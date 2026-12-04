//Available on the asset store at
//https://assetstore.unity.com/packages/tools/utilities/prefab-brush-easy-object-placement-tool-260560?aid=1100lACye&utm_campaign=unity_affiliate&utm_medium=affiliate&utm_source=partnerize-linkmaker
//Harpia Games Studio - 2026
// Copyright (c) Harpia Games. All rights reserved.

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;
using Toggle = UnityEngine.UIElements.Toggle;
using VisualElement = UnityEngine.UIElements.VisualElement;
using LayerMaskField = UnityEditor.UIElements.LayerMaskField;
#if UNITY_6000_5_OR_NEWER
using MaskField = UnityEngine.UIElements.MaskField;

#else
using MaskField = UnityEditor.UIElements.MaskField;
#endif

namespace Harpia.PrefabBrush
{
    /// <summary>
    ///     Manual physics control for erase mode.
    /// </summary>
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PbEraseWithPhysics
    {
        public static Toggle eraseWithPhysicsToggle;
        public static LayerMaskField physicsLayerMask;
        public static MaskField physicsTagMask;
        public static Toggle addPhysicsComponentsToggle;

        private static Button _startStopButton;
        private static Button _resetTransformButton;
        private static VisualElement _fieldsContainer;
        private static Label _toolOffHint;

        /// <summary>
        ///     True when simulation added physics components.
        /// </summary>
        private static bool _addedComponents;

        private static double _lastUpdateTime;

        private static readonly List<SimBody> Bodies = new();

        /// <summary>
        ///     Saved start poses for reset.
        /// </summary>
        private static readonly Dictionary<Transform, (Vector3 pos, Quaternion rot)> StartTransforms = new();

        public static bool IsSimulating { get; private set; }

        public static void Init(VisualElement root)
        {
            VisualElement erasePanel = root.Q<VisualElement>("erase-mode");
            if (erasePanel == null) return;

            eraseWithPhysicsToggle = erasePanel.Find<Toggle>("erase-with-physics-toggle", PrefabBrushTemplate.EraseWithPhysics);
            eraseWithPhysicsToggle.RegisterValueChangedCallback(OnToggle);

            _fieldsContainer = erasePanel.Q<VisualElement>("erase-with-physics-fields");

            physicsLayerMask = erasePanel.Find<LayerMaskField>("erase-physics-layer-mask", PrefabBrushTemplate.ErasePhysicsLayerMask);

            physicsTagMask = erasePanel.Find<MaskField>("erase-physics-tag-mask", PrefabBrushTemplate.ErasePhysicsTagMask);
            physicsTagMask.choices = PrefabBrushTool.GetTagsChoices();

            addPhysicsComponentsToggle = erasePanel.Find<Toggle>("erase-physics-add-components-toggle", PrefabBrushTemplate.EraseAddPhysicsComponents);

            _startStopButton = erasePanel.Q<Button>("erase-physics-start-button");
            _startStopButton.RegisterCallback<ClickEvent>(OnStartStopButton);

            _resetTransformButton = erasePanel.Q<Button>("erase-physics-reset-button");
            _resetTransformButton?.RegisterCallback<ClickEvent>(OnResetTransformButton);

            //Hint shown when brush is off
            _toolOffHint = new Label("Start the brush to run physics.")
            {
                pickingMode = PickingMode.Ignore,
                style =
                {
                    unityFontStyleAndWeight = new StyleEnum<FontStyle>(FontStyle.Italic),
                    whiteSpace = new StyleEnum<WhiteSpace>(WhiteSpace.Normal),
                    fontSize = 10,
                    paddingLeft = 3,
                    marginTop = 2
                }
            };
            _startStopButton.parent.Add(_toolOffHint);

            UpdateUI();
        }

        private static void OnToggle(ChangeEvent<bool> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbEraseWithPhysics)}] Erase With Physics toggle {evt.newValue}");
#endif
            //Turning off must stop simulation
            if (!evt.newValue && IsSimulating) StopSimulation();
            UpdateUI();
        }

        private static void OnStartStopButton(ClickEvent evt)
        {
            if (IsSimulating) StopSimulation();
            else StartSimulation();
        }

        public static void StartSimulation()
        {
            if (Application.isPlaying)
            {
                PrefabBrush.DisplayError("Can't simulate physics while in play mode.");
                return;
            }

            if (!PrefabBrushTool.isUsingTool)
            {
                PrefabBrush.DisplayError("Physics can only run while the Prefab Brush tool is active.\n\nClick 'Start Brush' first.");
                return;
            }

            bool addComponents = addPhysicsComponentsToggle != null && addPhysicsComponentsToggle.value;

            List<GameObject> targets = GetTargets(addComponents);
            if (targets.Count == 0)
            {
                if (addComponents)
                    PrefabBrush.DisplayError("No Prefab Brush objects match the current Physics Layer Mask and Physics Tag Mask.\n\nSelect the objects you want to simulate (or clear the selection to use every painted object).");
                else
                    PrefabBrush.DisplayError("No Prefab Brush objects with a non-kinematic Rigidbody and a physical Collider match the current Physics Layer Mask and Physics Tag Mask.\n\nSelect the objects you want to simulate (or clear the selection to use every painted object) and make sure they already have a Rigidbody and a Collider.\n\nTip: enable 'Add Rigidbody And Collider To Existing Objects' to simulate objects that don't have them yet.");
                return;
            }

            Bodies.Clear();
            StartTransforms.Clear();
            _addedComponents = false;

            //Register undo for moved transforms
            List<Rigidbody> undoBodies = new();

            foreach (GameObject go in targets)
            {
                //Optionally add missing physics components
                if (addComponents && !PbPhysicsSimulator.HasValidRigidbody(go))
                {
                    int desiredLayer = PbPhysicsSimulator.GetPhysicalLayer(go);
                    RigidbodyData.AddRigidbodyToList(go, null, desiredLayer, true, PbPhysicsSimulator.AffectMode.All);
                    _addedComponents = true;

                    //Register undo for added bodies
                    foreach (Rigidbody addedRb in go.GetComponentsInChildren<Rigidbody>())
                    {
                        if (addedRb == null || addedRb.isKinematic) continue;
                        undoBodies.Add(addedRb);
                        RecordStartTransform(addedRb.transform);
                    }

                    continue;
                }

                //Handle multiple child rigidbodies
                foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>())
                {
                    if (rb == null || rb.isKinematic) continue;
                    Bodies.Add(PrepareBody(rb));
                    undoBodies.Add(rb);
                    RecordStartTransform(rb.transform);
                }
            }

            PB_UndoManager.RegisterUndoTransforms(undoBodies, "Erase With Physics Simulation");

            PbPhysicsSimulator.ChangePhysicsMode(true);
            _lastUpdateTime = EditorApplication.timeSinceStartup;
            IsSimulating = true;

            UpdateUI();
        }

        public static void StopSimulation()
        {
            if (!IsSimulating && Bodies.Count == 0 && !_addedComponents) return;

            for (int i = Bodies.Count - 1; i >= 0; i--) RestoreBody(Bodies[i]);
            Bodies.Clear();

            //Remove added components, restore objects
            if (_addedComponents)
            {
                RigidbodyData.Dispose();
                _addedComponents = false;
            }

            PbPhysicsSimulator.ChangePhysicsMode(false);
            IsSimulating = false;

            UpdateUI();
        }

        private static void RecordStartTransform(Transform transform)
        {
            if (transform == null) return;

            //Record each transform only once
            if (StartTransforms.ContainsKey(transform)) return;

            StartTransforms[transform] = (transform.position, transform.rotation);
        }

        private static void OnResetTransformButton(ClickEvent evt)
        {
            ResetTransform();
        }

        /// <summary>
        ///     Stops simulation and restores start poses.
        /// </summary>
        public static void ResetTransform()
        {
            if (StartTransforms.Count == 0)
            {
                PrefabBrush.DisplayError("No start transforms recorded yet.\n\nPress 'Start Physics' first.");
                return;
            }

            //Stop simulation before moving objects
            if (IsSimulating || _addedComponents) StopSimulation();

            //Register undo for the reset
            List<Transform> transforms = new(StartTransforms.Count);
            foreach (Transform tr in StartTransforms.Keys)
                if (tr != null)
                    transforms.Add(tr);

            if (transforms.Count > 0) Undo.RecordObjects(transforms.ToArray(), "Prefab Brush Reset Erase With Physics Transforms");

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

            StartTransforms.Clear();
            UpdateUI();
        }

        /// <summary>
        ///     Advances the simulation each editor frame.
        /// </summary>
        public static void Update(double deltaTime)
        {
            if (!IsSimulating) return;
            if (Application.isPlaying)
            {
                StopSimulation();
                return;
            }

            //Only run in erase mode
            if (PrefabBrush.instance == null || PrefabBrush.instance.GetPaintMode() != PrefabBrush.PaintMode.Eraser || !PrefabBrushTool.isUsingTool)
            {
                StopSimulation();
                return;
            }

            float dt = (float)(EditorApplication.timeSinceStartup - _lastUpdateTime);
            _lastUpdateTime = EditorApplication.timeSinceStartup;

            //Skip huge frames
            if (dt <= 0f || dt > 0.5f) return;

            PbPhysicsSimulator.ChangePhysicsMode(true);
            Physics.Simulate(dt);
        }

        public static void UpdateUI()
        {
            if (eraseWithPhysicsToggle == null) return;

            bool on = eraseWithPhysicsToggle.value;
            bool toolRunning = PrefabBrushTool.isUsingTool;

            _fieldsContainer?.SetActive(on);

            //Start/Stop only shown when brush runs
            _startStopButton?.SetActive(toolRunning);
            _toolOffHint?.SetActive(!toolRunning);

            if (_startStopButton != null)
            {
                _startStopButton.text = IsSimulating ? "Stop Physics" : "Start Physics";
                _startStopButton.SetBackgroundColor(IsSimulating ? PrefabBrush._styleBackgroundColorGreen : Color.clear);
            }

            //Reset needs a recorded start state
            _resetTransformButton?.SetActive(toolRunning && StartTransforms.Count > 0);
        }

        private static List<GameObject> GetTargets(bool addComponents)
        {
            HashSet<PrefabBrushObject> set = new();

            GameObject[] selected = Selection.gameObjects;
            if (selected != null && selected.Length > 0)
            {
                foreach (GameObject go in selected)
                {
                    if (go == null) continue;
                    //Accept selected object or parent
                    PrefabBrushObject pbo = go.GetComponentInParent<PrefabBrushObject>();
                    if (pbo != null) set.Add(pbo);
                }
            }
            else
            {
                //Nothing selected: use all brush objects
                PrefabBrushObject[] all = PrefabBrushObject.GetBrushObjects();
                if (all != null)
                    foreach (PrefabBrushObject pbo in all)
                        if (pbo != null)
                            set.Add(pbo);
            }

            //Resolve tag filter once (null = all)
            HashSet<string> allowedTags = GetAllowedTags();

            List<GameObject> result = new();
            foreach (PrefabBrushObject pbo in set)
            {
                GameObject go = pbo.gameObject;
                if (!IsLayerAllowed(go.layer)) continue;
                if (allowedTags != null && !allowedTags.Contains(go.tag)) continue;

                //Require existing rigidbody and collider
                if (!addComponents)
                {
                    if (!PbPhysicsSimulator.HasValidRigidbody(go)) continue;
                    if (!PbPhysicsSimulator.HasPhysicalCollider(go)) continue;
                }

                result.Add(go);
            }

            return result;
        }

        private static bool IsLayerAllowed(int layer)
        {
            if (physicsLayerMask == null) return true;
            int mask = physicsLayerMask.value;
            return mask == (mask | (1 << layer));
        }

        /// <summary>
        ///     Returns allowed tags, or null for all.
        /// </summary>
        private static HashSet<string> GetAllowedTags()
        {
            if (physicsTagMask == null) return null;
            if (physicsTagMask.value == -1) return null; //Everything

            List<string> selected = physicsTagMask.GetSelectedChoices();
            return selected != null ? new HashSet<string>(selected) : new HashSet<string>();
        }

        /// <summary>
        ///     Caches body state and prepares stepping.
        /// </summary>
        private static SimBody PrepareBody(Rigidbody rb)
        {
            SimBody body = new()
            {
                go = rb.gameObject,
                rb = rb,
                originalIsKinematic = rb.isKinematic,
                originalCollisionMode = rb.collisionDetectionMode
            };

            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.angularVelocity = Vector3.zero;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.zero;
#else
            rb.velocity = Vector3.zero;
#endif

            return body;
        }

        private static void RestoreBody(SimBody body)
        {
            if (body.rb != null)
            {
                body.rb.collisionDetectionMode = body.originalCollisionMode;
                body.rb.isKinematic = body.originalIsKinematic;
            }

            if (body.go != null) EditorUtility.SetDirty(body.go);
        }

        /// <summary>
        ///     Cached original body state for restore.
        /// </summary>
        private struct SimBody
        {
            public GameObject go;
            public Rigidbody rb;
            public bool originalIsKinematic;
            public CollisionDetectionMode originalCollisionMode;
        }
    }
}