세븐벨즈 배경음 넣는 방법

처음에는 Plaza.ogg, Expedition.ogg, Boss.ogg 세 곡만 준비해도 됩니다.
곡의 시작과 끝이 자연스럽게 이어지는 파일을 권장합니다.
파일명은 아래 영문을 그대로 쓰고 실제 파일 형식에 맞는 확장자를 붙여 주세요.

Windows 실행판
  SevenBells.exe 옆 SevenBells_Data/StreamingAssets/Music 폴더에 복사한 뒤 게임을 다시 실행합니다.
  OGG Vorbis, WAV PCM, MP3를 지원합니다. 같은 이름이면 .ogg, .wav, .mp3 순으로 한 곡만 사용합니다.
  슬라이더는 설정에서 배경음과 효과음을 따로 조절할 수 있습니다.

Unity 프로젝트
  Codex_01/Assets/SevenBells/Resources/Audio/Music 에 넣으면 다음 빌드에 포함됩니다.
  긴 곡은 Unity 오디오 임포트 설정의 Load Type을 Streaming으로 지정하는 것을 권장합니다.
  Windows 및 에디터에서는 Assets/StreamingAssets/Music 파일이 같은 이름의 Resources 파일보다 우선합니다.
  모바일 빌드용은 Resources 쪽을 사용하세요. 두 위치에 같은 곡을 중복해서 넣을 필요는 없습니다.

메뉴 6곡
  Plaza         원정광장과 마을 시설
  Equipment     장비와 장신구
  Pets          펫
  DungeonHall   던전 선택과 소탕
  Summon        소환소 3곳. 연출 중에는 음악이 잠시 작아집니다.
  Shop          상점

전투와 결과 6곡
  Expedition    일반 전투 공통
  Dungeon       던전 전투 공통
  Challenge     특별 원정과 도전
  Boss          수호자와 중간 보스가 등장하는 전투
  Victory       승리 결과
  Defeat        패배 결과

던전별 8곡
  Dungeon01     금화금고
  Dungeon02     각인의 시련
  Dungeon03     침묵의 종탑
  Dungeon04     강돌 석공소
  Dungeon05     서리등 온실
  Dungeon06     반딧불 유리공방
  Dungeon07     물냉이 정원
  Dungeon08     바람개비 나루

지역별 20곡
  Chapter01  물수제비 여울       Chapter11  종이등 포구
  Chapter02  재바람 분화구       Chapter12  유리꽃 온실
  Chapter03  초승달 수로         Chapter13  은모래 역참
  Chapter04  사금빛 모래굴       Chapter14  별기차 승강장
  Chapter05  서리송곳 능선       Chapter15  능금빛 과수원
  Chapter06  이끼종 왕릉         Chapter16  구름위 풍차
  Chapter07  태엽 종루           Chapter17  조수의 극장
  Chapter08  먹빛 서고           Chapter18  오팔빛 광갱
  Chapter09  꿀등 정원           Chapter19  비단바늘 숲
  Chapter10  산호 등대           Chapter20  종언의 천문대

빈자리 처리
  메뉴는 개별 곡 → Plaza → 원래 광장 음악 순서로 찾습니다.
  전투는 해당할 경우 Boss → Challenge → Dungeon01~08 또는 Chapter01~20 순서로 찾습니다.
  던전은 다음으로 Dungeon을 찾습니다. 모든 전투의 마지막 공통 곡은 Expedition입니다.
  승리와 패배는 각자 해당하는 파일만 사용합니다.
  전투나 결과에 쓸 곡이 없으면 효과음만 재생됩니다.
  같은 곡을 유지할 때는 처음부터 다시 재생하지 않습니다. 다른 곡은 약 0.5초에 걸쳐 바뀝니다.

