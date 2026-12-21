# 세븐벨즈 Android 알림과 Google 로그인

## 적용 범위

- **기기 알림**은 Firebase 설정 없이 동작하도록 만들었다. 광장 설정의 ‘마을 알림’에서 건설·증축 완료, 방앗간 창고 포화, 배달 도착을 각각 켠다. 초기값은 모두 꺼짐이다.
- **Firebase를 연결한 빌드**에서는 광장 설정의 ‘계정 및 알림’에 서비스 공지와 Google 계정 관리가 추가된다. 제목 화면에서는 자동 입장하지 않을 때 Google 로그인과 게스트 진행을 선택한다. 기존 게스트는 광장 설정에서도 로그인할 수 있다.
- **저장 위치**는 기기 한 곳이다. [계정 인증](../../Codex_01/Assets/SevenBells/Editor/Android~/GoogleAccount.java)은 원정 기록을 불러오거나 계정에 귀속시키지 않는다. 계정 전환으로 저장 슬롯이 바뀌지 않는다. 공유 기기라면 다른 이용자가 같은 게임 기록에 접근할 수 있다. 기기 이전·재설치 복구를 안내하려면 별도 서버 저장, 충돌 시 선택, 계정별 격리와 삭제까지 먼저 구현한다.
- **서버 공지**는 기기에서 동의한 경우에만 FCM의 `sevenbells_notices` 주제를 구독한다. 로그인 상태와 독립적이다. 개인 지급, 유료 재화, 로그인 코드, 마케팅 발송에는 이 채널을 쓰지 않는다.

## 프로젝트 연결 순서

1. [Firebase 콘솔](https://console.firebase.google.com/)에서 프로젝트를 만들고 **프로젝트 ID**를 확인한다. 공유할 값은 프로젝트 ID다. 서비스 계정 JSON, 키스토어, 인증 코드와 비밀번호는 공유하지 않는다. Analytics와 Firestore는 이번 구현에 필요하지 않다.
2. Android 앱 `com.pinous.sevenbells`를 등록한다. 실제 설치본을 서명하는 인증서의 SHA-1을 등록한다. Play 앱 서명을 쓰면 Play가 배포하는 APK의 앱 서명 인증서를 확인한다. 테스트용 인증서도 필요한 경우 별도로 등록한다. [Firebase Google 로그인 준비](https://firebase.google.com/docs/auth/android/google-signin)
3. Authentication → 로그인 방법에서 Google을 켜고 프로젝트 지원 메일을 선택한다. 외부 앱이 테스트 상태라면 테스트 이용자와 OAuth 동의 화면을 확인한다. 홈페이지 문의 주소는 `ceo@pinous.co.kr`이다. Firebase 콘솔에서 선택 가능한 메일은 해당 프로젝트의 권한을 확인한다.
4. 아래 명령으로 [Firebase CLI](https://firebase.google.com/docs/cli) 로그인 계정의 프로젝트 조회 권한, Android 앱 ID, OAuth 웹 클라이언트, 서명 지문을 확인한다. 로그인이 만료된 경우에만 담당자가 `firebase login`으로 브라우저 인증을 한다. 이 PC에서는 에뮬레이터를 사용하지 않는다.

```powershell
# 실제 프로젝트 ID로 바꾼다.
$project = "YOUR_PROJECT_ID"
python -B Tools/Startup/connect_firebase.py --project $project
python -B Tools/Startup/connect_firebase.py --project $project --save
python -B Tools/Startup/check_firebase.py
python -B Tools/Startup/check_mobile.py
```

[연결 도구](connect_firebase.py)는 프로젝트와 앱을 **조회**한다. `--save`가 있으면 검증된 클라이언트 파일을 `Codex_01/Firebase/com.pinous.sevenbells/google-services.json`에 저장한다. 기존 파일을 바꿀 때만 `--save --replace`를 명시한다. 특정 설치본의 서명까지 대조할 때는 `--sha1`에 공개 인증서 지문을 넣는다. [파일 검사](check_firebase.py)는 클라이언트 설정의 형식과 일치 여부만 검사한다. 실제 제공자 활성화, 서명 일치와 로그인 성공은 실기기에서 확인한다.

5. [Android 빌드 후크](../../Codex_01/Assets/SevenBells/Editor/AndroidServicesBuild.cs)는 패키지별 파일이 있을 때만 Gradle에 Google 서비스 플러그인과 인증·FCM SDK를 넣는다. 파일은 Git에서 제외했다. CI에도 같은 경로를 구성한다. Firebase가 필요한 빌드는 `check_firebase.py` 성공을 확인하고 진행한다. 설정 파일이 없는 경우에는 게스트와 기기 알림만 포함한다. [내장형 테스트 도구](build_android_test.py)는 별도 사본에 `com.sevenbells.playtest`를 사용하며 원본 Firebase 디렉터리를 복사하지 않는다. 운영용 파일을 테스트 APK에 넣지 않는다.
6. 프로젝트의 [Addressables](README.md#addressables) 미리보기 모드는 여전히 일반 플레이어 빌드를 막는다. 별도 안정적인 빌드 환경에서 Local 또는 검증된 Remote를 선택하고, 설치 후 아래 표를 점검한다.

## 공지 운영

[공지 도구](send_notice.py)의 기본 동작은 오프라인 미리보기다. 한 공지의 재시도에는 같은 ID를 사용한다.

```powershell
python -B Tools/Startup/send_notice.py --project $project --notice-id maintenance-001 --title "점검 안내" --body "정기 점검을 마쳤어요."
```

- FCM HTTP v1 API 사용 여부와 발송 주체 권한을 확인한다. 신뢰할 수 있는 서버에만 Python `firebase-admin` 및 [애플리케이션 기본 사용자 인증 정보](https://firebase.google.com/docs/cloud-messaging/send/v1-api)를 구성한다. Firebase CLI 프로젝트 조회와 발송 인증은 별개다. 발송 도구도 대상 확인을 위해 위 정식 Android 설정 파일을 읽는다.
- 원격 유효성 검사에는 위 명령에 `--validate`를 붙인다. [Admin SDK의 dry run](https://firebase.google.com/docs/reference/admin/python/firebase_admin.messaging)은 실제 전송을 생략한다. 운영자가 발송을 승인했을 때만 `--send --confirm-project` 뒤에 같은 프로젝트 ID를 한 번 더 넣어 발송한다. 메시지는 정식 Android 패키지로 제한하고 수명은 12시간이다.
- [데이터 메시지](https://firebase.google.com/docs/cloud-messaging/android/receive-messages)의 `title`, `body`, `notice_id`만 사용한다. 콘솔의 일반 알림 메시지는 백그라운드에서 OS가 직접 표시할 수 있어 게임의 수신 거부 확인을 건너뛸 수 있다. 공지 끄기는 앱에서 즉시 표시를 차단하고 서버 구독 해제를 재시도한다. Firebase 설치 ID 전체를 삭제하는 동작은 포함하지 않는다.

## 실기기 승인 항목

| 시험 | 기대 결과 |
|---|---|
| 첫 설치, 알림 거절, OS 설정에서 재허용 | 첫 실행 시 요청 없음. 알림을 켤 때만 [Android 13 이상 권한](https://developer.android.com/develop/ui/views/notifications/notification-permission)을 요청한다. 거절해도 플레이 가능 |
| 두 건물 동시 공사, 가속권, 완공 후 재접속 | 바뀐 마감만 반영. 한 번에 끝난 여러 작업은 한 알림에 묶임. 게임이 보이는 동안 마을 알림 생략 |
| 수확, 증축, 2시간·6시간 배달 | 수확 뒤 12시간 창고 한도 재예약. 증축 전후 생산량과 배달 도착 시각 일치 |
| 네트워크 차단, 재시작, 절전, 시간 변경 | 기기 알림은 오프라인 유지. 재부팅 뒤 예약 복원. [절전 정책](https://developer.android.com/develop/background-work/services/alarms/schedule)으로 지연 가능. 강제 중지 상태는 재실행 후 확인 |
| 공지 켜기·끄기, 권한 철회, 토큰 교체 | 동의한 기기만 표시. 중복된 최근 공지 ID는 한 번 표시. 오프라인 해제 상태에서 재연결 확인 |
| 로그인 취소, 다른 계정 선택, 로그아웃, 계정 삭제 | 게스트 진행도 유지. 삭제 확인 후 본인 재인증에 성공해야 게임의 Firebase 계정 삭제. Google 계정 자체와 로컬 저장은 유지 |

배포 전 한·영 처리방침과 Play 데이터 보안에 Firebase 인증, 설치 식별자·알림 처리, 실제 보관과 삭제 방식을 반영한다. [Google Play 계정 삭제 안내](https://support.google.com/googleplay/android-developer/answer/13327111?hl=ko)에 맞춰 앱 밖에서도 이용 가능한 삭제 요청 페이지를 공개하고 등록한다. 지원 메일 수신, 본인 확인과 처리 절차는 운영 담당자가 검증한다. 로그인 이미지는 [Google 공식 버튼](https://developers.google.com/identity/branding-guidelines)의 Android + Web, Light, Pill, 2x 원본을 사용했다.
