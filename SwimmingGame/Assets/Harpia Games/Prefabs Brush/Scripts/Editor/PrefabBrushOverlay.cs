using System;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEngine.UIElements;

namespace Harpia.PrefabBrush
{
    [Overlay(typeof(SceneView), "Prefab Brush")]
    public class PrefabBrushOverlay : Overlay
    {
        public const string OverlayId = "Prefab Brush";

        private PrefabBrush.PaintMode mode => PrefabBrush.instance.GetPaintMode();

        //Raised when the overlay is shown or hidden, to keep the window toggle in sync.
        public static event Action<bool> VisibilityChanged;

        public override void OnCreated()
        {
            displayedChanged += OnDisplayedChanged;
            Selection.selectionChanged += OnSelectionChanged;
        }

        public override void OnWillBeDestroyed()
        {
            displayedChanged -= OnDisplayedChanged;
            Selection.selectionChanged -= OnSelectionChanged;
        }

        private void OnDisplayedChanged(bool visible)
        {
            VisibilityChanged?.Invoke(visible);
        }

        private static void OnSelectionChanged()
        {
            SceneView.RepaintAll();
        }

        //Finds this overlay on the active Scene View, if any.
        private static bool TryGetOverlay(out Overlay overlay)
        {
            overlay = null;
            SceneView sv = SceneView.lastActiveSceneView;
            return sv != null && sv.TryGetOverlay(OverlayId, out overlay);
        }

        public static bool IsOverlayVisible()
        {
            return TryGetOverlay(out Overlay overlay) && overlay.displayed;
        }

        public static void SetOverlayVisible(bool visible)
        {
            if (TryGetOverlay(out Overlay overlay)) overlay.displayed = visible;
        }

        public override VisualElement CreatePanelContent()
        {
            IMGUIContainer guiContainer = new();
            guiContainer.onGUIHandler = OnGUI;

            return guiContainer;
        }

        private void OnGUI()
        {
            DrawArrangeChildrenButton();

            if (PrefabBrush.instance == null)
            {
                if (GUILayout.Button("Open Prefab Brush Window")) PrefabBrush.ShowWindow();

                return;
            }

            if (!PrefabBrushTool.isUsingTool)
            {
                EditorGUILayout.HelpBox("Prefab Brush Tool is not active.", MessageType.Info);
                return;
            }

            switch (mode)
            {
                case PrefabBrush.PaintMode.Precision:
                {
                    GUILayout.Label("Reset Free...", EditorStyles.boldLabel);
                    GUILayout.BeginHorizontal();

                    const float buttonWidth = 75f; // Set a fixed width for all buttons

                    if (GUILayout.Button("Rotation", GUILayout.Width(buttonWidth))) ResetRotation();

                    if (GUILayout.Button("Offset", GUILayout.Width(buttonWidth))) ResetOffset();

                    if (GUILayout.Button("Scale", GUILayout.Width(buttonWidth))) ResetScale();

                    GUILayout.EndHorizontal();

                    PbPrecisionModeManager.resetAfterPlace = GUILayout.Toggle(PbPrecisionModeManager.resetAfterPlace, "Reset Values After Placing");
                    break;
                }
                case PrefabBrush.PaintMode.Multiple:
                {
                    Slider slider = PrefabBrush.instance.brushRadiusSlider;
                    float newRadius = EditorGUILayout.Slider("Radius", slider.value, slider.lowValue, slider.highValue);
                    slider.SetValueWithoutNotify(newRadius);
                    break;
                }
                case PrefabBrush.PaintMode.Eraser:
                {
                    Slider slider = PbEraserManager.eraserRadiusSlider;
                    float newRadius = EditorGUILayout.Slider("Radius", slider.value, slider.lowValue, slider.highValue);
                    slider.SetValueWithoutNotify(newRadius);
                    break;
                }
                case PrefabBrush.PaintMode.Edit:
                {
                    Slider slider = PbEditModeManager.editRadiusSlider;
                    float newRadius = EditorGUILayout.Slider("Radius", slider.value, slider.lowValue, slider.highValue);
                    slider.SetValueWithoutNotify(newRadius);
                    break;
                }
            }
        }

        private static void DrawArrangeChildrenButton()
        {
            Transform selectedTransform = Selection.activeTransform;
            if (selectedTransform == null || Selection.transforms.Length != 1 || selectedTransform.childCount == 0) return;
            if (selectedTransform.TryGetComponent(out LODGroup _)) return;
            if (selectedTransform.TryGetComponent(out SkinnedMeshRenderer _)) return;
            if (!HasEnabledChildRenderer(selectedTransform)) return;

            if (GUILayout.Button($"Align Children of {selectedTransform.name}")) PbArrangeChildrenWindow.Open(selectedTransform);
        }

        private static bool HasEnabledChildRenderer(Transform parent)
        {
            for (int i = 0; i < parent.childCount; i++)
                if (HasEnabledRenderer(parent.GetChild(i)))
                    return true;

            return false;
        }

        private static bool HasEnabledRenderer(Transform transform)
        {
            if (transform.TryGetComponent(out Renderer renderer) && renderer.enabled && renderer.gameObject.activeInHierarchy) return true;

            for (int i = 0; i < transform.childCount; i++)
                if (HasEnabledRenderer(transform.GetChild(i)))
                    return true;

            return false;
        }

        private void ResetRotation()
        {
            PbPrecisionModeManager.ResetFreeRotation();
        }

        private void ResetOffset()
        {
            PbPrecisionModeManager.ResetFreeOffset();
        }

        private void ResetScale()
        {
            PbPrecisionModeManager.ResetFreeScale();
        }

        private static void ForceShowOverlay()
        {
            OverlayCanvas a = SceneView.lastActiveSceneView.overlayCanvas;

#if UNITY_6000_0_OR_NEWER
            a.overlaysEnabled = true;
#endif
        }
    }
}