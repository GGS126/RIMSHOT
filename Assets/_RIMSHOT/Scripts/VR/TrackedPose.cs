using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Rimshot
{
    [DefaultExecutionOrder(-100)]
    public sealed class TrackedPose : MonoBehaviour
    {
        public enum Source { Head, LeftHand, RightHand }

        [SerializeField] private Source source;
        [SerializeField] private GameObject trackedVisual;
        private InputAction position;
        private InputAction rotation;
        private InputAction tracked;
        private InputAction trackingState;

        public bool IsTracked { get; private set; }
        public Source TrackingSource => source;

        private void OnEnable()
        {
            var path = source switch
            {
                Source.Head => "<XRHMD>",
                Source.LeftHand => "<XRController>{LeftHand}",
                _ => "<XRController>{RightHand}"
            };
            position = CreateAction(path, source == Source.Head ? "centerEyePosition" : "devicePosition", "Vector3");
            rotation = CreateAction(path, source == Source.Head ? "centerEyeRotation" : "deviceRotation", "Quaternion");
            tracked = CreateAction(path, "isTracked", "Button");
            trackingState = CreateAction(path, "trackingState", "Integer");
            if (source == Source.Head)
                Application.onBeforeRender += UpdatePose;
            SetTracked(false);
        }

        private static InputAction CreateAction(string devicePath, string control, string layout)
        {
            var action = new InputAction(type: InputActionType.Value, binding: devicePath + "/" + control,
                expectedControlType: layout);
            action.Enable();
            return action;
        }

        private void Update() => UpdatePose();

        private void UpdatePose()
        {
            const InputTrackingState required = InputTrackingState.Position | InputTrackingState.Rotation;
            var state = (InputTrackingState)trackingState.ReadValue<int>();
            var valid = tracked.ReadValue<float>() > 0.5f && (state & required) == required;
            if (valid)
                transform.SetLocalPositionAndRotation(position.ReadValue<Vector3>(), rotation.ReadValue<Quaternion>());
            SetTracked(valid);
        }

        private void SetTracked(bool valid)
        {
            IsTracked = valid;
            if (trackedVisual != null && trackedVisual.activeSelf != valid)
                trackedVisual.SetActive(valid);
        }

        private void OnDisable()
        {
            Application.onBeforeRender -= UpdatePose;
            SetTracked(false);
            position?.Dispose();
            rotation?.Dispose();
            tracked?.Dispose();
            trackingState?.Dispose();
        }
    }
}
