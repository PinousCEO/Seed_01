"""시나리오를 바꿀 때 실제 게임 규칙과 기획 표를 함께 확인한다."""
import unittest

if __package__:
    from . import model
else:
    import model

Wallet = model.Wallet


class Economy(unittest.TestCase):
    def test_ledger(self):
        self.assertEqual(model.START, Wallet(120, 6, 5))
        self.assertEqual((model.KEYS, model.EXTRA), (10, 1))
        self.assertEqual(sum(len(r["rounds"]) for r in model.REGIONS), 600)
        self.assertEqual(sum(map(model.chapter_payout, range(1, 21)), Wallet(0, 0, 0)),
                         Wallet(9722, 92, 40))
        self.assertEqual(model.chapter_payout(1), Wallet(214, 4, 2))
        self.assertEqual(model.chapter_payout(20), Wallet(812, 5, 2))

    def test_tower(self):
        self.assertEqual(model.FREE, 2)
        self.assertEqual([model.belfry(n, 0).keys for n in (2, 3, 5, 6)], [1, 2, 2, 3])
        self.assertEqual(model.belfry(1, 1), Wallet(93, 0, 1))
        self.assertEqual(model.belfry(30, 4), Wallet(1020, 0, 3))

    def test_early(self):
        base, light, fixed, high = (d for _, d in model.scenarios(1, 1, 0, stress=True))
        self.assertEqual(base.payout, Wallet(364, 4, 5))
        self.assertEqual(model.START + base.payout, Wallet(484, 10, 10))
        self.assertEqual(base.draws(1, 5), (11, 0, 0))
        self.assertEqual(base.draws(8, 5), (44, 5, 0))
        self.assertEqual(base.draws(9, 5), (55, 0, 1))
        self.assertEqual(base.draws(28, 5), (154, 5, 3))
        self.assertEqual(light.draws(28, 5), (248, 1, 4))
        self.assertEqual(fixed.payout, Wallet(908, 14, 9))
        self.assertEqual((fixed.claims, fixed.wins), (11, base.wins))
        self.assertEqual(fixed.draws(28, 5), (359, 7, 7))
        self.assertEqual(high.draws(28, 5), (480, 9, 9))
        self.assertEqual(high.payout, Wallet(1208, 14, 13))
        self.assertEqual((high.claims, high.wins, high.extra_draws), (15, 4, 3))

    def test_late_and_caps(self):
        self.assertEqual(model.limits(), dict(Revive=0, FreeSummon=1, ShopSilver=0,
                                              ShopSeals=0, DoubleReward=1, DungeonEntry=0))
        base, *_, high = (d for _, d in model.scenarios(20, 30, 4, stress=True))
        self.assertEqual(base.payout, Wallet(2852, 5, 9))
        self.assertEqual(high.payout, Wallet(9964, 16, 29))
        self.assertEqual(high.draws(28, 0), (975, 2, 19))

    def test_current_policy(self):
        base, active = [d for _, d in model.scenarios(1, 1, 0)]
        self.assertEqual((active.claims, active.wins, active.extra_draws), (2, base.wins, 1))
        self.assertEqual(active.payout, Wallet(578, 8, 7))
        count, spread = model.audit()
        self.assertEqual(count, 3000)
        self.assertEqual([(round(lo, 3), round(hi, 3)) for lo, hi in spread],
                         [(1.095, 1.844), (2.0, 2.0), (1.222, 1.4)])

    def test_spread(self):
        count, ranges = model.audit(stress=True)
        self.assertEqual(count, 3000)
        self.assertEqual([(round(lo, 3), round(hi, 3)) for lo, hi in ranges],
                         [(2.499, 3.890), (3.2, 3.5), (2.6, 3.222)])


class Revenue(unittest.TestCase):
    def test_overlap_and_zero(self):
        self.assertEqual(model.sales(1000, 10, 5, 2, 600, 10000), (13, 82500, 6000))
        self.assertEqual(model.sales(1000, 0, 0, 0, 0, 0), (0, 0, 0))
        self.assertEqual(model.sales(1, 1, 1, 1, 0, 0), (1, 13200, 0))

    def test_invalid_populations(self):
        for args in [(0, 0, 0, 0), (10, 9, 5, 1), (10, 4, 3, 4), (1, -1, 0, 0)]:
            with self.subTest(args=args), self.assertRaises(ValueError):
                model.sales(*args, 0, 0)


if __name__ == "__main__":
    unittest.main()
