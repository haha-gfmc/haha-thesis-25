using UnityEditor;
using UnityEngine;

namespace Harpia.PrefabBrush
{
    [CustomEditor(typeof(PrefabBrushAttractor))]
    [CanEditMultipleObjects]
    public class PrefabBrushAttractorEditor : Editor
    {
        private const string HandlesPrefsKey = "PrefabBrushAttractor_DrawHandlers";

        private static GUIStyle _nameLabelStyle;
        private static readonly GUIContent NameLabelContent = new();
        private bool _drawHandlers = true;
        private bool _showAbout2;
        private bool _wasShiftPressed;

        private void OnEnable()
        {
            _drawHandlers = EditorPrefs.GetBool(HandlesPrefsKey, true);
        }

        private void OnDisable()
        {
            //Restore Unity's transform gizmo when this attractor is deselected
            Tools.hidden = false;
        }

        private void OnSceneGUI()
        {
            PrefabBrushAttractor script = (PrefabBrushAttractor)target;
            bool isShiftPressed = Event.current.shift;

            //Hide Unity's transform gizmo only while shift-editing the offset, so the two handles don't overlap.
            //Without shift the object is moved with Unity's own gizmo, so keep it visible.
            Tools.hidden = _drawHandlers && script.enabled && isShiftPressed;

            //Scene View doesn't repaint on modifier release, so force it so the gizmo reappears immediately
            if (isShiftPressed != _wasShiftPressed)
            {
                _wasShiftPressed = isShiftPressed;
                SceneView.RepaintAll();
            }

            if (!_drawHandlers) return;
            if (!script.enabled) return;

            // Draw a position handle for localeOffset
            EditorGUI.BeginChangeCheck();
            Vector3 handlePosition = script.GetAttractPosition();

            if (isShiftPressed)
            {
                bool isLocal = Tools.pivotRotation == PivotRotation.Local;
                Vector3 newOffset = Handles.PositionHandle(handlePosition, isLocal ? script.transform.rotation : Quaternion.identity);

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(script, "Move Locale Offset");
                    script.SetLocalOffset(newOffset);
                    EditorUtility.SetDirty(script);
                }

                PrefabBrushPivotEditor.HandlesDrawSphere(handlePosition, script.GetRadius(), Color.cyan);
            }

            DrawName(handlePosition, "Attractor " + script.AttractorName);
        }

        public override void OnInspectorGUI()
        {
            PrefabBrushAttractor script = (PrefabBrushAttractor)target;
            if (!script.enabled) return;
            SerializedObject serializedObj = new(script);

            _showAbout2 = EditorGUILayout.Foldout(_showAbout2, "About");
            if (_showAbout2)
            {
                EditorGUILayout.LabelField(@"This will attract the Prefab Brush pivot that contains the key in the attractedBy list.");
                //EditorGUILayout.LabelField("Tip: Use the V key shortcut to quickly align the pivot with object mesh vertices.");
                EditorGUILayout.LabelField("Hold <b>SHIFT</b> to move the pivot offset and view radius");
                EditorGUILayout.LabelField("Not packed to the build");
                EditorGUILayout.Space();
            }

            //Draw
            bool old = _drawHandlers;
            _drawHandlers = EditorGUILayout.Toggle("Draw Scene Handles", _drawHandlers);
            if (old != _drawHandlers)
            {
                SceneView.RepaintAll();
                EditorPrefs.SetBool(HandlesPrefsKey, _drawHandlers);
            }

            //Name
            SerializedProperty attractorName = serializedObj.FindProperty("attractorName");
            EditorGUILayout.PropertyField(attractorName, new GUIContent("Attractor Name", "The name of this attractor. Any pivot that contains this name in their attractors list will be snapped to this location."));

            // Range
            SerializedProperty attractorRange = serializedObj.FindProperty("attractorRadius");
            attractorRange.floatValue = EditorGUILayout.Slider(
                new GUIContent("Attractor Range", "The range within which this attractor will influence pivots."),
                attractorRange.floatValue, 0.01f, 10f);

            // Offset
            EditorGUILayout.Space(10);
            SerializedProperty localeOffset = serializedObj.FindProperty("localOffset");
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(localeOffset, new GUIContent("Locale Offset", "You can set this value using scene handles."));
            if (GUILayout.Button("Reset", GUILayout.Width(50))) localeOffset.vector3Value = Vector3.zero;

            EditorGUILayout.EndHorizontal();

            serializedObj.ApplyModifiedProperties();
        }

        internal static void DrawName(Vector3 handlePosition, string text)
        {
            Handles.BeginGUI();
            Vector3 screenPosition = HandleUtility.WorldToGUIPoint(handlePosition);

            GUIStyle labelStyle = _nameLabelStyle ??= new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            NameLabelContent.text = text;
            float width = labelStyle.CalcSize(NameLabelContent).x + 10;

            Rect labelRect = new(screenPosition.x - width / 2f, screenPosition.y - 20, width, 20);
            GUI.color = Color.black;
            GUI.Box(labelRect, GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(labelRect, text, labelStyle);
            Handles.EndGUI();
        }
    }
}