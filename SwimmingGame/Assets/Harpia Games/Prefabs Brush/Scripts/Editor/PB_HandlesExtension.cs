using System.Diagnostics.CodeAnalysis;
using UnityEditor;
using UnityEngine;

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PbHandlesExtension
    {
        private static float _timer;
        private static bool _useMousePos;
        private static string _tempText = "";
        private static int _currentPriority = -1;
        public static readonly Color ErrorColor = new(1f, 0.61f, 0.58f);

        private static Color _tempColor;
        private static RaycastHit _hit;
        private static GUIStyle _mainStyle;

        public static void WriteAngle(RaycastHit raycastHit)
        {
            if (_timer > 0) return;
            if (!PrefabBrush.instance.useAngleLimitsToggle.value) return;
            float angle = Vector3.Angle(raycastHit.normal, Vector3.up);
            bool isValid = PrefabBrush.instance.IsAngleValid(angle);
            Color color = isValid ? Color.white : ErrorColor;
            _useMousePos = false;
            WriteText(angle.ToString("f0") + "°", color, raycastHit.point);
        }

        private static void WriteText(string t, Color color, Vector3 p)
        {
            //Draw text

            if (_mainStyle == null || _mainStyle.normal.background == null)
            {
                Texture2D transparentTexture = new(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                transparentTexture.SetPixel(0, 0, new Color(0f, 0f, 0f, .3f));
                transparentTexture.Apply();

                _mainStyle = new GUIStyle
                {
                    normal = { textColor = color, background = transparentTexture },
                    fontSize = 14,
                    padding = new RectOffset(3, 3, 1, 1),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
            }

            _mainStyle.normal.textColor = color;

            Vector3 pos;
            Camera cam = PrefabBrush.instance.sceneCamera;

            if (!_useMousePos)
            {
                float distance = Vector3.Distance(cam.transform.position, p);

                Transform camTransform = cam.transform;
                Vector3 offset = -camTransform.up * distance * .05f;
                offset += camTransform.right * distance * .05f;
                pos = p + offset;
            }
            else
            {
                Vector2 mousePos = Event.current.mousePosition;
                mousePos.y = cam.pixelHeight - mousePos.y - 20;
                mousePos.x += 20;
                Ray r = cam.ScreenPointToRay(mousePos);
                pos = r.origin + r.direction * 1f;
            }

            Handles.Label(pos, t, _mainStyle);
        }

        public static void WriteTempText(string t, Vector3 value, RaycastHit lastHitInfo)
        {
            WriteTempText(t + " " + Vec3ToReadable(value), lastHitInfo, Color.white);
        }

        public static string Vec3ToReadable(Vector3 value)
        {
            float min = Mathf.Min(value.x, value.y, value.z);
            string format = min < 1 ? "f2" : "f1";
            string v = "X " + value.x.ToString(format);
            v += "    Y " + value.y.ToString(format);
            v += "    Z " + value.z.ToString(format);
            return v;
        }

        public static void WriteNoRaycastHit(float deltaTime)
        {
            if (PrefabBrush.instance._isMouse1Down) return;

            //Debug.LogWarning($"{PrefabBrush.DebugLogStart} No Raycast Hit Detected");
            bool hasLayerMask = PrefabBrush.instance.layerMaskField.value != -1;
            bool hasTagMask = PrefabBrush.instance.tagMaskField.value != -1;

            string errorMsg = "No Raycast Hit";
            if (hasLayerMask && hasTagMask)
                errorMsg += "\nCheck Layer and Tag Masks";
            else if (hasLayerMask)
                errorMsg += "\nCheck Layer Mask";
            else if (hasTagMask)
                errorMsg += "\nCheck Tag Mask";

            WriteTempTextAtMousePos(errorMsg, Color.white, 1, deltaTime);
        }

        public static void WriteTempTextAtMousePos(string t, Color c, int priority, float time = .8f)
        {
            if (priority < _currentPriority) return;

            _tempText = t;
            _timer = time;
            _tempColor = c;
            _useMousePos = true;
            _currentPriority = priority;
        }

        public static void WriteTempText(string t, float time = 0.8f, int priority = 1)
        {
            WriteTempText(t, PrefabBrush.instance.lastHitInfo, Color.white, time, priority);
        }

        public static void WriteTempText(string t, RaycastHit lastHitInfo, Color c, float time = .8f, int currentPriorityParam = 1)
        {
            if (currentPriorityParam < _currentPriority) return;

            _hit = lastHitInfo;
            _tempText = t;
            _timer = time;
            _tempColor = c;
            _useMousePos = false;
            _currentPriority = currentPriorityParam;
        }

        public static void Update(float deltaTime)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_timer < 0)
            {
                _currentPriority = -1;
                return;
            }

            _timer -= deltaTime;

            WriteText(_tempText, _tempColor, _hit.point);
        }

        public static void WriteVector3(Vector3 rot, RaycastHit lastHitInfo, string name, string complement)
        {
            if (_currentPriority >= 0) return;

            string text = $"{name}\n" + "X   " + PrefabBrushTool.GetStringFormat(rot.x) + $"{complement}     ";
            text += "Y   " + PrefabBrushTool.GetStringFormat(rot.y) + $"{complement}     ";
            text += "Z   " + PrefabBrushTool.GetStringFormat(rot.z) + $"{complement}";
            WriteTempText(text, lastHitInfo, Color.white);
            _currentPriority = -1;
        }

        public static void WriteTextErrorTemp(string msg, RaycastHit raycastHit, float t = -1)
        {
            WriteTempText(msg, raycastHit, ErrorColor, t == -1 ? PrefabBrush.deltaTime : t);
        }
    }
}