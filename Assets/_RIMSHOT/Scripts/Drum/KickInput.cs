using UnityEngine;
using UnityEngine.InputSystem;

namespace Rimshot
{
    public sealed class KickInput : MonoBehaviour
    {
        [SerializeField] private DrumPad kick;
        [SerializeField] private BossBattle battle;
        [SerializeField] private StageMenuButton menu;
        [SerializeField] private string binding = "<XRController>{RightHand}/secondaryButton";

        private InputAction button;
        private InputAction trigger;

        private void OnEnable()
        {
            button = new InputAction(type: InputActionType.Button, binding: binding);
            trigger = new InputAction(type: InputActionType.Button, binding: "<XRController>{RightHand}/triggerPressed");
#if UNITY_EDITOR
            trigger.AddBinding("<XRSimulatedController>{RightHand}/triggerButton");
#endif
            button.Enable();
            trigger.Enable();
        }

        private void OnDisable()
        {
            button?.Dispose();
            trigger?.Dispose();
        }

        private void Update()
        {
            if (kick == null || kick.Instrument != DrumType.Kick || !Application.isFocused ||
                StageMenuPanels.PerformancePaused ||
                (battle != null && (!battle.CanAcceptInput || battle.IsFinished)))
                return;

            // The right-hand trigger belongs to the menu when its ray targets a button.
            if (button.WasPressedThisFrame() ||
                (trigger.WasPressedThisFrame() && (menu == null || !menu.HasRightHandButton)))
                kick.TryPlayHit(3f, null, AudioSettings.dspTime, buttonHand: DrumHand.Right);
        }
    }
}
