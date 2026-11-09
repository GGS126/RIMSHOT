# 🥁 RIMSHOT (림샷)

**드럼을 연주하고, 보스의 공격을 반격하는 VR 리듬 액션 게임.**

RIMSHOT은 Meta Quest 2에서 두 컨트롤러를 드럼 스틱처럼 사용하는 1인 개발 프로젝트입니다. 자유연주에서는 박자에 맞춰 FLOW를 쌓고, 보스가 공격을 예고하면 화면에 표시된 드럼 패턴을 연주해 반격합니다.

## 현재 프로토타입

- 왼쪽 킥, 가운데 스네어, 오른쪽 하이햇과 양손 스틱
- 120 BPM 기준의 `PERFECT` / `GOOD` / `MISS` 판정과 FLOW 게이지
- 보스 공격 예고, 양쪽 HP, 승패 및 재시작
- 제한 시간 안에 드럼 순서를 입력하는 QTE 3종

STEP 1~5를 통합한 Quest 2 APK의 빌드와 기기 설치·실행을 확인했습니다. 세부 실기 검증은 [개발 현황](개발-및-검증-현황.md)에 기록합니다.

## Unity에서 열기

1. Unity Hub에서 Unity **6.3 LTS (6000.3.15f1)**와 Android Build Support를 설치합니다.
2. 저장소를 클론하고 프로젝트를 Unity Hub에서 엽니다.
3. [DrumPrototype 씬](Assets/_RIMSHOT/Scenes/DrumPrototype.unity)을 열고 **File → Build Profiles → Quest 2 APK**로 Android 빌드를 만듭니다.

**기술 스택** · Unity / C# / URP / OpenXR / XR Interaction Toolkit / Android ARM64

Quest 2 없이 테스트하려면 [PC 테스트 가이드](docs/PC-테스트-가이드.md)에서 Unity Play Mode와 키보드·마우스 조작법을 확인하세요.

## 프로젝트 문서

- [게임 기획서](docs/게임-기획서.md)
- [개발 실행 계획](docs/개발-실행-계획서.md)
- [개발 및 테스트 현황](개발-및-검증-현황.md)
