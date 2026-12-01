using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rimshot
{
    public sealed class StageMenuButton : MonoBehaviour
    {
        private const string MenuScene = "Assets/_RIMSHOT/Scenes/MainMenu.unity";
        private const string StageScene = "Assets/_RIMSHOT/Scenes/DrumPrototype.unity";

        [SerializeField] private Camera view;
        [SerializeField] private TrackedPose leftHand;
        [SerializeField] private TrackedPose rightHand;
        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private LineRenderer pointer;
        [SerializeField] private BossBattle battle;
        [SerializeField] private TrackedPose menuHead;
        [SerializeField] private float editorEyeHeight = 1.55f;
        [SerializeField] private Color idleColor = new(0.12f, 0.80f, 0.73f);
        [SerializeField] private Color hoverColor = new(0.54f, 1f, 0.91f);

        private sealed class ControllerInput
        {
            public readonly InputAction Trigger;
            public readonly InputAction Position;
            public readonly InputAction Rotation;

            public ControllerInput(string hand)
            {
                var device = "<XRController>{" + hand + "}/";
                Trigger = new InputAction(type: InputActionType.Button, binding: device + "triggerPressed");
                Position = new InputAction(type: InputActionType.Value, binding: device + "pointerPosition", expectedControlType: "Vector3");
                Rotation = new InputAction(type: InputActionType.Value, binding: device + "pointerRotation", expectedControlType: "Quaternion");
                Trigger.Enable();
                Position.Enable();
                Rotation.Enable();
            }

            public Ray Aim(Transform hand)
            {
                var rotation = Rotation.ReadValue<Quaternion>();
                if (Position.controls.Count == 0 || Quaternion.Dot(rotation, rotation) < 0.5f)
                    return new Ray(hand.position, hand.forward);
                var origin = hand.parent;
                return new Ray(origin.TransformPoint(Position.ReadValue<Vector3>()), origin.rotation * rotation * Vector3.forward);
            }

            public void Dispose()
            {
                Trigger.Dispose();
                Position.Dispose();
                Rotation.Dispose();
            }
        }

        [SerializeField] private AudioSource clickAudio;
        private readonly System.Collections.Generic.List<UnityEngine.UI.Button> buttons = new();
        private RectTransform target;
        private ControllerInput left;
        private ControllerInput right;
        private bool loading;
        public bool ShowPointer { get; set; } = true;
        internal bool ShowPointerOnlyOnHover { get; set; }

        private void OnEnable()
        {
            target = (RectTransform)button.transform;
            Register(button);
            left = new ControllerInput("LeftHand");
            right = new ControllerInput("RightHand");
            button.onClick.AddListener(Navigate);
            if (battle != null) battle.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (battle != null) battle.Changed -= Refresh;
            button.onClick.RemoveListener(Navigate);
            left?.Dispose();
            right?.Dispose();
            if (pointer != null) pointer.enabled = false;
        }

        private void Refresh()
        {
            button.gameObject.SetActive(battle == null || battle.IsFinished);
            button.targetGraphic.color = idleColor;
            if (pointer != null) pointer.enabled = false;
        }

        private void LateUpdate()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (menuHead != null && !menuHead.IsTracked)
                menuHead.transform.SetPositionAndRotation(transform.position + Vector3.up * editorEyeHeight, transform.rotation);
#endif
            if (loading)
            {
                if (pointer != null) pointer.enabled = false;
                return;
            }

            var rightButton = FindHandButton(rightHand, right, out var rightRay, out var rightDistance);
            var leftButton = FindHandButton(leftHand, left, out var leftRay, out var leftDistance);
            var hover = rightButton != null ? rightButton : leftButton;
            var selected = rightButton != null && right.Trigger.WasPressedThisFrame() ? rightButton :
                leftButton != null && left.Trigger.WasPressedThisFrame() ? leftButton : null;
            var hasButtons = buttons.Exists(candidate => candidate.gameObject.activeInHierarchy && candidate.interactable);
            if (pointer != null)
            {
                var useRight = rightButton != null || (leftButton == null && rightHand != null && rightHand.IsTracked);
                pointer.enabled = ShowPointer && hasButtons && (!ShowPointerOnlyOnHover || hover != null) &&
                    (useRight || (leftHand != null && leftHand.IsTracked));
                if (pointer.enabled)
                {
                    var ray = useRight ? rightRay : leftRay;
                    var distance = useRight ? rightDistance : leftDistance;
                    pointer.SetPosition(0, ray.origin);
                    pointer.SetPosition(1, ray.GetPoint(distance));
                    pointer.startColor = pointer.endColor = hover != null ? hoverColor : idleColor;
                }
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var mouseButton = FindButton(view.ScreenPointToRay(mouse.position.ReadValue()), out _);
                if (mouseButton != null)
                {
                    hover = mouseButton;
                    if (mouse.leftButton.wasPressedThisFrame) selected = mouseButton;
                }
            }
#endif
            foreach (var candidate in buttons)
                candidate.targetGraphic.color = candidate == hover ? hoverColor : idleColor;
            if (selected != null)
            {
                if (clickAudio != null) clickAudio.PlayOneShot(clickAudio.clip, 0.45f * PlayerSettings.Get(PlayerSettings.Option.Sfx));
                selected.onClick.Invoke();
            }
        }

        public void Register(UnityEngine.UI.Button candidate)
        {
            if (!buttons.Contains(candidate)) buttons.Add(candidate);
        }

        internal bool TryGetHandAim(bool rightSide, out Transform hand, out Ray ray)
        {
            var pose = rightSide ? rightHand : leftHand;
            hand = pose != null ? pose.transform : null;
            ray = default;
            if (pose == null || !pose.IsTracked) return false;
            ray = (rightSide ? right : left).Aim(hand);
            return true;
        }

        internal bool HasRightHandButton => FindHandButton(rightHand, right, out _, out _) != null;

        private UnityEngine.UI.Button FindHandButton(TrackedPose pose, ControllerInput input, out Ray ray, out float distance)
        {
            ray = default;
            distance = 0f;
            if (pose == null || !pose.IsTracked)
                return null;
            ray = input.Aim(pose.transform);
            var hit = FindButton(ray, out distance);
            if (hit == null) distance = 2.8f;
            return hit;
        }

        private UnityEngine.UI.Button FindButton(Ray ray, out float distance)
        {
            distance = float.PositiveInfinity;
            UnityEngine.UI.Button best = null;
            foreach (var candidate in buttons)
            {
                if (!candidate.gameObject.activeInHierarchy || !candidate.interactable) continue;
                if (!HitsRect((RectTransform)candidate.transform, ray, out var depth) || depth >= distance) continue;
                best = candidate;
                distance = depth;
            }
            return best;
        }

        private bool HitsButton(Ray ray, out float distance) => HitsRect(target, ray, out distance);

        private static bool HitsRect(RectTransform target, Ray ray, out float distance)
        {
            distance = 0f;
            var plane = new Plane(-target.forward, target.position);
            return Vector3.Dot(ray.direction, target.forward) > 0f &&
                plane.Raycast(ray, out distance) && distance <= 8f &&
                target.rect.Contains(target.InverseTransformPoint(ray.GetPoint(distance)));
        }

        private void Navigate()
        {
            if (loading || (battle != null && (!battle.IsFinished || !battle.CanAcceptInput)))
                return;

            if (battle == null) GetComponent<StageMenuPanels>().ShowSongSelection();
            else OpenMainMenu();
        }

        public void OpenTutorial() => LoadScene(StageScene, true);
        public void OpenDrumSetup() => LoadScene(StageScene, false, calibration: true);
        public void OpenMainMenu() => LoadScene(MenuScene, false);
        public void OpenStage() => LoadScene(StageMenuPanels.UseArcadeVenue ? "Assets/_RIMSHOT/Scenes/ArcadeLive.unity" : StageScene, false);

        private void LoadScene(string path, bool tutorial, bool calibration = false)
        {
            if (loading) return;
            var index = SceneUtility.GetBuildIndexByScenePath(path);
            if (index < 0)
            {
                Debug.LogError($"Scene is missing from the active build profile: {path}", this);
                return;
            }

            loading = true;
            button.interactable = false;
            StageMenuPanels.TutorialRequested = tutorial;
            StageMenuPanels.CalibrationRequested = calibration;
            StartCoroutine(LoadAfterClick(index));
        }

        private System.Collections.IEnumerator LoadAfterClick(int index)
        {
            yield return new WaitForSecondsRealtime(0.10f);
            SceneManager.LoadSceneAsync(index, LoadSceneMode.Single);
        }
    }
}
