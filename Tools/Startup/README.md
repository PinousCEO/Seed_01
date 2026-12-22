# Seven Bells 시작 화면

Unity 6000.3.13f1에서 `Codex_01`을 열고 `Assets/SevenBells/Entry.unity`에서 실행한다. 빌드에 포함되는 장면 순서는 Entry → Main → SevenBells다.

Android 기기 알림, 선택형 Google 로그인과 공지 푸시의 설정 경로 및 검증 절차는 [Firebase 연결 안내](FIREBASE.md)에 정리했다. 게스트 모드에서 마을 알림을 설정할 수 있다.

## Android 내장형 테스트 APK

Windows에서 저장소 루트 기준으로 실행한다. [출시 진행 기록](RELEASE.md)에 공개 배포 전 확인할 항목이 있다.

```powershell
$work = Join-Path 'D:\SevenBellsWork' ("SevenBells-" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
python -B Tools/Startup/build_android_test.py --work $work
```

- Unity Hub의 프로젝트 버전, Android Build Support, SDK 36, NDK, OpenJDK 및 Python 3.10 이상을 사용한다. 별도 설치한 경우 `UNITY_DATA`에 해당 Unity의 `Editor/Data` 경로를 지정한다.
- 위의 D 드라이브는 이 PC의 예시다. 빌드 중 생성되는 C++ 및 Gradle 중간 파일과 마지막 디버그 백업까지 고려해 작업 드라이브의 여유 공간이 24 GiB 미만이면 복사 전에 멈춘다. 30 GiB 이상 여유가 있는 로컬 SSD를 권장한다. 사용자 폴더가 다른 드라이브에 있다면 Gradle 캐시 여유 공간도 확인한다.
- [빌드 도구](build_android_test.py)가 저장소 밖 새 폴더에 현재 `Assets`, `Packages`, `ProjectSettings`를 복사하고 [테스트 전용 에디터 코드](AndroidPlaytest.cs)를 추가한다. 수정 중인 로컬 파일도 포함된다. 새 폴더에서만 Local로 전환하고 플레이어와 콘텐츠를 함께 만든다. 첫 임포트 시 패키지 복원과 충분한 디스크 여유가 필요하다.
- `$work/SevenBells-playtest.apk`는 ARM64·IL2CPP, 패키지 `com.sevenbells.playtest`, 표시 이름 ‘세븐벨즈 테스트’, 소환 보석 아이콘과 기본 테스트 서명을 사용한다. 프로젝트의 정식 Android 패키지는 `com.pinous.sevenbells`이다. 테스트 APK는 별도 설치되며 정식 서명은 아직 미설정이다. `$work/Android-playtest.log`에서 Unity 실행 결과를 확인한다.
- 빌드 후 [APK 검사](check_apk.py)가 자동 실행된다. 기존 파일만 재검사하려면 `python -B Tools/Startup/check_apk.py "$work/SevenBells-playtest.apk"`를 실행한다. 실제 터치·저장·렌더링은 설치 후 확인한다.
- 새 APK에서 `Legacy summon videos`가 0개, 0바이트인지 확인한다. 구형 APK는 기존 소환 영상 3개가 차지하는 용량을 별도로 표시한다. 이 값은 어드레서블 번들 합계에 포함되지 않는다.
- APK를 별도로 보관한 뒤 사본을 정리할 때는 이번 명령에서 만든 작업 폴더인지 확인한다. Unity 로그에는 실패 시 환경 변수 값이 포함될 수 있으므로 로그 원본을 공유하거나 커밋하지 않는다.
- 기기를 고른 뒤 Android SDK의 `adb -s <기기번호> install "$work/SevenBells-playtest.apk"`로 설치한다. 기존 설치가 있으면 신규 설치와 업데이트를 구분한다. 저장을 유지하는 업데이트에는 같은 서명과 `install -r`이 필요하다.
- 새 기기에서 인터넷 연결을 끈 채 게스트 시작 → 프롤로그 → 광장 → 원정 시작 → 1장 1라운드를 확인한다. 첫 라운드를 통과하고 다음 라운드에서 재실행해 광장 자동 로그인과 야영지 이어하기를 확인한다. 잠금이 풀리면 무기·장신구·펫 화면도 확인한다.

## 저장된 메뉴 캡처 검사

이 PC에서는 에뮬레이터를 사용하지 않는다. Python과 Pillow만으로 아래 검사를 실행할 수 있다. [메뉴 비교](../../작업기록/2026-12-21/review/index.html)에서 본문과 그림도 확인한다.

```powershell
python -B Tools/Startup/review_menu.py 작업기록/2026-12-21/review
python -B Tools/Startup/review_menu.py 작업기록/2026-12-21/review/gear-short.png
```

[파일 검사](review_menu.py)는 폴더를 주면 전환 순서, 탭 조합, 제목과 선택 표시를 확인한다. 사진 한 장을 주면 게임 화면 중앙의 밝기를 검사한다. 이전에 실패한 `hole-black.png`와 `hole-restore.png`는 각각 종료 코드 1이 정상이다. 어두운 연출이 없는 메뉴 화면에만 쓴다.

### 글꼴과 로딩 문구 검사

Pillow와 fonttools가 설치된 환경에서 `python -B Tools/Startup/review_text.py`를 실행한다. [문구 검사](review_text.py)는 런타임 C# 문자열에 직접 쓰인 문자와 두 글꼴의 문자표를 대조하고 시작 화면의 한·영 안내문, 다운로드 용량 예시, 0~100% 진행률을 기본 크기로 측정한다. 문자열을 조합한 최종 화면, 외부 데이터와 Unity의 실제 줄바꿈은 별도 확인한다.

## Android 메뉴와 화면 변경 반복 검사

**별도 시험 환경용 절차다. 이 PC에서 실행하지 않는다.**

아래 검사는 Pillow를 설치한 PC와 전용 가상 기기 `SevenBellsQA`에서 실행한다. 실제 기기나 사용자가 플레이하는 계정을 쓰지 않는다. 테스트 앱의 메뉴 방문 기록과 읽은 안내가 달라질 수 있다. 앱을 실행해 한국어 원정 광장을 열고 팝업을 닫는다. 화면은 기본 720×1560, 밀도 320dpi, Android 화면 크기 재정의 및 카메라 구멍 모의 설정은 꺼 둔다. 기기 번호를 확인하고 검사마다 빈 출력 폴더를 쓴다.

```powershell
$serial = 'emulator-5564'
$out = Join-Path $env:TEMP ("SevenBells-QA-" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
python -B Tools/Startup/test_navigation.py --serial $serial --cycles 30 --out "$out/nav"
```

- [메뉴 검사](test_navigation.py)는 7개 탭의 서로 다른 출발·도착 조합 42개를 6바퀴마다 한 번씩 시도한다. 30바퀴면 210회다. 선택 표시와 제목, 프로세스, 포커스와 앱 오류 로그를 확인한다. 첫 바퀴의 탭별 PNG를 직접 대조해야 한다. 제목이 맞아도 본문이 비었거나 잘린 문제는 이 검사만으로 판정할 수 없다.
- [화면 변경 검사](test_lifecycle.py)는 **원정 광장 또는 장비 화면**에서 시작한다. 각 시험이 끝나면 `summary.json`의 상태와 `restored.png`를 확인한다. 크기나 카메라 구멍을 바꾸는 시험은 `changed.png`도 확인한다. 검은 화면이나 앱 종료가 있으면 다음 시험으로 넘어가기 전에 기기 상태와 `events.log`를 확인한다.

```powershell
foreach ($case in @('home', 'resize', 'hole', 'combined')) {
    python -B Tools/Startup/test_lifecycle.py $case --serial $serial --out "$out/$case"
    if ($LASTEXITCODE -ne 0) { break }
}
```

`home`은 백그라운드 복귀, `resize`는 720×1280으로 변경, `hole`은 카메라 구멍 모의 설정을 검사한다. `combined`는 카메라 구멍을 켠 직후 해상도를 바꾼다. 각 시험이 끝나면 바꾼 설정을 복원한다. 도중에 검사를 강제 종료했다면 같은 가상 기기인지 확인하고 `adb -s $serial shell wm size`와 `adb -s $serial shell cmd overlay list --user 0`에서 원복 여부를 점검한다. 결과 파일에는 화면과 로그가 포함되므로 공유 전 확인한다.

## 로그인과 저장

첫 화면에서 **플레이 통계 · 꺼짐**을 누르면 [기기 내 통계](../Analytics/README.md)의 보관 기간과 항목이 표시된다. 선택하지 않아도 게스트로 시작할 수 있다. 로그인 전에 켜면 웹툰을 건너뛴 경우와 마지막 장까지 진행한 경우를 구분하고, 첫 원정 3라운드까지의 도달 단계를 기록한다. 광장 메뉴 → 원정 기록 → 플레이 통계에서 언제든지 중지하고 삭제할 수 있다.

- 새 기기에서 **게스트로 시작**을 선택한다. 이전 설치의 원정이 있는 경우에는 **원정 이어하기**가 표시된다.
- 필수 파일을 읽은 뒤 `ExpeditionProfile.Load(fromEntry:true)`로 원정을 불러온다. 최초 성공 시 기기별 게스트 ID와 자동 로그인 여부를 저장한다. 다음 실행부터는 바로 로딩이 시작된다.
- 광장 메뉴의 **설정 → 로그아웃**은 자동 로그인만 끈다. 원정과 게스트 ID는 보존되며 같은 기기에서 다시 이어갈 수 있다.
- 한 기기에 원정 하나를 사용한다. 기기 데이터 삭제나 기기 변경 시 게스트 ID만으로 복구할 수 없다. 표시용 ID는 서버 인증이나 리그 동기화에 쓰지 않는다.

### 첫 접속 프롤로그

- 새 원정 저장을 만든 뒤 광장이 열리기 전에 [일곱 개의 종탑](../../Codex_01/Assets/SevenBells/Startup/BellPrologue.cs)이 한 번 자동 재생된다. 예전 저장, 로그아웃 후 재로그인, 원정 복귀, Main 직접 실행에서는 자동 재생하지 않는다. 재생 중 앱을 종료하면 다음 로그인 때 처음부터 다시 보여준다.
- [세로 세 장](../../작업기록/2026-12-21/prologue/index.html)에 각각 다섯 컷이 차례로 나타난다. **한 번에 보기**로 그 장의 남은 컷을 펼치고 **다음 장**으로 넘긴다. 자동으로 다음 장으로 넘어가지 않는다. **이전 장**으로 되돌아가거나 UI 애니메이션을 끄면 다섯 컷을 한꺼번에 표시한다. 마지막 장의 **광장으로**, 오른쪽 위 **건너뛰기** 또는 기기 뒤로가기로 종료한다. **설정 → 안내 → 프롤로그 다시 보기**로 연 경우에는 **돌아가기**와 **닫기**로 설정에 복귀한다.
- [장면 구성](../../Codex_01/Assets/SevenBells/Startup/BellPrologue.Scenes.cs)과 [한국어·영어 배치 미리보기](../../작업기록/2026-12-21/prologue/game.html)를 대조한다. 첫 장에서만 [종소리](../../Codex_01/Assets/SevenBells/Content/Library/Audio/SFX/Guild/prologue_bell.wav)가 여섯 번 들린다. 2장에서 맷돌가재가 수문을 열고, 3장에서 성문이 공격받는다. 세공사가 보석을 건네면 길드장이 같은 색 셋을 맞춰 가재를 물리친다. 모션을 끄거나 즉시 펼친 부분은 효과음을 생략한다.
- `python -B -X utf8 Tools/Startup/review_text.py`로 두 언어에서 대사와 컷 경계의 간격, 그림 여덟 구역, 팩과 주소를 확인한다. 긴 기기와 최저 화질에서도 세공사의 손과 가로로 놓인 불 보석 세 개가 대사 위로 온전히 보이는지 확인한다. 반격 컷에서 불덩이가 집게를 맞히고 마지막 컷에서 가재가 물레방아 쪽으로 물러나야 한다.

## Addressables

`com.unity.addressables` 2.10.4를 쓴다. 로그인과 다운로드 안내, 오류 화면은 번들 없이 열린다. 원격 모드는 앱에 시작용 카탈로그를 두고 서버에서 변경된 카탈로그와 필요한 번들을 가져온다. 기기에 없는 파일의 합계를 십진 MB로 표시하고 동의한 뒤 받는다. ‘나중에’는 로그인 화면이나 원래 메뉴로 돌아간다. 같은 버전을 이미 받았다면 확인창을 생략한다. 기기 캐시가 지워지면 다시 받는다.

| 로드 시점 | SevenBells 그룹 | 해제 시점 |
| --- | --- | --- |
| 게스트 진입 전 `entry-required` | Plaza, Combat, Guild, Inventory, Guide, MenuAudio, Transitions | 로그아웃 또는 종료 |
| 장비·장신구·펫·소환 탭 | Cast | 해당 탭을 벗어나거나 전투 진입 |
| 전투 진입 전 | Battlefield, BattleAudio, SpellAudio, AugmentAudio | 메인 복귀 |
| 전투 편성·지역 선택 | Weapons, Terrain에서 장착 무기와 해당 지역 배경을 개별 로드 | 다음 전투가 열리거나 메인 복귀 |

광장과 전투 시트는 기존 `plaza/파일명`, `combat/파일명` 주소를 유지한다. 나머지는 `Assets/SevenBells/Content/Library/` 아래 상대 경로에서 확장자만 뺀다. 대소문자를 구분한다. 이 폴더는 원본 에셋이므로 프로젝트 최상위의 Unity 캐시 `Library/`와 구분한다.

같은 시점에 쓰는 에셋은 `pack/Inventory` 같은 인덱스로 한 번에 읽는다. 마지막 장비 아이콘은 `GameContent.Load<Sprite>("Watermill/GuildItems/items_14[item_299]")`로 조회한다. 큰 무기 이미지 300개와 지역 배경 38개는 각각 독립된 번들이다. 다른 지역으로 가거나 무기를 바꿔도 새로 필요한 파일만 요청한다. Main이나 SevenBells 장면을 에디터에서 직접 실행하면 원본으로 대체하므로 로딩 검사는 Entry에서 시작한다.

## 에셋 변경과 검증

1. 파일을 이동할 때는 `.meta`도 함께 옮긴다. 새 파일은 `Content/Library`에 넣고 분류를 바꿀 때만 `Editor/ContentBuild.cs`의 `Category`를 수정한다. Plaza와 Combat의 목록은 `Startup/EntryContent.cs`에서 관리한다.
2. Unity에서 **Seven Bells → Configure startup content**를 실행해 주소, 라벨과 `Content/Packs` 인덱스를 갱신한다. 원본과 인덱스, `Assets/AddressableAssetsData` 설정 및 각 `.meta`를 함께 관리한다.
3. **Seven Bells → Addressables → Validate content**로 주소 중복, 누락된 장비·지역 파일, 스프라이트 이름, 그룹과 인덱스 일치를 검사한다.
4. **Seven Bells → Addressables**에서 다음 표의 명령을 고른다. 명령이 끝나면 해당 모드로 설정이 저장된다. 모드를 바꿀 때는 메뉴나 스크립트를 사용한다. 프로필 이름만 바꾸면 그룹 경로와 카탈로그가 함께 전환되지 않는다.

| 명령 | PowerShell 모드 | 결과 |
|---|---|---|
| Build loopback preview | Preview | 이 PC의 127.0.0.1에서만 서버 통신을 시험한다. 일반 플레이어 제작은 차단한다. |
| Build remote content | Remote | 공개 HTTPS 주소를 사용하는 카탈로그와 서버용 파일을 만든다. |
| Build local content | Local | 번들을 앱에 다시 포함해 완전 오프라인으로 시험한다. |

Unity를 닫은 상태에서는 저장소 루트에서 같은 작업을 실행할 수 있다. `-Target`을 생략하면 현재 플랫폼을 사용한다. 다른 플랫폼은 해당 Unity 모듈이 필요하다.

```powershell
.\Tools\Startup\BuildContent.ps1 -ValidateOnly
.\Tools\Startup\BuildContent.ps1 -Target Android -Mode Preview
python -B Tools/Startup/delivery.py check
python -B Tools/Startup/delivery.py serve
```

`check`는 해시 검사 후 이번 배포의 총량과 용도별 파일 크기를 표시한다. `entry`는 첫 광장까지 필요한 번들 합계다. 장비·펫·소환 등에 쓰는 `gear and companions`는 처음 열 때만 필요하다. 원정은 `battle base`에 실제 편성과 지역에 해당하는 파일만 더한다. `weapons (all)`과 `terrain (all)`은 서버가 보유한 전체 합계다. 실제 다운로드 안내는 기기에 남은 캐시와 의존성을 반영해 카탈로그에서 계산한다.

별도 터미널에서 `python -B Tools/Startup/delivery.py verify-http`로 전체 파일을 다시 받아 SHA-256을 검사한다. 서버 종료는 Ctrl+C다. Windows 에디터에서 재생하려면 `-Target Win64 -Mode Preview`와 `delivery.py serve --target StandaloneWindows64`를 사용하고 Play Mode Script를 Use Existing Build로 설정한다. Android 기기에서 127.0.0.1은 기기 자신을 가리킨다. 실기기는 HTTPS 모드로 확인한다. 평문 통신 허용 범위는 변경하지 않았다.

## 원격 배포와 복구

저장소 루트에서 실행한다. `SB_CONTENT_ORIGIN`에는 게임에서 접근할 공개 HTTPS 접두 경로만 넣는다. 접두 경로는 배포 폴더의 루트와 일치해야 한다. 키·계정·서명 쿼리는 카탈로그에 남기지 않는다. 배포 권한은 마운트된 웹 폴더 쪽에서 관리한다.

```powershell
# 공개 주소와 서버에 연결된 웹 폴더가 환경에 설정돼 있을 때 실행
.\Tools\Startup\BuildContent.ps1 -Target Android -Mode Remote -Origin $env:SB_CONTENT_ORIGIN
python -B Tools/Startup/delivery.py check
python -B Tools/Startup/delivery.py publish --webroot "$env:SB_WEBROOT"
python -B Tools/Startup/delivery.py verify-http
```

1. 상대 경로는 `sevenbells/v1/Android/`다. Windows는 `StandaloneWindows64`, iOS는 `iOS`를 사용한다. 플랫폼마다 따로 빌드한다. 주소를 변경하면 앱이 가진 첫 카탈로그도 다시 만들어야 한다. **Preview 파일을 상용 서버에 그대로 올리지 않는다.**
2. 서버 원본은 `Codex_01/ServerData/`, 이번 빌드 목록은 `Codex_01/Library/SevenBells/<대상>.sha256`이다. 목록 첫 줄에는 서버 경로가 있다. 나머지는 파일별 해시다. 앱에 들어가는 파일은 `Library/com.unity.addressables/aa/<플랫폼>/`에 생성된다. 일반 플레이어 제작 시에도 콘텐츠가 다시 생성되므로 같은 프로젝트 상태에서 배포용 명령을 실행하고 실제 앱의 카탈로그와 대조한다.
3. 게시 도구는 목록에 있는 번들만 복사한 뒤 카탈로그 `.bin`, 마지막에 갱신 신호 `.hash`를 교체한다. 미리보기 주소와 손상된 파일, 내용이 다른 동명 번들은 거부한다. 오브젝트 스토리지에 직접 올릴 때도 같은 순서를 지킨다. 번들은 해시가 붙어 장기 캐시가 가능하다. 카탈로그와 해시는 매번 재검증한다. CDN에서 응답을 HTML 오류 페이지로 대체하지 않는다.
4. 릴리스마다 원본·목록·카탈로그 쌍과 `addressables_content_state.bin`을 비공개 보관한다. 콘텐츠 상태 파일은 웹 공개 대상에서 제외한다. 기존 번들은 이전 클라이언트 지원 기간 동안 보존한다. 되돌릴 때는 직전 카탈로그와 해시를 같은 순서로 복구하고 다시 검증한다. 앱 코드·직렬화 변경에는 새 앱 버전을 사용한다.
5. 실패 시 `Codex_01/Logs/Content-*.log`에서 원인을 확인한다. 네트워크 단절, 저장 공간 부족, 잘못된 파일을 해결한 뒤 게임에서 재시도한다. 캐시가 남은 상태와 새로 설치한 상태를 각각 확인한다. 카탈로그 요청 제한은 8초이며 번들은 25초 타임아웃과 2회 재시도를 사용한다.

배포 도구 자체 검사는 `python -B Tools/Startup/test_delivery.py`로 실행한다. [상점·수급 정책과 검증](../Business/README.md)은 별도로 관리한다.

## 격리된 Windows 로컬 콘텐츠 테스트

아래 두 스크립트는 `-Mode Local`에서 번들이 포함된 플레이어를 검사한다. 원격 모드는 위 HTTP 검사와 함께 빈 캐시의 다운로드 거절·수락, 캐시 재실행, 파일 누락 후 재시도를 따로 확인한다.

실제 사용자 저장소에 접근하지 않도록 별도 프로젝트 복사본에서만 테스트한다. 이 폴더의 `EntryTest.cs`와 `EntryBattleTest.cs`를 복사본의 `Assets/SevenBells`에 넣고 Company Name은 `SevenBellsIsolatedQA`, Product Name은 `SevenBellsEntry1218`로 지정한다. 테스트 빌드에만 `SEVEN_BELLS_ENTRY_QA`를 정의한다.

각 명령이 종료된 뒤 다음 명령을 실행한다. 출력 폴더의 `result.txt`와 장면별 캡처를 확인한다.

```powershell
.\SevenBells.exe -batchmode -noaudio -force-d3d11 -screen-fullscreen 0 -screen-width 720 -screen-height 1280 -entryTest D:\QA\first
.\SevenBells.exe -batchmode -noaudio -force-d3d11 -screen-fullscreen 0 -screen-width 720 -screen-height 1600 -entryTest D:\QA\return -returning -signout
```

첫 검사는 시작 버튼, 로딩, 광장 진입, 장비 탭과 복귀를 확인한다. 장비가 잠긴 계정에서는 화덕이 닫힌 대장간에 1장 3라운드 개방 안내가 표시되고, 작업 장면과 강화 메뉴가 없으며 장비 자료를 불러오지 않는지 확인한다. 하단 원정 탭으로 광장에 복귀하면 휴업 표시가 사라져야 한다. 이어서 메모리에서만 장비를 개방한 테스트 프로필로 장비 화면을 열고, 광장으로 돌아가기 전에 기존 게스트 프로필을 다시 연결한다. 두 번째 검사는 자동 로그인 후 로그아웃해 원정이 유지되는지 확인한다.

전투 검사에는 첫 명령 뒤에 `-entryBattle`을 추가하고 별도의 출력 폴더를 지정한다. 광장에서 원정을 시작해 주문 45의 검 이펙트가 실제로 전투 번들의 스티커를 그렸는지 확인하고 광장으로 돌아온다. 기존 야영 기록을 발견하면 덮어쓰지 않고 종료한다.
 실패 경로는 테스트 빌드의 광장 번들 하나에만 `.hold`를 덧붙인 뒤 첫 명령에 `-broken -restore`를 추가해 확인한다. 원본 파일을 복구하고 **다시 시도**를 눌러 광장까지 진행한다.
