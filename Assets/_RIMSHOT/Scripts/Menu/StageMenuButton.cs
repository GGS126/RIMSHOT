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

        private RectTransform target;
        private ControllerInput left;
        private ControllerInput right;
        private bool loading;

        private void OnEnable()
        {
            target = (RectTransform)button.transform;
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
            if (loading || !button.gameObject.activeInHierarchy || (battle != null && !battle.CanAcceptInput))
            {
                if (pointer != null) pointer.enabled = false;
                return;
            }

            var rightHit = TryHand(rightHand, right, out var rightRay, out var rightDistance);
            var leftHit = TryHand(leftHand, left, out var leftRay, out var leftDistance);
            var hover = rightHit || leftHit;
            var select = (rightHit && right.Trigger.WasPressedThisFrame()) || (leftHit && left.Trigger.WasPressedThisFrame());
            if (pointer != null)
            {
                var useRight = rightHit || (!leftHit && rightHand != null && rightHand.IsTracked);
                pointer.enabled = useRight || (leftHand != null && leftHand.IsTracked);
                if (pointer.enabled)
                {
                    var ray = useRight ? rightRay : leftRay;
                    var distance = useRight ? rightDistance : leftDistance;
                    pointer.SetPosition(0, ray.origin);
                    pointer.SetPosition(1, ray.GetPoint(distance));
                    pointer.startColor = pointer.endColor = hover ? hoverColor : idleColor;
                }
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            var mouse = Mouse.current;
            if (mouse != null && HitsButton(view.ScreenPointToRay(mouse.position.ReadValue()), out _))
            {
                hover = true;
                select |= mouse.leftButton.wasPressedThisFrame;
            }
#endif
            button.targetGraphic.color = hover ? hoverColor : idleColor;
            if (select) button.onClick.Invoke();
        }

        private bool TryHand(TrackedPose pose, ControllerInput input, out Ray ray, out float distance)
        {
            ray = default;
            distance = 0f;
            if (pose == null || !pose.IsTracked)
                return false;
            ray = input.Aim(pose.transform);
            var hit = HitsButton(ray, out distance);
            if (!hit) distance = 2.8f;
            return hit;
        }

        private bool HitsButton(Ray ray, out float distance)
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

            var path = battle == null ? StageScene : MenuScene;
            var index = SceneUtility.GetBuildIndexByScenePath(path);
            if (index < 0)
            {
                Debug.LogError($"Scene is missing from the active build profile: {path}", this);
                return;
            }

            loading = true;
            button.interactable = false;
            SceneManager.LoadSceneAsync(index, LoadSceneMode.Single);
        }
    }
}
