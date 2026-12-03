<p align="center">
  <img src="docs/images/RIMSHOT-cover.png" alt="RIMSHOT — VR Drum Rhythm Game" width="520">
</p>

# 🥁 RIMSHOT (림샷)

**Meta Quest 2에서 실제 드럼처럼 연주하는 VR 리듬 게임.**

RIMSHOT은 Meta Quest 2에서 두 컨트롤러를 드럼 스틱처럼 사용하는 1인 개발 프로젝트입니다. 최신 대표곡 AFTERSHOCK는3D 접근형 일반 타일을 연주하는 방식이며 보스·QTE·피버 이벤트를 추가하지 않습니다. 이전 보스전 프로토타입은 기존 콘텐츠로 보존합니다.

## 다운로드하고 실행하기

**[Quest 2 실행 APK 다운로드](https://github.com/GGS126/RIMSHOT/releases/tag/rimshot-submission-2026-12-02)**

1. Releases에서 `RIMSHOT-Aftershock-Final.apk`를 내려받습니다. Windows용 실행 파일이 아니라 **Meta Quest 2용 Android APK**입니다.
2. 개발자 모드와 USB 디버깅이 허용된 Quest 2를 연결하고 기기 안의 연결 승인을 확인합니다.
3. PC의 Android Platform Tools로 `adb install -r "RIMSHOT-Aftershock-Final.apk"`를 실행합니다. 기존 앱 데이터는 유지합니다.
4. 기기의 알 수 없는 출처 앱에서 RIMSHOT을 실행하거나 `adb shell am start -n com.rimshot.drumprototype/com.unity3d.player.UnityPlayerGameActivity`를 사용합니다.
5. AFTERSHOCK와 NEON LIVE를 선택합니다. 기본값은 **자동 시연**입니다. 실제 입력으로 연주하려면 설정 → 리듬 설정 → 자동 시연 끄기 후 곡을 새로 시작합니다.

APK에는 게임 실행에 필요한 빌드 리소스가 포함돼 Unity 설치가 필요 없습니다. 저장소와 Releases는 공개되어 로그인 없이 다운로드할 수 있습니다. 실제 기기 호환성과 플레이 체감은 설치 환경에서 확인해야 합니다.

**소스 받기:** Code → Download ZIP 또는 `git clone https://github.com/GGS126/RIMSHOT.git`. Unity 프로젝트이므로 압축을 풀고 Unity Hub에서 엽니다. 라이선스로 제외한 Asset Store 원본·파생 자산은 포함되지 않아 Git 소스만으로 최종 외형 전체를 똑같이 복원할 수는 없습니다. 게임 실행만 필요하면 위 APK를 사용하세요. [최종 인계](docs/최종-프로젝트-인계.md).

## 최종 대표 버전 — 2026-12-03

- **NEON LIVE / AFTERSHOCK**:98.8초,150 BPM,679개 일반 노트와3D 접근 타일.
- 양손7악기 타격,킥 트리거 보조,소리·햅틱·시각 피드백,전체/개별 드럼 배치 저장.
- 일반 모드는 실제 입력으로 채점하며 PERFECT±70ms/GOOD±150ms, MISS 시 콤보 초기화.
- 별도 **자동 시연 모드**는 표시된 자동 판정과 곡당 무작위3 MISS를 사용하고 MISS 때 콤보를0으로 만든다. 일반 최고 기록은 저장하지 않는다. 설정→리듬 설정에서 끄고 곡을 새로 시작하면 일반 모드로 돌아간다.
- 메뉴→곡 선택→연주→점수·정확도·랭크·콤보 결과→재도전. 음악 DSP시계와 주기 관객 호응을 사용한다.
- 보스/QTE/FLOW/피버·특수 동작은 현재 대표곡에 활성화하지 않는다. 과거 개발 콘텐츠는 보존한다.
- A750노트,3D A,이전 테스트곡·공연장은 삭제하지 않았다. B의 초기731노트에서 빠른 하이햇52개만 줄였고 남은 노트 시각은 유지한다.

최종 메뉴·튜토리얼35개 + 자동 시연31개 + 일반 회귀59개, 총125개 검사 통과. AFTERSHOCK APK 오류0/기존 경고5. Quest설치 성공과 실제 플레이·장시간 성능 검증을 구분한다. [최종 인계와 APK·해시](docs/최종-프로젝트-인계.md), [누적 개발 기록](개발-및-검증-현황.md).

## 보관 및 복원

APK는 Git 파일 이력에 넣지 않고 [GitHub Releases](https://github.com/GGS126/RIMSHOT/releases/tag/rimshot-submission-2026-12-02)와 PC outputs에 보관한다. 로컬 Asset Store 자산도 라이선스 때문에 공개 저장소에서 제외한다. 프로젝트 폴더와 로컬 자산 백업을 함께 유지해야 현재 외형을 복원할 수 있다. 상세 경로와 미검증 사항은 [최종 인계](docs/최종-프로젝트-인계.md)를 따른다.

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

정식 배포 전 음원·환호·채보 이용 조건과 Quest 2 정량 성능·체감 싱크를 확인해야 합니다.


### 별도 공연장 ARCADE LIVE

기존 아레나를 보존하고 라이브하우스·오락실 공간을 추가했습니다. 현재 선택 목록은 NEON LIVE 하나이며, ARCADE LIVE 원본 씬은 개발 이력으로 보존합니다. [실행 방법과 실제 Unity 화면](docs/아케이드-라이브-공연장.md). Quest 2 공간감과 성능은 실기 검증 대기입니다.


### NEON PULSE 가상 공연장

기존 두 맵을 유지하고 청록/자홍 네온 가상 공간을 추가했습니다. 곡 선택의 **공연장** 버튼으로 NEON PULSE를 선택하세요. NeonPulse 씬 직접 Play는 보스 없는 최신 타일 연습곡으로 시작합니다. [실제 화면과 안내](docs/네온-펄스-공연장.md). Quest 실기는 미검증입니다.


### NEON PULSE+ 확장판

원본 NEON PULSE를 보존하고 무대 외장·대형 기둥·공중 링·가상 배경을 보강한 별도 맵입니다. 곡 선택의 공연장 버튼으로 **NEON PULSE+**를 선택하세요. [실제 화면과 안내](docs/네온-펄스-확장판.md).


### NEON LIVE 가상 콘서트 공연장

NEON PULSE+를 보존하고 입체 관객석·후방 발코니·공중 스피커·공연 트러스·LED를 보강한 별도 맵입니다. 곡 선택의 공연장 버튼으로 **NEON LIVE**를 선택하세요. [실제 화면과 안내](docs/네온-라이브-공연장.md).

### 메뉴·결과 화면 개선

메뉴·설정·곡 선택의 글꼴/대비/버튼을 통일하고, 결과를 큰 랭크·점수·정확도·최대 콤보로 정리했습니다. 초기 합성 관객음6종을 제거하고 실제 환호 녹음을 유지했습니다. [실제 Unity 화면·검증278개·실기 대기 항목](docs/메뉴-결과-관객음-개선.md).

### 최신 연주 방식

대표 채보는 **CHART B**, 타일은 전방에서 다가오는3D 방식입니다. 강약·연타 교대·양손 준비 조건을 없애고 모두 일반 타격으로 통일했습니다. 큰 색상 콤보, 하이햇 중심의 여유 있는 타격 영역, 주기적인 실제 관객 환호를 적용했습니다. A와 원본 채보 자료는 보존합니다. [변경 내용·실제 화면·검증](docs/일반타격-3D-관객-개선.md).

### 3D 타일 외형 후속

두꺼운 칩을 얇고 각진 직사각형 패널로 변경했습니다. 채보와 판정은 유지합니다. [실제 Unity 화면](docs/3D-직사각형-타일.md).
