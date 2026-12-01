#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace Rimshot
{
    // 에디터 플레이 때만 생성하며 씬이나 Quest 빌드에는 컴포넌트를 저장하지 않는다.
    internal sealed class DrumPrototypePlaytest : MonoBehaviour
    {
        private const string ScenePath = "Assets/_RIMSHOT/Scenes/DrumPrototype.unity";
        private readonly List<InputAction> drumActions = new();
        private readonly List<InputActionReference> simulatorReferences = new();
        private BossBattle battle;
        private XROrigin origin;
        private TrackedPose head;
        private GameObject simulator;
        private InputActionAsset simulatorActions;
        private Vector3 originalFloorOffset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= SetUp;
            SceneManager.sceneLoaded += SetUp;
        }

        private static void SetUp(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != ScenePath && scene.path != "Assets/_RIMSHOT/Scenes/ArcadeLive.unity" && scene.path != "Assets/_RIMSHOT/Scenes/NeonPulse.unity" && scene.path != "Assets/_RIMSHOT/Scenes/NeonPulsePlus.unity" && scene.path != "Assets/_RIMSHOT/Scenes/NeonLive.unity")
                return;

            var root = new GameObject("RIMSHOT Editor Playtest");
            SceneManager.MoveGameObjectToScene(root, scene);
            var playtest = root.AddComponent<DrumPrototypePlaytest>();
            foreach (var obj in scene.GetRootGameObjects())
            {
                playtest.battle ??= obj.GetComponentInChildren<BossBattle>();
                playtest.origin ??= obj.GetComponentInChildren<XROrigin>();
                foreach (var pad in obj.GetComponentsInChildren<DrumPad>())
                    playtest.BindPad(pad);
            }
            if (playtest.origin != null && playtest.origin.Camera != null)
                playtest.head = playtest.origin.Camera.GetComponent<TrackedPose>();
        }

        private void BindPad(DrumPad pad)
        {
            var key = pad.Instrument switch
            {
                DrumType.HiHat => "a",
                DrumType.Snare => "s",
                DrumType.Tom1 => "d",
                DrumType.Tom2 => "f",
                DrumType.Crash => "g",
                DrumType.LeftCrash => "h",
                DrumType.Kick => "space",
                _ => null
            };
            if (key == null)
                return;

            var action = new InputAction(type: InputActionType.Button, binding: "<Keyboard>/" + key);
            action.performed += _ =>
            {
                if (battle != null && battle.CanAcceptInput && !battle.IsFinished)
                {
                    var keyboard = Keyboard.current;
                    var speed = keyboard?.leftShiftKey.isPressed == true ? 6.5f :
                        keyboard?.leftCtrlKey.isPressed == true ? 1.05f : 3f;
                    var hand = pad.Instrument switch
                    {
                        DrumType.LeftCrash => DrumHand.Left,
                        DrumType.Crash => DrumHand.Right,
                        _ => keyboard?.leftAltKey.isPressed == true ? DrumHand.Right : DrumHand.Left
                    };
                    pad.TryPlayHit(speed, null, AudioSettings.dspTime, buttonHand: hand);
                }
            };
            action.Enable();
            drumActions.Add(action);
        }

        private void Update()
        {

            if (Keyboard.current?.f8Key.wasPressedThisFrame != true || head == null || origin.CameraFloorOffsetObject == null)
                return;
            if (simulator != null)
                StopSimulator();
            else if (!head.IsTracked)
                StartSimulator();
        }

        private void LateUpdate()
        {
            if (simulator == null && head != null && !head.IsTracked)
            {
                var position = origin.transform.TransformPoint(new Vector3(0f, origin.CameraYOffset, 0f));
                head.transform.SetPositionAndRotation(position, origin.transform.rotation * Quaternion.Euler(7f, 0f, 0f));
            }
        }

        private void StartSimulator()
        {
            var floor = origin.CameraFloorOffsetObject.transform;
            originalFloorOffset = floor.localPosition;
            floor.localPosition = new Vector3(originalFloorOffset.x, origin.CameraYOffset, originalFloorOffset.z);

            simulatorActions = ScriptableObject.CreateInstance<InputActionAsset>();
            var controls = new InputActionMap("RIMSHOT pose simulation");
            simulatorActions.AddActionMap(controls);

            simulator = new GameObject("XR Device Simulator (Editor only)");
            simulator.SetActive(false);
            simulator.transform.SetParent(transform, false);
            var device = simulator.AddComponent<XRDeviceSimulator>();
            device.cameraTransform = head.transform;
            device.axis2DTargets = XRDeviceSimulator.Axis2DTargets.Position;
            device.deviceSimulatorActionAsset = simulatorActions;
            device.controllerActionAsset = simulatorActions;
            device.handActionAsset = simulatorActions;

            device.manipulateLeftAction = Reference(controls.AddAction("Left controller", InputActionType.Button, "<Keyboard>/q"));
            device.manipulateRightAction = Reference(controls.AddAction("Right controller", InputActionType.Button, "<Keyboard>/e"));
            device.mouseDeltaAction = Reference(controls.AddAction("Mouse", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2"));
            device.negateModeAction = Reference(controls.AddAction("Translate mouse", InputActionType.Button, "<Keyboard>/leftShift"));
            device.resetAction = Reference(controls.AddAction("Reset device", InputActionType.Button, "<Keyboard>/backspace"));
            device.keyboardXTranslateAction = BindAxis(controls, "Horizontal", "leftArrow", "rightArrow");
            device.keyboardYTranslateAction = BindAxis(controls, "Vertical", "z", "x");
            device.keyboardZTranslateAction = BindAxis(controls, "Depth", "downArrow", "upArrow");
            simulator.SetActive(true);
            simulatorActions.Enable();
        }

        private InputActionReference BindAxis(InputActionMap map, string name, string negative, string positive)
        {
            var action = map.AddAction(name, InputActionType.Value, expectedControlLayout: "Axis");
            action.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/" + negative)
                .With("Positive", "<Keyboard>/" + positive);
            return Reference(action);
        }

        private InputActionReference Reference(InputAction action)
        {
            var reference = InputActionReference.Create(action);
            simulatorReferences.Add(reference);
            return reference;
        }

        private void StopSimulator()
        {
            if (simulator == null)
                return;
            simulator.SetActive(false);
            Destroy(simulator);
            simulator = null;
            simulatorActions.Disable();
            foreach (var reference in simulatorReferences)
                Destroy(reference);
            simulatorReferences.Clear();
            Destroy(simulatorActions);
            if (origin != null && origin.CameraFloorOffsetObject != null)
                origin.CameraFloorOffsetObject.transform.localPosition = originalFloorOffset;
        }

        private void OnDestroy()
        {
            foreach (var action in drumActions)
                action.Dispose();
            StopSimulator();
        }
    }
}
#endif
