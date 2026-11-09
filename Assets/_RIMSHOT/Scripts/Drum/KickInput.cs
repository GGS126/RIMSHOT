using UnityEngine;
using UnityEngine.InputSystem;

namespace Rimshot
{
    public sealed class KickInput : MonoBehaviour
    {
        [SerializeField] private DrumPad kick;
        [SerializeField] private BossBattle battle;
        [SerializeField] private string binding = "<XRController>{RightHand}/secondaryButton";

        private InputAction press;

        private void OnEnable()
        {
            press = new InputAction(type: InputActionType.Button, binding: binding);
            press.performed += OnPressed;
            press.Enable();
        }

        private void OnDisable()
        {
            if (press == null)
                return;
            press.performed -= OnPressed;
            press.Dispose();
            press = null;
        }

        private void OnPressed(InputAction.CallbackContext context)
        {
            if (kick == null || kick.Instrument != DrumType.Kick ||
                (battle != null && (!battle.CanAcceptInput || battle.IsFinished)))
                return;

            var hand = DrumHand.None;
            foreach (var usage in context.control.device.usages)
            {
                if (usage == CommonUsages.RightHand) hand = DrumHand.Right;
                if (usage == CommonUsages.LeftHand) hand = DrumHand.Left;
            }
            kick.TryPlayHit(3f, null, AudioSettings.dspTime, buttonHand: hand);
        }
    }
}
