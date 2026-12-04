using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Harpia.PrefabBrush
{
    /// <summary>
    ///     Short-lived Scene View feedback used to make paint, snap, and preview interactions clearer.
    /// </summary>
    public static class PbSceneFeedback
    {
        private const float PlacementDuration = 0.24f;
        private const float SnapDuration = 0.18f;
        private const float PreviewDuration = 0.2f;
        private const float MinimumSnapDistanceSqr = 0.0001f;

        private static readonly Color PlacementColor = new(0.2f, 1f, 0.67f, 0.85f);
        private static readonly Color SnapColor = new(0.25f, 0.75f, 1f, 0.9f);
        private static readonly Color PreviewColor = new(1f, 0.9f, 0.35f, 0.6f);

        private static double _placementStartedAt = -1d;
        private static Vector3 _placementPosition;
        private static Vector3 _placementNormal;

        private static double _snapStartedAt = -1d;
        private static Vector3 _snapSource;
        private static Vector3 _snapTarget;
        private static Vector3 _snapNormal;

        private static double _previewStartedAt = -1d;
        private static Vector3 _previewPosition;
        private static Vector3 _previewNormal;

        /// <summary>Shows a short expanding ring at the final placement point.</summary>
        public static void PlayPlacementPulse(Vector3 position, Vector3 normal)
        {
            _placementPosition = position;
            _placementNormal = GetValidNormal(normal);
            _placementStartedAt = EditorApplication.timeSinceStartup;
            SceneView.RepaintAll();
        }

        /// <summary>Updates the visual magnet between an unsnapped point and its snap target.</summary>
        public static void UpdateSnapMagnet(Vector3 source, Vector3 target, Vector3 normal)
        {
            if ((source - target).sqrMagnitude <= MinimumSnapDistanceSqr)
            {
                _snapStartedAt = -1d;
                return;
            }

            double time = EditorApplication.timeSinceStartup;
            bool targetChanged = (_snapTarget - target).sqrMagnitude > MinimumSnapDistanceSqr;
            bool needsRestart = _snapStartedAt < 0d || time - _snapStartedAt >= SnapDuration;

            _snapSource = source;
            _snapTarget = target;
            _snapNormal = GetValidNormal(normal);

            if (targetChanged || needsRestart) _snapStartedAt = time;
            SceneView.RepaintAll();
        }

        /// <summary>Starts a subtle pop for a newly created or changed precision preview.</summary>
        public static void PlayPrecisionPreviewPop()
        {
            _previewStartedAt = EditorApplication.timeSinceStartup;
            SceneView.RepaintAll();
        }

        /// <summary>Provides the temporary precision-preview scale multiplier.</summary>
        public static float GetPrecisionPreviewScaleMultiplier()
        {
            float progress = GetProgress(_previewStartedAt, PreviewDuration);
            if (progress < 0f) return 1f;
            return Mathf.Lerp(0.86f, 1f, Mathf.SmoothStep(0f, 1f, progress));
        }

        /// <summary>Updates the precision-preview effect position without starting a new animation.</summary>
        public static void UpdatePrecisionPreviewPosition(Vector3 position, Vector3 normal)
        {
            _previewPosition = position;
            _previewNormal = GetValidNormal(normal);
        }

        /// <summary>Draws active feedback and keeps repainting only for its short lifetime.</summary>
        public static void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;

            double time = EditorApplication.timeSinceStartup;
            Color previousColor = Handles.color;
            CompareFunction previousZTest = Handles.zTest;
            Handles.zTest = CompareFunction.LessEqual;

            bool isAnimating = DrawPlacementPulse(time);
            isAnimating |= DrawSnapMagnet(time);
            isAnimating |= DrawPreviewPop(time);

            Handles.color = previousColor;
            Handles.zTest = previousZTest;

            if (isAnimating) SceneView.RepaintAll();
        }

        private static bool DrawPlacementPulse(double time)
        {
            float progress = GetProgress(_placementStartedAt, PlacementDuration, time);
            if (progress < 0f) return false;

            Color color = PlacementColor;
            color.a *= 1f - progress;
            Handles.color = color;
            Handles.DrawWireDisc(_placementPosition, _placementNormal, Mathf.Lerp(0.12f, 0.7f, progress), 2.5f);
            return true;
        }

        private static bool DrawSnapMagnet(double time)
        {
            float progress = GetProgress(_snapStartedAt, SnapDuration, time);
            if (progress < 0f) return false;

            float easedProgress = Mathf.SmoothStep(0f, 1f, progress);
            Vector3 magnetPosition = Vector3.Lerp(_snapSource, _snapTarget, easedProgress);
            Color color = SnapColor;
            color.a *= 1f - progress * 0.35f;
            Handles.color = color;
            Handles.DrawDottedLine(_snapSource, _snapTarget, 3f);
            Handles.DrawSolidDisc(magnetPosition, _snapNormal, Mathf.Lerp(0.11f, 0.055f, progress));
            Handles.DrawWireDisc(_snapTarget, _snapNormal, Mathf.Lerp(0.16f, 0.07f, progress), 2f);
            return true;
        }

        private static bool DrawPreviewPop(double time)
        {
            float progress = GetProgress(_previewStartedAt, PreviewDuration, time);
            if (progress < 0f) return false;

            Color color = PreviewColor;
            color.a *= 1f - progress;
            Handles.color = color;
            Handles.DrawWireDisc(_previewPosition, _previewNormal, Mathf.Lerp(0.16f, 0.48f, progress), 2f);
            return true;
        }

        private static float GetProgress(double startedAt, float duration)
        {
            return GetProgress(startedAt, duration, EditorApplication.timeSinceStartup);
        }

        private static float GetProgress(double startedAt, float duration, double time)
        {
            if (startedAt < 0d) return -1f;
            float progress = (float)((time - startedAt) / duration);
            return progress >= 1f ? -1f : Mathf.Clamp01(progress);
        }

        private static Vector3 GetValidNormal(Vector3 normal)
        {
            return normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
        }
    }
}