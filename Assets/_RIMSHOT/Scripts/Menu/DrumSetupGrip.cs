using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rimshot
{
    internal sealed class DrumSetupGrip : MonoBehaviour
    {
        private StageMenuButton navigator;
        private DrumKitHeight kit;
        private Action<int> pick;
        private Func<int> selection;
        private Action changed;
        private InputAction[] grip;
        private InputAction[] stick;
        private int activeHand = -1;
        private int heldTarget;
        private Vector3 grabOffset;

        internal bool IsHolding => activeHand >= 0;

        internal void Initialize(StageMenuButton menu, DrumKitHeight drumKit, Action<int> pickPad,
            Func<int> selectedTarget, Action onChanged)
        {
            navigator = menu;
            kit = drumKit;
            pick = pickPad;
            selection = selectedTarget;
            changed = onChanged;
            grip = new InputAction[2];
            stick = new InputAction[2];
            for (var i = 0; i < grip.Length; i++)
            {
                var device = i == 0 ? "<XRController>{LeftHand}/" : "<XRController>{RightHand}/";
                grip[i] = new InputAction(type: InputActionType.Button, binding: device + "gripPressed");
                stick[i] = new InputAction(type: InputActionType.Value, binding: device + "thumbstick");
#if UNITY_EDITOR
                var simulator = i == 0 ? "<XRSimulatedController>{LeftHand}/" : "<XRSimulatedController>{RightHand}/";
                grip[i].AddBinding(simulator + "gripButton");
                stick[i].AddBinding(simulator + "primary2DAxis");
#endif
                grip[i].Enable();
                stick[i].Enable();
            }
        }

        private void Update()
        {
            if (grip == null || StageMenuPanels.IsTestingDrums || !Application.isFocused)
            {
                Release();
                return;
            }

            if (IsHolding)
            {
                if (!grip[activeHand].IsPressed() || !navigator.TryGetHandAim(activeHand == 1, out var hand, out _))
                {
                    Release();
                    return;
                }

                var target = TargetTransform();
                var next = Vector3.MoveTowards(target.position, hand.position + grabOffset, .95f * Mathf.Min(Time.unscaledDeltaTime, .05f));
                if (kit.Move(heldTarget, next)) changed();
                return;
            }

            for (var i = 0; i < grip.Length; i++)
            {
                if (!grip[i].WasPressedThisFrame() || !navigator.TryGetHandAim(i == 1, out var hand, out var ray))
                    continue;

                var index = FindPad(ray, hand.position);
                if (index < 0) continue;
                heldTarget = selection() < 0 ? -1 : index;
                if (heldTarget >= 0) pick(index);
                activeHand = i;
                grabOffset = TargetTransform().position - hand.position;
                changed();
                return;
            }

            var left = stick[0].ReadValue<Vector2>();
            var right = stick[1].ReadValue<Vector2>();
            var direction = left.sqrMagnitude >= right.sqrMagnitude ? left : right;
            if (direction.sqrMagnitude > .25f && kit.Rotate(selection(), direction * (55f * Time.unscaledDeltaTime)))
                changed();
        }

        private Transform TargetTransform() => heldTarget < 0 ? kit.transform : kit.Pads[heldTarget].transform;

        private int FindPad(Ray ray, Vector3 handPosition)
        {
            var nearest = -1;
            var best = float.PositiveInfinity;
            for (var i = 0; i < kit.Pads.Length; i++)
            {
                var pad = kit.Pads[i];
                var center = pad.transform.position;
                var radius = pad.SurfaceRadius + .025f;
                var near = Vector3.Distance(handPosition, center);
                var plane = new Plane(pad.transform.up, center);
                var aimed = plane.Raycast(ray, out var distance) && distance <= 2.5f &&
                    (ray.GetPoint(distance) - center).sqrMagnitude <= radius * radius;
                if (!aimed && near > radius) continue;
                var rank = near <= radius ? near : 1f + distance;
                if (rank >= best) continue;
                best = rank;
                nearest = i;
            }
            return nearest;
        }

        internal void Release()
        {
            if (!IsHolding) return;
            activeHand = -1;
            changed();
        }

        private void OnDestroy()
        {
            if (grip == null) return;
            foreach (var action in grip) action.Dispose();
            foreach (var action in stick) action.Dispose();
        }
    }
}
