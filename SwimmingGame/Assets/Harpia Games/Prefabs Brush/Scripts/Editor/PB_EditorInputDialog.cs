using System;
using UnityEditor;
using UnityEngine;

namespace Harpia.PrefabBrush
{
    /// <summary>
    ///     Used to change the prefab name in the list
    /// </summary>
    public class PbEditorInputDialog : EditorWindow
    {
        private string _cancelButton;
        private string _description;
        private bool _initializedPosition;
        private string _inputText;
        private string _okButton;
        private Action _onOkButton;

        private bool _shouldClose;

        private void OnGUI()
        {
            Event e = Event.current;
            if (e.type == EventType.KeyDown)
                switch (e.keyCode)
                {
                    case KeyCode.Escape:
                        _shouldClose = true;
                        break;

                    case KeyCode.Return:
                    case KeyCode.KeypadEnter:
                        _onOkButton?.Invoke();
                        _shouldClose = true;
                        break;
                }

            if (_shouldClose) Close();

            Rect rect = EditorGUILayout.BeginVertical();

            EditorGUILayout.Space(12);

            EditorGUILayout.LabelField(_description);
            EditorGUILayout.Space(8);
            GUI.SetNextControlName("inText");
            _inputText = EditorGUILayout.TextField("", _inputText);
            GUI.FocusControl("inText");
            EditorGUILayout.Space(12);

            Rect r = EditorGUILayout.GetControlRect();
            r.width /= 2;
            if (GUI.Button(r, _okButton))
            {
                _onOkButton?.Invoke();
                _shouldClose = true;
            }

            r.x += r.width;
            if (GUI.Button(r, _cancelButton))
            {
                _inputText = null; // Cancel - delete inputText
                _shouldClose = true;
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.EndVertical();

            // Force change size of the window
            if (rect.width != 0 && minSize != rect.size) minSize = maxSize = rect.size;

            if (!_initializedPosition)
            {
                Vector2 mousePos = GUIUtility.GUIToScreenPoint(Event.current.mousePosition);
                position = new Rect(mousePos.x + 32, mousePos.y, position.width, position.height);
                _initializedPosition = true;
            }
        }

        public static string Show(string title, string description, string inputText, string okButton = "OK", string cancelButton = "Cancel")
        {
            string ret = null;
            PbEditorInputDialog wnd = CreateInstance<PbEditorInputDialog>();
            wnd.titleContent = new GUIContent(title);
            wnd._description = description;
            wnd._inputText = inputText;
            wnd._okButton = okButton;
            wnd._cancelButton = cancelButton;
            wnd._onOkButton += () => ret = wnd._inputText;
            wnd.ShowModal();

            return ret;
        }
    }
}