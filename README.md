# 🥁 RIMSHOT (림샷)

**Meta Quest 2에서 실제 드럼처럼 연주하는 VR 리듬 게임.**

RIMSHOT은 Meta Quest 2에서 두 컨트롤러를 드럼 스틱처럼 사용하는 1인 개발 프로젝트입니다. 최신 비교곡은 지정 채보와 SOFT·POWER·ROLL·LIFT 동작을 연주하는 방식이며 보스·QTE·피버 이벤트를 추가하지 않습니다. 이전 보스전 프로토타입은 기존 콘텐츠로 보존합니다.

## 현재 구현 및 보존된 프로토타입

- 양손 스틱으로 치는 하이햇·스네어·탐 2개·좌우 크래시·킥. 킥은 오른손 검지 트리거 또는 B 버튼으로도 연주 가능
- 곡의 BPM에 맞춘 지정 노트 판정과 FLOW 게이지. GROOVE 자유연주 중에는 자동 MISS 없이 연주 가능
- PULSE CORE 보스, 박자 카운트다운과 다음 악기 강조가 있는 QTE, HP·승패·재도전
- 세계 공간 Rhythm HUD, 드럼 표면에 표시되는 노트 링, FILL 에너지 바
- 키트 전체와 개별 악기의 위치·각도 조절, 앉아서·서서 프리셋, 배치 저장 및 연주 테스트
- 악기별 약타·강타, 좌우 크래시 잔향, 타격 감도 설정과 OpenXR 햅틱
- FLOW와 곡 타임라인으로 발동하는 피버, 타격 및 반격 연출 강화
- 연주 성과·QTE·피버에 따라 반응하는 3단 관객석, 관객음과 무대 조명
- 메인 메뉴, 단계별 연습, 저장되는 오디오·게임 설정, 일시정지와 메뉴 복귀
- 곡 선택, 목표 노트 점수·콤보, 결과 및 곡별 최고 기록

| 곡 | 구성 |
| --- | --- |
| TRACK 01 - CHART A | 사용자 원곡98.8초,150 BPM,AutoChart 기반750노트. 중앙 낙하형. |
| TRACK 01 - CHART A · 3D 접근 | A와 동일한 채보를 사용하는 독립3D 접근형 비교곡. |
| TRACK 01 - CHART B | 동일 원곡,일반721+ROLL6+LIFT4=731타격. 승인된 V5 비교본. |
| FIRST IMPACT | Stable Audio 3 테스트 음원, 3:01, 120 BPM. CHALLENGE 7개·36노트, FILL ZONE 5개, QTE 6회. |
| STAGE 02 | 사용자 제공 테스트 음원, 1:46, 135 BPM. CHALLENGE 7개·37노트, FILL ZONE 4개, QTE 5회. |
| PROTOTYPE BEAT | 자체 제작 테스트 비트, 약 1:12, 120 BPM. |

최신 비교는 곡 선택의 **TRACK 01 - CHART A / CHART B**에서 실행합니다. TILE PLAYTEST와 과거 스테이지도 보존합니다. Quest 2에서는 STEP 23 설치와 앱 실행을 확인했습니다. 최근 개선의 헤드셋 플레이 검증은 진행 대기 상태입니다. 단계별 테스트, APK 경로와 해시는 [개발 및 검증 현황](개발-및-검증-현황.md)에 기록합니다.

## 발표판 개발 방향

발표판은 한 곡을 처음부터 끝까지 플레이할 수 있도록 다듬습니다. 현재 사용자 원곡98.8초의 채보 A/B를 비교 중이며 최종 채보는 미확정입니다. STEP 25는 기존 테스트 비트로 타일 안내와 타격 피드백을 비교합니다. 다음 단계는 Quest 2 플레이 리뷰 이후에 결정합니다. 현재 공연 스테이지는 기존 GROOVE·CHALLENGE·FILL·QTE 구조로 플레이할 수 있습니다. [발표판 작업 순서](docs/RIMSHOT_ROADMAP.md#발표판-작업-순서)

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

테스트 음원의 배포 권한과 Quest 2 체감 싱크는 확인 대기입니다.


### 별도 공연장 ARCADE LIVE

기존 아레나를 보존하고 라이브하우스·오락실 공간을 추가했습니다. 곡 선택 화면에서 **공연장** 버튼으로 ARCADE LIVE를 고른 뒤 시작하세요. [실행 방법과 실제 Unity 화면](docs/아케이드-라이브-공연장.md). Quest 2 공간감과 성능은 실기 검증 대기입니다.


### NEON PULSE 가상 공연장

기존 두 맵을 유지하고 청록/자홍 네온 가상 공간을 추가했습니다. 곡 선택의 **공연장** 버튼으로 NEON PULSE를 선택하세요. NeonPulse 씬 직접 Play는 보스 없는 최신 타일 연습곡으로 시작합니다. [실제 화면과 안내](docs/네온-펄스-공연장.md). Quest 실기는 미검증입니다.


### NEON PULSE+ 확장판

원본 NEON PULSE를 보존하고 무대 외장·대형 기둥·공중 링·가상 배경을 보강한 별도 맵입니다. 곡 선택의 공연장 버튼으로 **NEON PULSE+**를 선택하세요. [실제 화면과 안내](docs/네온-펄스-확장판.md).


### NEON LIVE 가상 콘서트 공연장

NEON PULSE+를 보존하고 입체 관객석·후방 발코니·공중 스피커·공연 트러스·LED를 보강한 별도 맵입니다. 곡 선택의 공연장 버튼으로 **NEON LIVE**를 선택하세요. [실제 화면과 안내](docs/네온-라이브-공연장.md).

### 메뉴·결과 화면 개선

메뉴·설정·곡 선택의 글꼴/대비/버튼을 통일하고, 결과를 큰 랭크·점수·정확도·최대 콤보로 정리했습니다. 초기 합성 관객음6종을 제거하고 실제 환호 녹음을 유지했습니다. [실제 Unity 화면·검증278개·실기 대기 항목](docs/메뉴-결과-관객음-개선.md).
