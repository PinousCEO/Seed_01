# 세븐벨즈 모바일 출시 준비

**다음 요청 예시**　“세븐벨즈 출시 준비 이어서 해줘. 안드로이드에서 처음 설치해 광장과 첫 전투까지 확인하는 단계부터 진행해.”

## 현재 단계 · 2026-12-20

**첫 목표는 Android 기기에서 새로 설치한 뒤 게스트로 시작해 광장과 첫 전투까지 들어가는 것이다.** 한국어 무료 비공개 테스트를 먼저 진행하는 제안이다. 출시 국가, 앱 ID, 사업자명, 판매 상품, 배포 주소는 확정 전이다. 사용자가 새로 정한 범위가 있으면 그 결정을 우선한다.

- 현재 [어드레서블 설정](../../Codex_01/Assets/AddressableAssetsData/AddressableAssetSettings.asset)은 루프백 미리보기다. [빌드 검사](../../Codex_01/Assets/SevenBells/Editor/ContentDelivery.cs)가 이 주소의 일반 플레이어 제작을 차단한다. 이 PC에서 확인한 시점에는 `SB_CONTENT_ORIGIN`과 `SB_WEBROOT`가 없었다. 다음 환경에서 다시 확인한다.
- 게임에는 무기고·조명으로 비춘 보석 세공실·펫 쉼터와 단일 강화 비용 상자가 반영됐다. [최종 게임 캡처](../../작업기록/2026-12-20/upgrade-cost/index.html)와 [검증 기록](../../작업기록/2026-12-20.md)을 참고한다. 새 배경 3종은 검사 플레이어에서 PNG를 직접 읽었으므로 새 Cast 번들 로딩은 미확인이다.
- Unity 6000.3.13f1에서 주소 1,255개와 14개 그룹을 검증했다. 기존 Android 미리보기는 **새 배경 반영 전** 352개 파일 합계 272.48 MB였다. 새로 만든 앱의 설치 크기와 첫 다운로드량은 따로 측정한다.
- 원정 20장 600라운드, 성장 던전 8종 100단계, 해금 경계 14개를 검사했다. 기기 간 저장 복구, 실결제, 실광고, 운영 서버, 모바일 서명·스토어 제출은 검증되지 않았다. 게스트는 기기 로컬 저장이다. [수익 모델](../Business/README.md)의 가격과 상품은 기획안이다.

## 다음 세션에서 시작하는 순서

저장소 루트에서 실행한다. Windows 기준 Python 3.10 이상, .NET 8 런타임과 프로젝트 버전의 Unity가 필요하다. 기본 설치 위치가 다르면 `UNITY_DATA`에 해당 에디터의 `Editor/Data` 경로를 지정하고, 아래 PowerShell 명령에도 `-Unity`로 Unity.exe를 지정한다.

```powershell
git status --short --branch
git log -3 --oneline
python -B Tools/Startup/check_mobile.py
python -B Tools/Startup/check_mobile.py --test
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Startup\BuildContent.ps1 -Target Android -ValidateOnly
```

1. 첫 Python 명령은 설정을 읽고 도구와 환경 변수의 존재 여부만 표시한다. 이전 브라우저의 체크 상태보다 현재 파일과 작업 기록을 우선한다.
2. `--test`는 [배포](test_delivery.py)·[상점](../Business/test_model.py)·[조합 통신](../League/test_service.py) 테스트와 [게임 규칙](../Balance/README.md) 검사 3종을 실행한다. 로컬 임시 폴더와 루프백 테스트 서버를 사용한다. 회전 검사는 비교를 위해 기준일 2026-12-20을 고정했다.
3. 마지막 명령은 Unity에서 해당 프로젝트를 닫고 실행한다. 열려 있다면 에디터의 **Seven Bells → Addressables → Validate content**도 가능하다. 새 체크아웃은 첫 임포트와 패키지 복원이 필요하다. `-ValidateOnly`는 번들을 만들지 않는다.

## 첫 설치 테스트에 필요한 작업

1. [PlayerSettings](../../Codex_01/ProjectSettings/ProjectSettings.asset)에서 앱 이름, Android 패키지 ID, 버전, 아이콘과 서명 경로를 검토한다. 기존 배포가 있다면 같은 앱으로 업데이트할 수 있도록 Play 등록 정보와 대조한다. 현재 저장소에는 DefaultCompany와 Codex_01이 남아 있다. 영구 식별자나 키를 추측해 등록하지 않는다.
2. **HTTPS 주소가 준비된 경우** 공개 접두 경로를 `SB_CONTENT_ORIGIN`에 지정하고 아래 원격 명령을 쓴다. 접두 경로 뒤의 `/sevenbells/v1/Android`는 자동으로 붙는다. **주소가 없는 경우** 아래 로컬 명령으로 앱 내장형 테스트를 준비할 수 있다. 앱 설정, Android 플레이어 제작 경로, 오프라인 기동 검증도 독립적으로 진행한다.
3. [기존 스크립트](BuildContent.ps1)는 콘텐츠 전용이다. 활성 모드와 그룹 설정을 저장하므로 실행 전후 `git diff`를 비교한다. 임시 로컬 설정을 운영 설정으로 혼동하지 않는다. [프로젝트 원본 리소스](../../Codex_01/Assets/SevenBells/Content/Library/)와 Unity가 생성하는 `Codex_01/Library/`를 구분한다.
4. Android 테스트 APK 또는 내부 트랙용 AAB를 만드는 플레이어 빌드 절차를 마련하고 `Entry → Main → SevenBells` 순서를 유지한다. 실제 설치본에서 게스트 시작, 광장, 첫 원정, 강제 종료 후 이어하기를 확인한다. 이후 1-3 강화, 1-20 장신구, 2-5 펫의 Cast 배경과 부족·최대 강화 표시를 비교한다. 종료 시 관찰된 ComputeBuffer 해제 경고도 기기에서 추적한다.
5. 원격판은 실제 앱이 다시 생성한 카탈로그와 업로드할 목록을 대조한다. 배포 시 [게시와 복구 절차](README.md#원격-배포와-복구)에 따라 번들 → 카탈로그 → 해시 순서와 HTTP 검증을 지킨다. 신규 설치·기존 캐시·중단·재시도·구버전 복구를 각각 기록한다. 로컬판으로 통과한 항목과 구분한다.

**원격 콘텐츠를 만드는 경우**

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Startup\BuildContent.ps1 -Target Android -Mode Remote -Origin $env:SB_CONTENT_ORIGIN
python -B Tools/Startup/delivery.py check --target Android
```

새 체크아웃에는 서버 파일과 해시 목록이 없다. 첫 명령이 성공한 뒤에만 두 번째 명령으로 해당 목록을 검사한다. 업로드는 별도다. `SB_WEBROOT`는 기존 게시 도구가 사용하는 웹 서버 연결 폴더다. 키, 비밀번호, 서명 URL, 서버 산출물과 사용자 저장 파일은 커밋하지 않는다.

**서버 없이 내장형 콘텐츠를 만드는 경우**

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Startup\BuildContent.ps1 -Target Android -Mode Local
```

## 후속 작업과 진행 기록

[오프라인 점검표 35개](../../작업기록/2026-12-20/launch/index.html)에서 각 행을 펼치면 완료 기준, 구현 위치, 공식 문서가 보인다. 아래 표를 다음 세션과 공유하는 진행 기록으로 쓴다. 항목을 완료할 때 확인한 날짜·기기·빌드·근거 링크와 다음 단계를 남긴다.

| 분류 | 남은 작업 | 지금 확인할 내용 |
|---|---|---|
| 01 출시 설정 | 6 | 대상, 앱 ID, 아이콘, 클린 체크아웃, 서명, AAB |
| 02 콘텐츠 배포 | 4 | HTTPS, 새 번들 및 크기, 게시·복구, 다운로드 장애 |
| 03 플레이 검증 | 6 | 저장 이관, 해금, 기기 UI, 보상, 성능, [성장 속도](../Balance/Earned.md) |
| 04 스토어 심사 | 6 | 약관·문의, 데이터, 등급·확률, 권리, 등록 자료, 테스트 트랙 |
| 05 출시 운영 | 3 | 품질 기준, 장애 대응, 첫 공개 및 업데이트 |
| 06 계정·랭킹 선택 시 | 3 | 클라우드 복구, 삭제, [온라인 순위 검증](../League/README.md) |
| 07 판매·광고 선택 시 | 4 | 장식 상품, 결제·환불, 광고 중단 복구, 영상 생략 상품 판단 |
| 08 iOS 선택 시 | 3 | 서명·전용 콘텐츠, 개인정보와 심사, TestFlight |
