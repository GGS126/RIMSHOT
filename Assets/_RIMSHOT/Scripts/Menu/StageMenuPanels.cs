using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rimshot
{
    [RequireComponent(typeof(StageMenuButton))]
    public sealed class StageMenuPanels : MonoBehaviour
    {
        internal static bool TutorialRequested;
        public static bool PerformancePaused { get; private set; }
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private BossBattle battle;
        [SerializeField] private MusicManager music;
        [SerializeField] private RhythmManager rhythm;
        [SerializeField] private FlowManager flow;
        [SerializeField] private QteSequence qte;
        [SerializeField] private AudioSource metronome;

        private StageMenuButton navigator;
        private RectTransform pausePanel;
        private RectTransform settingsPanel;
        private GameObject home;
        private InputAction pause;
        private bool paused;
        private bool training;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRoute()
        {
            TutorialRequested = false;
            PerformancePaused = false;
        }

        private void Awake()
        {
            navigator = GetComponent<StageMenuButton>();
            training = battle != null && TutorialRequested;
            if (battle != null) TutorialRequested = false;
            if (training) music.enabled = false;
        }

        private void Start()
        {
            if (battle == null)
            {
                home = playButton.transform.parent.gameObject;
                MakeButton((RectTransform)home.transform, "TUTORIAL", -145, -176, 250, navigator.OpenTutorial);
                MakeButton((RectTransform)home.transform, "SETTINGS", 145, -176, 250, OpenSettings);
                var hint = home.transform.Find("Input Hint") as RectTransform;
                if (hint != null) hint.anchoredPosition = new Vector2(0, -225);
            }
            else if (training)
            {
                var panel = NewPanel("Tutorial HUD", 890, 244, new Vector3(0, 2.48f, 3.3f), 2);
                var title = Label(panel, "", 0, 80, 850, 42, 32);
                var instruction = Label(panel, "", 0, 17, 850, 82, 25);
                var previous = MakeButton(panel, "PREVIOUS", -272, -77, 245, () => GetComponent<StageTutorial>().Previous());
                var next = MakeButton(panel, "NEXT", 0, -77, 245, () => GetComponent<StageTutorial>().Next());
                MakeButton(panel, "MAIN MENU", 272, -77, 245, navigator.OpenMainMenu);
                gameObject.AddComponent<StageTutorial>().Initialize(battle, rhythm, flow, qte, metronome, title, instruction, previous, next);
                return;
            }
            else
            {
                pausePanel = NewPanel("Pause Menu", 610, 450, new Vector3(0, 1.55f, 2f), 3);
                Label(pausePanel, "PAUSED", 0, 165, 560, 55, 46);
                MakeButton(pausePanel, "RESUME", 0, 83, 390, Resume);
                MakeButton(pausePanel, "RESTART", 0, 15, 390, Restart);
                MakeButton(pausePanel, "SETTINGS", 0, -53, 390, OpenSettings);
                MakeButton(pausePanel, "MAIN MENU", 0, -121, 390, navigator.OpenMainMenu);
                pausePanel.gameObject.SetActive(false);
                pause = new InputAction(type: InputActionType.Button, binding: "<XRController>{LeftHand}/secondaryButton");
#if UNITY_EDITOR
                pause.AddBinding("<Keyboard>/p");
#endif
                pause.Enable();
            }
            CreateSettings();
        }

        private void OnDestroy()
        {
            pause?.Dispose();
            if (paused) PerformancePaused = false;
        }

        private void Update()
        {
            if (pause == null || !pause.WasPressedThisFrame()) return;
            if (settingsPanel.gameObject.activeSelf)
            {
                CloseSettings();
                return;
            }
            if (paused) Resume();
            else if (!battle.IsFinished && music.State != MusicState.Idle && music.State != MusicState.Ended)
            {
                music.SetPaused(true);
                if (music.State != MusicState.Paused) return;
                paused = true;
                PerformancePaused = true;
                pausePanel.gameObject.SetActive(true);
            }
        }

        private void Resume()
        {
            paused = false;
            PerformancePaused = false;
            pausePanel.gameObject.SetActive(false);
            music.SetPaused(false);
        }

        private void Restart()
        {
            battle.Restart();
            Resume();
        }

        private void OpenSettings()
        {
            if (home != null) home.SetActive(false);
            else pausePanel.gameObject.SetActive(false);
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
            Label(settingsPanel, "SETTINGS", 0, 270, 760, 50, 42);
            var names = new[] { "MASTER", "MUSIC", "DRUMS", "SFX", "CROWD", "INPUT TIMING", "HIT EFFECTS", "HAPTICS", "STAGE EFFECTS" };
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
                Refresh();
            }
            MakeButton(settingsPanel, "BACK", 0, -258, 330, CloseSettings);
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
            navigator.Register(button);
            return button;
        }

        private static UnityEngine.UI.Text Label(RectTransform parent, string text, float x, float y, float width, float height, int size)
        {
            var label = Rect("Label", parent, x, y, width, height).gameObject.AddComponent<UnityEngine.UI.Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
