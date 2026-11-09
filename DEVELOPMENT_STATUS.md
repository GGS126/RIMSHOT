# RIMSHOT 누적 개발 상태

## 최신 통합 빌드

| 항목 | 상태 |
| --- | --- |
| 누적 범위 | STEP 1 VR 드럼 + STEP 2 BPM + STEP 3 FLOW + STEP 4 보스전 + STEP 5 QTE |
| Unity / 대상 | Unity 6.3 LTS `6000.3.15f1`, URP, OpenXR, Android ARM64, Quest 2 |
| 빌드 프로필 / 씬 | `Quest 2 APK` / `Assets/_RIMSHOT/Scenes/DrumPrototype.unity` |
| 빌드 결과 | 성공, Unity 보고 오류 0건 |
| 패키지 / APK 버전 | `com.rimshot.drumprototype` / `0.1.0` (versionCode 1) |
| 최신 APK | `C:\Users\GSS\Documents\Codex\2026-11-08\new-chat\outputs\RIMSHOT-DrumPrototype-PCCheck.apk` |
| SHA-256 | `42C0A17B23D86F33E20AB8105F84A43530A16A5F4A0E58B23F66FDC222C83E34` |
| HMD 연결 상태 | 이전 STEP 5 APK의 설치와 Activity 실행 확인. PC 테스트 작업에서는 HMD 조회 및 설치를 수행하지 않음. STEP 2~5 헤드셋 플레이 결과는 미확인 |

STEP 5 통합 APK의 파일 존재, 패키지 ID, ARM64, Quest 2 VR 대상 및 실행 가능한 Activity(`com.unity3d.player.UnityPlayerGameActivity`)를 확인했다. 서명을 검증했으며 STEP 1과 STEP 3 APK의 서명 인증서와 일치한다. Android 프로필과 IL2CPP 설정은 기존대로 사용했다. 이후 코드 또는 빌드 설정이 바뀌면 최신 통합 APK를 다시 확인하고 이 표를 갱신한다.

## PC 에디터 테스트

- [PC 테스트 절차와 키](docs/PC_TESTING.md). 기존 DrumPrototype 씬에서 Play 후 L/C/R로 드럼을 치고 결과 화면에서 R로 재시작한다.
- 합성 키 입력으로 드럼 소리, BPM·FLOW, 세 QTE 패턴, 양쪽 HP, 승리·패배 및 재시작을 확인했다. F8 토글, 가상 HMD와 양손 추적, Q/E로 고른 손의 이동·회전과 Shift 마우스 이동을 확인했다.
- STEP 1~5 회귀 재검증 통과. 타격 경로 18건, BPM 경계 12건, 양손 스윙과 쿨다운, 소리·색상, FLOW 감소·일시정지·범위 제한, QTE 시간 초과 및 자유연주 복귀를 확인했다.
- 기존 Quest 2 APK 프로필의 ARM64·IL2CPP 빌드 성공(오류 0건). Quest 2 매니페스트와 기존 서명 일치를 검증했다. APK의 IL2CPP 메타데이터에서 에디터 테스트 클래스와 키보드 R 재시작 바인딩이 제외된 것을 확인했다.
- 현재 고정된 XRI의 클래식 XR Device Simulator를 사용한다. 사용 중단 예고 경고가 발생하며, XRI 버전 변경 시 대체 API 검토가 필요하다.

## 단계별 이력

| 단계 | 구현 완료 | 자동 검증 및 빌드 | Quest 2 실기 |
| --- | --- | --- | --- |
| STEP 1 · VR 드럼 | XR Origin, 양손 컨트롤러 추적과 스틱, L 킥·C 스네어·R 하이햇, 경로 기반 타격 검사, 패드별 중복 제한, 타격음과 색상 반응 | 에디터 타격 경로 18개 사례 통과. OpenXR 검증 오류 0건. Android APK 빌드 성공, Quest 2 VR 대상 등록 확인 | 사용자가 STEP 1 실행 및 동작을 확인함. 실기 세부 항목별 결과는 별도로 보고되지 않음 |
| STEP 2 · 리듬 판정 | DSP 기반 120 BPM, 최근접 박자 판정, 타격·판정 이벤트, 월드 공간 판정과 BPM·박자 점멸 | Play Mode에서 0.5초 간격, 경계·최근접 박자 12개 사례, 양손 합성 스윙, 쿨다운, 오디오 재생·색상 반응, UI 표시·자동 숨김 통과. 통합 APK 빌드 오류 0건 | 보류·미검증. STEP 2 APK에 대한 설치·실행 및 플레이 확인 기록 없음 |
| STEP 3 · FLOW | RhythmManager.Judged 구독, 0~100 게이지, 판정별 증감, 유효 타격 이후의 연주 중단 감소, 월드 공간 FLOW UI | Play Mode 통합 검증 통과. STEP 2 타이밍 12개 사례·양손·세 패드·쿨다운·사운드·UI 회귀 확인. STEP 3 초기값, +5/+2/-4, 2초 유예, 초당 -5, MISS로 감소 중단, 상·하한, 90Hz와 큰 시간 간격 비교, 일시정지·포커스 복귀, UI 확인. Android APK 오류 0건 | 보류·미검증. 연결 응답 후 STEP 2와 통합 실기 확인 예정 |
| STEP 4 · 보스전 | 3D 보스, 양쪽 HP, 준비·공격·반격·경직, 승패 화면과 재시작 | QTE 연동 전 Play Mode에서 HP 100, 20 피해, 상태 전이, 승패 후 차단, 재시작 검증. 통합 Play Mode에서 승패와 초기화 재검증 | 보류·미검증 |
| STEP 5 · QTE | L-C-R, C-C-L, R-L-C-R, 순서·제한 시간 판정, 남은 시간·강조·결과 UI, 반격 성공음, QTE 전용 FLOW ±10 | 통합 Play Mode에서 양손, 세 패턴, 연속 C·쿨다운, 오입력·시간 초과, QTE 중 BPM·자연 감소 차단, 결과 및 자유연주 복귀 검증. STEP 1~3 회귀 및 Android 빌드 오류 0건 | 보류·미검증 |

## 다음 실기 확인 항목

- 최신 통합 APK에서 헤드셋과 양손 스틱 추적, 세 패드의 소리와 색상 반응을 재확인한다.
- 각 손으로 같은 패드와 서로 다른 패드를 빠르게 번갈아 쳐서 중복 판정과 누락 여부를 확인한다.
- 박자 점멸에 맞춰 연주해 체감 타이밍과 `PERFECT`·`GOOD`·`MISS` 표시를 확인한다. 판정판의 가독성과 표시 시간도 확인한다.

- 시작 FLOW 50, 판정별 증감, 2초 무타격 이후 감소와 IDLE 표시, 타격 재개와 감소 중단을 확인한다.
- 헤드셋 메뉴나 앱 전환 후 복귀할 때 비활성 시간에 해당하는 FLOW가 한꺼번에 차감되지 않는지, FLOW와 판정 UI가 동시에 읽히는지 확인한다.

- 보스 공격 경고와 QTE 패턴·현재 위치·남은 시간의 가독성, 성공음·경직·보스 HP 감소, 오입력·시간 초과에 따른 플레이어 피해를 확인한다.
- 연속 C 입력, QTE 전용 FLOW 보상, 자유연주 복귀, 승패 후 A/X 재시작과 HP·FLOW 초기화를 확인한다.

## 알려진 문제 및 후속 작업

- 기록된 빌드 차단 오류는 없다. STEP 1 OpenXR 검증에서 모바일 SSAO 비용과 선택 사항인 입력 폴링 최적화 경고가 보고됐다.
- STEP 2의 기기 체감 타이밍과 STEP 3의 FLOW 가독성 및 실제 헤드셋 중단·복귀 동작은 아직 확인되지 않았다. 수치 밸런스는 통합 실기 결과를 바탕으로 조정한다.
- Quest 2의 실제 QTE 입력 체감, HUD 간격, A/X 재시작, 앱 설치·실행은 미검증이다. 기본 패턴 제한 시간은 5초이며 실기 결과에 따라 조정한다. 터보타임과 FLOW 기반 공격 배율은 구현 범위 밖이다.
