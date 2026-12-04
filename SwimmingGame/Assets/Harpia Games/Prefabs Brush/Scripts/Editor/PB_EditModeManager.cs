using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Slider = UnityEngine.UIElements.Slider;
using Toggle = UnityEngine.UIElements.Toggle;
#if UNITY_6000_5_OR_NEWER
using MaskField = UnityEngine.UIElements.MaskField;
#else
using MaskField = UnityEditor.UIElements.MaskField;
#endif
using VisualElement = UnityEngine.UIElements.VisualElement;
using LayerMaskField = UnityEditor.UIElements.LayerMaskField;

namespace Harpia.PrefabBrush
{
    /// <summary>
    ///     Edit Mode: re-aligns already-placed PrefabBrushObjects to the Ground Layer using the configured offset.
    /// </summary>
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PbEditModeManager
    {
        public static Slider editRadiusSlider;
        public static LayerMaskField editMask;
        public static MaskField editTagMask;
        public static Toggle boundsSizeFilterToggle;
        public static FloatField boundsSizeFilterField;
        public static Toggle alignWithGroundToggle;
        public static LayerMaskField groundLayerMask;
        public static Toggle alignToNormalToggle;
        public static Vector3ModeElement offsetField;
        public static Vector3ModeElement moveField;
        public static Vector3ModeElement scaleField;
        public static Toggle scaleRelativeToggle;
        public static Vector3ModeElement rotationField;

        private static List<string> _currentEditTagsSelected;
        private static VisualElement _editModePanel;

        //Tracks objects edited this stroke, so each is aligned only once (important for random offsets).
        private static readonly HashSet<ulong> StrokeEditedObjects = new();
        private static int _undoGroup = -1;

        //Reused buffer of objects that pass all filters and are inside the brush radius.
        private static readonly List<PrefabBrushObject> EditableBuffer = new();

        private static readonly Color EditCircleColor = new(1f, 0.55f, 0f, 0.25f);
        private static readonly Color EditableBoundsColor = new(1f, 0f, 0f, 0.9f);
        private static RaycastHit Hit => PrefabBrush.instance.lastHitInfo;

        public static void Init(VisualElement root)
        {
            _editModePanel = root.Q<VisualElement>("edit-mode");

            editMask = _editModePanel.Find<LayerMaskField>("edit-mask", PrefabBrushTemplate.EditMask);
            editMask.RegisterCallback<ChangeEvent<int>>(OnEditLayerMaskChanged);
            editMask.SetValueWithoutNotify(-1);

            editTagMask = _editModePanel.Find<MaskField>("edit-tag-mask", PrefabBrushTemplate.EditTagMask);
            editTagMask.RegisterCallback<ChangeEvent<int>>(OnEditTagMaskChanged);
            editTagMask.SetValueWithoutNotify(-1);
            editTagMask.choices = PrefabBrushTool.GetTagsChoices();

            boundsSizeFilterToggle = _editModePanel.Find<Toggle>("edit-bounds-size-filter-toggle", PrefabBrushTemplate.EditUseBoundsSizeFilter);
            boundsSizeFilterToggle.RegisterValueChangedCallback(_ => UpdateUI());

            boundsSizeFilterField = _editModePanel.Find<FloatField>("edit-bounds-size-filter-field", PrefabBrushTemplate.EditBoundsSizeFilter);
            boundsSizeFilterField.RegisterFocusEvents_PB();

            editRadiusSlider = _editModePanel.Find<Slider>("edit-radius-slider", PrefabBrushTemplate.EditRadius);
            editRadiusSlider.RegisterFocusEvents_PB();
            PB_EditorInputSliderMinMax.LoadSliderMinMaxValues(editRadiusSlider, "edit-radius");
            editRadiusSlider.AddManipulator(new ContextualMenuManipulator(evt => { evt.menu.AppendAction("Set Range Values", _ => PB_EditorInputSliderMinMax.Show("Update Slider Range", editRadiusSlider, "edit-radius"), DropdownMenuAction.AlwaysEnabled); }));

            alignWithGroundToggle = _editModePanel.Find<Toggle>("edit-align-ground-toggle", PrefabBrushTemplate.EditAlignWithGround);
            alignWithGroundToggle.RegisterValueChangedCallback(_ => UpdateUI());

            groundLayerMask = _editModePanel.Find<LayerMaskField>("edit-ground-layer", PrefabBrushTemplate.EditGroundLayer);
            groundLayerMask.RegisterCallback<ChangeEvent<int>>(OnGroundLayerMaskChanged);
            groundLayerMask.SetValueWithoutNotify(-1);

            alignToNormalToggle = _editModePanel.Find<Toggle>("edit-align-normal-toggle", PrefabBrushTemplate.EditAlignToNormal);

            offsetField = new Vector3ModeElement(_editModePanel, "edit-offset-type", "edit-offset-fixed", "edit-offset-max", "edit-offset-min", "", false, PrefabBrushTemplate.EditOffsetMode, PrefabBrushTemplate.EditOffsetFixed, PrefabBrushTemplate.EditOffsetMax, PrefabBrushTemplate.EditOffsetMin, null, null, null);
            offsetField.RegisterFocusEvents();

            //Change Offset operation
            moveField = new Vector3ModeElement(_editModePanel, "edit-move-type", "edit-move-fixed", "edit-move-max", "edit-move-min", "edit-use-move-toggle", false, PrefabBrushTemplate.EditMoveMode, PrefabBrushTemplate.EditMoveFixed, PrefabBrushTemplate.EditMoveMax, PrefabBrushTemplate.EditMoveMin, PrefabBrushTemplate.EditUseMove, null, null);
            moveField.RegisterFocusEvents();

            //Change Size operation (supports Fixed, Random and Random Uniform, like paint mode)
            scaleField = new Vector3ModeElement(_editModePanel, "edit-scale-type", "edit-scale-fixed", "edit-scale-max", "edit-scale-min", "edit-use-scale-toggle", true, PrefabBrushTemplate.EditScaleMode, PrefabBrushTemplate.EditScaleFixed, PrefabBrushTemplate.EditScaleMax, PrefabBrushTemplate.EditScaleMin, PrefabBrushTemplate.EditUseScale, PrefabBrushTemplate.EditScaleMaxUniform, PrefabBrushTemplate.EditScaleMinUniform);
            scaleField.RegisterFocusEvents();

            scaleRelativeToggle = _editModePanel.Find<Toggle>("edit-scale-relative-toggle", PrefabBrushTemplate.EditScaleRelative);
            scaleField.useToggle.RegisterValueChangedCallback(_ => UpdateUI());

            //Rotate operation
            rotationField = new Vector3ModeElement(_editModePanel, "edit-rotation-type", "edit-rotation-fixed", "edit-rotation-max", "edit-rotation-min", "edit-use-rotation-toggle", false, PrefabBrushTemplate.EditRotationMode, PrefabBrushTemplate.EditRotationFixed, PrefabBrushTemplate.EditRotationMax, PrefabBrushTemplate.EditRotationMin, PrefabBrushTemplate.EditUseRotation, null, null);
            rotationField.RegisterFocusEvents();

            _editModePanel.SetActive(false);
        }

        private static void OnEditLayerMaskChanged(ChangeEvent<int> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[Prefab Brush] OnEditLayerMaskChanged - {evt.newValue}");
#endif
            OnFocus();
        }

        private static void OnGroundLayerMaskChanged(ChangeEvent<int> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[Prefab Brush] OnGroundLayerMaskChanged - {evt.newValue}");
#endif
            OnFocus();
        }

        private static void OnEditTagMaskChanged(ChangeEvent<int> evt)
        {
            OnFocus();
        }

        /// <summary>
        ///     Returns true if at least one edit operation is enabled.
        /// </summary>
        public static bool HasAnyOperationEnabled()
        {
            if (alignWithGroundToggle == null) return false;
            return alignWithGroundToggle.value || moveField.useToggle.value || scaleField.useToggle.value || rotationField.useToggle.value;
        }

        /// <summary>
        ///     Fills the buffer with placed objects passing all filters, using horizontal (XZ) distance.
        /// </summary>
        private static void CollectEditableObjects(RaycastHit brushHit, float radius)
        {
            EditableBuffer.Clear();

            PrefabBrushObject[] list = PrefabBrushObject.GetBrushObjects();
            if (list == null || list.Length == 0) return;

            float radiusSqr = radius * radius;
            int objectsMask = editMask.value;
            bool tagsNotNull = _currentEditTagsSelected != null;
            bool useBoundsFilter = boundsSizeFilterToggle.value;
            float minBoundsSize = boundsSizeFilterField.value;

            for (int i = 0; i < list.Length; i++)
            {
                PrefabBrushObject brushObject = list[i];
                if (brushObject == null) continue;

                GameObject go = brushObject.gameObject;

                //Layer mask check
                if (objectsMask != (objectsMask | (1 << go.layer))) continue;

                //Tag mask check
                if (tagsNotNull && !_currentEditTagsSelected.Contains(go.tag)) continue;

                //Horizontal distance check
                Vector3 pos = brushObject.transform.position;
                float dx = pos.x - brushHit.point.x;
                float dz = pos.z - brushHit.point.z;
                if (dx * dx + dz * dz > radiusSqr) continue;

                //Renderer bounds size check (largest dimension)
                if (useBoundsFilter)
                {
                    Vector3 size = brushObject.GetBounds().size;
                    float maxDimension = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                    if (maxDimension < minBoundsSize) continue;
                }

                EditableBuffer.Add(brushObject);
            }
        }

        /// <summary>
        ///     Edits objects in radius: Change Size, Rotate, Align With Ground, Change Offset (in order).
        /// </summary>
        public static void EditBrush(RaycastHit brushHit, float radius)
        {
            bool align = alignWithGroundToggle.value;
            bool useMove = moveField.useToggle.value;
            bool useScale = scaleField.useToggle.value;
            bool useRotation = rotationField.useToggle.value;
            if (!align && !useMove && !useScale && !useRotation) return;

            int groundMask = groundLayerMask.value;
            if (align && groundMask == 0) return;

            CollectEditableObjects(brushHit, radius);
            if (EditableBuffer.Count == 0) return;

            bool alignToNormal = alignToNormalToggle.value;

            for (int i = 0; i < EditableBuffer.Count; i++)
            {
                PrefabBrushObject brushObject = EditableBuffer[i];
                Transform t = brushObject.transform;

                //Only edit each object once per stroke
                ulong id = PrefabBrush.GetObjectID(brushObject.gameObject);
                if (StrokeEditedObjects.Contains(id)) continue;
                StrokeEditedObjects.Add(id);

                Undo.RecordObject(t, "Prefab Brush - Edit Mode");

                //Change Size
                if (useScale)
                {
                    Vector3 scaleValue = scaleField.GetValue(true, brushHit);

                    //Relative: multiplies the current scale regardless of original size
                    if (scaleRelativeToggle.value) t.localScale = Vector3.Scale(t.localScale, scaleValue);
                    else t.localScale = scaleValue;
                }

                //Rotate
                if (useRotation) t.rotation = Quaternion.Euler(rotationField.GetValue(true, brushHit));

                //Align With Ground
                if (align && TryGetGroundHit(brushObject, brushHit, groundMask, out RaycastHit groundHit))
                {
                    t.position = groundHit.point + offsetField.GetValue(true, groundHit);

                    if (alignToNormal) t.rotation = Quaternion.FromToRotation(t.up, groundHit.normal) * t.rotation;
                }

                //Change Offset (added to the current position)
                if (useMove) t.position += moveField.GetValue(true, brushHit);
            }
        }

        /// <summary>
        ///     Vertical raycast at the object's XZ against the ground layer; starts above bounds, ignores itself.
        /// </summary>
        private static bool TryGetGroundHit(PrefabBrushObject obj, RaycastHit brushHit, int groundMask, out RaycastHit groundHit)
        {
            Transform t = obj.transform;
            Vector3 pos = t.position;
            Bounds bounds = obj.GetBounds();

            float height = Mathf.Max(bounds.size.y, 1f);
            float topY = Mathf.Max(brushHit.point.y, Mathf.Max(bounds.max.y, pos.y));
            float startY = topY + height + 2f;
            float lowestY = Mathf.Min(pos.y, bounds.min.y);
            float maxDistance = startY - lowestY + height + 100f;

            Vector3 origin = new(pos.x, startY, pos.z);
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, maxDistance, groundMask, QueryTriggerInteraction.Ignore);

            groundHit = default;
            float closest = float.MaxValue;
            bool found = false;

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit h = hits[i];
                if (h.collider == null) continue;

                //Ignore the object itself (and its children)
                Transform hitTransform = h.collider.transform;
                if (hitTransform == t || hitTransform.IsChildOf(t)) continue;

                if (h.distance >= closest) continue;
                closest = h.distance;
                groundHit = h;
                found = true;
            }

            return found;
        }

        /// <summary>
        ///     Calls this when a new edit stroke begins (mouse down).
        /// </summary>
        public static void OnStrokeStart()
        {
            StrokeEditedObjects.Clear();
            Undo.IncrementCurrentGroup();
            _undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Prefab Brush - Edit Mode");
        }

        /// <summary>
        ///     Collapses all the edits of the stroke into a single undo operation (mouse up).
        /// </summary>
        public static void OnStrokeEnd()
        {
            if (_undoGroup < 0) return;
            Undo.CollapseUndoOperations(_undoGroup);
            _undoGroup = -1;
        }

        public static void DrawCircleEdit(RaycastHit hitInfo, float radius)
        {
            Handles.color = EditCircleColor;
            Handles.DrawSolidDisc(hitInfo.point, hitInfo.normal, radius);

            Handles.color = new Color(0f, 0f, 0f, 0.39f);
            Handles.DrawWireDisc(hitInfo.point, hitInfo.normal, radius, 5f);
            Handles.DrawLine(hitInfo.point, hitInfo.point + hitInfo.normal * radius / 2f, 2f);
            Handles.DrawWireArc(hitInfo.point, hitInfo.normal, Vector3.up, 360f, radius);

            DrawEditableBounds(hitInfo, radius);
        }

        /// <summary>
        ///     Draws red renderer bounds for every object the brush will edit.
        /// </summary>
        private static void DrawEditableBounds(RaycastHit hitInfo, float radius)
        {
            CollectEditableObjects(hitInfo, radius);
            if (EditableBuffer.Count == 0) return;

            Handles.color = EditableBoundsColor;
            for (int i = 0; i < EditableBuffer.Count; i++)
            {
                Bounds bounds = EditableBuffer[i].GetBounds();
                Handles.DrawWireCube(bounds.center, bounds.size);
            }
        }

        public static void AddShortcuts()
        {
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.increaseRadius);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.decreaseRadius);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.changeMode);
        }

        public static void IncreaseRadius(float val)
        {
            float newValue = editRadiusSlider.value;
            newValue += newValue * val;
            newValue = Mathf.Clamp(newValue, editRadiusSlider.lowValue, editRadiusSlider.highValue);
            editRadiusSlider.value = newValue;
            PbHandlesExtension.WriteTempText("Edit Radius: " + PrefabBrushTool.GetStringFormat(newValue), Hit, Color.white);
        }

        public static bool IsOnEditMode()
        {
            return PrefabBrush.instance.GetPaintMode() == PrefabBrush.PaintMode.Edit;
        }

        public static void ToggleUI(bool onEditMode)
        {
            _editModePanel.SetActive(onEditMode);
            if (onEditMode) UpdateUI();
        }

        public static void UpdateUI()
        {
            if (offsetField == null) return;

            moveField.UpdateUIVec3Element();
            scaleField.UpdateUIVec3Element();
            rotationField.UpdateUIVec3Element();

            //The bounds size field is only relevant while the filter is enabled
            boundsSizeFilterField.SetActive(boundsSizeFilterToggle.value);

            //The relative toggle is only relevant while Change Size is enabled
            scaleRelativeToggle.SetActive(scaleField.useToggle.value);

            //Hide the ground variables when Align With Ground is disabled
            bool align = alignWithGroundToggle.value;
            groundLayerMask.SetActive(align);
            alignToNormalToggle.SetActive(align);
            offsetField.SetActive(align);
        }

        public static void OnFocus()
        {
            if (editMask == null) return;

            editMask.SetBackgroundColor(editMask.value != 0 ? Color.clear : PrefabBrush.errorColorBG);
            groundLayerMask.SetBackgroundColor(groundLayerMask.value != 0 ? Color.clear : PrefabBrush.errorColorBG);
            _currentEditTagsSelected = editTagMask.GetSelectedChoices();
            editTagMask.SetBackgroundColor(_currentEditTagsSelected.Count > 0 ? Color.clear : PrefabBrush.errorColorBG);
        }
    }
}