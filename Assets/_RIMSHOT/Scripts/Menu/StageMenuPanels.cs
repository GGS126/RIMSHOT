using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rimshot
{
    [RequireComponent(typeof(StageMenuButton))]
    public sealed partial class StageMenuPanels : MonoBehaviour
    {
        internal static bool TutorialRequested;
        public static int VenueIndex { get; private set; } = 4;
        public static bool UseArcadeVenue => VenueIndex == 1;
        public static string VenueName => VenueIndex == 1 ? "ARCADE LIVE" : VenueIndex == 2 ? "NEON PULSE" : VenueIndex == 3 ? "NEON PULSE+" : VenueIndex == 4 ? "NEON LIVE" : "기존 아레나";
        public static string VenueScene => VenueIndex == 1 ? "Assets/_RIMSHOT/Scenes/ArcadeLive.unity" : VenueIndex == 2 ? "Assets/_RIMSHOT/Scenes/NeonPulse.unity" : VenueIndex == 3 ? "Assets/_RIMSHOT/Scenes/NeonPulsePlus.unity" : VenueIndex == 4 ? "Assets/_RIMSHOT/Scenes/NeonLive.unity" : "Assets/_RIMSHOT/Scenes/DrumPrototype.unity";
        private void ToggleVenue() { VenueIndex=(VenueIndex+1)%5; RefreshSongSelection(); }
        public static bool PerformancePaused { get; private set; }
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private BossBattle battle;
        [SerializeField] private MusicManager music;
        [SerializeField] private RhythmManager rhythm;
        [SerializeField] private FlowManager flow;
        [SerializeField] private QteSequence qte;
        [SerializeField] private AudioSource metronome;
        [SerializeField] private SongData combatPracticeSong;

        private static bool combatPracticeRequested;
        private static bool openTutorialMenuOnLoad;
        private bool combatPractice;
        private RectTransform tutorialMenu;

        private StageMenuButton navigator;
        private RectTransform pausePanel;
        private RectTransform settingsPanel;
        private GameObject home;
        private InputAction pause;
        private bool paused;
        private bool training;
        private UnityEngine.UI.Text countdownLabel;
        private float countdownRemaining;
        private bool restartAfterCountdown;
        private static Font menuFont;

        public static Font MenuFont => menuFont != null
            ? menuFont : menuFont = Resources.Load<Font>("Menu/NanumGothic-Regular");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRoute()
        {
            TutorialRequested = false;
            VenueIndex = 4;
            combatPracticeRequested = false;
            openTutorialMenuOnLoad = false;
            CalibrationRequested = false;
            IsCalibrating = false;
            IsTestingDrums = false;
            PerformancePaused = false;
            selectedSong = null;
            lastPlayedRecordId = null;
            openSelectorOnLoad = false;
        }

        private void Awake()
        {
            navigator = GetComponent<StageMenuButton>();
            training = battle != null && TutorialRequested;
            calibration = battle != null && CalibrationRequested;
            if (calibration)
            {
                IsCalibrating = true;
                music.enabled = false;
                battle.enabled = false;
                rhythm.enabled = false;
                flow.enabled = false;
                qte.enabled = false;
                CalibrationRequested = false;
            }
            if (battle != null)
            {
                TutorialRequested = false;
                if (!training && !calibration)
                {
                    music.SelectSong(selectedSong);
                    combatPractice = combatPracticeRequested && selectedSong != null && music.Song == selectedSong;
                }
                combatPracticeRequested = false;
                selectedSong = null;
            }
            if (training)
            {
                music.enabled = false;
                navigator.ShowPointer = false;
                var battleHud = GetComponent<Canvas>();
                if (battleHud != null) battleHud.enabled = false;
            }
        }

        private void Start()
        {
            if (battle == null)
            {
                home = playButton.transform.parent.gameObject;
                MakeButton((RectTransform)home.transform, "튜토리얼", -255, -169, 224, ShowTutorialMenu);
                MakeButton((RectTransform)home.transform, "드럼 배치", 0, -169, 224, navigator.OpenDrumSetup);
                MakeButton((RectTransform)home.transform, "설정", 255, -169, 224, OpenSettings);
                var hint = home.transform.Find("Input Hint") as RectTransform;
                if (hint != null) hint.anchoredPosition = new Vector2(0, -220);
                PolishHome();
            }
            else if (calibration)
            {
                CreateDrumSetup();
                return;
            }
            else if (training)
            {
                var panel = NewPanel("Tutorial HUD", 890, 244, new Vector3(0, 2.03f, 2.25f), 2);
                var title = Label(panel, "", 0, 80, 850, 42, 32);
                var instruction = Label(panel, "", 0, 17, 850, 82, 25);
                var previous = MakeButton(panel, "이전", -272, -77, 245, () => GetComponent<StageTutorial>().Previous());
                var next = MakeButton(panel, "다음", 0, -77, 245, () => GetComponent<StageTutorial>().Next());
                MakeButton(panel, "홈으로", 272, -77, 245, navigator.OpenMainMenu);
                CreateTilePlaytestHud();
                gameObject.AddComponent<StageTutorial>().Initialize(this, battle, rhythm, flow, qte, metronome,
                    panel, title, instruction, previous, next);
                return;
            }
            else
            {
                pausePanel = NewPanel("Pause Menu", 610, 450, new Vector3(0, 1.55f, 2f), 3);
                Label(pausePanel, "일시정지", 0, 165, 560, 55, 46);
                MakeButton(pausePanel, "계속하기", 0, 83, 390, BeginResume);
                MakeButton(pausePanel, "다시 시작", 0, 15, 390, () => BeginCountdown(restart: true));
                MakeButton(pausePanel, "설정", 0, -53, 390, OpenSettings);
                MakeButton(pausePanel, "홈으로", 0, -121, 390, navigator.OpenMainMenu);
                if (music.Song.TilePlaytest) AddTileComparisonButtons();
                if (music.RhythmOnly) MakeButton(pausePanel, "타일 연주 안내", 0, 123, 350, OpenTechniqueGuide, 28);
#if UNITY_EDITOR
                if (!music.RhythmOnly) AddBattleAudioComparison();
#endif
                pausePanel.gameObject.SetActive(false);
                pause = new InputAction(type: InputActionType.Button, binding: "<XRController>{LeftHand}/secondaryButton");
#if UNITY_EDITOR || UNITY_STANDALONE
                pause.AddBinding("<Keyboard>/escape");
                pause.AddBinding("<Keyboard>/p");
#endif
                pause.Enable();
            }
            CreateSettings();
            if (battle == null)
            {
                if (openTutorialMenuOnLoad) ShowTutorialMenu();
                else if (openSelectorOnLoad) ShowSongSelection();
            }
            if (battle != null && music.enabled) CreateScorePanels();
        }

        private void ShowTutorialMenu()
        {
            openTutorialMenuOnLoad = false;
            if (tutorialMenu == null)
            {
                tutorialMenu = NewPanel("Tutorial Menu", 720, 415, new Vector3(0f, 1.55f, 2.30f), 4);
                Label(tutorialMenu, "튜토리얼", 0, 141, 640, 62, 42);
                MakeButton(tutorialMenu, "기본 조작 연습", 0, 43, 480, navigator.OpenTutorial);
                var practice = MakeButton(tutorialMenu, "보스전 연습", 0, -37, 480, StartCombatPractice);
                practice.interactable = combatPracticeSong != null && combatPracticeSong.Clip != null;
                MakeButton(tutorialMenu, "뒤로", 0, -135, 280, () =>
                {
                    tutorialMenu.gameObject.SetActive(false);
                    home.SetActive(true);
                });
            }
            home.SetActive(false);
            tutorialMenu.gameObject.SetActive(true);
        }

        private void StartCombatPractice()
        {
            if (combatPracticeSong == null || combatPracticeSong.Clip == null) return;
            selectedSong = combatPracticeSong;
            combatPracticeRequested = true;
            navigator.OpenStage();
        }

#if UNITY_EDITOR
        private void AddBattleAudioComparison()
        {
            foreach (var cue in music.Song.Timeline)
            {
                if (cue.Type is not (SongEventType.BossAttack or SongEventType.Qte)) continue;

                var audio = FindFirstObjectByType<BattleAudio>();
                if (audio == null) return;
                var button = MakeButton(pausePanel, "", 0f, 123f, 350f, () => { }, 28f);
                var caption = button.GetComponentInChildren<UnityEngine.UI.Text>();
                caption.fontSize = 17;
                void Refresh()
                {
                    caption.text = !audio.HasFantasyEffects ? "보스음 · 클립 없음 (기존음)" :
                        audio.FantasyEffectsSelected ? "보스음 · Fantasy SFX" : "보스음 · 기존";
                    button.interactable = audio.HasFantasyEffects;
                }
                button.onClick.AddListener(() =>
                {
                    audio.ToggleFantasyEffectsForPlaytest();
                    Refresh();
                });
                Refresh();
                return;
            }
        }
#endif

        private void OnDestroy()
        {
            DestroyDepthTiles();
            pause?.Dispose();
            if (score != null) score.TileResolved -= OnTileResolved;
            if (techniqueGuide != null) Destroy(techniqueGuide.gameObject);
            if (qte != null) qte.Result -= OnFallingBattleResult;
            DisposeRhythmHud();
            if (paused) PerformancePaused = false;
            if (calibration)
            {
                IsCalibrating = false;
                IsTestingDrums = false;
            }
        }

        private void Update()
        {
            UpdateScoreHud();
            if (pause == null) return;
            var pressed = pause.WasPressedThisFrame();
            if (countdownRemaining > 0f)
            {
                if (pressed)
                {
                    countdownRemaining = 0f;
                    countdownLabel.transform.parent.gameObject.SetActive(false);
                    pausePanel.gameObject.SetActive(true);
                }
                else if (Application.isFocused)
                {
                    AdvanceCountdown(Time.unscaledDeltaTime);
                }
                return;
            }
            if (!pressed) return;
            if (techniqueGuide != null && techniqueGuide.gameObject.activeSelf)
            { CloseTechniqueGuide(); return; }
            if (rhythmSettingsPanel != null && rhythmSettingsPanel.gameObject.activeSelf)
            {
                CloseRhythmSettings();
                return;
            }
            if (strikeSettingsPanel != null && strikeSettingsPanel.gameObject.activeSelf)
            {
                CloseStrikeSettings();
                return;
            }
            if (settingsPanel.gameObject.activeSelf || (hudSettingsPanel != null && hudSettingsPanel.gameObject.activeSelf))
            {
                if (hudSettingsPanel != null && hudSettingsPanel.gameObject.activeSelf) CloseHudSettings();
                else CloseSettings();
                return;
            }
            if (paused) BeginResume();
            else if (!battle.IsFinished && music.State != MusicState.Idle && music.State != MusicState.Ended)
            {
                music.SetPaused(true);
                if (music.State != MusicState.Paused) return;
                paused = true;
                PerformancePaused = true;
                pausePanel.gameObject.SetActive(true);
            }
        }

        private UnityEngine.UI.Text countdownHeading;

        private void BeginResume() => BeginCountdown(restart: false);

        private void BeginCountdown(bool restart)
        {
            if (!paused || countdownRemaining > 0f) return;
            if (countdownLabel == null)
            {
                var panel = NewPanel("Resume Countdown", 340, 245, new Vector3(0, 1.55f, 2f), 4);
                countdownHeading = Label(panel, "", 0, 73, 310, 38, 23);
                countdownLabel = Label(panel, "3", 0, -13, 280, 123, 108);
            }
            pausePanel.gameObject.SetActive(false);
            restartAfterCountdown = restart;
            countdownHeading.text = restart ? "처음부터 다시 시작" : "이어서 연주";
            countdownRemaining = 3f;
            countdownLabel.text = "3";
            countdownLabel.transform.parent.gameObject.SetActive(true);
        }

        private void AdvanceCountdown(float elapsed)
        {
            countdownRemaining = Mathf.Max(0f, countdownRemaining - elapsed);
            if (countdownRemaining <= 0f)
            {
                countdownLabel.transform.parent.gameObject.SetActive(false);
                if (restartAfterCountdown) music.RestartPerformance();
                Resume();
                return;
            }

            var label = Mathf.CeilToInt(countdownRemaining).ToString();
            if (countdownLabel.text != label) countdownLabel.text = label;
        }

        private void Resume()
        {
            paused = false;
            PerformancePaused = false;
            pausePanel.gameObject.SetActive(false);
            music.SetPaused(false);
        }

        private readonly System.Collections.Generic.List<Action> settingsRefresh = new();

        private void OpenSettings()
        {
            if (home != null) home.SetActive(false);
            else pausePanel.gameObject.SetActive(false);
            foreach (var refresh in settingsRefresh) refresh();
            settingsPanel.gameObject.SetActive(true);
        }

        private void CloseSettings()
        {
            settingsPanel.gameObject.SetActive(false);
            if (home != null) home.SetActive(true);
            else pausePanel.gameObject.SetActive(true);
        }

        private void CreateSettings()
        {
            settingsPanel = NewPanel("Settings", 850, 630, new Vector3(0, 1.55f, 2.1f), 4);
            Label(settingsPanel, "설정", 0, 270, 760, 50, 42);
            var names = new[] { "전체 음량", "배경음악", "드럼", "효과음", "관객 소리", "입력 판정 보정", "타격 VFX", "진동", "무대 연출" };
            for (var i = 0; i < names.Length; i++)
            {
                var option = (PlayerSettings.Option)i;
                var y = 214 - i * 51;
                Label(settingsPanel, names[i], -205, y, 335, 44, 27).alignment = TextAnchor.MiddleLeft;
                var value = Label(settingsPanel, "", 167, y, 145, 44, 25);
                void Refresh() => value.text = option == PlayerSettings.Option.Timing
                    ? $"{PlayerSettings.Get(option):+0;-0;0} ms"
                    : $"{PlayerSettings.Get(option) * 100:0}%";
                void Step(float sign)
                {
                    var step = option == PlayerSettings.Option.Timing ? 5f : 0.1f;
                    PlayerSettings.Set(option, PlayerSettings.Get(option) + sign * step);
                    Refresh();
                }
                MakeButton(settingsPanel, "-", 57, y, 62, () => Step(-1), 42);
                MakeButton(settingsPanel, "+", 277, y, 62, () => Step(1), 42);
                settingsRefresh.Add(Refresh);
                Refresh();
            }
            MakeButton(settingsPanel, "뒤로", -300, -258, 175, CloseSettings);
            MakeButton(settingsPanel, "타격 설정", -100, -258, 175, OpenStrikeSettings);
            MakeButton(settingsPanel, "HUD 설정", 100, -258, 175, OpenHudSettings);
            MakeButton(settingsPanel, "리듬 설정", 300, -258, 175, OpenRhythmSettings);
            Label(settingsPanel, "드럼 Kroko.blend · 스피커 radioape · CC BY 4.0 (수정)", 0, -300, 790, 26, 18);
            settingsPanel.gameObject.SetActive(false);
        }

        private RectTransform NewPanel(string name, float width, float height, Vector3 position, int order)
        {
            var panel = Rect(name, null, 0, 0, width, height);
            panel.position = position;
            panel.localScale = Vector3.one * 0.00265f;
            var canvas = panel.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = order;
            canvas.worldCamera = Camera.main;
            var background = panel.gameObject.AddComponent<UnityEngine.UI.Image>();
            background.color = new Color32(12, 27, 43, 255);
            background.raycastTarget = false;
            if (order >= 3) SkinPanel(panel, width, height);
            return panel;
        }

        private UnityEngine.UI.Button MakeButton(RectTransform parent, string name, float x, float y, float width, Action select, float height = 53)
        {
            var rect = Rect(name, parent, x, y, width, height);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = new Color32(32, 206, 186, 255);
            image.raycastTarget = false;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            button.onClick.AddListener(() => select());
            var caption = Label(rect, name, 0, 0, width - 8, height, 28);
            caption.color = new Color32(8, 18, 29, 255);
            SkinButton(button, name is "이 곡으로 시작" or "다시 플레이" or "계속하기");
            navigator.Register(button);
            return button;
        }

        private static UnityEngine.UI.Text Label(RectTransform parent, string text, float x, float y, float width, float height, int size)
        {
            var label = Rect("Label", parent, x, y, width, height).gameObject.AddComponent<UnityEngine.UI.Text>();
            label.font = size >= 30 && HeadingFont != null ? HeadingFont : MenuFont;
            label.lineSpacing = 1.1f;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = text;
            label.color = new Color32(237, 247, 255, 255);
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }
    }
}
