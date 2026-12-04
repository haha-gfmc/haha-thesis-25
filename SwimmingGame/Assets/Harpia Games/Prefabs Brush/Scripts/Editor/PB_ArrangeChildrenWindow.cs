//Available on the asset store at
//https://assetstore.unity.com/packages/tools/utilities/prefab-brush-easy-object-placement-tool-260560?aid=1100lACye&utm_campaign=unity_affiliate&utm_medium=affiliate&utm_source=partnerize-linkmaker
//Harpia Games Studio - 2026
// Copyright (c) Harpia Games. All rights reserved.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;

namespace Harpia.PrefabBrush
{
    /// <summary>
    /// Provides a live, undoable layout preview for the direct children of a selected hierarchy object.
    /// </summary>
    public sealed class PbArrangeChildrenWindow : EditorWindow
    {
        private const string MenuRoot = "GameObject/Prefab Brush/Arrange Children";
        private const string UndoMessage = "Prefab Brush - Arrange Children";
        private const string GroundLayerMaskPreferenceKey = "Harpia.PrefabBrush.ArrangeChildren.GroundLayerMask";
        private const float GroundRayStartHeight = 1000f;
        private const float GroundRayDistance = GroundRayStartHeight * 2f;
        private const int LayerCount = 32;
        private static readonly string[] LayoutTabs = { "Line", "Grid", "Circle", "Arc", "Scatter", "Ground", };
        private static readonly string[] XAxisRotationNormals = { "Y", "Z", };
        private static readonly string[] YAxisRotationNormals = { "X", "Z", };
        private static readonly string[] ZAxisRotationNormals = { "X", "Y", };

        private enum Layout
        {
            Line,
            Grid,
            Circle,
            Arc,
            Scatter,
            GroundAlignment,
        }

        private enum Axis
        {
            X,
            Y,
            Z,
        }

        [FormerlySerializedAs("_children")]
        [SerializeField]
        private List<Transform> children = new();

        [FormerlySerializedAs("_originalLocalPositions")]
        [SerializeField]
        private List<Vector3> originalLocalPositions = new();

        [FormerlySerializedAs("_originalLocalRotations")]
        [SerializeField]
        private List<Quaternion> originalLocalRotations = new();

        [FormerlySerializedAs("_parent")]
        [SerializeField]
        private Transform parent;

        [FormerlySerializedAs("_layout")]
        [SerializeField]
        private Layout layout = Layout.Line;

        [FormerlySerializedAs("_lineAxis")]
        [SerializeField]
        private Axis lineAxis = Axis.X;

        [FormerlySerializedAs("_lineRotationNormal")]
        [SerializeField]
        private Axis lineRotationNormal = Axis.Y;

        [FormerlySerializedAs("_lineAxisOffset")]
        [SerializeField]
        private float lineAxisOffset;

        [FormerlySerializedAs("_planeNormal")]
        [SerializeField]
        private Axis planeNormal = Axis.Y;

        [FormerlySerializedAs("_layoutRotation")]
        [SerializeField]
        private float layoutRotation;

        [FormerlySerializedAs("_spacing")]
        [SerializeField]
        private float spacing = 1f;

        [FormerlySerializedAs("_gridColumns")]
        [SerializeField]
        private int gridColumns = 4;

        [FormerlySerializedAs("_arcAngle")]
        [SerializeField]
        private float arcAngle = 180f;

        [FormerlySerializedAs("_scatterSize")]
        [SerializeField]
        private Vector2 scatterSize = new(5f, 5f);

        [FormerlySerializedAs("_scatterSeed")]
        [SerializeField]
        private int scatterSeed = 12345;

        [FormerlySerializedAs("_localOffset")]
        [SerializeField]
        private Vector3 localOffset;

        [FormerlySerializedAs("_alignToGround")]
        [SerializeField]
        private bool alignToGround;

        [FormerlySerializedAs("_groundLayerMask")]
        [SerializeField]
        private int groundLayerMask = ~0;

        [FormerlySerializedAs("_groundOffset")]
        [SerializeField]
        private Vector3 groundOffset;

        [FormerlySerializedAs("_rotateToGroundNormal")]
        [SerializeField]
        private bool rotateToGroundNormal;

        [FormerlySerializedAs("_showSceneGuides")]
        [SerializeField]
        private bool showSceneGuides = true;

        [FormerlySerializedAs("_lockSeed")]
        [SerializeField]
        private bool lockSeed;

        [FormerlySerializedAs("_hasPreview")]
        [SerializeField]
        private bool hasPreview;

        [FormerlySerializedAs("_keepPreview")]
        [SerializeField]
        private bool keepPreview;

        private static bool _isDomainReloading;
        private readonly RaycastHit[] _groundRaycastHits = new RaycastHit[32];
        private readonly List<Vector3> _calculatedLocalPositions = new();
        [NonSerialized]
        private string[] _groundLayerNames;
        private int _groundHitCount;

        [MenuItem(MenuRoot, false, 49)]
        private static void OpenFromSelection()
        {
            Open(Selection.activeTransform);
        }

        [MenuItem(MenuRoot, true)]
        private static bool ValidateOpenFromSelection()
        {
            return Selection.activeTransform != null && Selection.activeTransform.childCount > 0;
        }

        /// <summary>
        /// Opens a utility window for arranging the direct children of the supplied parent.
        /// </summary>
        public static void Open(Transform parent)
        {
            if (parent == null) return;

            PbArrangeChildrenWindow window = CreateInstance<PbArrangeChildrenWindow>();
            window.titleContent = new GUIContent("Arrange Children");
            window.minSize = new Vector2(360f, 460f);
            window.maxSize = new Vector2(560f, 720f);
            window.Initialize(parent);
            window.ApplyPreview();
            window.Show();
        }

        private void Initialize(Transform parent)
        {
            this.parent = parent;
            children.Clear();
            originalLocalPositions.Clear();
            originalLocalRotations.Clear();
            _calculatedLocalPositions.Clear();
            _groundHitCount = 0;

            foreach (Transform child in parent)
            {
                children.Add(child);
                originalLocalPositions.Add(child.localPosition);
                originalLocalRotations.Add(child.localRotation);
            }
        }

        [InitializeOnLoadMethod]
        private static void RegisterAssemblyReloadCallback()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= MarkDomainReloading;
            AssemblyReloadEvents.beforeAssemblyReload += MarkDomainReloading;
        }

        private static void MarkDomainReloading()
        {
            _isDomainReloading = true;
        }

        private void OnEnable()
        {
            _isDomainReloading = false;
            InitializeGroundLayerNames();
            groundLayerMask = EditorPrefs.GetInt(GroundLayerMaskPreferenceKey, groundLayerMask);
            SceneView.duringSceneGui -= DrawSceneGuides;
            SceneView.duringSceneGui += DrawSceneGuides;
        }

        private void Update()
        {
            if (parent != null) ApplyPreview();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawSceneGuides;
            if (!keepPreview && !_isDomainReloading) RestoreOriginalPositions();
        }

        private void OnGUI()
        {
            if (parent == null)
            {
                EditorGUILayout.HelpBox("The selected parent no longer exists.", MessageType.Warning);
                return;
            }

            DrawHeader();
            EditorGUILayout.Space(6f);

            EditorGUI.BeginChangeCheck();
            layout = (Layout)GUILayout.Toolbar((int)layout, LayoutTabs);

            if (layout != Layout.GroundAlignment)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField($"{layout} Settings", EditorStyles.boldLabel);
                    DrawLayoutSettings();
                }
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Ground Alignment", EditorStyles.boldLabel);
                DrawGroundAlignmentSettings();
            }

            bool layoutChanged = EditorGUI.EndChangeCheck();

            if (layoutChanged) ApplyPreview();

            bool showSceneGuides = EditorGUILayout.ToggleLeft(new GUIContent("Scene Guides", "Show target positions and layout guides in the Scene view while this window is open."), this.showSceneGuides);
            if (showSceneGuides != this.showSceneGuides)
            {
                this.showSceneGuides = showSceneGuides;
                SceneView.RepaintAll();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!hasPreview))
                {
                    if (GUILayout.Button("Revert")) RestoreOriginalPositions();
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Cancel", GUILayout.Height(25f))) Cancel();

                Color originalColor = GUI.backgroundColor;
                GUI.backgroundColor = new Color(0.34f, 0.78f, 0.46f);
                if (GUILayout.Button("Apply", GUILayout.Height(25f))) Apply();
                GUI.backgroundColor = originalColor;
            }
        }

        private void DrawHeader()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUIContent parentContent = EditorGUIUtility.ObjectContent(parent.gameObject, typeof(GameObject));
                    const float previewIconSize = 32f;
                    Rect previewIconRect = GUILayoutUtility.GetRect(previewIconSize, previewIconSize,
                        GUILayout.Width(previewIconSize), GUILayout.Height(previewIconSize));
                    GUI.DrawTexture(previewIconRect, parentContent.image, ScaleMode.ScaleToFit);
                    GUILayout.Space(6f);
                    GUILayout.Label(parentContent.text, EditorStyles.boldLabel);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Ping", GUILayout.Width(46f))) EditorGUIUtility.PingObject(parent.gameObject);
                }

                string previewState = hasPreview ? "Preview active - Apply to keep it" : "Original positions";
                EditorGUILayout.LabelField($"{children.Count} direct children | {previewState}", EditorStyles.miniLabel);
            }
        }

        private void DrawLayoutSettings()
        {
            switch (layout)
            {
                case Layout.Line:
                    lineAxis = (Axis)EditorGUILayout.EnumPopup("Axis", lineAxis);
                    lineRotationNormal = DrawLineRotationNormalField(lineAxis, lineRotationNormal);
                    spacing = EditorGUILayout.FloatField("Spacing", spacing);
                    lineAxisOffset = EditorGUILayout.FloatField("Axis Offset", lineAxisOffset);
                    break;

                case Layout.Grid:
                    planeNormal = (Axis)EditorGUILayout.EnumPopup("Plane Normal", planeNormal);
                    spacing = EditorGUILayout.FloatField("Spacing", spacing);
                    gridColumns = EditorGUILayout.IntField("Columns", gridColumns);
                    break;

                case Layout.Circle:
                    planeNormal = (Axis)EditorGUILayout.EnumPopup("Plane Normal", planeNormal);
                    spacing = EditorGUILayout.FloatField("Neighbor Spacing", spacing);
                    break;

                case Layout.Arc:
                    planeNormal = (Axis)EditorGUILayout.EnumPopup("Plane Normal", planeNormal);
                    spacing = EditorGUILayout.FloatField("Spacing", spacing);
                    arcAngle = EditorGUILayout.Slider("Arc Angle", arcAngle, 1f, 359f);
                    break;

                case Layout.Scatter:
                    planeNormal = (Axis)EditorGUILayout.EnumPopup("Plane Normal", planeNormal);
                    scatterSize = EditorGUILayout.Vector2Field("Area Size", scatterSize);
                    DrawScatterSeedField();
                    break;
            }

            layoutRotation = EditorGUILayout.Slider(new GUIContent("Rotation", "Rotates the arranged child positions around the selected normal."),
                layoutRotation, 0f, 360f);
            localOffset = EditorGUILayout.Vector3Field("Local Offset", localOffset);
        }

        private void DrawGroundAlignmentSettings()
        {
            if (layout != Layout.GroundAlignment)
            {
                alignToGround = EditorGUILayout.ToggleLeft("Align to Ground", alignToGround);
                if (!alignToGround) return;
            }

            int groundLayerMask = EditorGUILayout.MaskField("Ground Layer Mask", this.groundLayerMask, GetGroundLayerNamesForGUI());
            if (groundLayerMask != this.groundLayerMask)
            {
                this.groundLayerMask = groundLayerMask;
                EditorPrefs.SetInt(GroundLayerMaskPreferenceKey, this.groundLayerMask);
            }

            groundOffset = EditorGUILayout.Vector3Field("Ground Offset", groundOffset);
            rotateToGroundNormal = EditorGUILayout.ToggleLeft("Rotate to Normal", rotateToGroundNormal);
            EditorGUILayout.LabelField($"Ground hits: {_groundHitCount}/{children.Count}", EditorStyles.miniLabel);
        }

        private void DrawScatterSeedField()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                scatterSeed = EditorGUILayout.IntField("Seed", scatterSeed);
                lockSeed = GUILayout.Toggle(lockSeed, "Lock", EditorStyles.miniButton, GUILayout.Width(42f));

                using (new EditorGUI.DisabledScope(lockSeed))
                {
                    if (GUILayout.Button("New", EditorStyles.miniButton, GUILayout.Width(40f)))
                        scatterSeed = Guid.NewGuid().GetHashCode();
                }
            }
        }

        private void DrawSceneGuides(SceneView sceneView)
        {
            if (!showSceneGuides || parent == null || children.Count == 0 ||
                _calculatedLocalPositions.Count != children.Count || Event.current.type != EventType.Repaint) return;

            Vector3[] worldPositions = new Vector3[_calculatedLocalPositions.Count];
            for (int i = 0; i < _calculatedLocalPositions.Count; i++)
                worldPositions[i] = parent.TransformPoint(_calculatedLocalPositions[i]);

            Color originalColor = Handles.color;
            Color targetColor = new(0.25f, 0.9f, 0.7f, 0.95f);
            Color movementColor = new(0.8f, 0.8f, 0.8f, 0.35f);

            Handles.color = movementColor;
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] != null && (children[i].position - worldPositions[i]).sqrMagnitude > 0.0001f)
                    Handles.DrawDottedLine(children[i].position, worldPositions[i], 4f);
            }

            Handles.color = targetColor;
            DrawSceneLayoutConnections(worldPositions);

            for (int i = 0; i < worldPositions.Length; i++)
            {
                float size = HandleUtility.GetHandleSize(worldPositions[i]) * 0.07f;
                Handles.SphereHandleCap(0, worldPositions[i], Quaternion.identity, size, EventType.Repaint);
                Handles.Label(worldPositions[i] + Vector3.up * size, (i + 1).ToString(), EditorStyles.whiteMiniLabel);
            }

            float labelOffset = HandleUtility.GetHandleSize(parent.position) * 0.2f;
            Handles.Label(parent.position + Vector3.up * labelOffset, $"{GetLayoutDisplayName()} targets", EditorStyles.boldLabel);
            Handles.color = originalColor;
        }

        private void DrawSceneLayoutConnections(Vector3[] positions)
        {
            switch (layout)
            {
                case Layout.Line:
                case Layout.Arc:
                    DrawDottedPath(positions, false);
                    break;

                case Layout.Grid:
                    int columns = Mathf.Max(1, gridColumns);
                    for (int i = 0; i < positions.Length; i++)
                    {
                        if (i % columns < columns - 1 && i + 1 < positions.Length)
                            Handles.DrawDottedLine(positions[i], positions[i + 1], 4f);
                        if (i + columns < positions.Length)
                            Handles.DrawDottedLine(positions[i], positions[i + columns], 4f);
                    }

                    break;

                case Layout.Circle:
                    DrawDottedPath(positions, true);
                    break;
            }
        }

        private static void DrawDottedPath(Vector3[] positions, bool closePath)
        {
            for (int i = 1; i < positions.Length; i++)
                Handles.DrawDottedLine(positions[i - 1], positions[i], 4f);

            if (closePath && positions.Length > 2)
                Handles.DrawDottedLine(positions[positions.Length - 1], positions[0], 4f);
        }

        private void CalculateLayoutPositions(Vector3[] positions, Quaternion[] rotations)
        {
            int count = positions.Length;
            if (count == 0) return;

            if (layout == Layout.GroundAlignment)
            {
                for (int i = 0; i < count; i++)
                {
                    positions[i] = i < originalLocalPositions.Count ? originalLocalPositions[i] : Vector3.zero;
                    rotations[i] = i < originalLocalRotations.Count ? originalLocalRotations[i] : Quaternion.identity;
                }

                ApplyGroundAlignment(positions, rotations);
                return;
            }

            float spacing = Mathf.Max(0f, this.spacing);
            int columns = Mathf.Max(1, gridColumns);
            Vector2 scatterSize = new(Mathf.Max(0f, this.scatterSize.x), Mathf.Max(0f, this.scatterSize.y));
            GetPlaneAxes(planeNormal, out Vector3 planeAxisA, out Vector3 planeAxisB);
            Vector3 rotationAxis = GetLineOrPlaneRotationAxis();
            Quaternion layoutRotation = Mathf.Approximately(this.layoutRotation, 0f)
                ? Quaternion.identity
                : Quaternion.AngleAxis(this.layoutRotation, rotationAxis);
            System.Random random = layout == Layout.Scatter ? new System.Random(scatterSeed) : null;

            int rows = Mathf.CeilToInt(count / (float)columns);
            float gridWidth = (columns - 1) * spacing;
            float gridHeight = (rows - 1) * spacing;

            float circleRadius = count <= 1
                ? 0f
                : spacing / (2f * Mathf.Sin(Mathf.PI / count));
            float arcRadians = arcAngle * Mathf.Deg2Rad;
            float arcRadius = count <= 1 ? 0f : spacing * (count - 1) / arcRadians;

            for (int i = 0; i < count; i++)
            {
                Vector3 position = layout switch
                {
                    Layout.Line => GetLineAxis(lineAxis) * ((i - (count - 1) * 0.5f) * spacing + lineAxisOffset),
                    Layout.Grid => GetGridPosition(i, columns, gridWidth, gridHeight, spacing, planeAxisA, planeAxisB),
                    Layout.Circle => GetCirclePosition(i, count, circleRadius, planeAxisA, planeAxisB),
                    Layout.Arc => GetArcPosition(i, count, arcRadians, arcRadius, planeAxisA, planeAxisB),
                    Layout.Scatter => GetScatterPosition(random, scatterSize, planeAxisA, planeAxisB),
                    _ => Vector3.zero,
                };

                positions[i] = layoutRotation * position + localOffset;
                rotations[i] = i < originalLocalRotations.Count ? originalLocalRotations[i] : Quaternion.identity;
            }

            ApplyGroundAlignment(positions, rotations);
        }

        private void ApplyPreview()
        {
            Vector3[] positions = new Vector3[children.Count];
            Quaternion[] rotations = new Quaternion[children.Count];
            CalculateLayoutPositions(positions, rotations);

            _calculatedLocalPositions.Clear();
            _calculatedLocalPositions.AddRange(positions);

            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] == null) continue;

                children[i].localPosition = positions[i];
                children[i].localRotation = rotations[i];
            }

            hasPreview = true;
            SceneView.RepaintAll();
        }

        private void ApplyGroundAlignment(Vector3[] positions, Quaternion[] rotations)
        {
            _groundHitCount = 0;
            if ((layout != Layout.GroundAlignment && !alignToGround) || parent == null) return;

            for (int i = 0; i < positions.Length; i++)
            {
                if (children[i] == null || !TryGetGroundHit(parent.TransformPoint(positions[i]), out RaycastHit groundHit)) continue;

                positions[i] = parent.InverseTransformPoint(groundHit.point + groundOffset);
                _groundHitCount++;

                if (!rotateToGroundNormal) continue;

                Quaternion originalWorldRotation = parent.rotation * rotations[i];
                Quaternion rotationToGround = Quaternion.FromToRotation(originalWorldRotation * Vector3.up, groundHit.normal);
                rotations[i] = Quaternion.Inverse(parent.rotation) * rotationToGround * originalWorldRotation;
            }
        }

        private bool TryGetGroundHit(Vector3 targetPosition, out RaycastHit groundHit)
        {
            Ray ray = new(targetPosition + Vector3.up * GroundRayStartHeight, Vector3.down);
            int hitCount = Physics.RaycastNonAlloc(ray, _groundRaycastHits, GroundRayDistance, groundLayerMask, QueryTriggerInteraction.Ignore);
            int closestHitIndex = -1;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _groundRaycastHits[i];
                if (IsArrangedChild(hit.collider) || hit.distance >= closestDistance) continue;

                closestDistance = hit.distance;
                closestHitIndex = i;
            }

            if (closestHitIndex >= 0)
            {
                groundHit = _groundRaycastHits[closestHitIndex];
                return true;
            }

            groundHit = default;
            return false;
        }

        private bool IsArrangedChild(Collider collider)
        {
            Transform hitTransform = collider.transform;
            foreach (Transform child in children)
            {
                if (child != null && (hitTransform == child || hitTransform.IsChildOf(child))) return true;
            }

            return false;
        }

        private static Vector3 GetGridPosition(int index, int columns, float gridWidth, float gridHeight, float spacing, Vector3 axisA, Vector3 axisB)
        {
            int column = index % columns;
            int row = index / columns;
            return axisA * (column * spacing - gridWidth * 0.5f) + axisB * (row * spacing - gridHeight * 0.5f);
        }

        private static Vector3 GetCirclePosition(int index, int count, float radius, Vector3 axisA, Vector3 axisB)
        {
            float angle = index * Mathf.PI * 2f / Mathf.Max(1, count);
            return axisA * (Mathf.Cos(angle) * radius) + axisB * (Mathf.Sin(angle) * radius);
        }

        private static Vector3 GetArcPosition(int index, int count, float radians, float radius, Vector3 axisA, Vector3 axisB)
        {
            float t = count <= 1 ? 0.5f : index / (float)(count - 1);
            float angle = Mathf.Lerp(-radians * 0.5f, radians * 0.5f, t);
            return axisA * (Mathf.Cos(angle) * radius) + axisB * (Mathf.Sin(angle) * radius);
        }

        private static Vector3 GetScatterPosition(System.Random random, Vector2 size, Vector3 axisA, Vector3 axisB)
        {
            float a = ((float)random.NextDouble() - 0.5f) * size.x;
            float b = ((float)random.NextDouble() - 0.5f) * size.y;
            return axisA * a + axisB * b;
        }

        private void Apply()
        {
            RestoreOriginalPositions();

            List<Object> objectsToUndo = new();
            foreach (Transform child in children)
            {
                if (child != null) objectsToUndo.Add(child);
            }

            if (objectsToUndo.Count > 0) Undo.RecordObjects(objectsToUndo.ToArray(), UndoMessage);
            ApplyPreview();
            keepPreview = true;
            Close();
        }

        private void Cancel()
        {
            RestoreOriginalPositions();
            keepPreview = true;
            Close();
        }

        private void RestoreOriginalPositions()
        {
            if (!hasPreview) return;

            int count = Mathf.Min(children.Count, originalLocalPositions.Count);
            for (int i = 0; i < count; i++)
            {
                if (children[i] == null) continue;

                children[i].localPosition = originalLocalPositions[i];
                if (i < originalLocalRotations.Count)
                    children[i].localRotation = originalLocalRotations[i];
            }

            hasPreview = false;
            SceneView.RepaintAll();
        }

        private void InitializeGroundLayerNames()
        {
            try
            {
                _groundLayerNames = CreateGroundLayerNames();
            }
            catch (UnityException exception)
            {
                _groundLayerNames = CreateFallbackGroundLayerNames();
                Debug.LogWarning($"Prefab Brush could not read the Unity layer names. Falling back to numbered layers.\n{exception.Message}", this);
            }
        }

        private string[] GetGroundLayerNamesForGUI()
        {
            if (!AreGroundLayerNamesValid(_groundLayerNames))
                _groundLayerNames = CreateFallbackGroundLayerNames();

            return _groundLayerNames;
        }

        private static string[] CreateGroundLayerNames()
        {
            string[] layerNames = new string[LayerCount];
            for (int i = 0; i < layerNames.Length; i++)
            {
                string layerName = LayerMask.LayerToName(i);
                layerNames[i] = string.IsNullOrEmpty(layerName) ? $"Layer {i}" : layerName;
            }

            return layerNames;
        }

        private static string[] CreateFallbackGroundLayerNames()
        {
            string[] layerNames = new string[LayerCount];
            for (int i = 0; i < layerNames.Length; i++)
                layerNames[i] = $"Layer {i}";

            return layerNames;
        }

        private static bool AreGroundLayerNamesValid(string[] layerNames)
        {
            if (layerNames == null || layerNames.Length != LayerCount) return false;

            for (int i = 0; i < layerNames.Length; i++)
            {
                if (string.IsNullOrEmpty(layerNames[i])) return false;
            }

            return true;
        }

        private string GetLayoutDisplayName()
        {
            return layout == Layout.GroundAlignment ? "Ground Alignment" : layout.ToString();
        }

        private static Vector3 GetLineAxis(Axis axis)
        {
            return axis switch
            {
                Axis.X => Vector3.right,
                Axis.Y => Vector3.up,
                _ => Vector3.forward,
            };
        }

        private Vector3 GetLineOrPlaneRotationAxis()
        {
            Axis rotationNormal = layout == Layout.Line
                ? GetPerpendicularAxis(lineAxis, lineRotationNormal)
                : planeNormal;
            return GetLineAxis(rotationNormal);
        }

        private static Axis DrawLineRotationNormalField(Axis lineAxis, Axis rotationNormal)
        {
            Axis firstOption;
            Axis secondOption;
            string[] options;

            switch (lineAxis)
            {
                case Axis.X:
                    firstOption = Axis.Y;
                    secondOption = Axis.Z;
                    options = XAxisRotationNormals;
                    break;
                case Axis.Y:
                    firstOption = Axis.X;
                    secondOption = Axis.Z;
                    options = YAxisRotationNormals;
                    break;
                default:
                    firstOption = Axis.X;
                    secondOption = Axis.Y;
                    options = ZAxisRotationNormals;
                    break;
            }

            int selectedIndex = rotationNormal == secondOption ? 1 : 0;
            return EditorGUILayout.Popup("Rotation Normal", selectedIndex, options) == 0
                ? firstOption
                : secondOption;
        }

        private static Axis GetPerpendicularAxis(Axis lineAxis, Axis requestedNormal)
        {
            if (requestedNormal != lineAxis) return requestedNormal;

            return lineAxis switch
            {
                Axis.X => Axis.Y,
                Axis.Y => Axis.Z,
                _ => Axis.Y,
            };
        }

        private static void GetPlaneAxes(Axis normal, out Vector3 axisA, out Vector3 axisB)
        {
            switch (normal)
            {
                case Axis.X:
                    axisA = Vector3.up;
                    axisB = Vector3.forward;
                    break;
                case Axis.Y:
                    axisA = Vector3.right;
                    axisB = Vector3.forward;
                    break;
                default:
                    axisA = Vector3.right;
                    axisB = Vector3.up;
                    break;
            }
        }
    }
}
