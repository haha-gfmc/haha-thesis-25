using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Harpia.PrefabBrush
{
    [CustomEditor(typeof(PrefabBrushPivot))]
    [CanEditMultipleObjects]
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public class PrefabBrushPivotEditor : Editor
    {
        private const string ShowGizmosPrefsKey = "PrefabBrushPivot_ShowGizmos";
        private const string ShowPivotPropertiesFoldoutPrefsKey = "PrefabBrushPivot_ShowPivotPropertiesFoldout";
        private const string ShowAboutFoldoutPrefsKey = "PrefabBrushPivot_ShowAboutFoldout";
        private const string ShowAttractedByFoldoutPrefsKey = "PrefabBrushPivot_ShowAttractedByFoldout";
        private const string ShowCloseAttractorsFoldoutPrefsKey = "PrefabBrushPivot_ShowCloseAttractorsFoldout";

        private static GUIStyle _italicStyle;
        private static PrefabBrushPivotEditor _currentHold;
        private PrefabBrushAttractor[] _allPivots;
        private float _distanceToMouse;
        private bool _drawHandlers;
        private bool _foldoutAttractedBy;
        private List<PrefabBrushAttractor> _frameList;
        private bool _hasMeshRenderer;
        private bool _isBeingHold1;
        private bool _isVKeyDown;

        private HashSet<string> _namesSet;
        private bool _pivotPropsFoldout;

        private PrefabBrushPivot _script;

        private int _selectedIndex;
        private bool _showAboutFoldout;
        private bool _showCloseAttractorsFoldout;

        private static GUIStyle ItalicStyle => _italicStyle ??= new GUIStyle(EditorStyles.label)
        {
            fontStyle = FontStyle.Italic
        };

        private void OnEnable()
        {
            _script = (PrefabBrushPivot)target;
            UpdateNameSet(true);
            _hasMeshRenderer = _script.GetComponent<MeshRenderer>() != null;

            if (_script.rootObject == null) _script.FindRootGameObject();

            _drawHandlers = EditorPrefs.GetBool(ShowGizmosPrefsKey, true);
            _showAboutFoldout = EditorPrefs.GetBool(ShowAboutFoldoutPrefsKey, true);
            _foldoutAttractedBy = EditorPrefs.GetBool(ShowAttractedByFoldoutPrefsKey, true);
            _pivotPropsFoldout = EditorPrefs.GetBool(ShowPivotPropertiesFoldoutPrefsKey, true);
            _showCloseAttractorsFoldout = EditorPrefs.GetBool(ShowCloseAttractorsFoldoutPrefsKey, true);
        }

        private void OnDisable()
        {
            //Restore Unity's transform gizmo when this pivot is deselected
            Tools.hidden = false;
        }

        private void OnPreSceneGUI()
        {
        }

        private void OnSceneGUI()
        {
            //Our custom handle replaces Unity's transform gizmo while we draw it.
            //When we can't draw (handlers off, V held for native vertex snap, etc.) let Unity's gizmo return.
            bool canDraw = !CantDrawSceneGUI();
            Tools.hidden = canDraw;
            if (!canDraw) return;

            EventType evtType = Event.current.type;

            _script = (PrefabBrushPivot)target;
            Vector3 pivotPosition = _script.GetPivotPosition();
            Vector3 p = pivotPosition;

            //Camera Distance checl
            Camera cam = SceneView.lastActiveSceneView.camera;
            Vector3 camera = cam.transform.position;
            float dot = Vector3.Dot((pivotPosition - camera).normalized, cam.transform.forward);
            if (dot < 0) return;

            bool isShiftDown = Event.current.shift;
            bool isAltDown = Event.current.alt;
            bool isMiddleMouseDown = Event.current.button == 2;
            bool isRightMouseDown = Event.current.button == 1;
            bool isLeftMouseDown = Event.current.button == 0;
            bool isCtrlDown = Event.current.control || Event.current.command;
            int idBefore = GUIUtility.GetControlID(FocusType.Passive);

            if (evtType == EventType.Repaint)
                Handles.matrix = _currentHold != null && _currentHold != this ? Matrix4x4.zero : Matrix4x4.identity;

            if (!isRightMouseDown && !isMiddleMouseDown && !isAltDown)
            {
                bool isLocal = Tools.pivotRotation == PivotRotation.Local;
                Tool currentTool = Tools.current;
                Quaternion rot = isLocal ? _script.transform.rotation : Quaternion.identity;
                Transform rootObjectTransform = _script.rootObject.transform;

                int hotControl = GUIUtility.hotControl;

                switch (currentTool)
                {
                    case Tool.Move when !_isVKeyDown:

                        EditorGUI.BeginChangeCheck();
                        p = Handles.PositionHandle(pivotPosition, rot);

                        if (evtType == EventType.Repaint && _isBeingHold1)
                        {
                            Handles.color = Color.green;
                            Handles.zTest = CompareFunction.LessEqual;
                            Handles.DrawDottedLine(p, p + new Vector3(0, 999, 0), 5f);

                            Handles.color = Color.red;
                            Handles.DrawDottedLine(p, p + new Vector3(999, 0, 0), 5f);

                            Handles.color = Color.blue;
                            Handles.DrawDottedLine(p, p + new Vector3(0, 0, 999), 5f);
                        }

                        if (EditorGUI.EndChangeCheck())
                        {
                            if (!isCtrlDown && isShiftDown)
                            {
                                Undo.RecordObject(_script, "Set Pivot Position");
                                _script.SetPivotPosition(p);
                            }
                            else
                            {
                                Undo.RecordObject(rootObjectTransform, "Set Object Position");
                                rootObjectTransform.position += p - pivotPosition;
                            }
                        }

                        break;

                    case Tool.Rotate when !isShiftDown:

                        Quaternion oldRot = _script.transform.rotation;
                        Quaternion newRotation = Handles.RotationHandle(oldRot, pivotPosition);
                        if (newRotation != oldRot)
                        {
                            Undo.RecordObject(_script.transform, "Set Object Rotation");
                            _script.transform.rotation = newRotation;
                            _script.SetObjectPositionByPivot(pivotPosition);
                        }

                        break;

                    case Tool.Scale when !isShiftDown:
                        Vector3 newScale = Handles.ScaleHandle(rootObjectTransform.localScale, pivotPosition, rot, HandleUtility.GetHandleSize(pivotPosition));
                        if (newScale != rootObjectTransform.localScale)
                        {
                            Undo.RecordObject(_script.transform, "Set Object Scale");
                            rootObjectTransform.localScale = newScale;
                            _script.SetObjectPositionByPivot(pivotPosition);
                        }

                        break;
                }

                //Held stuff

                int idAfter = GUIUtility.GetControlID(FocusType.Passive);
                _isBeingHold1 = hotControl >= idBefore && hotControl <= idAfter;

                if (evtType == EventType.Layout)
                {
                    if (_currentHold == null && _isBeingHold1)
                        _currentHold = this;
                    else if (_currentHold == this && !_isBeingHold1)
                        _currentHold = null;
                }
            }

            // Draw lines to attractors within range
            if (_frameList != null && _frameList.Count > 0)
                foreach (PrefabBrushAttractor attractor in _frameList)
                {
                    if (attractor == null) continue;
                    Handles.color = Color.yellow; // Yellow for the lines
                    Handles.DrawLine(_script.transform.position, attractor.GetAttractPosition());
                }

            // Draw the pivot tag
            PrefabBrushAttractorEditor.DrawName(p, "Pivot" + (string.IsNullOrEmpty(_script.pivotName) ? "" : $" {_script.pivotName}"));
        }

        private void UpdateNameSet(bool forceFind)
        {
            if (forceFind || _allPivots == null) _allPivots = PrefabBrushObject.Find<PrefabBrushAttractor>(false);

            _namesSet = new HashSet<string>();
            foreach (PrefabBrushAttractor pivot in _allPivots)
            {
                string attractedBy = pivot.GetAttractorName();
                if (string.IsNullOrEmpty(attractedBy)) continue;
                _namesSet.Add(attractedBy);
            }
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            _showAboutFoldout = EditorGUILayout.Foldout(_showAboutFoldout, "About");
            if (_showAboutFoldout)
            {
                EditorGUILayout.LabelField("Can be used as pivot for the Prefab Brush.");
                EditorGUILayout.LabelField("Hold SHIFT to move only the pivot position.");
                EditorGUILayout.LabelField("Not packed to the build");
                EditorGUILayout.Space();
            }

            EditorGUILayout.Space();

            //----------------------------------

            bool oldFoldout = _pivotPropsFoldout;
            _pivotPropsFoldout = EditorGUILayout.Foldout(_pivotPropsFoldout, "Pivot Properties");
            if (oldFoldout != _pivotPropsFoldout) EditorPrefs.SetBool(ShowPivotPropertiesFoldoutPrefsKey, _pivotPropsFoldout);

            if (_pivotPropsFoldout)
            {
                SerializedProperty rootProp = serializedObject.FindProperty("rootObject");
                EditorGUILayout.PropertyField(rootProp, new GUIContent("Root Object", "The root object of the prefab brush this pivot belongs to"));

                if (rootProp.objectReferenceValue == null)
                    if (GUILayout.Button(new GUIContent("Auto Find Root Object", "Automatically finds and assigns the root object of the prefab brush this pivot belongs to")))
                    {
                        Undo.RecordObjects(targets, "Auto Find Root Object");
                        foreach (Object t in targets) ((PrefabBrushPivot)t).FindRootGameObject();
                        serializedObject.Update();
                    }

                //SHOW GIZMOS
                bool old2 = _drawHandlers;
                _drawHandlers = EditorGUILayout.Toggle("Show Gizmos & Handlers", _drawHandlers);
                if (old2 != _drawHandlers) EditorPrefs.SetBool(ShowGizmosPrefsKey, _drawHandlers);

                if (_drawHandlers)
                {
                    SceneView scene = SceneView.lastActiveSceneView;
                    if (scene != null && !scene.drawGizmos) EditorGUILayout.HelpBox("Gizmos are turned off in the Scene View. To see the gizmos, please enable them by clicking the 'Gizmos' button in the Scene View toolbar.", MessageType.Info);
                }

                //NAME
                EditorGUILayout.PropertyField(serializedObject.FindProperty("pivotName"), new GUIContent("Pivot Name", "Optional, just for finding it easier in the handlers"));

                //OFFSET
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(serializedObject.FindProperty("pivotOffset"), new GUIContent("Pivot Offset"));

                // Add a button to snap to the closest vertex
                string tooltip = _hasMeshRenderer ? "Snap the pivot offset to the closest vertex of the mesh" : "No MeshRenderer found in the object to snap to closest vertex";
                bool buttonEnabled = _hasMeshRenderer;

                EditorGUI.BeginDisabledGroup(!buttonEnabled);
                if (GUILayout.Button(new GUIContent("Snap to Closest Vertex", tooltip), GUILayout.Width(150)))
                {
                    Undo.RecordObjects(targets, "Snap Pivot To Vertex");
                    foreach (Object t in targets) ((PrefabBrushPivot)t).SnapToClosestVertex();
                    serializedObject.Update();
                }

                EditorGUI.EndDisabledGroup();
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space();

            //----------------------------------------

            oldFoldout = _foldoutAttractedBy;
            _foldoutAttractedBy = EditorGUILayout.Foldout(_foldoutAttractedBy, "Attracted By...");
            if (oldFoldout != _foldoutAttractedBy) EditorPrefs.SetBool(ShowAttractedByFoldoutPrefsKey, _foldoutAttractedBy);

            if (_foldoutAttractedBy)
            {
                SerializedProperty attractedBy = serializedObject.FindProperty("attractedBy");
                for (int i = 0; i < attractedBy.arraySize; i++)
                {
                    EditorGUILayout.BeginHorizontal(); // Start horizontal layout

                    SerializedProperty element = attractedBy.GetArrayElementAtIndex(i);

                    element.stringValue = EditorGUILayout.TextField(
                        new GUIContent(
                            $"Attractor {i + 1}",
                            $"This pivot is attracted by any attractor with name {element.stringValue}"
                        ),
                        element.stringValue
                    );

                    if (GUILayout.Button("-", GUILayout.Width(30))) // Add a remove button
                    {
                        attractedBy.DeleteArrayElementAtIndex(i); // Remove the element
                        break; // Exit the loop to avoid issues with array size changes
                    }

                    EditorGUILayout.EndHorizontal(); // End horizontal layout
                }

                string[] predefinedValues = new[] { "Empty" }.Concat(_namesSet).ToArray();

                // ----------------------------
                EditorGUILayout.BeginHorizontal();
                _selectedIndex = Mathf.Clamp(_selectedIndex, 0, predefinedValues.Length - 1);
                _selectedIndex = EditorGUILayout.Popup(new GUIContent("Select Attractor", "This pivot will be attracted by any attractor with this name"), _selectedIndex, predefinedValues);

                if (GUILayout.Button("Add", GUILayout.Width(80)))
                {
                    attractedBy.arraySize++;
                    SerializedProperty newElement = attractedBy.GetArrayElementAtIndex(attractedBy.arraySize - 1);
                    newElement.stringValue = predefinedValues[_selectedIndex] == "Empty" ? null : predefinedValues[_selectedIndex];
                }

                EditorGUILayout.EndHorizontal();

                //No pivots found message
                if (_namesSet.Count == 0)
                    EditorGUILayout.HelpBox("No Attractors found in the scene. Please add PrefabBrushAttractor components to your objects.", MessageType.Info);
            }

            EditorGUILayout.Space();

            //-------------------------------

            // Foldout to show attractors
            bool old = _showCloseAttractorsFoldout;
            _showCloseAttractorsFoldout = EditorGUILayout.Foldout(_showCloseAttractorsFoldout, "Close Attractors");
            if (old != _showCloseAttractorsFoldout)
            {
                EditorPrefs.SetBool(ShowCloseAttractorsFoldoutPrefsKey, _showCloseAttractorsFoldout);
                SceneView.RepaintAll();
            }

            if (_showCloseAttractorsFoldout)
            {
                int c = 0;
                _frameList ??= new List<PrefabBrushAttractor>();
                _frameList.Clear();
                foreach (PrefabBrushAttractor attractor in _allPivots)
                {
                    PrefabBrushPivot prefabBrushPivot = (PrefabBrushPivot)target;

                    if (prefabBrushPivot.gameObject == attractor.gameObject) continue;
                    if (prefabBrushPivot.transform.IsChildOf(attractor.transform)) continue;

                    float distanceSqr = Vector3.SqrMagnitude(prefabBrushPivot.GetPivotPosition() - attractor.GetAttractPosition());
                    if (distanceSqr <= attractor.AttractionRadiusSQR)
                    {
                        EditorGUILayout.BeginHorizontal();
                        float realDistance = Mathf.Sqrt(distanceSqr);
                        EditorGUILayout.LabelField($"{attractor.GetAttractorName()} ({realDistance:F2}m)");
                        EditorGUILayout.ObjectField(attractor, typeof(PrefabBrushAttractor), true);
                        _frameList.Add(attractor);

                        //ping button
                        if (GUILayout.Button("Ping", GUILayout.Width(50))) EditorGUIUtility.PingObject(attractor.gameObject);

                        if (GUILayout.Button("Snap", GUILayout.Width(80)))
                        {
                            // Call the function to handle attraction
                            Undo.RecordObject(_script.transform, "Attract to Attractor");
                            _script.AttractTo(attractor);
                        }

                        EditorGUILayout.EndHorizontal();
                        c++;
                    }
                }

                if (c == 0) EditorGUILayout.LabelField("No attractors found within range.", ItalicStyle);

                EditorGUILayout.Space();

                // Button find attractor names in the scene with a tooltip
                if (GUILayout.Button(new GUIContent("Update Attractor Names", "Scans the scene for attractors and updates the list of attractor names.")))
                {
                    UpdateNameSet(true);
                    Debug.Log("Updated Attractor Names from Scene.");
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        [MenuItem("CONTEXT/PrefabBrushPivot/Duplicate Pivot")]
        private static void DuplicateComponent(MenuCommand command)
        {
            PrefabBrushPivot s = (PrefabBrushPivot)command.context;

            if (s == null)
            {
                Debug.LogError("No PrefabBrushPivot component selected for duplication.");
                return;
            }

            Undo.RecordObject(s.gameObject, "Duplicate Pivot");
            PrefabBrushPivot newPivot = s.gameObject.AddComponent<PrefabBrushPivot>();
            newPivot.pivotName = s.pivotName + " Copy";
            newPivot.pivotOffset = s.pivotOffset;
            if (s.attractedBy != null) newPivot.attractedBy = (string[])s.attractedBy.Clone();
            EditorUtility.SetDirty(s.gameObject);
        }

        private bool CantDrawSceneGUI()
        {
            _script = (PrefabBrushPivot)target;

            EventType evtType = Event.current.type;
            if (evtType == EventType.KeyUp)
            {
                if (Event.current.keyCode == KeyCode.V) _isVKeyDown = false;
                return true;
            }

            if (evtType == EventType.KeyDown && Event.current.keyCode == KeyCode.V) _isVKeyDown = true;

            if (_isVKeyDown) return true;
            if (!_drawHandlers) return true;
            if (!_script.enabled) return true;
            if (_script.rootObject == null) return true;
            return false;
        }

        internal static void HandlesDrawSphere(Vector3 pivotPosition, float r, Color c)
        {
            Handles.color = c;
            Handles.DrawWireDisc(pivotPosition, Vector3.right, r);
            Handles.DrawWireDisc(pivotPosition, Vector3.up, r);
            Handles.DrawWireDisc(pivotPosition, Vector3.forward, r);
        }
    }
}