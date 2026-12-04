#if UNITY_EDITOR_WIN
using System.Runtime.InteropServices;
#endif
using System.IO;
using UnityEngine;
using Application = UnityEngine.Application;

namespace Harpia.PrefabBrush
{
    /// <summary>File-system helpers used by the Prefab Brush editor.</summary>
    public static class PbFileManager
    {
        public static bool IsInsideAssetFolder(string path)
        {
#if HARPIA_DEBUG
            Debug.Log("IsInsideAssetFolder - path " + path);
#endif
            return path.Contains(Application.dataPath);
        }

        public static void RemoveFileNamesFromPath(ref string lastPath)
        {
            lastPath = lastPath.Replace(Path.GetFileName(lastPath), "");
        }
    }

    /// <summary>Platform-specific cursor helpers used by precision painting.</summary>
    public static class PbNativeMethods
    {
        public static Vector2 GetMousePos()
        {
#if UNITY_EDITOR_WIN
            if (GetCursorPos(out Point point)) return new Vector2(point.X, point.Y);
#endif
            return Vector2.zero;
        }

        public static void SetMousePos(Vector2 pos)
        {
            if (PrefabBrush.instance.GetPaintMode() != PrefabBrush.PaintMode.Precision) return;

#if UNITY_EDITOR_WIN
            SetCursorPos((int)pos.x, (int)pos.y);
#endif
        }

#if UNITY_EDITOR_WIN
        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out Point lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        private struct Point
        {
            public int X;
            public int Y;
        }
#endif
    }
}