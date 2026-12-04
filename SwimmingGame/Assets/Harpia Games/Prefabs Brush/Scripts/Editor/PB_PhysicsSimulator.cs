//Available on the asset store at
//https://assetstore.unity.com/packages/tools/utilities/prefab-brush-easy-object-placement-tool-260560?aid=1100lACye&utm_campaign=unity_affiliate&utm_medium=affiliate&utm_source=partnerize-linkmaker
//Harpia Games Studio - 2026
// Copyright (c) Harpia Games. All rights reserved.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using LayerField = UnityEditor.UIElements.LayerField;
using Label = UnityEngine.UIElements.Label;
using Button = UnityEngine.UIElements.Button;
using Slider = UnityEngine.UIElements.Slider;
using Toggle = UnityEngine.UIElements.Toggle;
using VisualElement = UnityEngine.UIElements.VisualElement;
using ClickEvent = UnityEngine.UIElements.ClickEvent;
using Foldout = UnityEngine.UIElements.Foldout;
using Application = UnityEngine.Application;

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PbPhysicsSimulator
    {
        public enum AffectMode
        {
            OnlyNewSpawnedObjects,

            //Only_Selected,
            All
        }

        public enum SimulationMode
        {
            Auto,
            Step
        }
        //https://forum.unity.com/threads/separating-physics-scenes.597697/

        private static bool _shouldSimulate;
        public static Slider physicsStepSlider;
        public static EnumField affectObjectsEnum;
        public static EnumField simulationModeEnum;

        public static Toggle useCustomLayerToggle;
        public static LayerField customLayerField;

        private static Toggle _simulatePhysicsToggle;
#if UNITY_2022_2_OR_NEWER
        private static UnityEngine.SimulationMode _defaultPhysicsSimulationMode;
#endif

        private static bool _isPhysicsActive;
        private static VisualElement _physicsStatus;
        public static Vector3ModeElement impulseFieldVec3;
        public static Slider impulseForceSlider;
        public static Button fixedButton;
        public static Button maxButton;
        public static Button minButton;
        private static double _lastUpdateTime;
        private static float _deltaTimeUpdate;
        private static Label _noRigidbodyLabel;
        private static Toggle _impulseToggle;
        private static VisualElement _impulseSection;
        private static Label _collideWithLabel;
        private static Label _physicsStatusLabel;
        private static Button _restoreStartPositionsButton;
        private static VisualElement _physicsContentWrapper;
        private static Label _physicsToolOffLabel;
        private static IVisualElementScheduledItem _stepRepeater;
        private static double _nextStatusUpdateTime;

        //Background color of the status bar when simulating ALL scene bodies (risky mode)
        private static readonly Color StatusOrangeColor = new(1f, 0.45f, 0f, 0.45f);

        //Where every simulated body was when the current simulation session started
        private static readonly Dictionary<Transform, (Vector3 pos, Quaternion rot)> StartTransforms = new();

        private static void OnSimulationModeChanged(ChangeEvent<Enum> evt)
        {
            Dispose();

            //If the Simulate Physics toggle is still on, re-initialize for the new mode
            //(re-caches bodies and re-adds components if needed)
            TryToStartPhysics();
        }

        public static AffectMode GetAffectMode()
        {
            if (affectObjectsEnum == null) return AffectMode.OnlyNewSpawnedObjects;
            return affectObjectsEnum.value as AffectMode? ?? AffectMode.All;
        }

        public static Vector3 GetImpulseForce()
        {
            return impulseFieldVec3.useToggle.value ? impulseFieldVec3.GetValue(true, PrefabBrush.instance.lastHitInfo) : Vector3.zero;
        }

        public static void Init(VisualElement root)
        {
            if (Application.isPlaying) return;

#if UNITY_2022_2_OR_NEWER
            _defaultPhysicsSimulationMode = Physics.simulationMode;
#else
            isPhysicsActive = Physics.autoSimulation;
#endif

            _physicsStatus = root.Q<VisualElement>("status-physics-section");
            _physicsStatus.SetActive(false);
            _physicsStatus.SetBackgroundColor(PrefabBrush._styleBackgroundColorGreen);
            _physicsStatus.Q<Button>("stop-physics-button").RegisterCallback<ClickEvent>(OnStopPhysicsButton);
            _physicsStatusLabel = _physicsStatus.Q<Label>("status");

            Foldout physicsFoldout = root.Q<Foldout>("physics-secttion");

            //Not template-bound: physics only runs while the tool runs, so the toggle always starts off
            _simulatePhysicsToggle = physicsFoldout.Q<Toggle>("simulate-physics-toggle");
            _simulatePhysicsToggle.SetValueWithoutNotify(false);
            _simulatePhysicsToggle.text = "Simulate Physics";
            _simulatePhysicsToggle.RegisterValueChangedCallback(OnSimulateToggle);

            useCustomLayerToggle = physicsFoldout.Find<Toggle>("physics-use-custom-toggle", PrefabBrushTemplate.PhysicsUseCustomLayer);
            useCustomLayerToggle.RegisterValueChangedCallback(OnUseCustomLayerToggle);

            customLayerField = physicsFoldout.Find<LayerField>("physics-use-custom-layer", PrefabBrushTemplate.PhysicsCustomLayer);
            customLayerField.SetActive(useCustomLayerToggle.value);
            customLayerField.RegisterValueChangedCallback(OnCustomLayerChanged);

            _collideWithLabel = physicsFoldout.Q<Label>("physics-collider-with-text");
            _collideWithLabel.text = "";
            _collideWithLabel.SetActive(useCustomLayerToggle.value);
            if (useCustomLayerToggle.value) OnCustomLayerChanged(null);

            Button resetBodiesButton = physicsFoldout.Q<Button>("physics-reset-bodies");
            resetBodiesButton.text = "Reset Velocities";
            resetBodiesButton.tooltip = "Zeroes velocity of all non-kinematic rigidbodies. Does not move objects - use 'Restore Start Positions'.";
            resetBodiesButton.RegisterCallback<ClickEvent>(OnResetBodiesClick);

            _restoreStartPositionsButton = new Button(OnRestoreStartPositions)
            {
                text = "Restore Start Positions",
                tooltip = "Moves all simulated bodies back to where the current session started. Undoable."
            };
            foreach (string ussClass in resetBodiesButton.GetClasses()) _restoreStartPositionsButton.AddToClassList(ussClass);
            resetBodiesButton.parent.Insert(resetBodiesButton.parent.IndexOf(resetBodiesButton) + 1, _restoreStartPositionsButton);
            UpdateRestoreButtonVisibility();

            fixedButton = physicsFoldout.Q<Button>("align-with-scene-view-fixed-impulse");
            fixedButton.RegisterFocusEvents_PB();

            maxButton = physicsFoldout.Q<Button>("align-with-scene-view-max-impulse");
            maxButton.RegisterFocusEvents_PB();

            minButton = physicsFoldout.Q<Button>("align-with-scene-view-min-impulse");
            minButton.RegisterFocusEvents_PB();

            //Impulse
            _impulseSection = physicsFoldout.Q<VisualElement>("add-force");
            _impulseToggle = physicsFoldout.Find<Toggle>("custom-props-impulse-toggle", PrefabBrushTemplate.UseImpulse);
            _impulseToggle.RegisterValueChangedCallback(OnImpulseToggle);

            impulseFieldVec3 = new Vector3ModeElement(root, "custom-props-impulse-type", "custom-props-impulse-fixed", "custom-props-impulse-max", "custom-props-impulse-min", null, false, PrefabBrushTemplate.ImpulseMode, PrefabBrushTemplate.ImpulseFixed, PrefabBrushTemplate.ImpulseMax, PrefabBrushTemplate.ImpulseMin, null, null, null);
            impulseFieldVec3.useToggle.RegisterValueChangedCallback(OnImpulseChanged);
            impulseFieldVec3.RegisterFocusEvents();
            impulseFieldVec3.SetButtons(fixedButton, maxButton, minButton);

            impulseForceSlider = physicsFoldout.Find<Slider>("impulse-force-slider", PrefabBrushTemplate.PhysicsImpulseForce);
            impulseForceSlider.SetActive(_impulseToggle.value);
            PB_EditorInputSliderMinMax.LoadSliderMinMaxValues(impulseForceSlider, "pb-impulse-force");
            impulseForceSlider.AddManipulator(new ContextualMenuManipulator(evt => { evt.menu.AppendAction("Set Range Values", _ => PB_EditorInputSliderMinMax.Show("Update Slider Range", impulseForceSlider, "pb-impulse-force"), DropdownMenuAction.AlwaysEnabled); }));

            fixedButton.RegisterCallback<ClickEvent>(_ => OnAlignWithImpulse(impulseFieldVec3.fixedField));
            maxButton.RegisterCallback<ClickEvent>(_ => OnAlignWithImpulse(impulseFieldVec3.maxField));
            minButton.RegisterCallback<ClickEvent>(_ => OnAlignWithImpulse(impulseFieldVec3.minField));

            //step (click = one step, hold = continuous stepping)
            Button stepButton = physicsFoldout.Q<Button>("step-physics-button");
            stepButton.tooltip = "Simulates one physics step.\n\nHold the button to step continuously.";

            //Lock the button width so the 'Running...' text swap doesn't resize it
            stepButton.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                float w = evt.newRect.width;
                if (w <= 0) return;
                if (stepButton.resolvedStyle.minWidth.value >= w) return;
                stepButton.style.minWidth = w;
            });
            string stepButtonOriginalText = stepButton.text;

            void StopStepRepeater()
            {
                _stepRepeater?.Pause();
                stepButton.text = stepButtonOriginalText;
            }

            stepButton.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0) return;

                if (!PrefabBrushTool.isUsingTool)
                {
                    PrefabBrush.DisplayError("Physics stepping can only be used while the Prefab Brush tool is active.\n\nClick 'Start Brush' first.");
                    return;
                }

                StepPhysics();
                _stepRepeater?.Pause();

                //Undo is registered once when the hold begins - not on single clicks or repeats
                bool undoRegistered = false;
                _stepRepeater = stepButton.schedule.Execute(() =>
                {
                    if (!undoRegistered)
                    {
                        undoRegistered = true;
                        stepButton.text = "Running...";
                        PB_UndoManager.RegisterUndoTransforms(GetAllBodies(), "Before Step Physics Simulation");
                    }

                    StepPhysics();
                }).Every(100).StartingIn(350);
            }, TrickleDown.TrickleDown);
            stepButton.RegisterCallback<PointerUpEvent>(_ => StopStepRepeater(), TrickleDown.TrickleDown);
            stepButton.RegisterCallback<PointerLeaveEvent>(_ => StopStepRepeater());

            //Physics settings
            physicsFoldout.Q<Button>("btn-physics-settings").RegisterCallback<ClickEvent>(_ => SettingsService.OpenProjectSettings("Project/Physics"));

            //Info
            simulationModeEnum = physicsFoldout.Q<EnumField>("physics-simulation-mode");
            simulationModeEnum.Init(SimulationMode.Auto);
            simulationModeEnum.BindProperty(PrefabBrush.instance._serializedObject.FindProperty(PrefabBrushTemplate.PhysicsSimulationMode));
            simulationModeEnum.RegisterValueChangedCallback(OnSimulationModeChanged);

            _noRigidbodyLabel = physicsFoldout.Q<Label>("no-rigidbody-selected");
            _noRigidbodyLabel.SetActive(false); //replaced by the NoPhysicsCompatiblePrefab warning

            affectObjectsEnum = physicsFoldout.Q<EnumField>("physics-affect-objects");
            affectObjectsEnum.Init(AffectMode.All);
            affectObjectsEnum.BindProperty(PrefabBrush.instance._serializedObject.FindProperty(PrefabBrushTemplate.PhysicsAffectMode));
            affectObjectsEnum.RegisterValueChangedCallback(evt => OnAffectsObjectsChanged(evt, true));
            OnAffectsObjectsChanged(null, false);

            physicsStepSlider = physicsFoldout.Find<Slider>("physics-step-slider", PrefabBrushTemplate.PhysicsStepValue);

            //Wrap all physics settings so they can be hidden together when the tool isn't running
            _physicsContentWrapper = new VisualElement();
            List<VisualElement> foldoutChildren = physicsFoldout.contentContainer.Children().ToList();
            foreach (VisualElement child in foldoutChildren) _physicsContentWrapper.Add(child);
            physicsFoldout.Add(_physicsContentWrapper);

            _physicsToolOffLabel = new Label("⚠ Physics can only be enabled once the tool is running.")
            {
                pickingMode = PickingMode.Ignore,
                style =
                {
                    unityFontStyleAndWeight = new StyleEnum<FontStyle>(FontStyle.Italic),
                    whiteSpace = new StyleEnum<WhiteSpace>(WhiteSpace.Normal),
                    backgroundColor = new Color(1f, 0.925f, 0f, 0.11f),
                    paddingTop = 5,
                    paddingBottom = 5,
                    paddingLeft = 5,
                    paddingRight = 5,
                    marginTop = 2,
                    marginBottom = 5,
                    borderTopLeftRadius = 5,
                    borderTopRightRadius = 5,
                    borderBottomLeftRadius = 5,
                    borderBottomRightRadius = 5
                }
            };
            physicsFoldout.contentContainer.Add(_physicsToolOffLabel);
        }

        private static void OnCustomLayerChanged(ChangeEvent<int> evt)
        {
            int value = customLayerField.value;
            string collideWith = "Collide With Layers: ";
            bool allLayers = true;
            bool none = true;

            for (int i = 0; i < 32; i++)
            {
                string layerName = LayerMask.LayerToName(i);
                if (string.IsNullOrEmpty(layerName)) continue;

                bool col = !Physics.GetIgnoreLayerCollision(value, i);
                if (!col)
                {
                    allLayers = false;
                    continue;
                }

                none = false;
                collideWith += layerName + ", ";
            }

            collideWith = collideWith.Remove(collideWith.Length - 2);
            collideWith = allLayers ? "Collide With All Layers" : collideWith;
            collideWith = none ? "Collide With None" : collideWith;

            _collideWithLabel.text = collideWith;
            _collideWithLabel.tooltip = collideWith;
        }

        private static void OnStopPhysicsButton(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbPhysicsSimulator)}] OnStopPhysicsButton");
#endif
            Dispose();
            _simulatePhysicsToggle.value = false;
        }

        private static void OnImpulseToggle(ChangeEvent<bool> evt)
        {
            UpdateUIPhysics();
        }

        private static void OnUseCustomLayerToggle(ChangeEvent<bool> evt)
        {
            customLayerField.SetActive(evt.newValue);
            _collideWithLabel.SetActive(evt.newValue);
            if (evt.newValue) OnCustomLayerChanged(null);
        }

        /// <summary>
        ///     Checks if the prefab has a non trigger collider
        /// </summary>
        public static bool HasPhysicalCollider(GameObject o)
        {
            if (o == null) return false;

            foreach (Collider collider in o.GetComponentsInChildren<Collider>())
            {
                if (!collider.enabled) continue;
                if (collider.isTrigger) continue;
                return true;
            }

            return false;
        }

        /// <summary>
        ///     Check If the Object has a non Kinematic rigidbody
        /// </summary>
        public static bool HasValidRigidbody(GameObject o)
        {
            if (o == null) return false;

            //Copy this method to prefabBrushObject
            foreach (Rigidbody rigidbody in o.GetComponentsInChildren<Rigidbody>())
                if (!rigidbody.isKinematic)
                    return true;

            return false;
        }

        private static void StepPhysics()
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] StepPhysics");
#endif
            if (GetSimulationMode() != SimulationMode.Step) return;
            if (!PrefabBrushTool.isUsingTool) return; //physics only runs while the tool is running

            ChangePhysicsMode(true);

            //If the Simulate Physics toggle is on, make sure every scene body is cached so
            //AffectMode is respected (existing bodies become kinematic in OnlyNewSpawned mode)
            if (IsUsingPhysics()) EnsureAllBodiesCached();

            RecordStartTransforms(GetAllBodies());
            Physics.Simulate(physicsStepSlider.value);
            _shouldSimulate = false;
        }

        /// <summary>
        ///     Wraps any untracked scene rigidbody so the current AffectMode applies, without re-caching tracked ones.
        /// </summary>
        private static void EnsureAllBodiesCached()
        {
            int desiredLayer = useCustomLayerToggle.value ? customLayerField.value : -1;
            AffectMode affectMode = GetAffectMode();

            foreach (Rigidbody rb in GetAllBodies())
            {
                if (RigidbodyData.IsTracked(rb)) continue;
                RigidbodyData.AddRigidbodyToList(rb.gameObject, rb, desiredLayer, false, affectMode);
            }
        }

        private static void RecordStartTransforms(IEnumerable<Rigidbody> bodies)
        {
            foreach (Rigidbody rb in bodies)
            {
                if (rb == null) continue;
                Transform tr = rb.transform;
                if (StartTransforms.ContainsKey(tr)) continue;
                StartTransforms[tr] = (tr.position, tr.rotation);
            }

            UpdateRestoreButtonVisibility();
        }

        private static void UpdateRestoreButtonVisibility()
        {
            _restoreStartPositionsButton?.SetActive(StartTransforms.Count > 0);
        }

        private static void OnRestoreStartPositions()
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbPhysicsSimulator)}] OnRestoreStartPositions - {StartTransforms.Count} recorded");
#endif
            if (StartTransforms.Count == 0)
            {
                PrefabBrush.DisplayError("No start positions recorded yet.\n\nStart a physics simulation first.");
                return;
            }

            //Register undo so the restore itself can be reverted
            List<Rigidbody> bodies = new();
            foreach (Transform tr in StartTransforms.Keys)
            {
                if (tr == null) continue;
                if (tr.TryGetComponent(out Rigidbody rb)) bodies.Add(rb);
            }

            PB_UndoManager.RegisterUndoTransforms(bodies, "Restore Physics Start Positions");

            foreach (KeyValuePair<Transform, (Vector3 pos, Quaternion rot)> kvp in StartTransforms)
            {
                Transform tr = kvp.Key;
                if (tr == null) continue;

                if (tr.TryGetComponent(out Rigidbody rb) && !rb.isKinematic)
                {
                    rb.angularVelocity = Vector3.zero;
#if UNITY_6000_0_OR_NEWER
                    rb.linearVelocity = Vector3.zero;
#else
                    rb.velocity = Vector3.zero;
#endif
                }

                tr.SetPositionAndRotation(kvp.Value.pos, kvp.Value.rot);
                EditorUtility.SetDirty(tr);
            }
        }

        private static void OnImpulseChanged(ChangeEvent<bool> evt)
        {
            // if (evt.newValue == false) return;
            // if (PrefabBrush.instance.currentPrefabs.Count == 0) return;
            // if (PrefabBrush.instance.currentPrefabs.Any(e => PB_PhysicsSimulator.HasValidRigidbody(e.prefabToPaint))) return;
            // PrefabBrush.DisplayError("None of the selected prefabs have a Rigidbody component. You will not be able to use the impulse feature.");
        }

        private static void OnAlignWithImpulse(Vector3Field field)
        {
            Camera cam = PrefabBrush.instance.sceneCamera;

            if (cam == null)
            {
                PrefabBrush.DisplayError("No scene view found, please add a scene view to your layout.");
                PrefabBrush.instance._warningManager.ShowWarning(PbWarnings.WarningType.NoSceneView, null);
                return;
            }

            //round to 3 decimals
            const float round = 1000f;
            Vector3 forward = cam.transform.forward;
            forward.x = Mathf.Round(forward.x * round) / round;
            forward.y = Mathf.Round(forward.y * round) / round;
            forward.z = Mathf.Round(forward.z * round) / round;

            field.SetValueWithoutNotify(forward);
        }

        private static void OnAffectsObjectsChanged(ChangeEvent<Enum> evt, bool canShowWarning)
        {
            AffectMode mode = evt == null ? AffectMode.OnlyNewSpawnedObjects : (AffectMode)evt.newValue;

            if (canShowWarning && evt != null && mode == AffectMode.All)
            {
                const string dialogTitle = "Warning: Affect All Objects";
                const string dialogMessage = "This option will turn on all the physical bodies in your scene. If used incorrectly, it can destroy it.\n\nAre you sure you want to proceed?";
                const string okOption = "OK";
                const string okDontShowAgainOption = "OK and Don't Show Again";
                const string cancelOption = "Cancel";

                string prefsKey = "PB-AffectModeAllDontShowAgain";
                if (!EditorPrefs.GetBool(prefsKey, false))
                {
                    int result = EditorUtility.DisplayDialogComplex(dialogTitle, dialogMessage, okOption, cancelOption, okDontShowAgainOption);

                    switch (result)
                    {
                        case 0: // OK
                            break;

                        case 1: // Cancel
                            (evt.target as EnumField).SetValueWithoutNotify(AffectMode.OnlyNewSpawnedObjects); // Replace with the previous value
                            return;

                        case 2: // OK and Don't Show Again
                            EditorPrefs.SetBool(prefsKey, true);
                            break;
                    }
                }
            }

            CacheRigidbodyData();
            UpdateUIPhysics();
        }

        public static void CacheRigidbodyData()
        {
            RigidbodyData.Dispose();

            if (!IsUsingPhysics()) return;

            //all rb in scene
            int desiredLayer = useCustomLayerToggle.value ? customLayerField.value : -1;
            AffectMode affectMode = GetAffectMode();
            //Cache
            IEnumerable<Rigidbody> all = GetAllBodies();
            RecordStartTransforms(all);
            foreach (Rigidbody rigidbody in all) RigidbodyData.AddRigidbodyToList(rigidbody.gameObject, rigidbody, desiredLayer, false, affectMode);

            //Undo
            PB_UndoManager.RegisterUndoTransforms(all, "Before Physics Simulation");

            //UI
            UpdateUIPhysics();
        }

        private static IEnumerable<Rigidbody> GetAllBodies()
        {
#if UNITY_2022_2_OR_NEWER
            IEnumerable<Rigidbody> allRBs = Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#else
            IEnumerable<Rigidbody> allRBs = Object.FindObjectsOfType<Rigidbody>();
#endif
            return allRBs;
        }

        private static void OnResetBodiesClick(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log("OnResetBodiesClick");
#endif

#if UNITY_2022_2_OR_NEWER
            Rigidbody[] list = Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
            Rigidbody[] list = Object.FindObjectsOfType<Rigidbody>();
#endif

            foreach (Rigidbody rb in list)
            {
                if (rb.isKinematic) continue;

                //If any compilation error occurs, try changing velocity to linearVelocity or vice versa
#if !UNITY_6000_0_OR_NEWER
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
#else
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
#endif
            }
        }

        private static void OnSimulateToggle(ChangeEvent<bool> changeEvent)
        {
            _shouldSimulate = changeEvent == null ? true : changeEvent.newValue;
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbPhysicsSimulator)}] On simulate toggle {_shouldSimulate}");
#endif

            if (Application.isPlaying)
            {
                PrefabBrush.DisplayError("Can't simulate physics while in play mode");
                //Don't leave the toggle and the internal flag in a stale 'on' state
                _shouldSimulate = false;
                _simulatePhysicsToggle.SetValueWithoutNotify(false);
                return;
            }

            //Physics can only run while the tool itself is running
            if (_shouldSimulate && !PrefabBrushTool.isUsingTool)
            {
                PrefabBrush.DisplayError("Physics simulation can only run while the Prefab Brush tool is active.\n\nClick 'Start Brush' first.");
                _shouldSimulate = false;
                _simulatePhysicsToggle.SetValueWithoutNotify(false);
                return;
            }

            if (_shouldSimulate)
            {
                StartTransforms.Clear();
                ChangePhysicsMode(true);
                _lastUpdateTime = EditorApplication.timeSinceStartup;
                _deltaTimeUpdate = 0;
                CacheRigidbodyData();
            }
            else
            {
                ChangePhysicsMode(false);
                RigidbodyData.Dispose();
            }

            UpdateUIPhysics();
        }

        public static void ChangePhysicsMode(bool isScript)
        {
#if UNITY_2022_2_OR_NEWER
            Physics.simulationMode = isScript ? UnityEngine.SimulationMode.Script : _defaultPhysicsSimulationMode;
#else
            Physics.autoSimulation = isScript? true : isPhysicsActive;
#endif
        }

        public static void UpdateUIPhysics()
        {
            if (_noRigidbodyLabel == null) return;

            bool toolRunning = PrefabBrushTool.isUsingTool;
            _physicsContentWrapper?.SetActive(toolRunning);
            _physicsToolOffLabel?.SetActive(!toolRunning);

            if (!toolRunning)
            {
                _physicsStatus?.SetActive(false);
                PrefabBrush.instance._warningManager?.RemoveWarning(PbWarnings.WarningType.NoPhysicsCompatiblePrefab);
                PrefabBrush.instance.UpdateScrollMarginTop();
                return;
            }

            SimulationMode simulationMode = GetSimulationMode();

            bool isOnEraseMode = PrefabBrush.instance.GetPaintMode() == PrefabBrush.PaintMode.Eraser;

            //Top
            bool statusVisible = _shouldSimulate || (simulationMode == SimulationMode.Step && IsUsingPhysics());
            _physicsStatus?.SetActive(statusVisible);
            if (statusVisible) UpdateStatusBar();

            _simulatePhysicsToggle.SetValueWithoutNotify(IsUsingPhysics());

            //Main
            physicsStepSlider?.parent.SetActive(simulationMode == SimulationMode.Step);
            _simulatePhysicsToggle.SetActive(true); //visible in both Auto and Step modes

            bool showNoPhysicsWarning = ShouldShowNoPhysicsWarning();
            if (showNoPhysicsWarning) PrefabBrush.instance._warningManager?.ShowWarning(PbWarnings.WarningType.NoPhysicsCompatiblePrefab, null);
            else PrefabBrush.instance._warningManager?.RemoveWarning(PbWarnings.WarningType.NoPhysicsCompatiblePrefab);

            //Impulse
            bool allowImpulse = simulationMode == SimulationMode.Auto;
            _impulseSection.SetActive(allowImpulse);
            _impulseToggle.SetActive(allowImpulse);
            impulseFieldVec3.SetActive(_impulseToggle.value);
            impulseForceSlider.SetActive(_impulseToggle.value);

            useCustomLayerToggle.SetActive(!isOnEraseMode);
            customLayerField.SetActive(useCustomLayerToggle.value && useCustomLayerToggle.IsActive());

            UpdateRestoreButtonVisibility();

            //Margin top
            PrefabBrush.instance.UpdateScrollMarginTop();
        }

        /// <summary>Returns whether the active physics settings need a compatibility warning.</summary>
        internal static bool ShouldShowNoPhysicsWarning()
        {
            PrefabBrush brush = PrefabBrush.instance;
            return _simulatePhysicsToggle != null && brush != null && _simulatePhysicsToggle.value &&
                   !brush.HasAnyPrefabsWithPhysics() && brush.GetPaintMode() != PrefabBrush.PaintMode.Eraser;
        }

        /// <summary>
        ///     Drops stale Transform references on play mode transitions; kept out of Dispose() so Restore works.
        /// </summary>
        public static void ClearStartTransforms()
        {
            StartTransforms.Clear();
            UpdateRestoreButtonVisibility();
        }

        public static void Dispose(bool stopSimulation = true)
        {
            if (Application.isPlaying) return;
            RigidbodyData.Dispose();

            if (stopSimulation) _shouldSimulate = false;

#if UNITY_2022_2_OR_NEWER
            Physics.simulationMode = _defaultPhysicsSimulationMode;
#else
            Physics.autoSimulation = isPhysicsActive;
#endif
            if (Selection.transforms.Length > 0) CacheRigidbodyData();

            //Update UI
            UpdateUIPhysics();
        }

        public static void Update(double deltaTime)
        {
            if (!_shouldSimulate) return;

            //Safety net: if the tool stopped through any path that didn't dispose, stop simulating
            if (!PrefabBrushTool.isUsingTool)
            {
                Dispose();
                return;
            }

            if (GetSimulationMode() != SimulationMode.Auto)
                //Only unity 6
                //Physics.Simulate((float)deltaTime);
                return;

            _deltaTimeUpdate = (float)(EditorApplication.timeSinceStartup - _lastUpdateTime);
            _lastUpdateTime = EditorApplication.timeSinceStartup;
            if (_deltaTimeUpdate > .5f) return;

            ChangePhysicsMode(true);
            Physics.Simulate(_deltaTimeUpdate);

            if (EditorApplication.timeSinceStartup > _nextStatusUpdateTime)
            {
                _nextStatusUpdateTime = EditorApplication.timeSinceStartup + 0.25;
                UpdateStatusBar();
            }
        }

        private static void UpdateStatusBar()
        {
            if (_physicsStatusLabel == null) return;

            bool affectAll = GetAffectMode() == AffectMode.All;
            bool isStepMode = GetSimulationMode() == SimulationMode.Step;
            RigidbodyData.GetSleepCounts(out int total, out int asleep);

            string prefix = isStepMode
                ? affectAll ? "Step Mode (ALL Scene Bodies)" : "Step Mode Ready"
                : affectAll
                    ? "Simulating ALL Scene Bodies"
                    : "Physics Is Running";
            _physicsStatusLabel.text = total > 0 ? $"{prefix} - {total} {(total == 1 ? "body" : "bodies")} ({asleep} asleep)" : prefix;

            //Risky 'All' mode gets a warning color instead of the safe green
            _physicsStatus.SetBackgroundColor(affectAll ? StatusOrangeColor : PrefabBrush._styleBackgroundColorGreen);
        }

        public static SimulationMode GetSimulationMode()
        {
            return simulationModeEnum.value as SimulationMode? ?? SimulationMode.Auto;
        }

        public static void ApplyImpulse(GameObject go)
        {
            //Get all body in children
            Rigidbody[] rbs = go.GetComponentsInChildren<Rigidbody>();
            if (rbs.Length == 0) return;

            //Cache variables
            bool addImpulse = _impulseToggle.value && _simulatePhysicsToggle.value;
            float force = impulseForceSlider.value;

            //Impulse checks
            if (addImpulse)
            {
                if (force == 0)
                    PbHandlesExtension.WriteTextErrorTemp("Impulse force is 0", PrefabBrush.instance.lastHitInfo, .8f);

                else if (impulseFieldVec3.GetValue(true, PrefabBrush.instance.lastHitInfo) == Vector3.zero)
                    PbHandlesExtension.WriteTextErrorTemp("Impulse direction is (0,0,0)", PrefabBrush.instance.lastHitInfo, .8f);
            }

            //Apply to all rigidbodies
            foreach (Rigidbody rb in rbs)
                if (addImpulse)
                    rb.AddForce(impulseFieldVec3.GetValue(true, PrefabBrush.instance.lastHitInfo).normalized * force, ForceMode.Impulse);
        }

        public static void DrawArrowHandles()
        {
            if (!_simulatePhysicsToggle.value) return;
            if (!_impulseToggle.value) return;
            if (!PrefabBrush.instance.isRaycastHit) return;
            if (GetSimulationMode() == SimulationMode.Step) return;

            Vector3 hit = PrefabBrush.instance.lastHitInfo.point + Vector3.up;

            Handles.color = Color.cyan;
            if (impulseFieldVec3.GetMode() == PrefabBrush.Vector3Mode.Fixed)
            {
                Vector3 fixedDir = impulseFieldVec3.fixedField.value;
                if (fixedDir.sqrMagnitude < 0.0001f) return; //LookRotation logs warnings on zero vectors
                Handles.ArrowHandleCap(-1, hit, Quaternion.LookRotation(fixedDir), 1, EventType.Repaint);
                return;
            }

            Vector3 minDir = impulseFieldVec3.minField.value;
            if (minDir.sqrMagnitude < 0.0001f) return;
            Handles.color = Color.cyan;
            Handles.ArrowHandleCap(-1, hit, Quaternion.LookRotation(minDir), 1, EventType.Repaint);
        }

        public static void DrawArrowHandles(Vector3 val, Vector3 hitInfoPoint)
        {
            if (val.sqrMagnitude < 0.0001f) return; //LookRotation logs warnings on zero vectors
            Handles.color = Color.cyan;
            Vector3 hit = hitInfoPoint + Vector3.up;
            Handles.ArrowHandleCap(-1, hit, Quaternion.LookRotation(val), 1, EventType.Repaint);
        }

        public static bool IsUsingPhysics()
        {
            if (_simulatePhysicsToggle == null) return false;
#if HARPIA_DEBUG
//f            Debug.Log($"[Prefab Brush] IsUsingPhysics {simulatePhysicsToggle.value}");
#endif
            //In Step mode, simulation is Script only while stepping, so the toggle value alone decides
            if (GetSimulationMode() == SimulationMode.Step) return _simulatePhysicsToggle.value;

            if (Physics.simulationMode != UnityEngine.SimulationMode.Script) return false;
            return _simulatePhysicsToggle.value;
        }

        public static void ShowDebugWindow()
        {
            EditorApplication.ExecuteMenuItem("Window/Analysis/Physics Debugger");
        }

        public static int GetPhysicalLayer(GameObject refGo)
        {
            if (useCustomLayerToggle == null) return -1;

            //If the prefab lacks a custom layer, use the physics simulator's custom layer
            return useCustomLayerToggle.value ? customLayerField.value : -1;
        }

        public static void DrawSphereHandles(float value, Vector3 hitInfoPoint)
        {
            //draw a sphere
            Handles.color = Color.cyan;
            Handles.SphereHandleCap(-1, hitInfoPoint, Quaternion.identity, value, EventType.Repaint);
        }

        public static void TryToStartPhysics()
        {
            if (!PrefabBrushTool.isUsingTool) return; //physics only runs while the tool is running
            if (!_simulatePhysicsToggle.value) return;
            OnSimulateToggle(null);
        }

        public static void CacheRigidbodyData(GameObject go, bool isNewSpawed)
        {
            if (go != null && !StartTransforms.ContainsKey(go.transform))
            {
                StartTransforms[go.transform] = (go.transform.position, go.transform.rotation);
                UpdateRestoreButtonVisibility();
            }

            int desiredLayer = useCustomLayerToggle.value ? customLayerField.value : -1;
            AffectMode affectMode = GetAffectMode();
            RigidbodyData.AddRigidbodyToList(go, null, desiredLayer, true, affectMode);
        }
    }
}