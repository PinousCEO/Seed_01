# 세븐벨즈 모바일 출시 준비

**다음 요청 예시**　“세븐벨즈 출시 준비 이어서 해줘. 이 PC에서는 에뮬레이터 없이 저장된 자료와 소스부터 점검해.”

## 현재 단계 · 2026-12-21

**이 PC에서는 사용자 요청에 따라 Android 에뮬레이터를 실행하거나 제어하지 않는다.** 작업 중 PC 비정상 재시작이 있었고 원인은 확정되지 않았다. [메뉴 7개 실제 캡처](../../작업기록/2026-12-21/review/index.html)와 [작업 기록](../../작업기록/2026-12-21.md)을 먼저 확인한다. 무료 비공개 테스트는 제안 단계다. [담당자 확인 항목](#출시-담당자가-정할-항목)도 참고한다.

### 게임 재검수 · 12월 21일 최신 소스

- 새 원정 저장에서 [일곱 개의 종탑](../../작업기록/2026-12-21/prologue/game.html)이 한 번 자동으로 열린다. 설정 → 안내 → 프롤로그 다시 보기로도 볼 수 있다. 세 장에 다섯 컷씩 결계가 사라진 이유, 수문을 연 맷돌가재의 습격, 길드장의 첫 반격을 보여 준다. [습격과 홍수](../../작업기록/2026-12-21/prologue/raid/art.md) 및 [반격 원화](../../작업기록/2026-12-21/prologue/stand/art.md)를 Guild 팩과 주소 목록에 등록했다. [한 컷씩 보기](../../작업기록/2026-12-21/prologue/index.html)는 무음 브라우저 미리보기다. 현재 C# 컴파일과 [흐름 모의 검사](../../작업기록/2026-12-21/prologue/stand/flow.txt) 520회, 한영 대사 30개와 두 원화의 여덟 영역 검사를 통과했다. 새 연출의 Unity 렌더링과 실제 기기 검증이 남았다.
- [이전 버전 에디터 캡처](../../작업기록/2026-12-21/prologue/plaza-game.html)와 [교체 도중 촬영한 네 컷](../../작업기록/2026-12-21/prologue/cats-game.html)은 과거 기록이다. 새 연출로 다시 촬영할 때는 가장 낮은 화질과 기본 화질에서 성문 타격과 반격 때 집게의 위치, 보석 세 개가 보이는지, 두 대사 영역이 그림과 겹치지 않는지 대조한다. 종소리는 1장에서만 여섯 번 울린다.
- 다음 Android 배포 때 현재 Guild와 MenuAudio를 포함한 Addressables와 카탈로그를 새로 생성한다. 실기기에서 다운로드 후 첫 로그인과 음량, 1080×1920과 노치 화면, 기기 뒤로가기, 중단 후 재시도, 2·3장의 자연 재생과 읽기 지연을 확인한다. [검사 순서](README.md#첫-접속-프롤로그)

- [정수와 증강 검수](../../작업기록/2026-12-21.md#원정-정수와-증강-선택-재검수)에서 보스 처치 후 증강, 대상 없는 공격 정수, 첫 원정의 반복 후보와 힌트를 수정했다. [같은 조건의 전후 비교](../../작업기록/2026-12-21/tempo/story.csv)는 각 1,760판이다. [재현 명령](../Balance/README.md#12월-21일-정수와-증강-선택-검사)과 1장 24판을 포함한 `check_mobile.py --test`를 사용한다. 실기기에서는 일반 원정 동시 발사, 정수 선택 문구, 3턴 효과 표시와 보스 처치 후 결과창 연결을 확인한다. 순위전 보상 선택과 주기는 기존 입력 재생을 위해 유지했다.

- [원정 광장 Unity 플레이 모드 캡처 18장](../../작업기록/2026-12-21/review/unity/index.html)과 [장면별 검증표](../../작업기록/2026-12-21/review/unity/checks.md)를 먼저 본다. [재검수](../../작업기록/2026-12-21.md#광장-unity-플레이-모드-재검수)에서 연구소·성문 시계와 메뉴가 겹치는 현상, 부두 아래쪽 입력이 광장으로 가는 현상을 재현하고 수정했다. 테스트 데이터와 카메라 렌더링을 사용한 Unity 검사다. 실기기에서는 노치 주변 배경, 공사 시계와 부두를 실제로 눌렀을 때 열리는 창을 확인하고 [지붕 비율 검사](review_plaza.py)를 다시 실행한다.
- [이전 배경 비교](../../작업기록/2026-12-21/review/plaza-check.png)는 중간 빌드와 과거 브라우저 미리보기다. 메뉴 전환 검사는 그림 왜곡을 판별하지 않는다.
- [이번 검수 기록](../../작업기록/2026-12-21.md#게임-재검수와-오류-수정)에 수정 범위와 재현 명령을 남겼다. 진행 기록 저장, 구형 도감 복구, 야영지 검증, 장비 강화 복귀, 상점과 소환의 입력 처리, 전투와 결과창 조작, 방앗간 알림을 보완했다.
- 새 시드 1,800판에서 70,058턴과 야영지 복원 8,700회를 검사했다. Android 일반·개발 조건의 런타임 C# 257개를 각각 오프라인 컴파일했다. `python -B Tools/Startup/check_mobile.py --test`와 [문구 검사](review_text.py)가 통과했다. 문구 검사는 Pillow와 fonttools를 사용한다.
- **다음 화면 확인은 실기기에서 진행한다.** 화면 재생성 후 검게 남는 현상과 응답 없음부터 확인한다. 이어서 짧은 화면의 장신구 이름과 능력치, 강화 → 재료 던전 → 강화 복귀, 상점 날짜 변경, 소환·합성 결과 닫기, 증강 선택 중 일시정지와 복귀, 방앗간 자동 정산 뒤 알림을 확인한다. 기존 메뉴 캡처 7장 및 전환 210건은 수정 전 자료다. 최신 소스의 APK는 만들지 않았다.

### 바로 이어서 할 일 · Android 알림 및 계정

- **다음 입력은 Firebase 프로젝트 ID**다. [Firebase 연결 순서](FIREBASE.md#프로젝트-연결-순서)에 따라 조회부터 진행한다. 담당자는 Google·Firebase 계정이 있다고 확인했다. 이 PC에서 CLI 15.27.0의 로그인 기록을 확인했다. 대상 프로젝트, 실제 권한 및 Play Console 개발자 등록 상태는 미확인이다. 비밀번호·키·인증 코드를 받지 않는다.
- 프로젝트의 `com.pinous.sevenbells` Android 앱과 서명 지문, Google 제공자 활성화가 필요하다. [연결 도구](connect_firebase.py)로 패키지와 OAuth 구성을 검증한 뒤 `--save`로 로컬에 저장한다. [빌드 후크](../../Codex_01/Assets/SevenBells/Editor/AndroidServicesBuild.cs)가 패키지별로 Firebase를 포함한다. 아직 운영 설정을 내려받거나 실제 공지를 보내지 않았다.
- **현재 소스**에는 서버 없이 건설·증축, 방앗간, 배달을 예약하는 로컬 알림과 선택형 Google 인증·FCM 공지가 있다. Google 로그인은 기기 내 원정 기록을 업로드·복원하지 않는다. 앱 내 게임 계정 삭제는 본인 재인증을 거친다. 운영 전 외부 삭제 요청 웹페이지와 개인정보처리방침 보완이 필요하다.
- Unity 전체 패키징 전 단계로 Java 소스 3개, Unity Android 빌드 후크와 어댑터를 쓴 C# 브리지를 컴파일했다. 가상 설정 및 CLI·발송 테스트 27개, 두 알림 처리 모의 검사 32건과 Android 내보내기 모의 검사 6건을 통과했다. [실기기 승인 항목](FIREBASE.md#실기기-승인-항목)은 모두 미검증이다.

### 패키지와 고객 문의

- Android 정식 패키지는 `com.pinous.sevenbells`, 고객지원은 [PINOUS 홈페이지](https://www.pinous.co.kr/)의 문의 주소 `ceo@pinous.co.kr`로 결정했다. [프로젝트 설정](../../Codex_01/ProjectSettings/ProjectSettings.asset)에 반영했다. Play Console의 패키지 등록 여부와 메일 수신은 확인 전이다. 테스트 패키지와는 별도 설치되므로 진행도 이관을 전제하지 않는다.
- [광장 설정](../../Codex_01/Assets/SevenBells/MainMenu.Settings.cs)의 안내에서 [국문 방침](https://www.pinous.co.kr/privacy.html) 또는 [영문 방침](https://www.pinous.co.kr/privacy-eng.html)을 연다. 두 주소는 [Main 씬](../../Codex_01/Assets/SevenBells/Main.unity)에 있다. 문의를 누르면 주소만 채운 편지 쓰기를 요청한다. 이용약관은 공개 주소가 없어 비활성이다.
- 두 방침은 2024년 10월 19일 시행된 회사 공통 문서다. 홈페이지의 문의 주소를 사용했고, 방침 본문에는 개인정보 담당자 연락처로 전화번호가 기재돼 있다. 출시 전에 세븐벨즈의 실제 처리 내역을 반영해 공통 방침을 보완하거나 별도 URL을 공개한다. [Google Play 사용자 데이터 정책](https://support.google.com/googleplay/android-developer/answer/10144311?hl=ko)에 따라 앱과 Play Console의 링크를 함께 점검한다.
- 문서 검토 시 [게스트 식별자와 자동 로그인](../../Codex_01/Assets/SevenBells/Startup/GuestSession.cs), 기기 내 저장과 삭제 방법, 고객 문의 메일, CDN 로그와 포함 SDK의 실제 수집·제공·보관·삭제 범위를 각각 대조한다. 로그아웃은 자동 로그인만 끈다. [순위 전송](../../Codex_01/Assets/SevenBells/MainMenu.League.cs)을 켜는 배포에서는 별도 토큰·조합·기록 등의 처리도 확인한다.

### 설치본과 현재 소스의 차이

- 최초 오프라인 설치, 게스트 로그인, 강제 종료 후 야영지 복원과 1장 3라운드 장비 개방·강화는 [이전 게임 캡처 15장](../../작업기록/2026-12-21/android/index.html)에 있다. 이전 앱은 509,664,189바이트였다.
- **중간 빌드**는 이 PC의 `D:\SevenBellsWork\Review1221\SevenBells-playtest.apk`로 503,003,538바이트다. Gradle 결과와 해시가 같고 [APK 검사](check_apk.py)에서 기존 소환 영상 0개와 ARM64 라이브러리 7개의 ELF 및 APK 정렬을 확인했다. 전체 Unity 빌드는 마지막 디버그 백업에서 공간 부족으로 실패했다. 현재 [빌드 도구](build_android_test.py)는 작업 드라이브 여유가 24 GiB 미만이면 시작하지 않는다.
- 같은 테스트 서명으로 업데이트한 뒤 게스트 진행도, 무기 +1, 금화 121개를 확인했다. Android 16 API 36, 720×1560, x86_64의 ARM64 변환 환경, 4KB 페이지였다. 실물 ARM64·16KB, 장신구와 펫의 개방 후 화면 및 소환 재생은 미확인이다.
- **현재 소스**는 중간 빌드 촬영 후 상단을 분리하고 안내판·피해 계수 간격을 조정했다. 분리 후에도 남아 있던 광장 위아래의 별도 세로 배율을 제거했다. 새 패키지에 반영한 뒤 실기기에서 광장과 작업실을 다시 확인한다.

### 검사 결과와 남은 문제

1. [전투 검사](../Balance/StressCheck.cs)에서 야영지 복원 후 마물별 피해·적중 기록이 사라지는 문제를 고쳤다. 서로 다른 1,200판의 규칙 검사를 두 번 돌려 합계가 같았다. 이전 버전이 기록하지 않은 수치는 복원할 수 없다.
2. 중간 빌드에서 7개 탭 전환 210회, 장비 화면 홈 복귀와 720×1560 → 720×1280 → 원래 크기 복원이 통과했다. Input System 1.19.0에서 크기 변경·복원 시 총 4회 발생한 입력 예외는 1.20.1에서 이번 시험 중 0회였다.
3. **미해결**　카메라 구멍 모의 설정을 단독 변경했을 때 Unity가 APP_CMD_DESTROY까지 기록한 뒤 검게 남았다. 원래 설정은 복구됐으나 50초 안에 같은 장비 화면이 돌아오지 않았다. 앱 프로세스와 포커스가 살아 있고 오류 로그가 없어도 실패다. 이전 버전의 두 설정 동시 변경 중 응답 없음 1건과 같은 원인인지는 미확인이다. 실제 기기나 별도 테스트 환경에서 화면 구성 변경·액티비티 재생성 시 복구와 저장 유지를 확인한다.
4. [저장된 화면 검사](review_menu.py)는 Pillow로 기존 PNG와 전환 기록만 읽는다. 아래 명령은 기기·Unity를 구동하지 않는다.

```powershell
python -B Tools/Startup/review_menu.py 작업기록/2026-12-21/review
python -B Tools/Startup/review_menu.py 작업기록/2026-12-21/review/gear-short.png
```

5. 광장을 열고 팝업을 닫은 상태에서 세로 화면 전체를 PNG로 저장한다. Pillow와 NumPy가 있는 환경에서 `python -B Tools/Startup/review_plaza.py "새_광장_캡처.png"`로 지붕 구간의 가로·세로 배율을 비교한다. 2% 초과는 실패이며 원화와 대조되는 줄이 적어도 통과시키지 않는다. 기존 `review/plaza.png`는 2.61배로 실패하는 대조 자료다. Unity 플레이 모드에서는 `Seven Bells/검증/광장 배경 원본 비율`로 하늘·폐허·완공 바닥의 실제 메시도 검사한다. 시장·정원과 길잡이, 연구소와 시즌 버튼의 간격 및 터치 위치를 짧은 화면과 긴 화면에서 확인한다.

### 콘텐츠와 운영 상태

- 현재 [어드레서블 설정](../../Codex_01/Assets/AddressableAssetsData/AddressableAssetSettings.asset)은 루프백 미리보기다. [빌드 검사](../../Codex_01/Assets/SevenBells/Editor/ContentDelivery.cs)가 이 주소의 일반 플레이어 제작을 차단한다. 이 PC에서 확인한 시점에는 `SB_CONTENT_ORIGIN`과 `SB_WEBROOT`가 없었다. 다음 환경에서 다시 확인한다.
- [내장형 테스트 빌드](README.md#android-내장형-테스트-apk)는 별도 작업 폴더에서만 Local로 바꾼다. 앱 이름은 ‘세븐벨즈 테스트’, 패키지는 `com.sevenbells.playtest`이며 소환 보석을 임시 아이콘으로 쓴다. [PlayerSettings](../../Codex_01/ProjectSettings/ProjectSettings.asset)에는 세로 시작, 새 입력 시스템과 Android 대상 SDK 36을 적용했다. 원본의 회사·제품 이름은 출시 전 확정해야 한다.
- Unity 6000.3.13f1에서 주소 1,255개와 14개 그룹을 검증했다. Android Local 번들 351개는 총 364,089,897바이트이며 이 중 Cast가 50,459,872바이트다. 12월 20일의 272.48 MB는 새 배경 적용 전 원격 미리보기 수치다. 새 원격 배포 용량과 첫 다운로드량은 HTTPS 구성을 만든 뒤 따로 측정한다.
- 무기고·보석 세공실·펫 쉼터와 단일 강화 비용 상자의 비교 기준은 [12월 20일 게임 캡처](../../작업기록/2026-12-20/upgrade-cost/index.html)다. 당시 검사용 플레이어는 PNG를 직접 읽었다. 모바일은 번들 내 주소 확인과 해당 화면 진입을 따로 기록한다.
- 원정 20장 600라운드, 성장 던전 8종 100단계, 해금 경계 14개를 검사했다. 기기 간 저장 복구, 실결제, 실광고, 운영 서버, 모바일 서명·스토어 제출은 검증되지 않았다. 게스트는 기기 로컬 저장이다. [수익 모델](../Business/README.md)의 가격과 상품은 기획안이다.

### 권장 원격 배포 구성

1. 12월 21일 공개 DNS 조회에서 `pinous.co.kr`의 네임서버는 가비아였다. 기존 웹과 메일을 유지하고 서울 리전의 비공개 S3 버킷에서 [CloudFront OAC](https://docs.aws.amazon.com/AmazonCloudFront/latest/DeveloperGuide/private-content-restricting-access-to-s3.html)로 배포하는 안을 권장한다. 아직 개설·게시하지 않았다.
2. 제안 주소는 `https://cdn.pinous.co.kr`이다. [ACM 인증서](https://docs.aws.amazon.com/AmazonCloudFront/latest/DeveloperGuide/cnames-and-https-requirements.html)를 `us-east-1`에서 준비하고, 도메인 검증 후 CloudFront에 대체 도메인을 추가한다. 가비아에서 기존 레코드를 확인한 뒤 [CDN용 CNAME](https://docs.aws.amazon.com/AmazonCloudFront/latest/DeveloperGuide/CNAMEs.html)만 해당 배포에 연결한다. 운영과 시험 경로는 분리한다.
3. HTTPS 확인 후 `SB_CONTENT_ORIGIN`에는 주소 접두부만 설정한다. 운영 경로 예시는 `https://cdn.pinous.co.kr/sevenbells/v1/Android/`이다. 시작 화면은 앱에 두고 기존 [단계별 로드](README.md#addressables)를 유지한다. 최초 광장 진입, 작업실 첫 진입, 첫 전투의 실제 다운로드량을 각각 기록한다.
4. [배포 도구](delivery.py)의 `publish`는 파일시스템용이다. S3에는 별도 업로드 절차가 필요하다. `check`를 통과한 배포 목록만 사용한다. 해시가 붙은 번들에만 장기 캐시를 적용하고 카탈로그와 해시에는 캐시를 끈다. 번들 → 카탈로그 `.bin` → `.hash` 순서로 게시한 뒤 `verify-http`로 확인한다. 직전 번들은 남기고 키와 `addressables_content_state.bin`은 공개 대상에서 제외한다.
5. [CloudFront 종량제 안내](https://aws.amazon.com/cloudfront/faqs/) 기준 월 인터넷 전송 1 TB와 HTTP/HTTPS 요청 1천만 건의 무료 범위는 다른 배포와 공유될 수 있다. S3 보관과 요청, 초과 전송 등의 비용을 별도로 확인하고 예산 알림을 설정한다.

## 출시 담당자가 정할 항목

1. **첫 배포 범위**를 결정한다. 제안은 한국어 Android 무료 비공개 테스트다. 게스트 저장은 기기를 바꾸거나 앱 데이터를 지우면 복구할 수 없다. 이 조건을 테스터에게 알리고, 실결제·광고·온라인 순위·기기 간 동기화가 첫 배포에 필요한지 정한다.
2. **개발자 계정과 앱 이름**을 확인한다. Play Console 계정 소유자가 개인 또는 조직 인증, 개발자 표시명, 출시 국가, 대상 연령, 앱 이름을 확정한다. 등록 전 `com.pinous.sevenbells` 사용 가능 여부를 확인하고 고객지원 이메일 `ceo@pinous.co.kr`을 등록한다. [Google Play 앱 설정 안내](https://support.google.com/googleplay/android-developer/answer/9859152?hl=ko)를 참고한다.
3. **배포 권한과 파일 보관**을 결정한다. 업로드 키 담당자와 백업 위치를 지정한다. 비밀번호와 키 파일은 채팅에 올리지 않는다. 원격 콘텐츠를 제공하려면 운영할 HTTPS 경로와 게시 권한을 준비한다. 운영 주소가 정해지면 번들을 다시 만든 후 새 설치 용량과 업데이트 전송량을 측정한다.
4. **스토어 공개 정보**를 승인한다. 게임 처리 내역을 반영한 개인정보처리방침과 이용약관, 실제 SDK와 서버의 데이터 처리 목록, 앱 콘텐츠·등급 설문, 확률 안내, 그림·음원·글꼴 사용 권리와 스토어 자료를 확인한다. 비공개 테스트에는 [Google Play 데이터 보안 양식](https://support.google.com/googleplay/android-developer/answer/10787469?hl=ko)이 필요하다.
5. **테스트 참여자와 기기**를 확보한다. 실제 Android ARM64 기기에서 설치, 업데이트, 절전·통화 후 복귀, 오프라인 및 16KB 페이지 환경을 확인한다. 2023년 11월 13일 이후 만든 개인 계정이면 프로덕션 액세스 신청 직전까지 12명 이상이 14일 연속 참여한 비공개 테스트가 필요하다. [Play Console의 해당 계정 요건](https://support.google.com/googleplay/android-developer/answer/14151465?hl=ko)을 확인한다.

## 다음 세션에서 시작하는 순서

저장소 루트에서 실행한다. Windows 기준 Python 3.10 이상, .NET 8 런타임과 프로젝트 버전의 Unity가 필요하다. 기본 설치 위치가 다르면 `UNITY_DATA`에 해당 에디터의 `Editor/Data` 경로를 지정하고, 아래 PowerShell 명령에도 `-Unity`로 Unity.exe를 지정한다.

```powershell
git status --short --branch
git log -3 --oneline
python -B Tools/Startup/check_mobile.py
python -B Tools/Startup/check_mobile.py --test
python -B Tools/Startup/review_menu.py 작업기록/2026-12-21/review
```

1. 첫 Python 명령은 정식 Android 패키지 ID가 다르거나 명시되지 않으면 실패한다. 도구와 환경 변수는 존재 여부만 표시한다. 이전 브라우저의 체크 상태보다 현재 파일과 작업 기록을 우선한다.
2. `--test`는 [배포](test_delivery.py)·[APK 검사기](test_apk.py)·[Firebase 설정](test_firebase.py)·[CLI](test_connect_firebase.py)·[공지](test_send_notice.py)·[상점](../Business/test_model.py)·[조합 통신](../League/test_service.py) 테스트와 [게임 규칙](../Balance/README.md) 검사 3종을 실행한다. 로컬 임시 폴더와 루프백 테스트 서버를 사용한다. 회전 검사는 비교를 위해 기준일 2026-12-20을 고정했다. 실제 APK는 [별도 검사](check_apk.py)를 실행한다.
3. 마지막 명령은 저장된 탭 전환 기록과 비교용 PNG를 대조한다. Unity 콘텐츠 검증은 안정적인 빌드 환경에서 에디터의 **Seven Bells → Addressables → Validate content** 또는 [콘텐츠 도구](BuildContent.ps1)의 `-ValidateOnly` 옵션으로 별도 진행한다.

## Android 테스트와 배포 준비

1. [PlayerSettings](../../Codex_01/ProjectSettings/ProjectSettings.asset)에서 앱 이름, Android 패키지 ID, 버전, 아이콘과 서명 경로를 검토한다. 기존 배포가 있다면 같은 앱으로 업데이트할 수 있도록 Play 등록 정보와 대조한다. 현재 저장소에는 DefaultCompany와 Codex_01이 남아 있다. 영구 식별자나 키를 추측해 등록하지 않는다.
2. **HTTPS 주소가 준비된 경우** 공개 접두 경로를 `SB_CONTENT_ORIGIN`에 지정하고 아래 원격 명령을 쓴다. 접두 경로 뒤의 `/sevenbells/v1/Android`는 자동으로 붙는다. **주소가 없는 경우** 아래 로컬 명령으로 앱 내장형 테스트를 준비할 수 있다. 앱 설정, Android 플레이어 제작 경로, 오프라인 기동 검증도 독립적으로 진행한다.
3. [기존 스크립트](BuildContent.ps1)는 콘텐츠 전용이다. 활성 모드와 그룹 설정을 저장하므로 실행 전후 `git diff`를 비교한다. 임시 로컬 설정을 운영 설정으로 혼동하지 않는다. [프로젝트 원본 리소스](../../Codex_01/Assets/SevenBells/Content/Library/)와 Unity가 생성하는 `Codex_01/Library/`를 구분한다.
4. 실물 ARM64와 16KB 환경에서 `Entry → Main → SevenBells`, 야영지 복원과 업데이트 전후 저장을 검증한다. 1-3 무기고는 설치본에서 확인했다. 1-20 장신구, 2-5 펫은 잠금 안내까지 확인했다. 두 화면의 개방 이후 Cast 배경과 부족·최대 강화 표시를 비교한다. 종료 시 관찰된 ComputeBuffer 해제 경고도 기기에서 추적한다. 배포 설정 확정 후 별도로 서명한 내부 트랙용 AAB를 검증한다.
5. 원격판은 실제 앱이 다시 생성한 카탈로그와 업로드할 목록을 대조한다. 배포 시 [게시와 복구 절차](README.md#원격-배포와-복구)에 따라 번들 → 카탈로그 → 해시 순서와 HTTP 검증을 지킨다. 신규 설치·기존 캐시·중단·재시도·구버전 복구를 각각 기록한다. 로컬판으로 통과한 항목과 구분한다.

**원격 콘텐츠를 만드는 경우**

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Startup\BuildContent.ps1 -Target Android -Mode Remote -Origin $env:SB_CONTENT_ORIGIN
python -B Tools/Startup/delivery.py check --target Android
```

새 체크아웃에는 서버 파일과 해시 목록이 없다. 첫 명령이 성공한 뒤에만 두 번째 명령으로 해당 목록을 검사한다. 업로드는 별도다. `SB_WEBROOT`는 기존 게시 도구가 사용하는 웹 서버 연결 폴더다. 키, 비밀번호, 서명 URL, 서버 산출물과 사용자 저장 파일은 커밋하지 않는다.

**서버 없이 새 테스트 APK를 만드는 경우**

아래 명령을 실행하면 앱과 내장 콘텐츠를 함께 만들고 APK까지 검사한다. 기존 APK의 검증만 필요하면 [사용법](README.md#android-내장형-테스트-apk)을 따른다.

```powershell
$work = Join-Path 'D:\SevenBellsWork' ("SevenBells-" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
python -B Tools/Startup/build_android_test.py --work $work
```

**원본 프로젝트의 활성 설정을 변경해 내장형 콘텐츠만 만드는 경우**

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Startup\BuildContent.ps1 -Target Android -Mode Local
```

## 후속 작업과 진행 기록

[오프라인 점검표 35개](../../작업기록/2026-12-20/launch/index.html)에서 각 행을 펼치면 완료 기준, 구현 위치, 공식 문서가 보인다. 아래 표를 다음 세션과 공유하는 진행 기록으로 쓴다. 항목을 완료할 때 확인한 날짜·기기·빌드·근거 링크와 다음 단계를 남긴다.

| 분류 | 남은 작업 | 지금 확인할 내용 |
|---|---|---|
| 01 출시 설정 | 6 | 대상, 표시명과 Play ID 대조, 아이콘, 클린 체크아웃, 서명, AAB |
| 02 콘텐츠 배포 | 4 | HTTPS, 새 번들 및 크기, 게시·복구, 다운로드 장애 |
| 03 플레이 검증 | 6 | 저장 이관, 해금, 기기 UI, 보상, 성능, [성장 속도](../Balance/Earned.md) |
| 04 스토어 심사 | 6 | 약관·문의, 데이터, 등급·확률, 권리, 등록 자료, 테스트 트랙 |
| 05 출시 운영 | 3 | 품질 기준, 장애 대응, 첫 공개 및 업데이트 |
| 06 계정·랭킹 선택 시 | 3 | [Google 로그인·FCM 실기기 검증](FIREBASE.md), 클라우드 복구 및 외부 삭제 요청, [온라인 순위 검증](../League/README.md) |
| 07 판매·광고 선택 시 | 4 | 장식 상품, 결제·환불, 광고 중단 복구, 영상 생략 상품 판단 |
| 08 iOS 선택 시 | 3 | 서명·전용 콘텐츠, 개인정보와 심사, TestFlight |
