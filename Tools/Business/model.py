"""Seven Bells 수급 시나리오와 가상 매출 계산. 로컬 세이브나 외부 서비스는 사용하지 않는다."""
import argparse
from dataclasses import dataclass
from functools import lru_cache
from itertools import product
import json
from pathlib import Path
import re


GAME = Path(__file__).resolve().parents[2] / "Codex_01" / "Assets" / "SevenBells"


def source(name):
    return (GAME / name).read_text(encoding="utf-8-sig")


def read_values(text, pattern):
    found = re.search(pattern, text)
    if not found:
        raise ValueError(f"게임 코드에서 설정을 찾지 못했습니다. 수급 식을 확인하세요. {pattern}")
    return tuple(map(int, found.groups()))


@dataclass(frozen=True)
class Wallet:
    gold: int
    stones: int
    keys: int

    def __add__(self, other):
        return Wallet(self.gold + other.gold, self.stones + other.stones, self.keys + other.keys)

    def times(self, n):
        return Wallet(self.gold * n, self.stones * n, self.keys * n)


PROFILE = source("ExpeditionProfile.cs")
CATALOG = source("ExpeditionProfile.Store.cs")
SILK_WON, = read_values(CATALOG, r"new\(Silk,\s*[^,]+,\s*(\d+),")
PASS_WON, = read_values(CATALOG, r"new\(Pass,\s*[^,]+,\s*(\d+),")
START = Wallet(*read_values(PROFILE, r"silver\s*=\s*(\d+);\s*seals\s*=\s*(\d+);\s*tickets\s*=\s*(\d+);"))
KEYS, EXTRA = read_values(PROFILE, r"BundleKeys\s*=\s*(\d+),\s*BundleDraws\s*=\s*BundleKeys\s*\+\s*(\d+)")
REGIONS = json.loads(source("Resources/RegionalEncounters.json"))["regions"]
ADS = source("RewardedAds.cs")
SILVER, STONES = read_values(ADS, r"ShopSilverAmount\s*=\s*(\d+),\s*ShopSealsAmount\s*=\s*(\d+)")
FREE, = read_values(source("Belfry.cs"), r"FreeEntries\s*=\s*(\d+)")


@lru_cache(maxsize=1)
def limits():
    def values(pattern):
        match = re.search(pattern, ADS)
        if not match:
            raise ValueError("RewardedAds.cs 광고 위치와 한도를 확인하세요.")
        return [v.strip() for v in match[1].split(",") if v.strip()]

    names = values(r"enum AdPlacement\s*\{([^}]+)\}")
    counts = values(r"DailyCaps\s*=\s*\{([^}]+)\}")
    return dict(zip(names, map(int, counts), strict=True))


@lru_cache(maxsize=None)
def chapter_payout(chapter):
    rooms = REGIONS[chapter - 1]["rounds"]
    return Wallet(*(sum(room[k] for room in rooms) for k in ("silver", "stones", "keys")))


def belfry(stage, oaths):
    # Belfry.Silver / Keys. 맹세 개수만 입력한다.
    gold = (60 + 15 * stage) * (100 + 25 * oaths) // 100
    return Wallet(gold, 0, 3 if stage >= 6 else 2 if stage >= 3 else 1)


@dataclass(frozen=True)
class Day:
    payout: Wallet
    extra_draws: int
    claims: int
    wins: int

    def draws(self, days, initial_keys):
        packs, left = divmod(initial_keys + self.payout.keys * days, KEYS)
        draws = packs * (KEYS + EXTRA) + days * self.extra_draws
        return draws, left, draws // 50


def scenarios(chapter, stage, oaths, stress=False):
    caps = limits()
    if caps != dict(Revive=0, FreeSummon=1, ShopSilver=0, ShopSeals=0, DoubleReward=1, DungeonEntry=0):
        raise ValueError("보상 정책이 달라졌습니다. 시나리오를 갱신하세요.")
    story = chapter_payout(chapter)
    tower = belfry(stage, oaths)
    # 종탑이 열린 계정이 매일 일일 의뢰 한 번 수령.
    base = story + tower.times(FREE) + Wallet(0, 0, 1)
    yield "기본", Day(base, 0, 0, FREE)
    yield "원정 2배와 1회 소환", Day(base + story, 1, 2, FREE)
    if not stress:
        return
    # Historical stress cases only. No in-game switch.
    caps = dict(FreeSummon=3, ShopSilver=3, ShopSeals=2, DoubleReward=5, DungeonEntry=2)
    supplies = Wallet(caps["ShopSilver"] * SILVER, caps["ShopSeals"] * STONES, 0)
    draws = caps["FreeSummon"]
    for name, entries in (("추가 입장 없이 보급", 0), ("추가 입장과 보급 포함", caps["DungeonEntry"])):
        doubles = min(caps["DoubleReward"], 1 + FREE + entries)
        full = base + story + tower.times(entries + doubles - 1) + supplies
        claims = entries + doubles + caps["ShopSilver"] + caps["ShopSeals"] + draws
        yield "구안 " + name, Day(full, draws, claims, FREE + entries)


def audit(stress=False):
    routes = product(range(1, len(REGIONS) + 1), range(1, 31), range(5))
    samples = []
    for chapter, stage, oaths in routes:
        base, *_, high = (d.payout for _, d in scenarios(chapter, stage, oaths, stress))
        samples.append((high.gold / base.gold, high.stones / base.stones, high.keys / base.keys))
    return len(samples), [(min(col), max(col)) for col in zip(*samples)]


def sales(players, silk, passes, both, impressions, ecpm):
    payers = silk + passes - both
    if players <= 0 or min(silk, passes, both, impressions, ecpm) < 0:
        raise ValueError("대상 인원은 양수, 나머지 입력은 0 이상이어야 합니다.")
    if both > min(silk, passes) or payers > players:
        raise ValueError("상품별 구매자와 중복 구매자 수를 확인하세요.")
    return payers, silk * SILK_WON + passes * PASS_WON, impressions * ecpm / 1000


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stress", action="store_true", help="이전 보급·추가 입장 조건까지 비교")
    parser.add_argument("--chapter", type=int, choices=range(1, len(REGIONS) + 1),
                        default=1, metavar="장", help=f"원정 1~{len(REGIONS)}장")
    parser.add_argument("--stage", type=int, choices=range(1, 31), default=1, metavar="단계", help="종탑 1~30단계")
    parser.add_argument("--oaths", type=int, choices=range(5), default=0, help="맹세 개수")
    parser.add_argument("--days", type=int, default=28)
    parser.add_argument("--initial-keys", type=int, default=START.keys, help="첫날 시작 열쇠")
    parser.add_argument("--audit", action="store_true", help="전체 원정과 종탑 조합의 수급 격차")
    parser.add_argument("--sales", type=int, nargs=6,
                        metavar=("대상", "장식", "영상생략", "둘다", "유효노출", "천회당원"))
    args = parser.parse_args()
    if args.days < 1 or args.initial_keys < 0:
        parser.error("기간은 1일 이상, 시작 열쇠는 0개 이상이어야 합니다.")
    if args.sales is not None:
        try:
            buyers, iap, ads = sales(*args.sales)
        except ValueError as error:
            parser.error(str(error))
    print(f"종탑 개방 후 가정 | 원정 {args.chapter}장 1승 · 종탑 {args.stage}단계 · 맹세 {args.oaths}개 · 의뢰 수령")
    print(f"시작 열쇠 {args.initial_keys}개 · {args.days}일간 장비 묶음 소환 · 다른 교환과 수령 제외")
    print("경로 | 하루 종탑 승리 | 하루 광고 보상 횟수 | 하루 금화 | 각인석 | 열쇠 | 추가 단발 | 누적 소환 | 잔여 열쇠 | 선택 가능 횟수")
    for name, day in scenarios(args.chapter, args.stage, args.oaths, args.stress):
        w = day.payout
        print(name, day.wins, day.claims, w.gold, w.stones, w.keys, day.extra_draws,
              *day.draws(args.days, args.initial_keys), sep=" | ")
    if args.audit:
        count, ranges = audit(args.stress)
        label = "구안 추가 입장과 보급 포함" if args.stress else "원정 2배와 1회 소환"
        print(f"전체 {count:,}개 조합 | {label} ÷ 기본 | 하루 지급량 배율 범위")
        for name, (low, high) in zip(("금화", "각인석", "열쇠"), ranges):
            print(f"{name} {low:.3f}~{high:.3f}배")
    if args.sales is not None:
        players = args.sales[0]
        arppu = f"{iap / buyers:,.2f}원" if buyers else "해당 없음"
        print(f"가격 가정 | 장식 {SILK_WON:,}원 · 영상 생략 {PASS_WON:,}원")
        print(f"가상 {args.days}일 누계 | {players:,}명 중 구매 {buyers:,}명 ({buyers / players:.2%})")
        print(f"결제 총액 {iap:,}원 · 결제자당 {arppu} · 대상자당 {iap / players:,.2f}원")
        print(f"광고 수입 가정 {ads:,.2f}원 · 결제와 단순 합계 {iap + ads:,.2f}원 · 비용 미반영")


if __name__ == "__main__":
    main()
