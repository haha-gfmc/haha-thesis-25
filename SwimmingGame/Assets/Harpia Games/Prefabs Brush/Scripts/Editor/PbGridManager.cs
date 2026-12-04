using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Slider = UnityEngine.UIElements.Slider;
using VisualElement = UnityEngine.UIElements.VisualElement;

namespace Harpia.PrefabBrush
{
    public class PbGridManager
    {
        private readonly VisualElement _gridSnapSection;
        internal readonly Vector2Field gridOffsetField;
        internal readonly Slider gridRotation;
        internal readonly FloatField gridSnapValueField;

        public PbGridManager(VisualElement root)
        {
            _gridSnapSection = root.Q<VisualElement>("grid-snapping-section");

            gridSnapValueField = _gridSnapSection.Find<FloatField>("grid-snap-value", PrefabBrushTemplate.GridSnapValue);
            gridSnapValueField.RegisterFocusEvents_PB();
            gridSnapValueField.SetMinValue(0.01f);

            gridOffsetField = _gridSnapSection.Find<Vector2Field>("grid-offset", PrefabBrushTemplate.GridOffset);
            gridOffsetField.RegisterFocusEvents_PB();
            gridOffsetField.RegisterValueChangedCallback(OnGridOffsetChanged);

            gridRotation = _gridSnapSection.Find<Slider>("grid-snap-rotation", PrefabBrushTemplate.GridRotation);
            gridRotation.tooltip = "The rotation angle applied to the grid.";
            gridRotation.RegisterFocusEvents_PB();
            gridRotation.lowValue = 0;
            gridRotation.highValue = 180;
        }

        private float Rotation => gridRotation.value;
        private float GridSpacing => gridSnapValueField.value;
        private Vector2 Offset => gridOffsetField.value;

        public Vector3 GetPointOnGrid(Vector3 refPoint, bool reAddOffset, bool ceil)
        {
            Vector3 center = Vector3.zero;
            Quaternion rotationQuat = Quaternion.Euler(0, Rotation, 0);

            Vector3 forward = rotationQuat * Vector3.forward;
            Vector3 right = rotationQuat * Vector3.right;

            // Calculate the closest point on the forward axis
            Vector3 pointToGridForward = ClosesPointOnLine(refPoint, center, forward);
            float distanceForward = Vector3.Distance(center, pointToGridForward);

            if (!ceil) distanceForward = Mathf.Ceil(distanceForward / GridSpacing) * GridSpacing;
            else distanceForward = Mathf.Round(distanceForward / GridSpacing) * GridSpacing;

            Vector3 crossForward = Vector3.Cross(forward, refPoint - center);
            float forwardMultiplier = crossForward.y > 0 ? 1 : -1;

            // Calculate the closest point on the right axis
            Vector3 pointToGridRight = ClosesPointOnLine(refPoint, center, right);
            float distanceRight = Vector3.Distance(center, pointToGridRight);

            if (!ceil) distanceRight = Mathf.Floor(distanceRight / GridSpacing) * GridSpacing;
            else distanceRight = Mathf.Round(distanceRight / GridSpacing) * GridSpacing;

            Vector3 crossRight = Vector3.Cross(right, refPoint - center);
            float rightMultiplier = crossRight.y < 0 ? 1 : -1;

            // Calculate the final point on the grid
            Vector3 finalPointForward = center + forward * ((distanceForward + Offset.y) * rightMultiplier);
            Vector3 retPoint = finalPointForward + right * (distanceRight * forwardMultiplier);

            if (reAddOffset) retPoint += rotationQuat * new Vector3(Offset.x, 0, Offset.y);

            // Maintain the original Y coordinate
            retPoint.y = refPoint.y;
            return retPoint;

            // Helper method to find the closest point on a line
            Vector3 ClosesPointOnLine(Vector3 refPoint, Vector3 lineCenter, Vector3 lineDir)
            {
                Vector3 centerToRef = refPoint - lineCenter;
                float projectionLength = Vector3.Dot(centerToRef, lineDir);
                return lineCenter + lineDir * projectionLength;
            }
        }

        private void OnGridOffsetChanged(ChangeEvent<Vector2> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PB_SnappingManager)}] Grid offset changed");
#endif
            float size = gridSnapValueField.value;
            Vector2 v = evt.newValue;
            v.x = Mathf.Clamp(v.x, 0, size);
            v.y = Mathf.Clamp(v.y, 0, size);
            gridOffsetField.SetValueWithoutNotify(v);
        }

        public void UpdateUI(bool canUseGrid, bool isUsingGrid)
        {
            _gridSnapSection.SetActive(canUseGrid && isUsingGrid);
            if (gridSnapValueField.value <= 0) gridSnapValueField.SetValueWithoutNotify(0.1f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 GetGridOffsetVector()
        {
            return new Vector3(gridOffsetField.value.x, 0, gridOffsetField.value.y);
        }

        public void DrawGrid(RaycastHit hitInfo, bool forceDraw, bool canUseGrid, bool isUsingGrid)
        {
            switch (forceDraw)
            {
                case false when !canUseGrid:
                case false when !isUsingGrid:
                    return;
            }

            float gridSpacing = GridSpacing;
            if (gridSpacing <= 0.0001f) return;

            Vector2 offset = Offset;
            Quaternion rotationQuat = Quaternion.Euler(0, Rotation, 0); // Rotation around the Y-axis
            Vector3 right = rotationQuat * Vector3.right;
            Vector3 forward = rotationQuat * Vector3.forward;

            //Snap point at the center of the grid.
            Vector3 center = GetPointOnGrid(hitInfo.point, false, false);
            center.y = hitInfo.point.y;

            Color gridColor = PrefabBrush.instance.advancedSettings.gridColor.value;
            CompareFunction occluded = CompareFunction.Greater;
            CompareFunction visible = CompareFunction.LessEqual;

            //Center marker.
            Handles.zTest = visible;
            Handles.color = Color.white;
            Handles.DrawWireDisc(center, Vector3.up, gridSpacing * 0.06f);

            const int halfLines = 12; // grid extends this many cells from the center
            const float lineWidth = 2f; // anti-aliased line width, in pixels
            float radius = gridSpacing * halfLines; // grid is drawn as a soft disc of this radius
            float radiusSqr = radius * radius;

            //Two families of parallel lines (one along each grid axis). Each line is a single
            //anti-aliased polyline clipped to the disc, faded out towards the edge. Using
            //DrawAAPolyLine keeps the look crisp and identical across Built-in, URP and HDRP,
            //and is far cheaper than drawing a dot at every intersection.
            for (int axis = 0; axis < 2; axis++)
            {
                Vector3 lineDir = axis == 0 ? right : forward; // direction each line runs
                Vector3 stepDir = axis == 0 ? forward : right; // direction we step between lines
                float stepOffset = axis == 0 ? offset.y : offset.x;

                for (int i = -halfLines; i <= halfLines; i++)
                {
                    float perp = i * gridSpacing + stepOffset; // signed distance from the center line
                    if (perp * perp >= radiusSqr) continue; // this line never reaches the disc

                    float halfChord = Mathf.Sqrt(radiusSqr - perp * perp);

                    //Fade lines out towards the edge of the disc for a soft falloff.
                    float fade = Mathf.Clamp01(1f - Mathf.Abs(perp) / radius);
                    fade *= fade;

                    Vector3 lineCenter = center + stepDir * perp;
                    Vector3 p0 = lineCenter - lineDir * halfChord;
                    Vector3 p1 = lineCenter + lineDir * halfChord;
                    p0.y = center.y;
                    p1.y = center.y;

                    //Faint pass for the part hidden behind geometry.
                    Handles.zTest = occluded;
                    Handles.color = new Color(gridColor.r, gridColor.g, gridColor.b, gridColor.a * fade * 0.15f);
                    Handles.DrawAAPolyLine(lineWidth, p0, p1);

                    //Solid pass for the visible part.
                    Handles.zTest = visible;
                    Handles.color = new Color(gridColor.r, gridColor.g, gridColor.b, gridColor.a * fade);
                    Handles.DrawAAPolyLine(lineWidth, p0, p1);
                }
            }

            //Circles at every grid intersection (the snap points), faded with distance and
            //clipped to the same disc as the lines.
            float dotRadius = gridSpacing * 0.09f;
            for (int ix = -halfLines; ix <= halfLines; ix++)
            for (int iz = -halfLines; iz <= halfLines; iz++)
            {
                Vector3 local = new(ix * gridSpacing + offset.x, 0f, iz * gridSpacing + offset.y);
                Vector3 worldPos = center + rotationQuat * local;
                worldPos.y = center.y;

                float distSqr = (worldPos - center).sqrMagnitude;
                if (distSqr > radiusSqr) continue;

                float fade = Mathf.Clamp01(1f - Mathf.Sqrt(distSqr) / radius);
                fade *= fade;

                //Faint pass behind geometry.
                Handles.zTest = occluded;
                Handles.color = new Color(gridColor.r, gridColor.g, gridColor.b, gridColor.a * fade * 0.15f);
                Handles.DrawSolidDisc(worldPos, Vector3.up, dotRadius);

                //Solid pass in front.
                Handles.zTest = visible;
                Handles.color = new Color(gridColor.r, gridColor.g, gridColor.b, gridColor.a * fade);
                Handles.DrawSolidDisc(worldPos, Vector3.up, dotRadius);
            }

            Handles.zTest = visible;
        }

        public void LoadTemplate(PrefabBrushTemplate lastLoadedTemplate)
        {
            gridRotation.SetValueWithoutNotify(lastLoadedTemplate.gridRotation);
            gridSnapValueField.SetValueWithoutNotify(lastLoadedTemplate.gridSnapValue);
            gridOffsetField.SetValueWithoutNotify(lastLoadedTemplate.gridOffset);
        }
    }
}