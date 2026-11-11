# 🥁 RIMSHOT (림샷)

**드럼을 연주하고, 보스의 공격을 반격하는 VR 리듬 액션 게임.**

RIMSHOT은 Meta Quest 2에서 두 컨트롤러를 드럼 스틱처럼 사용하는 1인 개발 프로젝트입니다. 자유연주에서는 박자에 맞춰 FLOW를 쌓고, 보스가 공격을 예고하면 화면에 표시된 드럼 패턴을 연주해 반격합니다.

## 현재 프로토타입

- 양손 스틱으로 치는 하이햇·스네어·탐 2개·좌우 크래시와 오른손 B 버튼 킥
- 120 BPM 기준의 `PERFECT` / `GOOD` / `MISS` 판정과 FLOW 게이지
- 보스 공격 예고, 양쪽 HP, 승패 및 재시작
- 박자 카운트다운과 다음 악기 강조가 있는 드럼 QTE 4종
- 자체 제작 120 BPM 테스트 비트, 곡에 맞춰 실행되는 보스 공격·QTE와 곡 진행 표시
- 악기별 약타·강타, 연타 잔향, 타격점 표시와 OpenXR 햅틱
- FLOW와 곡 타임라인으로 발동하는 피버, 타격 및 반격 연출 강화
- 연주 성과·QTE·피버에 따라 반응하는 3단 관객석, 관객음과 무대 조명
- 메인 메뉴, 단계별 연습, 저장되는 오디오·게임 설정, 일시정지와 메뉴 복귀
- 곡 선택, 목표 노트 점수·콤보, 결과 및 곡별 최고 기록
- FIRST IMPACT 스테이지. Stable Audio 3 테스트 음원 3:01, GROOVE 자유연주, CHALLENGE 8개, FILL ZONE 4개, QTE 9회

STEP 1~5의 Quest 2 실기 테스트는 개발자가 완료했습니다. STEP 1~11의 Quest 2 테스트 완료는 사용자 보고이며, STEP 12~13의 Quest 2 실기 확인은 남아 있습니다. 단계별 결과와 APK 정보는 [개발 현황](개발-및-검증-현황.md)에 기록합니다.

## Unity에서 열기

1. Unity Hub에서 Unity **6.3 LTS (6000.3.15f1)**와 Android Build Support를 설치합니다.
2. 저장소를 클론하고 프로젝트를 Unity Hub에서 엽니다.
3. [MainMenu 씬](Assets/_RIMSHOT/Scenes/MainMenu.unity)을 열어 메뉴부터 테스트하거나 [DrumPrototype 씬](Assets/_RIMSHOT/Scenes/DrumPrototype.unity)에서 바로 연주합니다. Android 빌드는 **File → Build Profiles → Quest 2 APK**를 사용합니다.

**기술 스택** · Unity / C# / URP / OpenXR / XR Interaction Toolkit / Android ARM64

Quest 2 없이 테스트하려면 [PC 테스트 가이드](docs/PC-테스트-가이드.md)에서 Unity Play Mode와 키보드·마우스 조작법을 확인하세요.

## 프로젝트 문서

- [게임 비전](docs/RIMSHOT_GAME_VISION.md)
- [개발 로드맵](docs/RIMSHOT_ROADMAP.md)
- 초기 원안 [게임 기획서](docs/게임-기획서.md)
- 초기 원안 [개발 실행 계획](docs/개발-실행-계획서.md)
- [개발 및 테스트 현황](개발-및-검증-현황.md)

두 번째 공연 스테이지 STAGE 02는 사용자 제공 테스트2.mp3를 사용한다. 약 1:46, 135 BPM 후보, CHALLENGE 7개·37노트, FILL ZONE 4개와 QTE 5개로 구성했다. 음악 출처·배포 권한과 Quest 2 체감 싱크는 확인 대기다. 자세한 조작은 docs/PC-테스트-가이드.md를 참고한다.
