using UnityEditor;

namespace Harpia.PrefabBrush
{
    [CustomEditor(typeof(PrefabBrushObject))]
    [CanEditMultipleObjects]
    public class PrefabBrushObjectEditor : Editor
    {
        private bool _showAbout;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            //draw default inspector; show the clipping size field only when override is on
            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;

                //these fields are drawn manually right after their toggle
                if (iterator.name == "clippingSize") continue;
                if (iterator.name == "handlerRadius") continue;

                using (new EditorGUI.DisabledScope(iterator.name == "m_Script"))
                {
                    EditorGUILayout.PropertyField(iterator, true);
                }

                if (iterator.name == "overrideClippingSize" && iterator.boolValue)
                {
                    SerializedProperty clippingSizeProp = serializedObject.FindProperty("clippingSize");
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(clippingSizeProp);
                    EditorGUI.indentLevel--;
                }

                if (iterator.name == "drawGizmosSphereHandler" && iterator.boolValue)
                {
                    SerializedProperty handlerRadiusProp = serializedObject.FindProperty("handlerRadius");
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(handlerRadiusProp);
                    EditorGUI.indentLevel--;
                }
            }

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();

            _showAbout = EditorGUILayout.Foldout(_showAbout, "About");

            if (_showAbout)
            {
                EditorGUILayout.LabelField("Allows the game object to interact with the Prefab Brush.");
                EditorGUILayout.LabelField("It is automatically added by the Prefab Brush when you instantiate it");
                EditorGUILayout.LabelField("Not packed to the build");
            }
        }

        public void OnInspectorUpdate()
        {
            Repaint();
        }
    }
}