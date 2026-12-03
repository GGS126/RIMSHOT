using UnityEngine;
using UnityEngine.UI;

namespace Rimshot
{
    public sealed partial class StageMenuPanels
    {
        internal static bool CalibrationRequested;
        internal static bool IsCalibrating { get; private set; }
        internal static bool IsTestingDrums { get; private set; }

        private bool calibration;
        private DrumKitHeight kit;
        private DrumSetupGrip grip;
        private RectTransform setupPanel;
        private RectTransform testPanel;
        private Text setupStatus;
        private Text setupWarning;
        private Text testStrength;
        private DrumKitHeight.Preset? pendingPreset;
        private string customDraft;
        private bool wholeKit = true;
        private int selectedPad;

        private static string PresetName(DrumKitHeight.Preset preset) => preset switch
        {
            DrumKitHeight.Preset.Default => "기본",
            DrumKitHeight.Preset.Seated => "앉아서",
            DrumKitHeight.Preset.Standing => "서서",
            _ => "사용자 설정"
        };

        private static string InstrumentName(DrumType instrument) => instrument switch
        {
            DrumType.HiHat => "하이햇",
            DrumType.Snare => "스네어",
            DrumType.Tom1 => "탐 1",
            DrumType.Tom2 => "탐 2",
            DrumType.Crash => "오른쪽 크래시",
            DrumType.LeftCrash => "왼쪽 크래시",
            _ => "킥"
        };

        private int SetupTarget => wholeKit ? -1 : selectedPad;

        private void CreateDrumSetup()
        {
            kit = FindFirstObjectByType<DrumKitHeight>();
            GetComponent<Canvas>().enabled = false;
            HideSetupHud<MusicFeedback>();
            HideSetupHud<FlowFeedback>();
            HideSetupHud<RhythmFeedback>();
            HideSetupHud<QteFeedback>();
            var crowd = FindFirstObjectByType<StadiumCrowdAudio>();
            if (crowd != null) crowd.enabled = false;
            var bossVisual = FindFirstObjectByType<PulseCoreVisual>();
            if (bossVisual != null) bossVisual.gameObject.SetActive(false);

            if (kit == null || kit.Pads.Length == 0)
            {
                Debug.LogError("Drum Setup requires an active drum kit.", this);
                navigator.OpenMainMenu();
                return;
            }

            setupPanel = NewPanel("Drum Setup", 658, 622, new Vector3(1.58f, 1.62f, 1.92f), 4);
            setupPanel.localScale = Vector3.one * .00215f;
            setupPanel.rotation = Quaternion.Euler(0f, 39f, 0f);
            Label(setupPanel, "드럼 배치 · NEON LIVE", 0, 267, 600, 55, 35);
            setupStatus = Label(setupPanel, "", 0, 216, 620, 48, 27);
            MakeButton(setupPanel, "전체 키트", -153, 159, 276, () => SelectSetupTarget(-1));
            MakeButton(setupPanel, "개별 악기", 153, 159, 276, () => SelectSetupTarget(selectedPad));
            MakeButton(setupPanel, "이전 악기", -212, 103, 179, () => CycleSetupPad(-1), 48);
            MakeButton(setupPanel, "다음 악기", 0, 103, 179, () => CycleSetupPad(1), 48);
            MakeButton(setupPanel, "선택 복원", 212, 103, 179, ResetSetupTarget, 48);

            Label(setupPanel, "그립: 이동 · 엄지스틱: 각도 · 저장 후 연주에 적용", 0, 56, 635, 35, 24);
            if (kit.CurrentPreset == DrumKitHeight.Preset.Custom) customDraft = kit.CaptureLayout();
            for (var i = 0; i < 4; i++)
            {
                var preset = (DrumKitHeight.Preset)i;
                MakeButton(setupPanel, preset == DrumKitHeight.Preset.Custom ? "사용자" : PresetName(preset), (i - 1.5f) * 151, 6, 143, () => ApplySetupPreset(preset), 49);
            }

            AddPositionControls();
            setupWarning = Label(setupPanel, "", 0, -173, 625, 44, 24);
            setupWarning.color = new Color32(255, 206, 128, 255);
            MakeButton(setupPanel, "연주 테스트", 0, -221, 272, () => SetDrumTesting(true), 48);
            MakeButton(setupPanel, "취소", -143, -275, 255, () => ExitDrumSetup(false), 48);
            MakeButton(setupPanel, "저장", 143, -275, 255, () => ExitDrumSetup(true), 48);

            testPanel = NewPanel("Drum Test", 435, 220, setupPanel.position, 4);
            testPanel.localScale = setupPanel.localScale;
            testPanel.rotation = setupPanel.rotation;
            Label(testPanel, "연주 테스트", 0, 72, 400, 44, 34);
            testStrength = Label(testPanel, "드럼을 쳐 보세요", 0, 11, 400, 51, 25);
            MakeButton(testPanel, "배치 조절로 돌아가기", 0, -64, 368, () => SetDrumTesting(false));
            testPanel.gameObject.SetActive(false);

            foreach (var pad in kit.Pads) pad.Hit += ShowTestStrike;
            grip = gameObject.AddComponent<DrumSetupGrip>();
            grip.Initialize(navigator, kit, PickSetupPad, () => SetupTarget, RefreshSetup);
            RefreshSetup();
        }

        private static void HideSetupHud<T>() where T : MonoBehaviour
        {
            var feedback = FindFirstObjectByType<T>();
            if (feedback != null) feedback.gameObject.SetActive(false);
        }

        private void AddPositionControls()
        {
            var names = new[] { "←", "→", "↓", "↑", "가까이", "멀리" };
            var directions = new[] { Vector3.left, Vector3.right, Vector3.down, Vector3.up, Vector3.back, Vector3.forward };
            for (var i = 0; i < names.Length; i++)
            {
                var direction = directions[i];
                MakeButton(setupPanel, names[i], (i - 2.5f) * 100, -49, 90, () =>
                {
                    if (grip.IsHolding) return;
                    var target = wholeKit ? kit.transform : kit.Pads[selectedPad].transform;
                    kit.Move(SetupTarget, target.position + direction * .025f);
                    RefreshSetup();
                }, 45);
            }

            MakeButton(setupPanel, "각도 −", -212, -105, 179, () => StepAngle(-5f, false), 45);
            MakeButton(setupPanel, "각도 +", -9, -105, 179, () => StepAngle(5f, false), 45);
            MakeButton(setupPanel, "기울기 −", 146, -105, 115, () => StepAngle(-5f, true), 45);
            MakeButton(setupPanel, "기울기 +", 266, -105, 115, () => StepAngle(5f, true), 45);
        }

        private void StepAngle(float degrees, bool pitch)
        {
            if (grip.IsHolding || (wholeKit && pitch)) return;
            kit.Rotate(SetupTarget, pitch ? new Vector2(0f, degrees) : new Vector2(degrees, 0f));
            RefreshSetup();
        }

        private void SelectSetupTarget(int index)
        {
            if (grip.IsHolding) return;
            wholeKit = index < 0;
            if (!wholeKit) selectedPad = index;
            RefreshSetup();
        }

        private void PickSetupPad(int index)
        {
            selectedPad = index;
            RefreshSetup();
        }

        private void CycleSetupPad(int step) => SelectSetupTarget(
            (selectedPad + step + kit.Pads.Length) % kit.Pads.Length);

        private void ResetSetupTarget()
        {
            if (grip.IsHolding) return;
            if (wholeKit) kit.ResetKit();
            else kit.ResetPad(selectedPad);
            RefreshSetup();
        }

        private void ApplySetupPreset(DrumKitHeight.Preset preset)
        {
            if (grip.IsHolding) return;
            if (preset == DrumKitHeight.Preset.Custom && customDraft == null)
            {
                setupWarning.text = "악기를 조절하면 사용자 배치가 만들어져요";
                return;
            }
            if (pendingPreset != preset)
            {
                pendingPreset = preset;
                setupWarning.text = $"{PresetName(preset)} 배치로 바꾸려면 한 번 더 누르세요";
                return;
            }
            if (kit.CurrentPreset == DrumKitHeight.Preset.Custom) customDraft = kit.CaptureLayout();
            if (preset == DrumKitHeight.Preset.Custom) kit.RestoreDraft(customDraft);
            else kit.SetPreset(preset);
            RefreshSetup();
        }

        private void RefreshSetup()
        {
            pendingPreset = null;
            setupStatus.text = $"{(wholeKit ? "전체 키트" : InstrumentName(kit.Pads[selectedPad].Instrument))}  ·  {PresetName(kit.CurrentPreset)}";
            var target = wholeKit ? kit.transform : kit.Pads[selectedPad].transform;
            var position = target.position;
            setupWarning.text = kit.HasOverlap() ? "악기가 가까이 겹쳐 있어요" :
                $"좌우 {position.x * 100:+0;-0;0}  ·  높이 {position.y * 100:0}  ·  깊이 {position.z * 100:0} cm";
            for (var i = 0; i < kit.Pads.Length; i++)
                kit.Pads[i].SetGuided(!IsTestingDrums && (wholeKit ? grip.IsHolding : i == selectedPad));
        }

        private void SetDrumTesting(bool testing)
        {
            grip.Release();
            IsTestingDrums = testing;
            navigator.ShowPointerOnlyOnHover = testing;
            Physics.SyncTransforms();
            setupPanel.gameObject.SetActive(!testing);
            testPanel.gameObject.SetActive(testing);
            testStrength.text = "드럼을 쳐 보세요";
            RefreshSetup();
        }

        private void ShowTestStrike(DrumHit hit)
        {
            if (IsTestingDrums)
                testStrength.text = $"{InstrumentName(hit.Instrument)}  ·  강도 {hit.Strength:P0}";
        }

        private void ExitDrumSetup(bool save)
        {
            if (grip.IsHolding) return;
            if (save) kit.Save();
            else kit.Load();
            navigator.OpenMainMenu();
        }
    }
}
