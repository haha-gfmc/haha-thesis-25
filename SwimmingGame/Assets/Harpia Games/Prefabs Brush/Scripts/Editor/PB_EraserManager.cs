using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Slider = UnityEngine.UIElements.Slider;
#if UNITY_6000_5_OR_NEWER
using MaskField = UnityEngine.UIElements.MaskField;
#else
using MaskField = UnityEditor.UIElements.MaskField;
#endif
using VisualElement = UnityEngine.UIElements.VisualElement;
using LayerMaskField = UnityEditor.UIElements.LayerMaskField;

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PbEraserManager
    {
        public static Slider eraserRadiusSlider;
        public static Slider eraserClippingRadiusSlider;
        public static Slider eraserDeleteChanceSlider;
        public static LayerMaskField eraserMask;
        public static MaskField eraserTagMask;

        private static List<string> _currentEraserTagsSelected;
        private static VisualElement _eraseModePanel;

        //Tracks objects that failed the delete-chance roll this stroke, so they are not re-rolled.
        private static readonly HashSet<ulong> StrokeSurvivors = new();
        private static RaycastHit Hit => PrefabBrush.instance.lastHitInfo;

        private static SerializedObject SerializedObject => PrefabBrush.instance._serializedObject;

        public static void Init(VisualElement root)
        {
            _eraseModePanel = root.Q<VisualElement>("erase-mode");

            eraserRadiusSlider = _eraseModePanel.Find<Slider>("eraser-radius-slider", PrefabBrushTemplate.EraserSize);
            eraserRadiusSlider.RegisterFocusEvents_PB();
            PB_EditorInputSliderMinMax.LoadSliderMinMaxValues(eraserRadiusSlider, "eraser-radius");
            eraserRadiusSlider.AddManipulator(new ContextualMenuManipulator(evt => { evt.menu.AppendAction("Set Range Values", _ => PB_EditorInputSliderMinMax.Show("Update Slider Range", eraserRadiusSlider, "eraser-radius"), DropdownMenuAction.AlwaysEnabled); }));
            eraserRadiusSlider.SetActive(false);
            eraserRadiusSlider.RegisterValueChangedCallback(OnEraseRadiusSliderValueChange);

            eraserClippingRadiusSlider = _eraseModePanel.Find<Slider>("eraser-radius-clipping-slider", PrefabBrushTemplate.EraserClipping);
            eraserClippingRadiusSlider.RegisterFocusEvents_PB();
            eraserClippingRadiusSlider.SetActive(false);
            eraserClippingRadiusSlider.RegisterValueChangedCallback(OnEraseRadiusSliderValueChange);
            eraserClippingRadiusSlider.tooltip = "Eraser precision: 1 needs the object fully inside; 0 erases any overlap. Default is 0";

            eraserDeleteChanceSlider = _eraseModePanel.Find<Slider>("eraser-delete-chance-slider", PrefabBrushTemplate.EraserDeleteChance);
            eraserDeleteChanceSlider.RegisterFocusEvents_PB();
            eraserDeleteChanceSlider.SetActive(false);
            eraserDeleteChanceSlider.tooltip = "Deletion probability: 1 all (default), 0.5 half, 0 none. Rolled once per stroke.";

            eraserMask = _eraseModePanel.Find<LayerMaskField>("erase-mask", PrefabBrushTemplate.EraserMask);
            eraserMask.RegisterCallback<ChangeEvent<int>>(OnEraserLayerMaskChanged);
            eraserMask.SetValueWithoutNotify(-1);

            eraserTagMask = _eraseModePanel.Find<MaskField>("eraser-tag-mask", PrefabBrushTemplate.EraserTagMask);
            eraserTagMask.RegisterCallback<ChangeEvent<int>>(OnEraserTagMaskChanged);
            eraserTagMask.SetValueWithoutNotify(-1);

            eraserTagMask.choices = PrefabBrushTool.GetTagsChoices();
        }

        private static void OnEraserLayerMaskChanged(ChangeEvent<int> evt)
        {
            PrefabBrush.instance._warningManager.RemoveWarning(PbWarnings.WarningType.RaycastLayerNone);
            PrefabBrush.instance._warningManager.RemoveWarning(PbWarnings.WarningType.RaycastLayerNoneDelete);

            if (evt.newValue == 0) PrefabBrush.instance._warningManager.ShowWarning(PbWarnings.WarningType.RaycastLayerNoneDelete, null);

#if HARPIA_DEBUG
            Debug.Log($"[Prefab Brush] OnEraserLayerMaskChanged - {evt.newValue}");
#endif

            OnFocus();
        }

        private static void OnEraseRadiusSliderValueChange(ChangeEvent<float> evt)
        {
#if HARPIA_DEBUG
            Debug.Log("[Prefab Brush] OnEraseRadiusSliderValueChange");
#endif
            PrefabBrushObject.SetClippingSize(1 - eraserClippingRadiusSlider.value, false);
        }

        private static void OnEraserTagMaskChanged(ChangeEvent<int> evt)
        {
            OnFocus();

#if HARPIA_DEBUG
            Debug.Log($"Eraser Tag selected {string.Join(", ", _currentEraserTagsSelected)}");
#endif
        }

        public static void Eraser(RaycastHit point, float radius)
        {
            PrefabBrushObject[] list = PrefabBrushObject.GetBrushObjects();

            NativeArray<float> inObjectsRadius = new(list.Length, Allocator.TempJob);
            NativeArray<Vector3> inPositions = new(list.Length, Allocator.TempJob);
            NativeArray<float> inClippingTolerances = new(list.Length, Allocator.TempJob);
            NativeArray<bool> inIsErasable = new(list.Length, Allocator.TempJob);
            NativeArray<int> inObjMask = new(list.Length, Allocator.TempJob);
            NativeArray<bool> outResults = new(list.Length, Allocator.TempJob);

            for (int i = 0; i < list.Length; i++)
            {
                PrefabBrushObject brushObject = list[i];
                if (brushObject == null)
                {
                    inIsErasable[i] = false;
                    continue;
                }

                inObjectsRadius[i] = brushObject.GetBoundsRadius();
                inPositions[i] = brushObject.transform.position;
                inClippingTolerances[i] = 1 - eraserClippingRadiusSlider.value;
                inIsErasable[i] = brushObject.erasable;
                inObjMask[i] = brushObject.gameObject.layer;
            }

            //Create the job
            EraserJob job = new()
            {
                eraserRadius = radius,
                eraseMask = eraserMask.value,
                eraserPosition = point.point,

                inObjectsRadius = inObjectsRadius,
                inPositions = inPositions,
                inClippingTolerances = inClippingTolerances,
                inIsErasable = inIsErasable,
                inObjMask = inObjMask,

                outResults = outResults
            };

            //Run the job
            JobHandle handle = job.Schedule(list.Length, 64);
            handle.Complete();

            //Dispose
            inObjectsRadius.Dispose();
            inPositions.Dispose();
            inClippingTolerances.Dispose();
            inIsErasable.Dispose();
            inObjMask.Dispose();

            //Process results
            bool currentEraserTagsNotNull = _currentEraserTagsSelected != null;
            float deleteChance = eraserDeleteChanceSlider != null ? eraserDeleteChanceSlider.value : 1f;
            bool useChance = deleteChance < 1f;

            for (int index = 0; index < list.Length; index++)
            {
                if (!outResults[index]) continue;

                PrefabBrushObject brushObject = list[index];
                GameObject objectToEraser = brushObject.gameObject;

                //Check if the tag mask is valid
                if (currentEraserTagsNotNull && !_currentEraserTagsSelected.Contains(objectToEraser.tag)) continue;

                //Delete-chance roll: each object is evaluated only once per erase stroke.
                if (useChance)
                {
                    ulong id = PrefabBrush.GetObjectID(objectToEraser);
                    if (StrokeSurvivors.Contains(id)) continue;

                    if (Random.value > deleteChance)
                    {
                        StrokeSurvivors.Add(id);
                        continue;
                    }
                }

                PB_UndoManager.DestroyAndRegister(objectToEraser);
            }

            outResults.Dispose();
        }

        /// <summary>
        ///     Clears the per-stroke delete-chance memory. Call on mouse down for a fresh roll.
        /// </summary>
        public static void ResetStroke()
        {
            StrokeSurvivors.Clear();
        }

        public static void DrawCircleEraser(RaycastHit hitInfo, float radius)
        {
            Handles.color = PrefabBrush.instance.advancedSettings.eraserColor.value;
            Handles.DrawSolidDisc(hitInfo.point, hitInfo.normal, radius);

            Handles.color = new Color(0f, 0f, 0f, 0.39f);
            Handles.DrawWireDisc(hitInfo.point, hitInfo.normal, radius, 5f);
            Handles.DrawLine(hitInfo.point, hitInfo.point + hitInfo.normal * radius / 2f, 2f);

            Handles.DrawWireArc(hitInfo.point, hitInfo.normal, Vector3.up, 360f, radius);

            if (!PrefabBrush.instance.showBoundsToggle.value) return;
            float d = Vector3.Distance(hitInfo.point, PrefabBrush.instance.sceneCamera.transform.position) + 2f;
            PrefabBrushObject.DrawBoundsCircles(hitInfo.point, d, eraserRadiusSlider.value, false);
        }

        public static void AddShortcuts()
        {
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.increaseRadius);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.decreaseRadius);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.changeMode);
        }

        public static void IncreaseRadius(float val)
        {
            float newValue = eraserRadiusSlider.value;
            newValue += newValue * val;
            Slider s = PrefabBrush.instance.brushRadiusSlider;
            newValue = Mathf.Clamp(newValue, s.lowValue, s.highValue);
            eraserRadiusSlider.value = newValue;
            PbHandlesExtension.WriteTempText("Eraser Radius: " + PrefabBrushTool.GetStringFormat(newValue), Hit, Color.white);
        }

        public static bool IsOnEraseMode()
        {
            return PrefabBrush.instance.GetPaintMode() == PrefabBrush.PaintMode.Eraser;
        }

        public static void ToggleUI(bool onEraserMode)
        {
            eraserRadiusSlider.SetActive(onEraserMode);
            _eraseModePanel.SetActive(onEraserMode);
            eraserClippingRadiusSlider.SetActive(onEraserMode);
            eraserDeleteChanceSlider.SetActive(onEraserMode);
        }

        public static void OnFocus()
        {
            if (eraserMask != null)
            {
                eraserMask.SetBackgroundColor(eraserMask.value != 0 ? Color.clear : PrefabBrush.errorColorBG);
                _currentEraserTagsSelected = eraserTagMask.GetSelectedChoices();
                eraserTagMask.SetBackgroundColor(_currentEraserTagsSelected.Count > 0 ? Color.clear : PrefabBrush.errorColorBG);
            }
        }
    }

    [BurstCompile]
    internal struct EraserJob : IJobParallelFor
    {
        [ReadOnly]
        public float eraserRadius;

        [ReadOnly]
        public int eraseMask;

        [ReadOnly]
        public Vector3 eraserPosition;

        [ReadOnly]
        public NativeArray<float> inObjectsRadius;

        //[ReadOnly]
        //public NativeArray<int> inObjectsTag;

        [ReadOnly]
        public NativeArray<Vector3> inPositions;

        [ReadOnly]
        public NativeArray<float> inClippingTolerances;

        public NativeArray<bool> inIsErasable;
        public NativeArray<int> inObjMask;

        [WriteOnly]
        public NativeArray<bool> outResults;

        public void Execute(int index)
        {
            if (!inIsErasable[index])
            {
                outResults[index] = false;
                return;
            }

            //Mask Check
            bool isInMask = eraseMask == (eraseMask | (1 << inObjMask[index]));
            if (!isInMask)
            {
                outResults[index] = false;
                return;
            }

            //Radius check
            float radius = inObjectsRadius[index];
            float clippingTolerance = inClippingTolerances[index];
            outResults[index] = Intersects(eraserPosition, eraserRadius, inPositions[index], radius, clippingTolerance);
        }

        /// <param name="clippingTollerance">0 to 1, where 1 is no tolerance</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool Intersects(Vector3 p1, float r1, Vector3 p2, float r2, float clippingTolerance)
        {
            float sum = (r1 + r2) * clippingTolerance;
            float radiusSumSqr = sum * sum;
            return (p1 - p2).sqrMagnitude < radiusSumSqr;
        }
    }
}