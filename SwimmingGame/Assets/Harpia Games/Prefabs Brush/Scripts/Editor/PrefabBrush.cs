//Available on the asset store at
//https://assetstore.unity.com/packages/tools/utilities/prefab-brush-easy-object-placement-tool-260560?aid=1100lACye&utm_campaign=unity_affiliate&utm_medium=affiliate&utm_source=partnerize-linkmaker
//Harpia Games Studio - 2026
// Copyright (c) Harpia Games. All rights reserved.

#define UNITY_DISABLE_API_UPDATER

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.EditorTools;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UIElements;
using static Harpia.PrefabBrush.PrefabBrush;
using LayerField = UnityEditor.UIElements.LayerField;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;
using Label = UnityEngine.UIElements.Label;
using Button = UnityEngine.UIElements.Button;
using Slider = UnityEngine.UIElements.Slider;
using Toggle = UnityEngine.UIElements.Toggle;
using TextField = UnityEngine.UIElements.TextField;
using ColorField = UnityEditor.UIElements.ColorField;
using ObjectField = UnityEditor.UIElements.ObjectField;
using MinMaxSlider = UnityEngine.UIElements.MinMaxSlider;
using VisualElement = UnityEngine.UIElements.VisualElement;
using DropdownField = UnityEngine.UIElements.DropdownField;
using LayerMaskField = UnityEditor.UIElements.LayerMaskField;
using ClickEvent = UnityEngine.UIElements.ClickEvent;
using DragEnterEvent = UnityEngine.UIElements.DragEnterEvent;
using DragLeaveEvent = UnityEngine.UIElements.DragLeaveEvent;
using DragExitedEvent = UnityEngine.UIElements.DragExitedEvent;
using Foldout = UnityEngine.UIElements.Foldout;
using Application = UnityEngine.Application;

#if UNITY_6000_5_OR_NEWER
using MaskField = UnityEngine.UIElements.MaskField;
#else
using MaskField = UnityEditor.UIElements.MaskField;
#endif

#if UNITY_2022_1_OR_NEWER
using Vector3Field = UnityEngine.UIElements.Vector3Field;
using DefaultEnumField = UnityEngine.UIElements.EnumField;
using FloatField = UnityEngine.UIElements.FloatField;

#else
using UnityEditor.UIElements;
using DefaultEnumField = UnityEditor.UIElements.EnumField; // This works in 2021.3
//using DefaultEnumField = UnityEngine.UIElements.EnumField;
#endif

// ReSharper disable ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator

// ReSharper disable CheckNamespace
// ReSharper disable InconsistentNaming
// ReSharper disable CoVariantArrayConversion
// ReSharper disable LoopCanBeConvertedToQuery
// ReSharper disable PossibleNullReferenceException
// ReSharper disable Unity.InstantiateWithoutParent
// ReSharper disable CompareOfFloatsByEqualityOperator
// ReSharper disable ConvertIfStatementToReturnStatement
// ReSharper disable Unity.PerformanceCriticalCodeInvocation
// ReSharper disable ConvertIfStatementToConditionalTernaryExpression
// ReSharper disable ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    [SuppressMessage("Domain reload", "UDR0004:Domain Reload Analyzer")]
    public class PrefabBrush : EditorWindow
    {
        //Cached folder of THIS assembly's PrefabBrush script, used to resolve the .uxml files
        //that ship next to it. Prevents a duplicate copy of Prefab Brush elsewhere in the
        //project from shadowing the correct layout (FindAssets matches by name project-wide).
        private static string _ownScriptFolder;

        private static readonly List<PbPrefabUI> _randomPrefabCandidates = new();

        private void OnPrecisionModeRotationAngleChanged(ChangeEvent<float> evt)
        {
            //Values below the minimum only come from uninitialized/old data - fall back to the default
            float v = evt.newValue < 0.01f ? 15f : Mathf.Clamp(evt.newValue, 0.01f, 180);
            if (Mathf.Approximately(v, evt.newValue)) return;

            precisionModeRotationAngle.SetValueWithoutNotify(v);
            _serializedObject.FindProperty(PrefabBrushTemplate.PrecisionModeRotationAngle).floatValue = v;
            _serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private void OnShowBrushGuideLinesChanged(ChangeEvent<bool> evt)
        {
            UpdateUITool();
        }

        private void OnUseAngleLimitsChanged(ChangeEvent<bool> evt)
        {
            UpdateUITool();
        }

        private void OnClippingToleranceChanged(ChangeEvent<float> evt)
        {
#if HARPIA_DEBUG
            Debug.Log("OnClippingToleranceChanged", this);
#endif
            PrefabBrushObject.SetClippingSize(1 - clippingToleranceSlider.value, true);
        }

        private void OnParentModeChanged(ChangeEvent<Enum> evt)
        {
            ParentMode newValue = (ParentMode)evt.newValue;
            RaycastMode raycastMode = GetRaycastMode();
            if (newValue == ParentMode.Hit_Surface_Object && raycastMode == RaycastMode.Mesh)
            {
                ParentMode oldValue = (ParentMode)evt.previousValue;
                DisplayError("Parenting to hit surface object is not supported when using Mesh Raycast Mode Yet." + "Please use the physical collider raycast mode in order to parent objects to hit surface" + $"\n\nChanging back to {oldValue}");
                parentModeDropdown.SetValueWithoutNotify(oldValue);
            }

            UpdateUITool();
        }

        //Forwards the visible "Use Mode" proxy dropdown (Multiple/Precision) to the internal
        //paintModeDropdown, which drives the actual mode state machine.
        private void OnBrushModeDropdownChanged(ChangeEvent<Enum> evt)
        {
            if (evt?.newValue == null) return;
            paintModeDropdown.value = (PaintMode)(int)(BrushMode)evt.newValue;
        }

        private void OnModeChanged(ChangeEvent<Enum> evt)
        {
            if (evt == null) return;
            PaintMode newMode = (PaintMode)evt.newValue;
#if HARPIA_DEBUG
            Debug.Log($"[Prefab Brush] Mode Changed to {newMode}");
#endif

            PB_ModularShortcuts.Dispose();
            PbPrecisionModeManager.DisposePrecisionMode();
            PrefabBrushObject.Dispose();
            PbAttractorManager.Dispose();
            PbTerrainHandler.Dispose();

            PbTerrainHandler.UpdateUI();
            //new mode
            if (newMode == PaintMode.Precision)
            {
                PbPrefabUI.SelectFirst();
                PbPrecisionModeManager.DisposePrecisionMode();
                PbPrecisionModeManager.SetPrefabToPaint();
            }

            if (newMode == PaintMode.Multiple)
            {
            }

            UpdateEraserModeUI();
            UpdateUITool();
            UpdateShortcuts();
        }

        private void OnAngleMaxChanged(ChangeEvent<float> evt)
        {
            Vector2 limits = angleLimitsField.value;
            limits.y = evt.newValue;
            _temporaryTemplate.angleLimits = limits;
        }

        private void OnAngleMinChanged(ChangeEvent<float> evt)
        {
            Vector2 limits = angleLimitsField.value;
            limits.x = evt.newValue;
            _temporaryTemplate.angleLimits = limits;
        }

        private void OnAngleLimitsChanged(ChangeEvent<Vector2> evt)
        {
            angleMinField.SetValueWithoutNotify(evt.newValue.x);
            angleMaxField.SetValueWithoutNotify(evt.newValue.y);
        }

        private static bool CanUseTool()
        {
            PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            bool isOnPrefabStage = prefabStage != null;
            return !isOnPrefabStage || PrefabBrushTool.isUsingTool;
        }

        //Start using tool
        public void OnStartButton(ClickEvent evt)
        {
            if (!CanUseTool()) return;

#if HARPIA_DEBUG
            Debug.Log($"{DebugLogStart} Start button clicked - isUsingTool {PrefabBrushTool.isUsingTool} {GetPaintMode()}");
#endif

            DisposeKeysVariables();

            PrefabBrushTool.isUsingTool = !PrefabBrushTool.isUsingTool;

            if (PrefabBrushTool.isUsingTool)
            {
                if (Application.isPlaying)
                {
                    DisplayError("Cannot use Prefab Brush Tool while in Play Mode.");
                    PrefabBrushTool.isUsingTool = false;
                    return;
                }

                PrefabBrushTool.EnableAutoRefresh();
                PbShortcutManager.ChangeProfile();
                PbPhysicsSimulator.TryToStartPhysics();
                _warningManager?.RemoveWarning(PbWarnings.WarningType.NoPrefabsAdded);

                Selection.objects = Array.Empty<Object>();
                _addSelectedPrefabsPanel.SetActive(false);
                PaintMode mode = GetPaintMode();

                if (mode is PaintMode.Eraser or PaintMode.Edit)
                {
                    UpdateUITool();
                    return;
                }

                if (currentPrefabs.Count == 0)
                {
                    PrefabBrushTool.isUsingTool = false;
                    instance._warningManager.ShowWarning(PbWarnings.WarningType.NoPrefabsAdded, null);
                    return;
                }

                if (mode == PaintMode.Precision && !PbPrefabUI.HasAnySelected()) PbPrefabUI.SelectFirst();

                if (mode == PaintMode.Multiple && !PbPrefabUI.HasAnySelected()) PbPrefabUI.SelectAll();
            }
            else
            {
                //Exit tool
                PrefabBrushTool.isUsingTool = false;
                PB_MeshBatcher.Dispose(true);
                PbPrecisionModeManager.DisposePrecisionMode();
                PbEraseWithPhysics.StopSimulation();
                PrefabBrushObject.Dispose();
                PbPhysicsSimulator.Dispose();
                PbShortcutManager.Dispose();
                PbAttractorManager.Dispose();
                PrefabBrushObject.Dispose();
                PbBoundsManager.DisposeBounds();
            }

            UpdateUITool();
        }

        private static void OnRevealTemplateButton(ClickEvent evt)
        {
            //log
#if HARPIA_DEBUG
            Debug.Log("Reveal template button clicked");
#endif
            PrefabBrushTemplate.RevealCurrentTemplate();
        }

        private void OnSaveTemplateButton(ClickEvent evt)
        {
            //log
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] Save template button clicked");
#endif

            if (_temporaryTemplate == null)
            {
                _temporaryTemplate = CreateInstance<PrefabBrushTemplate>();

                if (_temporaryTemplate == null)
                {
                    DisplayError("Could not save template. Temporary Template is null");
                    return;
                }
            }

            bool result = _temporaryTemplate.SaveScriptableObject();

            if (!result) return;

            string currentName = PrefabBrushTemplate.GetCurrentTemplateName();
            DisplayStatus($"Template [{currentName}] saved");

            PrefabBrushTemplate.InvalidatePresetCache();
            UpdateTemplatesDropdown();

            TakeTemplateSnapshot();
        }

        private static void DisplayStatus(string msg)
        {
            EditorUtility.DisplayDialog("Prefab Brush", msg, "Ok");
        }

        private void OnTemplateChanged(ChangeEvent<string> evt)
        {
            if (evt.newValue == PrefabBrushTemplate.NoPresetsFound) return;

#if HARPIA_DEBUG
            Debug.Log($"{DebugLogStart} Template changed to " + evt.newValue);
#endif

            _lastLoadedTemplate = PrefabBrushTemplate.LoadTemplate(evt.newValue);
            if (_lastLoadedTemplate == null) return;

            if (_lastLoadedTemplate == null)
            {
                if (evt.newValue != "None") DisplayError($"Could not load template {evt.newValue}");
                return;
            }

            LoadTemplate(_lastLoadedTemplate);
        }

        private void AddPrefab(PbPrefabUI objectList)
        {
            if (objectList == null) return;
            List<PbPrefabUI> prefabList = currentPrefabs;
            if (prefabList == null) return;
            if (prefabList.Contains(objectList)) return;
            prefabList.Add(objectList);
            objectList.InstantiateUI();
            UpdateEmptyStateUI();
        }

        private void AddPrefab(params Object[] objectList)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] Adding Prefabs to List {objectList.Length}");
#endif

            //Select the prefabs to add
            List<GameObject> toAdd = new();
            foreach (Object o in objectList)
            {
                //Null checks
                if (o == null) continue;

                //GO Check
                GameObject gameObject = o as GameObject;
                if (gameObject == null) continue;

                //Add to the list
                toAdd.Add(gameObject);
            }

            if (toAdd.Count == 0) return;

            //Make sure the editor state exists before touching the template
            //(it may have been destroyed by a domain reload / play mode transition)
            CreateSerializedObject();
            if (_temporaryTemplate == null || _temporaryTemplate.prefabs == null)
            {
                DisplayError("Could not add prefabs - the temporary template could not be created. Please close and reopen the Prefab Brush window.");
                return;
            }

            //Save the object - for some reason, unity redo after drag and drop
            //Undo.RecordObject(_temporaryTemplate, "Prefab Brush - Add  Prefab");

            //Split new prefabs from duplicates.
            List<GameObject> newPrefabs = new();
            List<GameObject> duplicates = new();
            foreach (GameObject o in toAdd)
                if (ProfileContainsPrefab(o)) duplicates.Add(o);
                else newPrefabs.Add(o);

            int addedCount = 0;

            void AddRange(List<GameObject> list)
            {
                foreach (GameObject o in list)
                {
                    AddPrefabEntry(o);
                    addedCount++;
                }
            }

            if (duplicates.Count == 0)
            {
                //No duplicates - add everything.
                AddRange(newPrefabs);
            }
            else
            {
                //Confirm duplicates in one dialog.
                int dupCount = duplicates.Count;
                string message = dupCount == 1
                    ? "This prefab is already present in the current profile.\n\nDuplicate prefabs are allowed because each entry can use different custom settings and properties.\n\nDo you want to add another instance of this prefab?"
                    : $"{dupCount} of these prefabs are already present in the current profile.\n\nDuplicate prefabs are allowed because each entry can use different custom settings and properties.\n\nDo you want to add another instance of these prefabs?";
                string confirmButton = dupCount == 1 ? "Add Again" : $"Add {dupCount} Prefabs";

                //0 = add all, 1 = cancel, 2 = only new.
                int choice = EditorUtility.DisplayDialogComplex("Prefab Already Exists", message,
                    confirmButton, "Cancel", "Add only new prefabs");

                Debug.Log("Showing display");

                if (choice == 0)
                {
                    AddRange(newPrefabs);
                    AddRange(duplicates);
                }
                else if (choice == 2)
                {
                    AddRange(newPrefabs);
                }
            }

            UpdateEmptyStateUI();

            if (addedCount == 0) return;

            _warningManager?.RemoveWarning(PbWarnings.WarningType.NoPrefabsAdded);

            //Keep search filter applied to newly added prefabs
            ApplyPrefabSearchFilter();

            //Update The Object
            _serializedObject?.Update();
        }

        public static ulong GetObjectID(Object o)
        {
            //EntityId (and EntityId.ToULong) exist from Unity 6.4 on, where the int InstanceID APIs became obsolete.
            //Unity 6.5 turns those obsolete warnings into errors, so both versions take the same branch.
#if UNITY_6000_4_OR_NEWER
            return EntityId.ToULong(o.GetEntityId());
#else
            return (ulong) o.GetInstanceID();
#endif
        }

        //Add one prefab entry.
        private void AddPrefabEntry(GameObject prefab)
        {
            if (_temporaryTemplate == null || _temporaryTemplate.prefabs == null) return;
            PbPrefabUI newObj = new(prefab);
            _temporaryTemplate.prefabs.Add(newObj);
        }

        //True if prefab already in profile.
        private bool ProfileContainsPrefab(GameObject prefab)
        {
            if (prefab == null) return false;
            if (_temporaryTemplate?.prefabs == null) return false;
            foreach (PbPrefabUI entry in _temporaryTemplate.prefabs)
                if (entry != null && entry.prefabToPaint == prefab)
                    return true;

            return false;
        }

        private void OnSelectionChanged()
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] OnSelectionChanged");
#endif

            //Probably the user pressed ctrl + A
            if (Selection.objects.Length > 100) return;

            //Probably the user wants to continue using the tool
            if (PrefabBrushTool.isUsingTool && _isMouseOnSceneView) return;

            UpdatePrefabList();
            PbPhysicsSimulator.Dispose(!PrefabBrushTool.isUsingTool);
            PB_MeshBatcher.Dispose();
            _addSelectedPrefabsPanel?.SetActive(false);

            if (Selection.objects.Length > 0 && PB_UndoManager.IsLastUndoTimeGreaterThan(0.5)) ExitTool();

            if (GetPaintMode() is PaintMode.Eraser or PaintMode.Edit) return;
            if (Selection.objects.Length == 0) return;
            if (!PrefabBrushTool.HasAnyPrefab(Selection.objects)) return;

            _prefabsToAddFromSelection = PrefabBrushTool.GetPrefabs(Selection.objects);
            if (_prefabsToAddFromSelection.Count == 0) return;
            if (_addSelectedPrefabsLabel == null || _addSelectedPrefabsPanel == null) return;

            _addSelectedPrefabsLabel.text = $"Add {_prefabsToAddFromSelection.Count} Selected Prefab(s) ";
            _addSelectedPrefabsPanel.SetActive(true);
        }

        private void OnActiveToolChanging()
        {
            //log the tool
#if HARPIA_DEBUG
            Debug.Log($"[Prefab Brush - Unity.ToolManager] Active tool changing from {ToolManager.activeToolType}");
#endif
            ExitTool();
            UpdateUITool();
        }

        private void OnActiveContextChanging()
        {
            //log the tool
#if HARPIA_DEBUG
            Debug.Log($"[Prefab Brush - Unity.ToolManager] Active context changing to {ToolManager.activeContextType}");
#endif
            UpdateUITool();
        }

        private void OnActiveToolChanged()
        {
            //log the tool
#if HARPIA_DEBUG
            Debug.Log($"[Prefab Brush - Unity.ToolManager] Active tool changed to {ToolManager.activeToolType}");
#endif

            bool isUsingPrefabTool = ToolManager.activeToolType.ToString().Equals(nameof(PrefabBrushTool));
            PrefabBrushTool.isUsingTool = isUsingPrefabTool;

            if (isUsingPrefabTool) Selection.activeGameObject = null;

            UpdateUITool();
        }

        private void UpdateUITool()
        {
            bool isUsingTool = PrefabBrushTool.isUsingTool;

            //The overlay toggle only shows while the tool is running, and mirrors the overlay state.
            if (_overlayToggle != null)
            {
                _overlayToggle.SetActive(isUsingTool);
                if (isUsingTool) _overlayToggle.SetValueWithoutNotify(PrefabBrushOverlay.IsOverlayVisible());
            }

            if (!CanUseTool())
            {
                _statusLabel.text = "Cannot Use The Tool On Prefab Mode";
                _statusBackground.style.backgroundColor = new Color(1f, 0f, 0f, 0.4f);
                _statusButton.text = "Start";
                _statusButton.SetActive(false);
            }

            else if (isUsingTool)
            {
                _statusLabel.text = GetRunningStatusText();
                _statusBackground.style.backgroundColor = _styleBackgroundColorGreen;
                _statusButton.text = "Stop";
                _statusButton.SetActive(true);
            }
            else
            {
                _statusLabel.text = "Brush is not running";
                _statusBackground.style.backgroundColor = new Color(1f, 0f, 0f, 0.4f);
                _statusButton.text = "Start";
                _statusButton.SetActive(true);
            }

            bool isInMultipleMode = GetPaintMode() == PaintMode.Multiple;
            bool isInPrecisionMode = GetPaintMode() == PaintMode.Precision;
            bool isInEraserMode = GetPaintMode() == PaintMode.Eraser;
            bool isInEditMode = GetPaintMode() == PaintMode.Edit;

            //Keep the visible "Use Mode" proxy dropdown in sync with the active paint sub-mode.
            if (isInMultipleMode) _brushModeDropdown?.SetValueWithoutNotify(BrushMode.Multiple);
            else if (isInPrecisionMode) _brushModeDropdown?.SetValueWithoutNotify(BrushMode.Precision);

            PB_SnappingManager.UpdateUI();
            PB_FakePlaneManger.UpdateUI();
            PbAttractorManager.UpdateUI();
            PbTerrainHandler.UpdateUI();

            _brushFoldout.SetActive(isInMultipleMode);
            _precisionModeFoldout.SetActive(isInPrecisionMode);
            placementSection.SetActive(isInMultipleMode || isInPrecisionMode);

            ParentMode parentMode = GetParentMode();
            parentField.SetActive(parentMode == ParentMode.Fixed_Transform);
            parentNameInput.SetActive(parentMode == ParentMode.Fixed_Transform);
            createParentButton.SetActive(parentMode == ParentMode.Fixed_Transform);
            bool requiresParent = parentMode == ParentMode.Fixed_Transform && parentField.value == null;
            _requiredParentWarningLabel.SetActive(false); //replaced by the NoParentSelected warning
            if (requiresParent) _warningManager?.ShowWarning(PbWarnings.WarningType.NoParentSelected, null);
            else _warningManager?.RemoveWarning(PbWarnings.WarningType.NoParentSelected);
            _toggleUniformScaleParent.SetActive(parentMode == ParentMode.Hit_Surface_Object);

            tagMaskField.SetActive(isInMultipleMode || isInPrecisionMode);
            precisionModeAddMeshToBatch.SetActive(GetRaycastMode() == RaycastMode.Mesh);

            bool angleLimits = useAngleLimitsToggle.value;
            angleLimitsField.parent.SetActive(angleLimits);
            angleMinField.parent.SetActive(angleLimits);

            bool showGuideLines = _showWorldLines.value;
            worldLinesDistance.SetActive(showGuideLines);

            PrefabBrushObject.SetClippingSize(clippingToleranceSlider, PbEraserManager.eraserClippingRadiusSlider);
            PB_TextureMaskHandler.UpdateUITerrain(false);

            PbEraserManager.ToggleUI(isInEraserMode);
            PbEditModeManager.ToggleUI(isInEditMode);
            _eraserModeButton.SetBackgroundColor(isInEraserMode ? activeButtonColor : Color.clear);
            _editModeButton.SetBackgroundColor(isInEditMode ? activeButtonColor : Color.clear);
            _paintModeButton.SetBackgroundColor(!isInEraserMode && !isInEditMode ? activeButtonColor : Color.clear);

            angleLimitsField.value = new Vector2(angleMinField.value, angleMaxField.value);

            scaleField.UpdateUIVec3Element();
            rotationField.UpdateUIVec3Element();
            offsetField.UpdateUIVec3Element();

            UpdateShortcuts();

            PbPhysicsSimulator.UpdateUIPhysics();
            PbEraseWithPhysics.UpdateUI();
            _warningManager?.RefreshWarnings();
        }

        /// <summary>
        ///     Status bar text while the tool is running, including what is currently being painted
        /// </summary>
        private string GetRunningStatusText()
        {
            PaintMode mode = GetPaintMode();

            if (mode == PaintMode.Eraser) return "Eraser is running";
            if (mode == PaintMode.Edit) return "Edit Mode is running";

            if (mode == PaintMode.Precision)
            {
                PbPrefabUI selectedPrefab = PbPrefabUI.GetSelectedPrefab();
                if (selectedPrefab != null) return $"Brush is running - {selectedPrefab.GetName()}";
                return "Brush is running";
            }

            //Multiple mode
            int selectedCount = PbPrefabUI.GetSelectedCount();
            if (selectedCount <= 0) return "Brush is running";
            return $"Brush is running - {selectedCount} prefab{(selectedCount == 1 ? "" : "s")} selected";
        }

        private void UpdateShortcuts()
        {
            PB_ModularShortcuts.Dispose();

            if (_shortcutParent == null)
            {
                InvalidateShortcutUI();
                return;
            }

            PaintMode mode = GetPaintMode();
            int shortcutRevision = PB_ModularShortcuts.Revision;
            if (_renderedShortcutParent == _shortcutParent && _renderedShortcutMode == mode &&
                _renderedShortcutRevision == shortcutRevision) return;

            PbShortcutManager.ClearShortcuts();

            switch (mode)
            {
                case PaintMode.Eraser:
                    PbEraserManager.AddShortcuts();
                    break;
                case PaintMode.Edit:
                    PbEditModeManager.AddShortcuts();
                    break;
                case PaintMode.Precision:
                    PbPrecisionModeManager.AddShortcuts();
                    break;
                default:
                    PbMultipleModeManager.AddShortcuts();
                    break;
            }

            PbShortcutManager.ApplyTo(_shortcutParent);
            _renderedShortcutMode = mode;
            _renderedShortcutParent = _shortcutParent;
            _renderedShortcutRevision = shortcutRevision;
        }

        private void InvalidateShortcutUI()
        {
            _renderedShortcutMode = null;
            _renderedShortcutParent = null;
            _renderedShortcutRevision = -1;
        }

        internal void RefreshShortcutUI()
        {
            InvalidateShortcutUI();
            if (!_isSettingsOpen) UpdateShortcuts();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public PaintMode GetPaintMode()
        {
            if (paintModeDropdown == null) return PaintMode.Multiple;
            if (paintModeDropdown.value == null) return lastMode;

            return (PaintMode)paintModeDropdown.value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ParentMode GetParentMode()
        {
            if (parentModeDropdown == null || parentModeDropdown.value == null) return ParentMode.No_Parent;
            return (ParentMode)parentModeDropdown.value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public PivotMode GetPivotMode()
        {
            if (pivotMode == null || pivotMode.value == null) return PivotMode.MeshPivot;
            return (PivotMode)pivotMode.value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetPivotMode(PivotMode mode)
        {
            pivotMode.SetValueWithoutNotify(mode);
        }

        private PbPrefabUI GetNextPrefab(GameObject prefabToPaint, bool reverse = false)
        {
            int index = currentPrefabs.FindIndex(e => e.prefabToPaint == prefabToPaint);

            if (!reverse)
            {
                index++;
                if (index >= currentPrefabs.Count) index = 0;
            }
            else
            {
                index--;
                if (index < 0) index = currentPrefabs.Count - 1;
            }

            currentPrefabs[index].Select();
            return currentPrefabs[index];
        }

        private void EventHandlerBoth()
        {
            EventType evtType = Event.current.type;

            switch (evtType)
            {
                case EventType.Repaint:
                {
                    double time = EditorApplication.timeSinceStartup;
                    deltaTime = (float)(time - lastRepaintTime);
                    lastRepaintTime = time;

                    PbBoundsManager.DrawBounds(new Bounds(), true);

                    if (!isRaycastTagAllowed)
                        if (lastHitInfo.transform != null)
                            PbHandlesExtension.WriteTextErrorTemp($"Tag not allowed: {lastHitInfo.transform.tag}", lastHitInfo);

                    if (!_isTextureAllowed && GetPaintMode() is not (PaintMode.Eraser or PaintMode.Edit))
                        PbHandlesExtension.WriteTextErrorTemp("Texture Not Allowed", lastHitInfo);

                    //Show the missing parent error in real time, not only when trying to paint
                    if (!IsParentOk() && GetPaintMode() is not (PaintMode.Eraser or PaintMode.Edit))
                        PbHandlesExtension.WriteTextErrorTemp("No Parent Selected\nAssign a parent in the Parenting section", lastHitInfo);

                    return;
                }
                case EventType.KeyDown when PB_ModularShortcuts.changeMode.IsShortcut(Event.current.keyCode):
                {
                    if (PbEraserManager.IsOnEraseMode())
                    {
                        ExitEraserMode();
                    }
                    else
                    {
                        if (PbEditModeManager.IsOnEditMode()) ExitEditMode();
                        EnterEraserMode();
                    }

                    return;
                }
                case EventType.KeyDown when PB_ModularShortcuts.multiModeShortcut.IsShortcut(Event.current.keyCode):
                {
                    SwitchToMode(PaintMode.Multiple);
                    return;
                }
                case EventType.KeyDown when PB_ModularShortcuts.precisionModeShortcut.IsShortcut(Event.current.keyCode):
                {
                    SwitchToMode(PaintMode.Precision);
                    return;
                }
                case EventType.KeyDown when PB_ModularShortcuts.eraserModeShortcut.IsShortcut(Event.current.keyCode):
                {
                    SwitchToMode(PaintMode.Eraser);
                    return;
                }
                case EventType.KeyDown when PB_ModularShortcuts.editModeShortcut.IsShortcut(Event.current.keyCode):
                {
                    SwitchToMode(PaintMode.Edit);
                    return;
                }
                case EventType.KeyDown when PB_ModularShortcuts.rotationXShortcut.IsShortcut():
                {
                    isXDown = true;
                    return;
                }
                case EventType.KeyDown when PB_ModularShortcuts.rotationYShortcut.IsShortcut() && !_isCtrlDown:
                {
                    isYDown = true;
                    return;
                }
                case EventType.KeyDown when PB_ModularShortcuts.rotationZShortcut.IsShortcut() && !_isCtrlDown:
                {
                    isZDown = true;
                    return;
                }
                case EventType.KeyDown when PB_ModularShortcuts.changeScaleShortcut.IsShortcut():
                {
                    isChangeSizeDown = true;
                    if (GetPaintMode() == PaintMode.Precision) UseCurrentEventPB();
                    return;
                }
                case EventType.KeyDown when PB_ModularShortcuts.yDisplacementShortcut.IsShortcut():
                {
                    isAdjustDistanceFromGroundDown = true;
                    if (GetPaintMode() == PaintMode.Precision) UseCurrentEventPB();
                    return;
                }
                case EventType.KeyDown:

                    switch (Event.current.keyCode)
                    {
                        case KeyCode.LeftShift or KeyCode.RightShift:
                            if (!_isShiftDown) _lastMousePosShift = Event.current.mousePosition;
                            _isShiftDown = true;
                            PbPrecisionModeManager.HideObject();
                            break;

                        case KeyCode.LeftAlt or KeyCode.RightAlt or KeyCode.AltGr:
                            _isAltDown = true;
                            PbPrecisionModeManager.HideObject();
                            break;

                        case KeyCode.RightControl or KeyCode.LeftControl or KeyCode.LeftCommand or KeyCode.RightCommand or KeyCode.LeftApple or KeyCode.RightApple:
                            if (!_isCtrlDown) _lastMousePosCtrl = Event.current.mousePosition;
                            _isCtrlDown = true;
                            PbPrecisionModeManager.HideObject();
                            break;
                    }

                    return;
                case EventType.KeyUp when PB_ModularShortcuts.rotationXShortcut.IsShortcut():
                    isXDown = false;
                    return;
                case EventType.KeyUp when PB_ModularShortcuts.rotationYShortcut.IsShortcut():
                    isYDown = false;
                    return;
                case EventType.KeyUp when PB_ModularShortcuts.rotationZShortcut.IsShortcut():
                    isZDown = false;
                    return;
                case EventType.KeyUp when PB_ModularShortcuts.changeScaleShortcut.IsShortcut():
                    isChangeSizeDown = false;
                    return;
                case EventType.KeyUp when PB_ModularShortcuts.yDisplacementShortcut.IsShortcut():
                    isAdjustDistanceFromGroundDown = false;
                    return;

                //Only restore the mouse position if the mode was actually engaged on KeyDown,
                //otherwise _shortcutStartMousePosNative is stale and the cursor jumps away
                case EventType.KeyUp when PB_ModularShortcuts.freeRotation.IsShortcut():
                    if (!_freeRotation) return;
                    _freeRotation = false;
                    PbHandlesExtension.WriteTempText("Free Rotation Disabled");
                    PbNativeMethods.SetMousePos(_shortcutStartMousePosNative);
                    return;

                case EventType.KeyUp when PB_ModularShortcuts.terrainFitOffset.IsShortcut():
                    if (!_freeTerrainOffset) return;
                    _freeTerrainOffset = false;
                    PbHandlesExtension.WriteTempText("Terrain Fit Offset Disabled");
                    PbNativeMethods.SetMousePos(_shortcutStartMousePosNative);
                    return;

                case EventType.KeyUp when PB_ModularShortcuts.freePosition.IsShortcut():
                    if (!_freeOffsetPosition) return;
                    _freeOffsetPosition = false;
                    PbHandlesExtension.WriteTempText("Free Offset Disabled");
                    PbNativeMethods.SetMousePos(_shortcutStartMousePosNative);
                    return;

                case EventType.KeyUp when PB_ModularShortcuts.freeScale.IsShortcut():
                    if (!_freeScale) return;
                    _freeScale = false;
                    PbHandlesExtension.WriteTempText("Free Scale Disabled");
                    PbNativeMethods.SetMousePos(_shortcutStartMousePosNative);
                    return;

                case EventType.KeyUp:
                {
                    switch (Event.current.keyCode)
                    {
                        case KeyCode.LeftShift or KeyCode.RightShift:
                            _isShiftDown = false;
                            break;
                        case KeyCode.RightControl or KeyCode.LeftControl or KeyCode.LeftCommand or KeyCode.RightCommand:
                            _isCtrlDown = false;
                            break;

                        case KeyCode.LeftAlt or KeyCode.RightAlt or KeyCode.AltGr:
                            _isAltDown = false;
                            break;
                    }

                    if (PB_ModularShortcuts.exitTool.IsShortcut()) ExitTool();

                    return;
                }
                case EventType.MouseDown:
                    PrefabBrushTool.EnableAutoRefresh();
                    UpdateShortcuts();
                    switch (Event.current.button)
                    {
                        case 0:
                            mouse0DownPosition = Event.current.mousePosition;
                            LastMouse0DownTime = EditorApplication.timeSinceStartup;
                            _isMouse0Down = true;
                            break;
                        case 1:
                            _isMouse1Down = true;
                            break;
                    }

                    return;
                case EventType.MouseUp:
                    switch (Event.current.button)
                    {
                        case 0:
                            _isMouse0Down = false;
                            LastMouse0DownTime = double.PositiveInfinity;
                            break;
                        case 1:
                            _isMouse1Down = false;
                            break;
                    }

                    UpdateShortcuts();
                    break;
                case EventType.MouseEnterWindow when !PrefabBrushTool.IsMouseOverAnySceneView():
                    return;
                case EventType.MouseEnterWindow:
                {
                    SceneView sceneView = SceneView.lastActiveSceneView;
                    if (sceneView != null) sceneView.Focus();
                    FocusWindowIfItsOpen<SceneView>();
                    break;
                }
            }
        }

        /// <summary>
        ///     Switches directly to the given paint mode, handling eraser enter/exit transitions
        /// </summary>
        private void SwitchToMode(PaintMode target)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] SwitchToMode {target}");
#endif
            PaintMode current = GetPaintMode();
            if (current == target) return;

            if (target == PaintMode.Eraser)
            {
                if (current == PaintMode.Edit) ExitEditMode();
                EnterEraserMode();
                return;
            }

            if (target == PaintMode.Edit)
            {
                if (current == PaintMode.Eraser) ExitEraserMode();
                EnterEditMode();
                return;
            }

            //Leaving eraser/edit mode restores the previous paint mode first
            if (current == PaintMode.Eraser) ExitEraserMode();
            if (current == PaintMode.Edit) ExitEditMode();

            if (GetPaintMode() == target) return;

            paintModeDropdown.value = target; //fires OnModeChanged, which initializes the new mode
            PbHandlesExtension.WriteTempTextAtMousePos($"Entered {target} Mode", Color.white, 2, 1f);
        }

        private void EnterEraserMode()
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] EnterEraserMode", this);
#endif
            _warningManager.RemoveWarning(PbWarnings.WarningType.NoPrefabsAdded);
            _warningManager.RemoveWarning(PbWarnings.WarningType.NoPrefabSelected);

            Selection.activeObject = null;
            SaveLastPaintMode();
            paintModeDropdown.SetValueWithoutNotify(PaintMode.Eraser);

            PB_SnappingManager.UpdateUI();
            advancedSettings.SetActive(false);
            PbPhysicsSimulator.impulseFieldVec3.SetActive(false);
            PbPhysicsSimulator.impulseForceSlider.parent.SetActive(false);

            PbPrecisionModeManager.SetCurrentObjectActive(false);
            UpdateUITool();
            UpdateEraserModeUI();
            PbBoundsManager.DisposeBounds();
            PrefabBrushObject.ForceInit();
            CustomPrefabProps.Hide();
            PbHandlesExtension.WriteTempTextAtMousePos($"Entered {GetPaintMode()} Mode", Color.white, 2, 1f);
        }

        private void ExitEraserMode()
        {
#if HARPIA_DEBUG
            Debug.Log("ExitEraserMode", this);
#endif
            PbPrecisionModeManager.SetCurrentObjectActive(true);
            PbPrecisionModeManager.SetCurrentObjectPos(lastHitInfo.point);
            paintModeDropdown.SetValueWithoutNotify(lastMode);

            PbPhysicsSimulator.impulseFieldVec3.SetActive(true);
            PbPhysicsSimulator.impulseForceSlider.parent.SetActive(true);

            UpdateEraserModeUI();
            PbHandlesExtension.WriteTempTextAtMousePos($"Entered {GetPaintMode()} Mode", Color.white, 2, 1f);
            PrefabBrushObject.Dispose(false);

            UpdateUITool();
        }

        /// <summary>
        ///     Saves the current paint mode so it can be restored when leaving the Eraser/Edit modes.
        ///     Only Multiple and Precision are valid modes to restore.
        /// </summary>
        private void SaveLastPaintMode()
        {
            PaintMode current = GetPaintMode();
            if (current is PaintMode.Multiple or PaintMode.Precision) lastMode = current;
        }

        private void EnterEditMode()
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] EnterEditMode", this);
#endif
            _warningManager.RemoveWarning(PbWarnings.WarningType.NoPrefabsAdded);
            _warningManager.RemoveWarning(PbWarnings.WarningType.NoPrefabSelected);

            Selection.activeObject = null;
            SaveLastPaintMode();
            paintModeDropdown.SetValueWithoutNotify(PaintMode.Edit);

            PB_SnappingManager.UpdateUI();
            advancedSettings.SetActive(false);
            PbPhysicsSimulator.impulseFieldVec3.SetActive(false);
            PbPhysicsSimulator.impulseForceSlider.parent.SetActive(false);

            PbPrecisionModeManager.SetCurrentObjectActive(false);
            CustomPrefabProps.Hide();
            UpdateUITool();
            UpdateEraserModeUI();
            PbBoundsManager.DisposeBounds();
            PrefabBrushObject.ForceInit();
            PbEditModeManager.OnFocus();
            PbHandlesExtension.WriteTempTextAtMousePos($"Entered {GetPaintMode()} Mode", Color.white, 2, 1f);
        }

        private void ExitEditMode()
        {
#if HARPIA_DEBUG
            Debug.Log("ExitEditMode", this);
#endif
            PbPrecisionModeManager.SetCurrentObjectActive(true);
            PbPrecisionModeManager.SetCurrentObjectPos(lastHitInfo.point);
            paintModeDropdown.SetValueWithoutNotify(lastMode);

            PbPhysicsSimulator.impulseFieldVec3.SetActive(true);
            PbPhysicsSimulator.impulseForceSlider.parent.SetActive(true);

            UpdateEraserModeUI();
            PbHandlesExtension.WriteTempTextAtMousePos($"Entered {GetPaintMode()} Mode", Color.white, 2, 1f);
            PrefabBrushObject.Dispose(false);

            UpdateUITool();
        }

        private void UpdateEraserModeUI()
        {
            bool onEraserMode = GetPaintMode() == PaintMode.Eraser;
            bool onEditMode = GetPaintMode() == PaintMode.Edit;
            bool hidePaintUI = onEraserMode || onEditMode;

            //Settings is a separate view, so mode refreshes must not reveal the paint panel.
            paintModePanel.SetActive(!_isSettingsOpen && !onEditMode);

            _precisionModeFoldout.SetActive(!hidePaintUI);
            parentField.parent.SetActive(!hidePaintUI);
            pivotMode.parent.SetActive(!hidePaintUI);
            scaleField.enumField.parent.SetActive(!hidePaintUI);

            //Hide the whole prefabs section, not just the scroll.
            prefabsUiHolder.parent.parent.SetActive(!hidePaintUI);
            _templatesDropdown.parent.parent.SetActive(!hidePaintUI);
            _dragAndDropLabel.parent.SetActive(!hidePaintUI);
            _addSelectedPrefabsPanel.SetActive(false);

            //Hide main settings, advanced settings and special effects too.
            rootVisualElement.Q<Foldout>("main-settings-foldout")?.SetActive(!hidePaintUI);
            rootVisualElement.Q<Foldout>("advanced-options-section")?.SetActive(!hidePaintUI);
            rootVisualElement.Q<Foldout>("special-effects-section")?.SetActive(!hidePaintUI);

            //The brush's own Physics section is replaced by the dedicated "Erase With Physics"
            //control in erase mode, so it is hidden here and restored in paint modes.
            rootVisualElement.Q<Foldout>("physics-secttion")?.SetActive(!hidePaintUI);

            PbEraserManager.ToggleUI(onEraserMode);
            PbEditModeManager.ToggleUI(onEditMode);

            //Erase-with-physics simulation must never keep running outside of erase mode
            if (!onEraserMode) PbEraseWithPhysics.StopSimulation();
            PbEraseWithPhysics.UpdateUI();

            UpdateShortcuts();
        }

        private void IncreaseBrushSize(float p0)
        {
            float previousValue = brushRadiusSlider.value;
            float value = previousValue;
            value += p0 * value;
            value = Mathf.Clamp(value, brushRadiusSlider.lowValue, brushRadiusSlider.highValue);
            brushRadiusSlider.value = value;

            if (!Mathf.Approximately(previousValue, value)) AnimateBrushRadius(previousValue);

            string format = value < 1 ? "f2" : "f1";
            string t1 = "Radius: " + value.ToString(format);
            PbHandlesExtension.WriteTempTextAtMousePos(t1, Color.white, 3);
        }

        private float GetDisplayedBrushRadius()
        {
            if (brushRadiusSlider == null) return 0f;
            return _isBrushRadiusAnimating ? _displayedBrushRadius : brushRadiusSlider.value;
        }

        private void AnimateBrushRadius(float startRadius)
        {
            if (!_isBrushRadiusAnimating) _displayedBrushRadius = startRadius;

            _isBrushRadiusAnimating = true;
            _lastBrushRadiusAnimationTime = EditorApplication.timeSinceStartup;
            SceneView.RepaintAll();
        }

        private void UpdateBrushRadiusAnimation()
        {
            if (!_isBrushRadiusAnimating) return;
            if (brushRadiusSlider == null)
            {
                _isBrushRadiusAnimating = false;
                return;
            }

            UpdateBrushRadiusAnimation(brushRadiusSlider.value);
        }

        private void UpdateBrushRadiusAnimation(float targetRadius)
        {
            double time = EditorApplication.timeSinceStartup;
            float delta = (float)(time - _lastBrushRadiusAnimationTime);
            _lastBrushRadiusAnimationTime = time;

            float t = Mathf.Clamp01(delta * BrushRadiusAnimationSpeed);
            _displayedBrushRadius = Mathf.Lerp(_displayedBrushRadius, targetRadius, t);

            if (Mathf.Abs(_displayedBrushRadius - targetRadius) <= 0.001f)
            {
                _displayedBrushRadius = targetRadius;
                _isBrushRadiusAnimating = false;
            }

            SceneView.RepaintAll();
        }

        private void OnRaycastModeChanged(ChangeEvent<Enum> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"On Raycast Mode Changed {evt.newValue}", this);
#endif

            RaycastMode newMode = (RaycastMode)evt.newValue;
            bool isMesh = newMode == RaycastMode.Mesh;
            _warningManager.RemoveWarning(PbWarnings.WarningType.MeshRaycastWithTerrain);
            _warningManager.RemoveWarning(PbWarnings.WarningType.ColliderOnTerrainDisabled);
            _warningManager.RemoveWarning(PbWarnings.WarningType.MissingColliderOnTerrain);

            if (isMesh)
            {
                if (!SystemInfo.supportsComputeShaders)
                {
                    DisplayError("Your system does not support compute shaders :(\n\nReverting mode to Physical Colliders");
                    raycastModeDropdown.SetValueWithoutNotify(RaycastMode.Physical_Collider);
                    return;
                }

                if (instance.hasFocus && PbTerrainHandler.HasAnyTerrain()) _warningManager.ShowWarning(PbWarnings.WarningType.MeshRaycastWithTerrain, null);
            }

            //Terrains Check
            if (!isMesh && PbTerrainHandler.HasAnyTerrain())
            {
                bool hasTerrainWithoutCollider = PbTerrainHandler.HasTerrainsWithoutCollider(out List<Terrain> terrainsWithoutCollider);
                if (hasTerrainWithoutCollider)
                    foreach (Terrain terrain in terrainsWithoutCollider)
                        _warningManager.ShowWarning(PbWarnings.WarningType.MissingColliderOnTerrain, terrain);

                bool hasTerrainWithDisabledCollider = PbTerrainHandler.HasTerrainsWithDisabledCollider(out List<Terrain> terrainsWithDisabledCollider);
                if (hasTerrainWithDisabledCollider)
                    foreach (Terrain terrain in terrainsWithDisabledCollider)
                        _warningManager.ShowWarning(PbWarnings.WarningType.ColliderOnTerrainDisabled, terrain);
            }

            precisionModeAddMeshToBatch.SetActive(isMesh);
            PB_TextureMaskHandler.UpdateUITerrain(false);
        }

        public void ExitTool()
        {
            if (!PrefabBrushTool.isUsingTool) return;
            PbTerrainHandler.ResetTerrainFit();
            PbTerrainHandler.Dispose();
            PrefabBrushTool.isUsingTool = false;
            PrefabBrushObject.Dispose();
            PbPrecisionModeManager.DisposePrecisionMode();
            PbMeshRaycaster.Dispose();
            PbVertexFinder.Dispose();
            PbTerrainHandler.Dispose();
            PB_TextureMaskHandler.Dispose();
            PbPhysicsSimulator.Dispose();
            PB_ThumbnailGenerator.Dispose();
            PbShortcutManager.Dispose();
            PbPrefabUI.Dispose(currentPrefabs);
            PbAttractorManager.Dispose();
            PbBoundsManager.DisposeBounds();

            _warningManager?.RemoveAll();

            UpdateShortcuts();
            UpdateUITool();
        }

        private void DisposeKeysVariables()
        {
            isXDown = false;
            isYDown = false;
            isZDown = false;
            _isShiftDown = false;
            _isAltDown = false;
            _isCtrlDown = false;

            isAdjustDistanceFromGroundDown = false;
            isChangeSizeDown = false;

            _freeRotation = false;
            _freeOffsetPosition = false;
            _freeScale = false;
            _freeTerrainOffset = false;
        }

        private void ResetStaticVariables()
        {
            mouse0DownPosition = Vector2.zero;
            _lastMousePosCtrl = Vector2.zero;
            _lastMousePosShift = Vector2.zero;
            LastMouse0DownTime = 0;

            _isMouse0Down = false;
            _isMouse1Down = false;
            isRaycastHit = false;
            lastHitInfo = new RaycastHit();
        }

        public bool IsParentOk()
        {
            return GetParentMode() != ParentMode.Fixed_Transform || parentField.value != null;
        }

        public bool IsParentScaleOk(Transform parent)
        {
            ParentMode mode = GetParentMode();
            bool isParentNull = parent == null;
            if (mode == ParentMode.No_Parent && isParentNull) return true;
            if (isParentNull) return false;

            if (mode == ParentMode.Hit_Surface_Object && _toggleUniformScaleParent.value && !PrefabBrushTool.IsVector3Uniform(parent.lossyScale)) return false;

            return true;
        }

        public Transform GetParent()
        {
            return GetParentMode() switch
            {
                ParentMode.Fixed_Transform => parentField.value as Transform,
                ParentMode.Hit_Surface_Object => lastHitInfo.transform,
                ParentMode.No_Parent => null,
                _ => null
            };
        }

        private void PaintDrag()
        {
            //Strength Random value
            bool chance = Random.value <= sliderBrushStrength.value;
            if (!chance) return;

            //Random Hit check
            randomPointInsideDisc = PrefabBrushTool.GetRandomPointInsideDisc(lastHitInfo, brushRadiusSlider.value);
            bool hitRandomPoint = PrefabBrushTool.RaycastToWorldPoint(sceneCamera, randomPointInsideDisc, layerMaskField.value, out RaycastHit hitInfoRandomPoint, GetRaycastMode(), out Ray r);
            if (!hitRandomPoint) return;

            //Grid Check
            if (PB_SnappingManager.IsUsingGridSnap()) randomPointInsideDisc = PB_SnappingManager.TryToGetPositionOnGrid(randomPointInsideDisc);

            //Angle check
            if (useAngleLimitsToggle.value)
            {
                float angle = Vector3.Angle(hitInfoRandomPoint.normal, Vector3.up);
                if (!IsAngleValid(angle)) return;
            }

            //Tag check; -1 allows everything. Collider is null in Mesh raycast mode.
            Collider hitCollider = hitInfoRandomPoint.collider;
            bool canPaint = tagMaskField.value == -1 || hitCollider == null
                                                     || IsTagAllowed(hitCollider.gameObject.tag, _currentTagsSelected);
            if (!canPaint) return;

            //Clip Test
            PbPrefabUI prefab = GetRandomPrefab(false);

            //Texture Check
            if (!PB_TextureMaskHandler.IsTextureValid(hitInfoRandomPoint.point)) return;

            //Paint
            PbMultipleModeManager.PaintPrefabMultiple(hitInfoRandomPoint, prefab, r);
        }

        public bool IsAngleValid(float a)
        {
            if (!useAngleLimitsToggle.value) return true;
            if (a > angleLimitsField.value.y) return false;
            if (a < angleLimitsField.value.x) return false;
            return true;
        }

        private bool IsAngleValid(Vector3 normal)
        {
            if (!useAngleLimitsToggle.value) return true;
            float a = Vector3.Angle(normal, Vector3.up);
            return IsAngleValid(a);
        }

        public static Quaternion GetAlignedRotation(RaycastHit hit)
        {
#if HARPIA_DEBUG
            //Debug.DrawRay(hit.point, hit.normal, Color.red, 1);
#endif
            return Quaternion.FromToRotation(Vector3.up, hit.normal);
        }

        public Vector3 GetLocalPosition(GameObject childObject, PivotMode pivotModeParam)
        {
            if (pivotModeParam == PivotMode.MeshPivot) return Vector3.zero;

            //Cache values
            Quaternion originalRotation = childObject.transform.rotation;

            //Reset position and rotation
            childObject.transform.position = Vector3.zero;
            childObject.transform.rotation = Quaternion.identity;

            //Bounds can only be calculated with identity rotation
            Bounds boundsToCalc = PrefabBrushObject.GetBoundsStatic(childObject.transform);

            //Reset
            childObject.transform.rotation = originalRotation;

            return CalculatePivot(childObject, pivotModeParam, boundsToCalc);
        }

        internal static Vector3 CalculatePivot(GameObject obj, PivotMode pivotModeParam, Bounds boundsToCalc)
        {
            Vector3 position1 = obj.transform.position;
            return pivotModeParam switch
            {
                PivotMode.Bounds_Center => position1 - boundsToCalc.center,
                PivotMode.Bounds_Center_Bottom => position1 - boundsToCalc.center + new Vector3(0, boundsToCalc.extents.y, 0),
                PivotMode.Bounds_Center_Top => position1 - boundsToCalc.center + new Vector3(0, -boundsToCalc.extents.y, 0),
                PivotMode.Bounds_Center_Forward => position1 - boundsToCalc.center + new Vector3(0, 0, boundsToCalc.extents.z),
                PivotMode.Bounds_Center_Back => position1 - boundsToCalc.center + new Vector3(0, 0, -boundsToCalc.extents.z),
                PivotMode.Bounds_Center_Right => position1 - boundsToCalc.center + new Vector3(boundsToCalc.extents.x, 0, 0),
                PivotMode.Bounds_Center_Left => position1 - boundsToCalc.center + new Vector3(-boundsToCalc.extents.x, 0, 0),
                PivotMode.Prefab_Brush_Pivot_Component =>
                    //We need to change the position after
                    Vector3.zero,
                _ => Vector3.zero
            };
        }

        internal static Vector3 CalculatePivot(PivotMode pivotModeParam, Bounds boundsToCalc)
        {
            return pivotModeParam switch
            {
                PivotMode.Bounds_Center => boundsToCalc.center,
                PivotMode.Bounds_Center_Bottom => boundsToCalc.center + new Vector3(0, boundsToCalc.extents.y, 0),
                PivotMode.Bounds_Center_Top => boundsToCalc.center + new Vector3(0, -boundsToCalc.extents.y, 0),
                PivotMode.Bounds_Center_Forward => boundsToCalc.center + new Vector3(0, 0, boundsToCalc.extents.z),
                PivotMode.Bounds_Center_Back => boundsToCalc.center + new Vector3(0, 0, -boundsToCalc.extents.z),
                PivotMode.Bounds_Center_Right => boundsToCalc.center + new Vector3(boundsToCalc.extents.x, 0, 0),
                PivotMode.Bounds_Center_Left => boundsToCalc.center + new Vector3(-boundsToCalc.extents.x, 0, 0),
                PivotMode.Prefab_Brush_Pivot_Component =>
                    //We need to change the position after
                    Vector3.zero,
                _ => Vector3.zero
            };
        }

        private void UseCurrentEventPB()
        {
            Event.current.Use();
            GUIUtility.hotControl = GUIUtility.GetControlID(FocusType.Passive);
        }

        private void DrawPrefabCircleMultiple()
        {
            if (!isRaycastHit) return;
            if (!isRaycastTagAllowed) return;

            bool validAngle = IsAngleValid(lastHitInfo.normal);
            PrefabBrushTool.DrawCircle(lastHitInfo, GetDisplayedBrushRadius(), validAngle);

            if (!validAngle)
            {
                PbHandlesExtension.WriteTextErrorTemp("Invalid Angle", lastHitInfo, deltaTime);
                return;
            }

            if (offsetField.GetMode() == Vector3Mode.Fixed)
            {
                if (offsetField.fixedField.value == Vector3.zero) return;
                PrefabBrushTool.DrawPoint(lastHitInfo.point + offsetField.fixedField.value);
                PrefabBrushTool.DrawDottedLines(lastHitInfo, offsetField.fixedField.value);
                return;
            }

            PrefabBrushTool.DrawPoint(lastHitInfo.point + offsetField.minField.value);
            PrefabBrushTool.DrawPoint(lastHitInfo.point + offsetField.maxField.value);
        }

        private void UpdateMouseRaycast()
        {
            void CalculateHitOnPlane(Ray ray)
            {
                if (!PB_FakePlaneManger.IsUsingFakePlane()) return;
                isRaycastHit = PB_FakePlaneManger.Raycast(ray, out float _, out lastHitInfo);
                firstRaycastHitPoint = lastHitInfo.point;
            }

            isRaycastHit = false;
            isRaycastTagAllowed = true;
            _isTextureAllowed = true;
            RaycastMode raycastMode = GetRaycastMode();
            bool calculateMeshRaycast = raycastMode is RaycastMode.Mesh or RaycastMode.Both;
            bool calculatePhysicsRaycast = raycastMode is RaycastMode.Physical_Collider or RaycastMode.Both;

            bool meshRaycastHit = false;
            bool physicsRaycastHit = false;
            RaycastHit meshRaycastHitInfo = new();
            RaycastHit physicsRaycastHitInfo = new();
            Ray ray = PrefabBrushTool.GetMouseGuiRay();

            //Mesh Raycast
            if (calculateMeshRaycast)
            {
                Mesh batch = PB_MeshBatcher.BatchForRaycast();

                if (batch != null)
                {
                    meshRaycastHit = PbMeshRaycaster.Raycast(ray, batch, out MeshRaycastResult meshHit);
                    meshRaycastHitInfo = meshHit.ToHitInfo();

                    //Fake plane test
                    if (PB_FakePlaneManger.TestClosesPosition(ray, meshRaycastHitInfo, out RaycastHit outHit)) meshRaycastHitInfo = outHit;

                    if (!calculatePhysicsRaycast)
                    {
                        if (!meshRaycastHit)
                        {
                            Ray mouseRay = PrefabBrushTool.GetMouseGuiRay();
                            CalculateHitOnPlane(mouseRay);
                            return;
                        }

                        isRaycastHit = true;
                        lastHitInfo = meshRaycastHitInfo;
                        firstRaycastHitPoint = lastHitInfo.point;
                    }
                }
            }

            //Physics Raycast
            if (calculatePhysicsRaycast)
            {
                physicsRaycastHit = PrefabBrushTool.RaycastPhysicsGUI(sceneCamera.farClipPlane, layerMaskField.value, out physicsRaycastHitInfo, ray);
                if (!calculateMeshRaycast)
                {
                    if (!physicsRaycastHit)
                    {
                        CalculateHitOnPlane(ray);
                        return;
                    }

                    isRaycastHit = physicsRaycastHit;
                    lastHitInfo = physicsRaycastHitInfo;

                    if (!isRaycastHit) return;

                    if (PB_FakePlaneManger.TestClosesPosition(ray, lastHitInfo, out RaycastHit outHit))
                    {
                        lastHitInfo = outHit;
                        return;
                    }

                    string tag = lastHitInfo.collider.gameObject.tag;
                    //-1 means Everything: allow all tags.
                    isRaycastTagAllowed = tagMaskField.value == -1 || IsTagAllowed(tag, _currentTagsSelected);
                    _isTextureAllowed = PB_TextureMaskHandler.IsTextureValid(lastHitInfo.point);

                    return;
                }
            }

            //Both Raycast
            switch (physicsRaycastHit)
            {
                case false when !meshRaycastHit:
                    CalculateHitOnPlane(ray);
                    return;
                case false:
                    lastHitInfo = meshRaycastHitInfo;
                    isRaycastHit = true;
                    return;
            }

            if (!meshRaycastHit)
            {
                lastHitInfo = physicsRaycastHitInfo;
                isRaycastHit = true;
                return;
            }

            lastHitInfo = meshRaycastHitInfo.distance < physicsRaycastHitInfo.distance ? meshRaycastHitInfo : physicsRaycastHitInfo;
            isRaycastHit = true;
        }

        public RaycastMode GetRaycastMode()
        {
            //Same guards as GetPaintMode - the dropdown may not exist yet (GUI not built,
            //play mode label only) or may hold no value (unbound enum field)
            if (raycastModeDropdown == null || raycastModeDropdown.value == null) return RaycastMode.Mesh;
            return (RaycastMode)raycastModeDropdown.value;
        }

        private void OnActiveContextChanged()
        {
#if HARPIA_DEBUG
            Debug.Log($"[Prefab Brush - Unity.ToolManager] Active context changed to {ToolManager.activeContextType}");
#endif
            UpdateUITool();
        }

        public void OnTagMaskChanged(ChangeEvent<int> evt)
        {
#if HARPIA_DEBUG
            if (evt != null)
                Debug.Log($"Tag mask changed to {evt.newValue} | {tagMaskField.choices.Count} ");
#endif

            _currentTagsSelected = tagMaskField.GetSelectedChoices();

            tagMaskField.SetBackgroundColor(_currentTagsSelected.Count > 0 ? Color.clear : errorColorBG);

            if (_currentTagsSelected.Count == 0)
                _warningManager.ShowWarning(PbWarnings.WarningType.TagsNone, null);
            else
                _warningManager.RemoveWarning(PbWarnings.WarningType.TagsNone);

#if HARPIA_DEBUG
            Debug.Log($"Tag selected {string.Join(", ", _currentTagsSelected)}");
#endif
            PB_MeshBatcher.Dispose();
        }

        private void OnLayerMaskChanged(ChangeEvent<int> changeEvent)
        {
#if HARPIA_DEBUG
            Debug.Log($"Layer mask changed to {changeEvent.newValue}");
#endif

            layerMaskField.SetBackgroundColor(layerMaskField.value != 0 ? Color.clear : errorColorBG);

            if (changeEvent.newValue == 0)
                _warningManager.ShowWarning(PbWarnings.WarningType.RaycastLayerNone, null);
            else
                _warningManager.RemoveWarning(PbWarnings.WarningType.RaycastLayerNone);

            PB_MeshBatcher.Dispose();
        }

        private void OnClearListButton(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log("Clear list button clicked");
#endif

            bool confirmed = DisplayConfirmation("Are you sure you want to clear the prefab list? This action cannot be undone.");
            if (!confirmed) return;

            currentPrefabs?.Clear();
            prefabsUiHolder?.Clear();
            UpdateEmptyStateUI();
        }

        private void OnParentChanged(ChangeEvent<Object> evt)
        {
#if HARPIA_DEBUG
            Debug.Log("Parent changed");
#endif
            UpdateUITool();
        }

        private void OnCreateParentButton(ClickEvent evt)
        {
            string parentBar = parentNameInput.value;

            if (string.IsNullOrEmpty(parentBar))
            {
                DisplayError("Parent name cannot be empty");
                return;
            }

            //Check if parent already exists
            GameObject foundParent = GameObject.Find(parentBar);

            if (foundParent != null)
            {
                const string skipParentKey = "prefab-brush-skip-parent-popup";

                if (!EditorPrefs.GetBool(skipParentKey, false))
                {
                    int option = EditorUtility.DisplayDialogComplex("Prefab Brush",
                        $"There's already a object named {parentBar}.\nDo you want ot use it as parent?",
                        "Yes and don't ask me again", "No", "Yes");

                    // 0 -> yes and don't ask
                    // 2 -> Yes
                    // 1 -> no

                    switch (option)
                    {
                        //If no
                        case 1: return;
                        //If save
                        case 0:
                            EditorPrefs.SetBool(skipParentKey, true);
                            break;
                    }
                }
            }
            else
            {
                //Create a new parent
                foundParent = new GameObject(parentBar);
            }

            //The field's objectType is Transform, a GameObject would fail the cast in GetParent()
            parentField.value = foundParent.transform;
        }

        private bool DisplayConfirmation(string msg)
        {
            return EditorUtility.DisplayDialog("Prefab Brush", msg, "Yes", "Cancel");
        }

        public static void DisplayError(string msg)
        {
            EditorUtility.DisplayDialog("Prefab Brush - Error", msg, "Ok");
        }

        private static string GetOwnScriptFolder()
        {
            if (!string.IsNullOrEmpty(_ownScriptFolder)) return _ownScriptFolder;

            foreach (string guid in AssetDatabase.FindAssets("t:MonoScript PrefabBrush"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                MonoScript ms = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                if (ms == null || ms.GetClass() != typeof(PrefabBrush)) continue;

                _ownScriptFolder = Path.GetDirectoryName(path)?.Replace('\\', '/');
                return _ownScriptFolder;
            }

            return null;
        }

        public static VisualTreeAsset LoadVisualTreeAsset(string xmlFileNameLocal, ref string visualTreeGuid)
        {
            string ownFolder = GetOwnScriptFolder();
            string xmlFilePath = AssetDatabase.GUIDToAssetPath(visualTreeGuid);

            //Only trust the cached GUID if it resolves inside our own package folder. A stale or
            //foreign GUID (e.g. from a duplicate install) is discarded so we re-resolve locally.
            if (!string.IsNullOrEmpty(xmlFilePath) && !string.IsNullOrEmpty(ownFolder) &&
                !xmlFilePath.Replace('\\', '/').StartsWith(ownFolder + "/", StringComparison.OrdinalIgnoreCase))
                xmlFilePath = null;

            if (string.IsNullOrEmpty(xmlFilePath))
            {
                //Scope the search to this script's own folder first so a duplicate copy of Prefab
                //Brush anywhere else in the project can never shadow the correct .uxml.
                string[] foundGUIDs = string.IsNullOrEmpty(ownFolder)
                    ? Array.Empty<string>()
                    : AssetDatabase.FindAssets(xmlFileNameLocal, new[] { ownFolder });

                //Fallback to the original project-wide search if nothing was found locally.
                if (foundGUIDs.Length == 0)
                    foundGUIDs = AssetDatabase.FindAssets(xmlFileNameLocal);

                if (foundGUIDs.Length == 0)
                {
                    DisplayError($"Could not find the {xmlFileNameLocal}.uxml, did you renamed the file? If so rename it {xmlFileNameLocal}.uxml");
                    return null;
                }

                //get the first found path
                visualTreeGuid = foundGUIDs[0];
                xmlFilePath = AssetDatabase.GUIDToAssetPath(visualTreeGuid);
            }

            VisualTreeAsset loaded = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(xmlFilePath);
            if (loaded == null) Debug.LogError($"{DebugLogStart} Could not load file at {xmlFilePath}");

            return loaded;
        }

        public static void Remove(PbPrefabUI pbPrefabData)
        {
            //Null checks - window may be gone or its editor state destroyed (domain reload / play mode)
            if (instance == null || pbPrefabData == null) return;

            //Get the main objects - recreate the state if it was destroyed
            instance.CreateSerializedObject();
            PrefabBrushTemplate templateObject = instance._temporaryTemplate;
            SerializedObject serializedObject = instance._serializedObject;
            if (templateObject == null || templateObject.prefabs == null) return;

            //Record Undo
            Undo.RecordObject(templateObject, "Prefab Brush - Remove Prefab");

            //Remove
            templateObject.prefabs.Remove(pbPrefabData);

            //Update the serialized object
            serializedObject?.Update();

            //If this prefab is the one being painted in precision mode, stop painting it
            PbPrecisionModeManager.OnPrefabRemoved(pbPrefabData);

            //Update the UI
            if (instance.CurrentPrefabsCount == 0) instance.ExitTool();
        }

        public PbPrefabUI GetRandomPrefab(bool select, params GameObject[] exclude)
        {
            bool isPrecision = GetPaintMode() == PaintMode.Precision;

            _randomPrefabCandidates.Clear();
            foreach (PbPrefabUI e in currentPrefabs)
            {
                if (!isPrecision && !e.selected) continue;
                if (exclude.Length > 0 && Array.IndexOf(exclude, e.prefabToPaint) >= 0) continue;
                _randomPrefabCandidates.Add(e);
            }

            if (_randomPrefabCandidates.Count == 0) return null;

            PbPrefabUI randomObj = _randomPrefabCandidates[Random.Range(0, _randomPrefabCandidates.Count)];

            if (select) randomObj.Select();

            return randomObj;
        }

        public List<string> GetPrefabGUIDs()
        {
            List<string> guids = new();

            foreach (PbPrefabUI prefab in currentPrefabs)
            {
                string guid = prefab.GetGuid();
                if (string.IsNullOrEmpty(guid)) continue;
                guids.Add(guid);
            }

            return guids;
        }

        public bool IsTagAllowed(string gameObjectTag, List<string> allowedTags)
        {
            if (string.IsNullOrEmpty(gameObjectTag)) return true;
            if (allowedTags == null) return false;
            if (allowedTags.Count == 0) return false;
            return allowedTags.Contains(gameObjectTag);
        }

        //Also apply physics
        public static PrefabBrushObject RegisterObject(GameObject go)
        {
#if HARPIA_DEBUG
            //Debug.Log($"[Physics] Registering object {go.name}");
#endif

            if (instance.makeObjectsStaticToggle.value)
                go.isStatic = true;

            //Already has the component
            PrefabBrushObject brushObject = null;
            if (go.TryGetComponent(typeof(PrefabBrushObject), out Component com))
                brushObject = com as PrefabBrushObject;
            else
                brushObject = go.AddComponent<PrefabBrushObject>();

            bool erasable = instance.makeErasableToggle.value;
            bool clippingTest = instance.addToClippingCheckToggle.value;
            bool usingPhysics = PbPhysicsSimulator.IsUsingPhysics();

            brushObject.Init(erasable, clippingTest);
            if (usingPhysics)
            {
                PbPhysicsSimulator.CacheRigidbodyData(go, true);
                PbPhysicsSimulator.ApplyImpulse(go);
            }

            return brushObject;
        }

        public void MovePrefabCard(PbPrefabUI pbPrefabUI, bool isLeft)
        {
            //get the card index in the list
            int index = currentPrefabs.IndexOf(pbPrefabUI);
            int newIndex = isLeft ? index - 1 : index + 1;

#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] MovePrefabCard - index {index} - new index {newIndex}");
#endif

            if (newIndex < 0 || newIndex >= currentPrefabs.Count)
            {
                Debug.LogWarning($"[{DebugLogStart}] Could Not Move Prefab Card");
                return;
            }

            //swap the cards
            PbPrefabUI temp = currentPrefabs[newIndex];
            currentPrefabs[index] = temp;
            currentPrefabs[newIndex] = pbPrefabUI;

            RefreshPrefabCardsUI();
        }

        public void MovePrefabCardTo(PbPrefabUI pbPrefabUI, int newIndex)
        {
            int index = currentPrefabs.IndexOf(pbPrefabUI);
            newIndex = Mathf.Clamp(newIndex, 0, currentPrefabs.Count - 1);

#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] MovePrefabCardTo - index {index} - new index {newIndex}");
#endif

            if (index < 0 || index == newIndex) return;

            currentPrefabs.RemoveAt(index);
            currentPrefabs.Insert(newIndex, pbPrefabUI);

            RefreshPrefabCardsUI();
        }

        private void RefreshPrefabCardsUI()
        {
            prefabsUiHolder.Clear();
            foreach (PbPrefabUI ui in currentPrefabs) ui.InstantiateUI();
        }

        public void LoadTemplate(PrefabBrushTemplate prefabBrushTemplate)
        {
            if (IsTemplateModified())
            {
                bool proceed = EditorUtility.DisplayDialog("Unsaved Template Changes",
                    $"Your current brush settings have unsaved changes.\n\nLoading '{prefabBrushTemplate.name}' will discard them.",
                    "Load Anyway", "Cancel");

                if (!proceed)
                {
                    _templatesDropdown?.SetValueWithoutNotify(PrefabBrushTemplate.GetCurrentTemplateName());
                    return;
                }
            }

            _lastLoadedTemplate = prefabBrushTemplate;

            PrefabBrushTemplate.SetLastTemplate(_lastLoadedTemplate.name);
            PbPrecisionModeManager.DisposePrecisionMode();

            _temporaryTemplate.CloneFrom(prefabBrushTemplate);
            if (_temporaryTemplate.paintMode is PaintMode.Eraser or PaintMode.Edit) _temporaryTemplate.paintMode = PaintMode.Precision;
            _temporaryTemplate.SetAllFoldoutsOpen(true);

            _serializedObject.Update();

            //Update the UI
            PB_SnappingManager.LoadTemplate(_temporaryTemplate);
            PbTerrainHandler.LoadTemplate(_temporaryTemplate);
            vfxObject?.LoadValues(_temporaryTemplate);
            PbPrecisionModeManager.LoadOffsetsFromTemplate(_temporaryTemplate);

            if (_lastLoadedTemplate.prefabs != null)
                foreach (PbPrefabUI prefab in _lastLoadedTemplate.prefabs)
                {
                    if (prefab == null) continue;
                    if (prefab.prefabToPaint == null)
                    {
                        Debug.LogWarning($"{DebugLogStart} Could not load prefab from template. Reason: Prefab is null, please remove it from your template {_lastLoadedTemplate.name}.");
                        continue;
                    }

                    AddPrefab(prefab);
                }

            UpdateUITool();
            UpdatePrefabList();

            if (GetPaintMode() == PaintMode.Precision && currentPrefabs.Count > 0) currentPrefabs[0].Select();

            _templatesDropdown.SetValueWithoutNotify(_lastLoadedTemplate.name);
            UpdatePresetBar();

            TakeTemplateSnapshot();
        }

        public bool HasAnyPrefabsWithPhysics()
        {
            foreach (PbPrefabUI prefabUI in currentPrefabs)
            {
                if (prefabUI == null) continue;
                if (!prefabUI.AllowsPhysicsPlacement()) continue;
                return true;
            }

            return false;
        }

        /// <summary>
        ///     This is useful for forcing the UNDO working making
        /// </summary>
        public void FocusHiddenElement()
        {
            _hiddenField.Focus();
        }

        public void UpdateScrollMarginTop()
        {
            _requiresTopRecalculation = true;
        }

        private void UpdateScrollMarginTopPrivate()
        {
            if (top == null) return;
            _requiresTopRecalculation = false;

            float topHeight = top.layout.height;
            if (float.IsNaN(topHeight)) return; //Layout not resolved yet

            float newMargin = topHeight + 10;

            //Skip the style write (and the relayout it triggers) when nothing changed
            if (Mathf.Approximately(mainScroll.resolvedStyle.marginTop, newMargin)) return;

            mainScroll.style.marginTop = newMargin;
            top.MarkDirtyRepaint();
            mainScroll.MarkDirtyRepaint();
        }

        #region Enums

        public enum PivotMode
        {
            MeshPivot,
            Bounds_Center,
            Bounds_Center_Bottom,
            Bounds_Center_Top,
            Bounds_Center_Forward,
            Bounds_Center_Back,
            Bounds_Center_Left,
            Bounds_Center_Right,
            Prefab_Brush_Pivot_Component
        }

        public enum PaintMode
        {
            Multiple,
            Precision,
            Eraser,
            Edit
        }

        /// <summary>
        ///     Paint sub-modes in the "Use Mode" dropdown, synced with
        ///     <see cref="PaintMode" /> Multiple/Precision.
        /// </summary>
        public enum BrushMode
        {
            Multiple,
            Precision
        }

        public enum RaycastMode
        {
            Physical_Collider,
            Mesh,
            Both
        }

        public enum Vector3Mode
        {
            Fixed,
            Random
        }

        public enum Vector3ModeUniform
        {
            Fixed,
            Random,
            Random_Uniform
        }

        public enum RotationTypes
        {
            Fixed,
            Random,
            Scene_Camera_Rotation,
            Look_At_Object
        }

        public enum ParentMode
        {
            No_Parent,
            Fixed_Transform,
            Hit_Surface_Object
        }

        #endregion

        #region VisualElementsVariables

        private VisualElement _shortcutParent;
        private PaintMode? _renderedShortcutMode;
        private VisualElement _renderedShortcutParent;
        private int _renderedShortcutRevision = -1;
        public VisualElement prefabsUiHolder;
        private ToolbarSearchField _prefabSearchField;
        private const string PrefabSearchPrefsKey = "PB-prefabs-search";
        private Slider _prefabThumbSizeSlider;
        private const string PrefabThumbSizePrefsKey = "PB-prefab-thumb-size";
        private VisualElement _statusBackground;
        private VisualElement _addSelectedPrefabsPanel;

        private DefaultEnumField pivotMode;
        private DefaultEnumField paintModeDropdown;
        private DefaultEnumField _brushModeDropdown;
        internal DefaultEnumField parentModeDropdown;
        private DefaultEnumField raycastModeDropdown;

        private Label _dragAndDropLabel;
        private Label _statusLabel;
        private Label _addSelectedPrefabsLabel;
        private Label _requiredParentWarningLabel;

        public Slider brushRadiusSlider;

        public Slider sliderBrushStrength;
        public Slider clippingToleranceSlider;

        public Toggle useAngleLimitsToggle;
        public Toggle showBoundsToggle;
        public Toggle showRaycastHitPoint;

        public Toggle precisionModeAddMeshToBatch;

        public Toggle _showWorldLines;

        public Toggle toggleAlignToHit;

        public Toggle precisionModeChangePrefabToggle;
        public Toggle keepPrecisionOffsetsToggle;

        private Foldout _brushFoldout;
        private Foldout _precisionModeFoldout;

        private FloatField angleMinField;
        private FloatField angleMaxField;
        public FloatField precisionModeRotationAngle;
        public FloatField worldLinesDistance;

        public TextField parentNameInput;

        private Button _statusButton;
        private Button _paintModeButton;
        private Button _eraserModeButton;
        private Button _editModeButton;
        private Toggle _overlayToggle;
        private Button createParentButton;
        private Button _addSelectedPrefabsButton;

        public MaskField tagMaskField;
        public ObjectField parentField;
        public MinMaxSlider angleLimitsField;
        public LayerMaskField layerMaskField;
        public DropdownField _templatesDropdown;
        private VisualElement _presetBar;
        private Foldout _presetBarFoldout;

        public Camera sceneCamera;
        public bool isRaycastHit;
        public Vector3 firstRaycastHitPoint;
        public RaycastHit lastHitInfo;

        [FormerlySerializedAs("_randomPointInsideDisc")]
        public Vector3 randomPointInsideDisc;

        private string _dragAndDropOriginalText;

        public bool _isMouse0Down; //Left
        public bool _isMouse1Down; //Right 
        private bool _isShiftDown;
        private bool _isAltDown;
        private bool _isCtrlDown;
        private bool _successPainted;

        private bool isXDown;
        private bool isYDown;
        private bool isZDown;
        private bool isChangeSizeDown;
        private bool isAdjustDistanceFromGroundDown;
        private bool _freeRotation;
        private bool _freeTerrainOffset;
        private bool _freeOffsetPosition;
        private bool _freeScale;
        private bool _lastIsMouseOverWindow;

        private Vector2 mouse0DownPosition;
        private Vector2 _lastMousePosCtrl;
        private Vector2 _lastMousePosShift;

        public List<string> _currentTagsSelected;

        private List<GameObject> _prefabsToAddFromSelection;

        //Self-healing: the temporary template is a non-asset ScriptableObject and can be
        //destroyed by domain reloads / play mode transitions before OnFocus recreates it.
        //Recreate it lazily instead of throwing NREs in every UI callback (see v1.3->1.5 upgrade reports).
        public List<PbPrefabUI> currentPrefabs
        {
            get
            {
                if (_temporaryTemplate == null) CreateSerializedObject();
                return _temporaryTemplate == null ? null : _temporaryTemplate.prefabs;
            }
        }

        public int CurrentPrefabsCount => currentPrefabs?.Count ?? 0;

        #endregion

        #region StaticVariables

        private const float BrushSizeIncrement = 0.06f;
        private const float BrushRadiusAnimationSpeed = 14f;
        private const string XmlFileName = "PrefabBrushXML";

        public static float deltaTime;
        private static Mesh _sphereMesh;
        private static Material _defaultMaterial;
        private static string _visualTreeGuid;
        private static double LastMouse0DownTime;
        private static double lastRepaintTime;
        private static double nextNoPrefabSelectedWarningTime;
        public static PrefabBrush instance;
        public static PrefabBrushTemplate _lastLoadedTemplate;

        private static PaintMode lastMode = PaintMode.Precision;
        private static bool isRaycastTagAllowed;
        private static bool _isTextureAllowed;
        internal static Color errorColorBG = new(1f, 0f, 0f, 0.25f);

        private static readonly Color activeButtonColor = new(0f, 1f, 0.61f, 0.39f);
        public static readonly Color _styleBackgroundColorGreen = new(0f, 1f, 0f, 0.4f);

        public const string DebugLogStart = "[Prefab Brush]";
        //private static double mouse0DownTime => EditorApplication.timeSinceStartup - LastMouse0DownTime;

        public VisualElement top;
        public ScrollView mainScroll;
        public VisualElement paintModePanel;
        private bool _isSettingsOpen;
        private VisualElement placementSection;
        public Vector3ModeElement scaleField;
        public Vector3ModeElement offsetField;
        public RotationTypeElement rotationField;

        private Label notAvailableInPlayModeLabel;
        public PrefabBrushTemplate _temporaryTemplate;
        public SerializedObject _serializedObject;
        private FloatField _hiddenField;
        private double _lastUpdateListTime;
        public PB_AdvancedSettings advancedSettings;
        private Vector2 _lastMousePos;
        public Toggle _toggleUniformScaleParent;
        public Toggle makeErasableToggle;
        public Toggle makeObjectsStaticToggle;
        public Toggle addToClippingCheckToggle;
        public Toggle _alignToHitAxisX;
        public Toggle _alignToHitAxisY;
        public Toggle _alignToHitAxisZ;
        public FloatField alignToHitDistance;
        private bool _isMouseOnSceneView;
        private PB_Review _review;

        /// <summary>
        ///     The position of the mouse when starting a shortcut that requires mouse movement
        /// </summary>
        private Vector2 _shortcutStartMousePosNative;

        private Vector2 _shortcutStartMousePosUnity;
        private bool _resetMousePos;
        internal PbSpecialEffects vfxObject;
        internal PbWarnings _warningManager;
        private bool _requiresTopRecalculation;
        private Vector2 _lastScreenSize;
        private bool _isBrushRadiusAnimating;
        private float _displayedBrushRadius;
        private double _lastBrushRadiusAnimationTime;

        private Label _dragDropLabel;

        //Unsaved template changes tracking
        private Foldout _templateSectionFoldout;
        private string _loadedTemplateSnapshot;
        private bool _templateModifiedIndicator;
        private double _nextTemplateDirtyCheck;
        private double _takeSnapshotAt = -1;

        #endregion

        #region UnityMessages

        [MenuItem("Tools/Prefab Brush/Open Prefab Brush", false, 1)]
        public static void ShowWindow()
        {
            if (instance != null)
            {
                //Window already exists - bring it to front instead of silently doing nothing
                instance.Show();
                instance.Focus();
                return;
            }

            Type inspectorType = Type.GetType("UnityEditor.InspectorWindow,UnityEditor.dll");
            PrefabBrush wnd = GetWindow<PrefabBrush>(inspectorType);

            wnd.titleContent = new GUIContent("Prefab Brush");
        }

#if HARPIA_DEBUG
        [DrawGizmo(GizmoType.NonSelected)]
        public static void OnDrawGizmos(PrefabBrushObject target, GizmoType gizmoType)
        {
            //PB_MeshBatcher.DebugDrawCurrentMesh();
        }
#endif

        private void OnDisable()
        {
            PrefabBrushTool.isUsingTool = false;
            PbPhysicsSimulator.Dispose();
            PrefabBrushOverlay.VisibilityChanged -= OnOverlayVisibilityChanged;
            ExitTool();
        }

        private void OnHierarchyChanged()
        {
            PbTerrainHandler.InvalidateTerrainCache();
            _warningManager?.RefreshWarnings();
        }

        private void OnGUI()
        {
            if (Event.current.type == EventType.KeyDown)
            {
                PB_ModularShortcuts.UpdateAssignKey();
                UseCurrentEventPB();
            }
        }

        private void OnDestroy()
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] On Destroy called ");
#endif

            //Clear the instance first so a Dispose failure below
            //can never leave a stale instance (which would block ShowWindow)
            instance = null;
            PbShortcutManager.Dispose();

            PB_ThumbnailGenerator.Dispose();

            //Events
            SceneView.duringSceneGui -= OnSceneGUI;
            Undo.undoRedoPerformed -= OnUndoRedo;

            ToolManager.activeContextChanged -= OnActiveContextChanged;
            ToolManager.activeToolChanged -= OnActiveToolChanged;
            ToolManager.activeContextChanging -= OnActiveContextChanging;
            ToolManager.activeToolChanging -= OnActiveToolChanging;

            PrefabStage.prefabStageClosing -= OnPrefabStageClosing;
            PrefabStage.prefabStageOpened -= OnPrefabStageOpened;
            PrefabStage.prefabStageDirtied -= OnPrefabStageDirtied;

            EditorSceneManager.sceneClosing -= OnSceneClosing;
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneSaved -= OnSceneSaved;

            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            AssemblyReloadEvents.afterAssemblyReload -= OnAfterAssemblyReload;
            CompilationPipeline.compilationStarted -= OnCompilationStarted;

            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.hierarchyChanged -= OnHierarchyChanged;
            vfxObject?.Dispose();

#if UNITY_2022_2_OR_NEWER
            EditorApplication.focusChanged -= OnEditorFocusChanged;
#endif

            if (_serializedObject != null) _serializedObject.Dispose();
            if (_temporaryTemplate != null) DestroyImmediate(_temporaryTemplate);

            EditorApplication.update -= OnEditorUpdate;
            Selection.selectionChanged -= OnSelectionChanged;
        }

        private void OnUndoRedo()
        {
            //Get the undo message
            string message = Undo.GetCurrentGroupName();
            PrefabBrushObject.Dispose();
            UpdatePrefabList();

            if (!PB_UndoManager.IsUndoMessage(message)) return;

            PbBoundsManager.DisposeBounds();
            PbMultipleModeManager.DisposeAddedGameObjects();
            PbTerrainHandler.Dispose();
#if HARPIA_DEBUG
            Debug.Log($"[Prefab Brush] Undo/Redo {message}");
#endif
        }

        public void CreateGUI()
        {
            if (Application.isPlaying)
            {
                notAvailableInPlayModeLabel = new Label("\nPrefab Brush is not available in play mode\nIt will load automatically when you exit play mode...") { style = { fontSize = 20, unityTextAlign = TextAnchor.MiddleCenter } };
                rootVisualElement.Add(notAvailableInPlayModeLabel);

                //on state changed
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

                return;
            }

            //Temporary Template

            CreateSerializedObject();

            instance = this;
            if (notAvailableInPlayModeLabel != null) notAvailableInPlayModeLabel.RemoveFromHierarchy();
            VisualTreeAsset tree = LoadVisualTreeAsset(XmlFileName, ref _visualTreeGuid);
            tree.CloneTree(rootVisualElement);
            VisualElement root = rootVisualElement;

            //Foldouts
            //Foldout states are global (EditorPrefs), handled inside InitAllFoldouts
            PrefabBrushTool.InitAllFoldouts(root);
            Foldout templateSectionFoldout = root.Q<Foldout>("template-section");
            _templateSectionFoldout = templateSectionFoldout;
            Foldout mainSettingsSection = root.Q<Foldout>("main-settings-foldout");
            Foldout parentSection = root.Q<Foldout>("parent-section");
            Foldout brushSection = root.Q<Foldout>("brush-section");
            Foldout placemenSection = root.Q<Foldout>("placement-section");
            Foldout transformSection = root.Q<Foldout>("transform-section");
            Foldout advancedSection = root.Q<Foldout>("advanced-options-section");

            //Top buttons
            paintModePanel = root.Q<VisualElement>("paint-mode");
            VisualElement topMenuButtonsHolder = root.Q<VisualElement>("top-menu");
            _eraserModeButton = topMenuButtonsHolder.Q<Button>("erase-mode-button");
            _paintModeButton = topMenuButtonsHolder.Q<Button>("paint-mode-button");
            _editModeButton = topMenuButtonsHolder.Q<Button>("edit-mode-button");
            root.Q<Button>("documentation-button").RegisterCallback<ClickEvent>(_ => OpenDocumentation());
            root.Q<Button>("settings-button").RegisterCallback<ClickEvent>(OnSettingsModeButtonClick);

            //Bottom-bar toggle that mirrors the Prefab Brush scene overlay visibility.
            //Only shown while the tool is running (handled in UpdateUITool).
            _overlayToggle = root.Q<Toggle>("overlay-toggle");
            if (_overlayToggle != null)
            {
                _overlayToggle.SetValueWithoutNotify(PrefabBrushOverlay.IsOverlayVisible());
                _overlayToggle.RegisterValueChangedCallback(evt => PrefabBrushOverlay.SetOverlayVisible(evt.newValue));
                //Keep the toggle in sync when the overlay is shown/hidden from the Scene View itself.
                PrefabBrushOverlay.VisibilityChanged -= OnOverlayVisibilityChanged;
                PrefabBrushOverlay.VisibilityChanged += OnOverlayVisibilityChanged;
            }

            _paintModeButton.RegisterCallback<ClickEvent>(OnPaintModeButtonClick);
            _eraserModeButton.RegisterCallback<ClickEvent>(OnEraseModeButtonClick);
            _editModeButton.RegisterCallback<ClickEvent>(OnEditModeButtonClick);

            top = root.Q<VisualElement>("top");
            mainScroll = root.Q<ScrollView>("main-scroll");

            //Update the scroll margin as soon as the header height changes,
            //avoiding the OnInspectorUpdate polling (~100ms lag)
            top.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                if (Mathf.Approximately(evt.oldRect.height, evt.newRect.height)) return;
                UpdateScrollMarginTopPrivate();
            });

            //Custom props
            CustomPrefabProps.Init(root);

            //Main Panels
            root.Q<VisualElement>("settings-mode");

            //Prefabs selected section
            _addSelectedPrefabsPanel = paintModePanel.Q("add-selected-objects");
            _addSelectedPrefabsButton = _addSelectedPrefabsPanel.Q<Button>("add-selected-objects-button");
            _addSelectedPrefabsLabel = _addSelectedPrefabsPanel.Q<Label>("add-selected-objects-label");
            _addSelectedPrefabsPanel.SetActive(false);
            _addSelectedPrefabsButton.RegisterCallback<ClickEvent>(OnAddSelectedPrefabsButton);

            //Section
            placementSection = paintModePanel.Q<VisualElement>("placement-section");

            //status
            _statusBackground = root.Q<VisualElement>("status-section");
            _statusLabel = _statusBackground.Q<Label>("status");
            _statusButton = _statusBackground.Q<Button>("start-brush");
            _statusButton.RegisterCallback<ClickEvent>(OnStartButton);

            Button revealTemplateButton = templateSectionFoldout.Q<Button>("reveal-template");
            revealTemplateButton.RegisterCallback<ClickEvent>(OnRevealTemplateButton);

            Button saveTemplateButton = templateSectionFoldout.Q<Button>("save-template");
            saveTemplateButton.RegisterCallback<ClickEvent>(OnSaveTemplateButton);

            //Prefabs
            prefabsUiHolder = paintModePanel.Q<VisualElement>("prefabs-holder");
            prefabsUiHolder.Clear();

            //Prefabs search bar - restore persisted search term
            _prefabSearchField = paintModePanel.Q<ToolbarSearchField>("prefabs-search");
            _prefabSearchField.SetValueWithoutNotify(EditorPrefs.GetString(PrefabSearchPrefsKey, ""));
            _prefabSearchField.RegisterValueChangedCallback(evt =>
            {
                EditorPrefs.SetString(PrefabSearchPrefsKey, evt.newValue);
                ApplyPrefabSearchFilter();
            });

            //Thumbnail size slider, persisted.
            _prefabThumbSizeSlider = paintModePanel.Q<Slider>("prefab-thumb-size");
            if (_prefabThumbSizeSlider != null)
            {
                float savedScale = EditorPrefs.GetFloat(PrefabThumbSizePrefsKey, 1f);
                PbPrefabUI.SizeScale = savedScale;
                _prefabThumbSizeSlider.SetValueWithoutNotify(savedScale);
                _prefabThumbSizeSlider.RegisterValueChangedCallback(evt =>
                {
                    EditorPrefs.SetFloat(PrefabThumbSizePrefsKey, evt.newValue);
                    PbPrefabUI.SizeScale = evt.newValue;
                    ApplyPrefabThumbSize();
                });
            }

            Button clearListButton = paintModePanel.Q<Button>("clear-list");
            clearListButton.RegisterCallback<ClickEvent>(OnClearListButton);

            //Parent
            parentModeDropdown = parentSection.Q<DefaultEnumField>("parenting-mode");
            parentModeDropdown.Init(ParentMode.No_Parent);
            parentModeDropdown.BindProperty(_serializedObject.FindProperty(PrefabBrushTemplate.ParentMode));
            parentModeDropdown.RegisterValueChangedCallback(OnParentModeChanged);
            _requiredParentWarningLabel = parentSection.Q<Label>("required-parent-label");

            _toggleUniformScaleParent = parentSection.Find<Toggle>("uniform-scaled-parent-only", PrefabBrushTemplate.UniformScaleParent);

            parentField = parentSection.Find<ObjectField>("parent", PrefabBrushTemplate.ParentObject);
            parentField.objectType = typeof(Transform);
            parentField.RegisterValueChangedCallback(OnParentChanged);

            parentNameInput = parentSection.Find<TextField>("parent-name", PrefabBrushTemplate.ParentName);
            createParentButton = parentSection.Q<Button>("create-parent");
            createParentButton.RegisterCallback<ClickEvent>(OnCreateParentButton);

            //Mode
            paintModeDropdown = root.Q<DefaultEnumField>("mode-dropdown");
            paintModeDropdown.Init(lastMode);
            paintModeDropdown.BindProperty(_serializedObject.FindProperty(PrefabBrushTemplate.PaintMode));
            paintModeDropdown.RegisterValueChangedCallback(OnModeChanged);

            //The visible "Use Mode" dropdown only offers the paint sub-modes (Multiple/Precision).
            //Eraser and Edit come from the top tabs, so they are excluded here.
            //The paintModeDropdown above remains the internal source of truth (bound to the template
            //and able to hold Eraser/Edit) but is hidden; this proxy mirrors and drives it.
            paintModeDropdown.style.display = DisplayStyle.None;
            _brushModeDropdown = new DefaultEnumField("Use Mode") { name = "brush-mode-dropdown" };
            _brushModeDropdown.Init(BrushMode.Precision);
            _brushModeDropdown.tooltip = "Precision: one prefab per click (Shortcut: P)\n\nMultiple: many per click (Shortcut: U)";
            if (GetPaintMode() is PaintMode.Multiple or PaintMode.Precision)
                _brushModeDropdown.SetValueWithoutNotify((BrushMode)(int)GetPaintMode());
            paintModeDropdown.parent.Insert(paintModeDropdown.parent.IndexOf(paintModeDropdown), _brushModeDropdown);
            _brushModeDropdown.RegisterValueChangedCallback(OnBrushModeDropdownChanged);

            //Shortcuts
            _shortcutParent = root.Q<Label>("shortcuts-label").parent;

            //Texture Mask
            PbTerrainHandler.ShowAlert();

            //Precision Mode
            _precisionModeFoldout = root.Q<Foldout>("single-section");
            precisionModeChangePrefabToggle = _precisionModeFoldout.Find<Toggle>("single-mode-change-prefab", PrefabBrushTemplate.PrecisionModeChangePrefabAfterPlacing);

            keepPrecisionOffsetsToggle = new Toggle("Keep Scroll Offset After Placing")
            {
                name = "single-mode-keep-offsets",
                tooltip = "Keep scrollwheel rotation and height (V) offsets for next placements instead of resetting. Saved per-template."
            };
            foreach (string ussClass in precisionModeChangePrefabToggle.GetClasses()) keepPrecisionOffsetsToggle.AddToClassList(ussClass);
            keepPrecisionOffsetsToggle.BindProperty(_serializedObject.FindProperty(PrefabBrushTemplate.KeepPrecisionOffsets));
            precisionModeChangePrefabToggle.parent.Insert(precisionModeChangePrefabToggle.parent.IndexOf(precisionModeChangePrefabToggle) + 1, keepPrecisionOffsetsToggle);
            precisionModeAddMeshToBatch = _precisionModeFoldout.Find<Toggle>("single-mode-add-mesh", PrefabBrushTemplate.PrecisionModeAddMesh);

            precisionModeRotationAngle = _precisionModeFoldout.Find<FloatField>("shortcut-rotation-angle", PrefabBrushTemplate.PrecisionModeRotationAngle);

            precisionModeRotationAngle.AddManipulator(new ContextualMenuManipulator(evt =>
            {
                for (int i = 5; i <= 90; i += 5)
                {
                    int i1 = i;
                    evt.menu.AppendAction($"Set to {i}", _ => precisionModeRotationAngle.value = i1, DropdownMenuAction.AlwaysEnabled);
                }
            }));

            precisionModeRotationAngle.RegisterValueChangedCallback(OnPrecisionModeRotationAngleChanged);

            PB_FakePlaneManger.Init(root);

            PbPhysicsSimulator.Init(root);

            //Drag and drop
            _dragAndDropLabel = root.Q<Label>("drag-drop-text");
            _dragAndDropOriginalText = _dragAndDropLabel.text;
            VisualElement dragAndDropSection = root.Q<VisualElement>("drag-drop-section");
            dragAndDropSection.RegisterCallback<DragEnterEvent>(OnDragAndDropPrefabsEnter);
            dragAndDropSection.RegisterCallback<DragExitedEvent>(OnDragPrefabsExit);
            dragAndDropSection.RegisterCallback<DragLeaveEvent>(OnDragPrefabsLeave);

            //Brush
            _brushFoldout = root.Q<Foldout>("brush-section");

            brushRadiusSlider = _brushFoldout.Find<Slider>("size", PrefabBrushTemplate.BrushSize);
            brushRadiusSlider.RegisterFocusEvents_PB();
            brushRadiusSlider.SetValueWithoutNotify(10);
            PB_EditorInputSliderMinMax.LoadSliderMinMaxValues(brushRadiusSlider, "pb-radius");
            brushRadiusSlider.AddManipulator(new ContextualMenuManipulator(evt => { evt.menu.AppendAction("Set Range Values", _ => PB_EditorInputSliderMinMax.Show("Update Slider Range", brushRadiusSlider, "pb-radius"), DropdownMenuAction.AlwaysEnabled); }));

            sliderBrushStrength = _brushFoldout.Find<Slider>("strength", PrefabBrushTemplate.BrushStrength);
            sliderBrushStrength.lowValue = 0.01f;
            sliderBrushStrength.highValue = 1f;
            //brushRadiusSlider.BindProperty(_serializedObject.FindProperty(PrefabBrushTemplate.BrushRadius));

            //Eraser
            PbEraserManager.Init(root);

            //Erase with physics (manual delete-with-physics control, erase mode only)
            PbEraseWithPhysics.Init(root);

            //Edit Mode
            PbEditModeManager.Init(root);

            //Snapping
            PB_SnappingManager.Init(placemenSection, _serializedObject);

            //Raycast mode
            raycastModeDropdown = mainSettingsSection.Q<DefaultEnumField>("raycast-mode");
            raycastModeDropdown.Init(RaycastMode.Mesh);
            raycastModeDropdown.BindProperty(_serializedObject.FindProperty(PrefabBrushTemplate.RaycastMode));
            raycastModeDropdown.RegisterValueChangedCallback(OnRaycastModeChanged);

            //Pivot mode
            pivotMode = root.Q<DefaultEnumField>("pivot-mode");
            pivotMode.Init(PivotMode.MeshPivot);
            pivotMode.BindProperty(_serializedObject.FindProperty(PrefabBrushTemplate.PivotModeValue));
            pivotMode.RegisterValueChangedCallback(OnPivotModeChanged);

            offsetField = new Vector3ModeElement(transformSection, "offset-type", "offset-fixed", "offset-max", "offset-min", "", false, PrefabBrushTemplate.OffsetMode, PrefabBrushTemplate.FixedOffset, PrefabBrushTemplate.MaxOffset, PrefabBrushTemplate.MinOffset, null, null, null);
            offsetField.RegisterFocusEvents();
            offsetField.enumField.RegisterValueChangedCallback(_ => PbPrecisionModeManager.UpdateCurrentOffset());
            offsetField.fixedField.RegisterValueChangedCallback(_ => PbPrecisionModeManager.UpdateCurrentOffset());
            offsetField.maxField.RegisterValueChangedCallback(_ => PbPrecisionModeManager.UpdateCurrentOffset());
            offsetField.minField.RegisterValueChangedCallback(_ => PbPrecisionModeManager.UpdateCurrentOffset());

            toggleAlignToHit = transformSection.Find<Toggle>("align-with-ground", PrefabBrushTemplate.AlignWithGround);
            toggleAlignToHit.RegisterValueChangedCallback(OnAlignToHitChanged);
            _alignToHitAxisX = transformSection.Find<Toggle>("align-to-hit-axis-x", PrefabBrushTemplate.AlignWithHitAxisX);
            _alignToHitAxisY = transformSection.Find<Toggle>("align-to-hit-axis-y", PrefabBrushTemplate.AlignWithHitAxisY);
            _alignToHitAxisZ = transformSection.Find<Toggle>("align-to-hit-axis-z", PrefabBrushTemplate.AlignWithHitAxisZ);
            alignToHitDistance = transformSection.Find<FloatField>("align-to-hit-distance", PrefabBrushTemplate.AlignWithHitDistance);
            OnAlignToHitChanged(null);

            //Context menu to check all
            ContextualMenuManipulator checkAllManipulator = new(evt =>
            {
                evt.menu.AppendAction("Check All", _ =>
                {
                    _alignToHitAxisX.value = true;
                    _alignToHitAxisY.value = true;
                    _alignToHitAxisZ.value = true;
                }, DropdownMenuAction.AlwaysEnabled);

                evt.menu.AppendAction("Uncheck All", _ =>
                {
                    _alignToHitAxisX.value = false;
                    _alignToHitAxisY.value = false;
                    _alignToHitAxisZ.value = false;
                }, DropdownMenuAction.AlwaysEnabled);
            });

            _alignToHitAxisX.AddManipulator(checkAllManipulator);
            _alignToHitAxisY.AddManipulator(checkAllManipulator);
            _alignToHitAxisZ.AddManipulator(checkAllManipulator);

            _alignToHitAxisX.tooltip = "If disabled, the X axis will not be aligned to the hit normal.";
            _alignToHitAxisY.tooltip = "If disabled, the Y axis will not be aligned to the hit normal.";
            _alignToHitAxisZ.tooltip = "If disabled, the Z axis will not be aligned to the hit normal.";

            //Layer
            layerMaskField = placemenSection.Find<LayerMaskField>("layer", PrefabBrushTemplate.LayerMask);
            layerMaskField.RegisterValueChangedCallback(OnLayerMaskChanged);
            layerMaskField.SetValueWithoutNotify(-1);

            root.Q<Button>("physics-debbuger-btn").RegisterCallback<ClickEvent>(_ => PbPhysicsSimulator.ShowDebugWindow());

            //Tag
            tagMaskField = placemenSection.Find<MaskField>("tags", PrefabBrushTemplate.TagMask);
            tagMaskField.RegisterCallback<ChangeEvent<int>>(OnTagMaskChanged);
            tagMaskField.SetValueWithoutNotify(-1);

            string[] tags = InternalEditorUtility.tags;
            tagMaskField.choices = tags.ToList();

            useAngleLimitsToggle = placemenSection.Find<Toggle>("use-angle-limits", PrefabBrushTemplate.UseAngleLimits);
            useAngleLimitsToggle.RegisterValueChangedCallback(OnUseAngleLimitsChanged);

            angleLimitsField = placemenSection.Find<MinMaxSlider>("slope-limits", PrefabBrushTemplate.AngleLimits);
            angleLimitsField.RegisterValueChangedCallback(OnAngleLimitsChanged);

            angleMaxField = placemenSection.Q<FloatField>("max-slope");
            angleMaxField.value = angleLimitsField.highLimit;
            angleMaxField.RegisterValueChangedCallback(OnAngleMaxChanged);

            angleMinField = placemenSection.Q<FloatField>("min-slope");
            angleMinField.value = angleLimitsField.lowLimit;
            angleMinField.RegisterValueChangedCallback(OnAngleMinChanged);

            //Rotation
            rotationField = new RotationTypeElement(transformSection, "rotation-type", "rotation-fixed", "rotation-max", "rotation-min", null, PrefabBrushTemplate.RotationMode, PrefabBrushTemplate.FixedRotation, PrefabBrushTemplate.MaxRotation, PrefabBrushTemplate.MinRotation, null);
            rotationField.fixedField.RegisterFocusEvents_PB();

            rotationField.enumField.RegisterValueChangedCallback(_ => PbPrecisionModeManager.UpdateCurrentRotation());
            rotationField.fixedField.RegisterValueChangedCallback(_ => PbPrecisionModeManager.UpdateCurrentRotation());
            rotationField.maxField.RegisterValueChangedCallback(_ => PbPrecisionModeManager.UpdateCurrentRotation());
            rotationField.minField.RegisterValueChangedCallback(_ => PbPrecisionModeManager.UpdateCurrentRotation());

            //scale
            scaleField = new Vector3ModeElement(transformSection, "scale-type", "scale-fixed", "scale-max", "scale-min", "", true, PrefabBrushTemplate.ScaleMode, PrefabBrushTemplate.FixedScale, PrefabBrushTemplate.MaxScale, PrefabBrushTemplate.MinScale, null, PrefabBrushTemplate.MaxScaleUniform, PrefabBrushTemplate.MinScaleUniform);
            scaleField.RegisterFocusEvents();
            scaleField.AddProportions("scale-proportions-toggle-fixed", "scale-proportions-toggle-max", "scale-proportions-toggle-min", root);

            //Note: do not write default values into the bound scale fields here - the binding
            //would push them into the temporary template, wiping its values on every domain reload.
            //Defaults live in the PrefabBrushTemplate field initializers instead.

            scaleField.enumField.RegisterValueChangedCallback(_ => PbPrecisionModeManager.UpdateCurrentScale());
            scaleField.fixedField.RegisterValueChangedCallback(_ => PbPrecisionModeManager.UpdateCurrentScale());
            scaleField.maxField.RegisterValueChangedCallback(_ => PbPrecisionModeManager.UpdateCurrentScale());
            scaleField.minField.RegisterValueChangedCallback(_ => PbPrecisionModeManager.UpdateCurrentScale());

            //Advanced options
            makeObjectsStaticToggle = advancedSection.Find<Toggle>("objects-static-toggle", PrefabBrushTemplate.MakeStatic);
            makeErasableToggle = advancedSection.Find<Toggle>("objects-erasable-toggle", PrefabBrushTemplate.MakeErasable);
            addToClippingCheckToggle = advancedSection.Find<Toggle>("objects-clipping-test-toggle", PrefabBrushTemplate.AddToClippingTest);

            _showWorldLines = advancedSection.Find<Toggle>("show-brush-world-lines", PrefabBrushTemplate.ShowWorldLines);
            _showWorldLines.RegisterValueChangedCallback(OnShowBrushGuideLinesChanged);
            _showWorldLines.RegisterFocusEvents_PB();

            worldLinesDistance = advancedSection.Find<FloatField>("guide-lines-distance", PrefabBrushTemplate.WorldLinesDistance);
            worldLinesDistance.RegisterFocusEvents_PB();
            worldLinesDistance.AddManipulator(new ContextualMenuManipulator(evt =>
            {
                float[] predefinedValues = { 1, 10, 50, 100, 500, 1000, 10_000 };
                foreach (float value in predefinedValues) evt.menu.AppendAction($"Set to {value}", _ => worldLinesDistance.value = value, DropdownMenuAction.AlwaysEnabled);
            }));

            showBoundsToggle = advancedSection.Find<Toggle>("show-bounds", PrefabBrushTemplate.ShowClippingBounds);
            showBoundsToggle.RegisterValueChangedCallback(_ => UpdateUITool());

            showRaycastHitPoint = advancedSection.Find<Toggle>("show-raycast-hit-point", PrefabBrushTemplate.ShowRaycastHitPoint);
            showRaycastHitPoint.RegisterValueChangedCallback(_ => UpdateUITool());

            //Clipping
            clippingToleranceSlider = brushSection.Find<Slider>("clipping-strength", PrefabBrushTemplate.ClippingStrenght);
            clippingToleranceSlider.lowValue = 0.01f;
            clippingToleranceSlider.highValue = 1f;
            clippingToleranceSlider.RegisterFocusEvents_PB();
            clippingToleranceSlider.RegisterValueChangedCallback(OnClippingToleranceChanged);

            //Template
            _templatesDropdown = root.Find<DropdownField>("select-template", PrefabBrushTemplate.Template);
            _templatesDropdown.RegisterValueChangedCallback(OnTemplateChanged);
            _presetBar = root.Q<VisualElement>("preset-bar");
            _presetBarFoldout = root.Q<Foldout>("preset-bar-foldout");
            UpdateTemplatesDropdown();

            //VFX
            vfxObject = new PbSpecialEffects(root);

            //Warnings
            _warningManager = new PbWarnings(root);

            //Shortcuts
            PB_ModularShortcuts.Init(root);

            //Events
            SceneView.duringSceneGui -= OnSceneGUI;
            SceneView.duringSceneGui += OnSceneGUI;

            Undo.undoRedoPerformed -= OnUndoRedo;
            Undo.undoRedoPerformed += OnUndoRedo;

            ToolManager.activeContextChanged += OnActiveContextChanged;
            ToolManager.activeToolChanged += OnActiveToolChanged;
            ToolManager.activeContextChanging += OnActiveContextChanging;
            ToolManager.activeToolChanging += OnActiveToolChanging;

            Selection.selectionChanged += OnSelectionChanged;
            PrefabStage.prefabStageClosing += OnPrefabStageClosing;
            PrefabStage.prefabStageOpened += OnPrefabStageOpened;
            PrefabStage.prefabStageDirtied += OnPrefabStageDirtied;

            EditorApplication.update += OnEditorUpdate;
            EditorApplication.hierarchyChanged -= OnHierarchyChanged;
            EditorApplication.hierarchyChanged += OnHierarchyChanged;

            //scene change event
            EditorSceneManager.sceneClosing += OnSceneClosing;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorSceneManager.sceneSaved += OnSceneSaved;

            //Editor lost focus
#if UNITY_2022_2_OR_NEWER
            EditorApplication.focusChanged += OnEditorFocusChanged;
#endif

            //Playmode
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

            //Compilation
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
            AssemblyReloadEvents.afterAssemblyReload += OnAfterAssemblyReload;
            CompilationPipeline.compilationStarted += OnCompilationStarted;

            //Hidden element
            _hiddenField = new FloatField();
            _hiddenField.style.display = DisplayStyle.None;
            root.Add(_hiddenField);

            //Review
            _review = new PB_Review(root);

            //Deformation
            PbTerrainHandler.Init(this, root);

            PB_TextureMaskHandler.Init(root);
            advancedSettings = new PB_AdvancedSettings(root);
            PB_PressurePen.Init(root);
            PB_ThumbnailGenerator.Init();
            PbAttractorManager.Init(root);
            UpdateUITool();
            UpdateEraserModeUI();
            OnAlignToHitChanged(null);
            UpdatePrefabList();

            Selection.objects = Array.Empty<Object>();
            PrefabBrushTool.isUsingTool = false;

            TakeTemplateSnapshot();

            EditorApplication.delayCall += UpdateScrollMarginTop;
        }

        /// <summary>
        ///     Requests a delayed snapshot of the template state to detect unsaved changes.
        /// </summary>
        private void TakeTemplateSnapshot()
        {
            _takeSnapshotAt = EditorApplication.timeSinceStartup + 0.6;
            UpdateTemplateModifiedIndicator();
        }

        private void TakeTemplateSnapshotNow()
        {
            _loadedTemplateSnapshot = _temporaryTemplate == null ? null : GetTemplateStateJson();
            UpdateTemplateModifiedIndicator();
        }

        private string GetTemplateStateJson()
        {
            string json = JsonUtility.ToJson(_temporaryTemplate);

            //Card selection is transient UI state - it should not count as a template change
            return json.Replace("\"selected\":true", "\"selected\":false");
        }

        /// <summary>
        ///     True when the current brush settings differ from the last loaded/saved template state
        /// </summary>
        public bool IsTemplateModified()
        {
            if (_temporaryTemplate == null || _loadedTemplateSnapshot == null) return false;
            if (_takeSnapshotAt > 0) return false; //a new snapshot is pending - state is considered clean
            return GetTemplateStateJson() != _loadedTemplateSnapshot;
        }

        private void UpdateTemplateModifiedIndicator()
        {
            if (_templateSectionFoldout == null) return;

            bool modified = IsTemplateModified();
            if (modified == _templateModifiedIndicator) return;

            _templateModifiedIndicator = modified;
            _templateSectionFoldout.text = modified ? "<b>Preset</b> <i>(unsaved changes)</i>" : "<b>Preset</b>";
        }

        private void OnInspectorUpdate()
        {
            //Vector2 currentSize = this.position.size;
            //if (_requiresTopRecalculation || _lastScreenSize != currentSize)
            if (_requiresTopRecalculation) UpdateScrollMarginTopPrivate();

            //_lastScreenSize = currentSize;

            //Pending template snapshot (deferred so UI bindings settle first)
            if (_takeSnapshotAt > 0 && EditorApplication.timeSinceStartup > _takeSnapshotAt)
            {
                _takeSnapshotAt = -1;
                TakeTemplateSnapshotNow();
            }

            if (EditorApplication.timeSinceStartup > _nextTemplateDirtyCheck)
            {
                _nextTemplateDirtyCheck = EditorApplication.timeSinceStartup + 0.5;
                UpdateTemplateModifiedIndicator();

                //Keep the running status text in sync with the active prefab (Q/E cycling etc.)
                if (PrefabBrushTool.isUsingTool && CanUseTool() && _statusLabel != null)
                {
                    string runningText = GetRunningStatusText();
                    if (_statusLabel.text != runningText) _statusLabel.text = runningText;
                }

                _warningManager?.RefreshWarnings();
            }
        }

        private void OnAlignToHitChanged(ChangeEvent<bool> evt)
        {
            bool val = toggleAlignToHit.value;
            _alignToHitAxisX.parent.parent.SetActive(val);
            alignToHitDistance.SetActive(val);
        }

        private void CreateSerializedObject()
        {
            //If the template was destroyed (e.g. created and destroyed during play mode),
            //the old SerializedObject is stale and FindProperty would return null - recreate both
            if (_serializedObject != null && _temporaryTemplate != null) return;

            if (_serializedObject != null)
            {
                _serializedObject.Dispose();
                _serializedObject = null;
            }

            if (_temporaryTemplate == null)
            {
                _temporaryTemplate = CreateInstance<PrefabBrushTemplate>();
                _temporaryTemplate.name = "Prefab Brush - Temporary Template";
            }

            _serializedObject = new SerializedObject(_temporaryTemplate);
        }

        private void UpdateTemplatesDropdown()
        {
            _templatesDropdown ??= rootVisualElement.Q<DropdownField>("select-template", PrefabBrushTemplate.Template);
            if (_templatesDropdown == null) return;
            _templatesDropdown.choices = PrefabBrushTemplate.GetAllPresetsNames();
            //avoid show the unsaved changes dialog.
            _templatesDropdown.SetValueWithoutNotify(PrefabBrushTemplate.GetCurrentTemplateName());
            UpdatePresetBar();
        }

        private void UpdatePresetBar()
        {
            _presetBar ??= rootVisualElement.Q<VisualElement>("preset-bar");
            if (_presetBar == null) return;

            _presetBar.Clear();

            List<string> names = PrefabBrushTemplate.GetFavoritePresetsNames();
            string currentName = PrefabBrushTemplate.GetCurrentTemplateName();

            foreach (string presetName in names)
            {
                if (presetName == PrefabBrushTemplate.NoPresetsFound) continue;

                string nameCopy = presetName;
                Button presetButton = new(() => OnPresetBarButtonClicked(nameCopy))
                {
                    text = presetName,
                    tooltip = $"Load template [{presetName}]"
                };

                presetButton.style.marginRight = 2;
                presetButton.style.marginBottom = 2;

                //Right-click context menu.
                presetButton.AddManipulator(new ContextualMenuManipulator(evt =>
                {
                    evt.menu.AppendAction("Open in Properties", _ =>
                    {
                        PrefabBrushTemplate template = PrefabBrushTemplate.LoadTemplate(nameCopy);
                        if (template != null) EditorUtility.OpenPropertyEditor(template);
                    }, DropdownMenuAction.AlwaysEnabled);

                    evt.menu.AppendAction("Ping", _ =>
                    {
                        PrefabBrushTemplate template = PrefabBrushTemplate.LoadTemplate(nameCopy);
                        if (template != null) EditorGUIUtility.PingObject(template);
                    }, DropdownMenuAction.AlwaysEnabled);

                    evt.menu.AppendAction("Delete", _ => DeletePreset(nameCopy), DropdownMenuAction.AlwaysEnabled);
                }));

                //Highlight the active preset
                bool isCurrent = presetName == currentName;
                if (isCurrent)
                {
                    presetButton.style.unityFontStyleAndWeight = FontStyle.Bold;
                    presetButton.SetBorderColor(new Color(0.2f, 0.75f, 1f));
                }

                _presetBar.Add(presetButton);
            }

            //Hide the whole foldout when there are no presets
            _presetBarFoldout ??= rootVisualElement.Q<Foldout>("preset-bar-foldout");
            _presetBarFoldout?.SetActive(_presetBar.childCount > 0);
        }

        //Delete preset asset after confirmation.
        private void DeletePreset(string presetName)
        {
            PrefabBrushTemplate template = PrefabBrushTemplate.LoadTemplate(presetName);
            if (template == null) return;

            string path = AssetDatabase.GetAssetPath(template);
            if (string.IsNullOrEmpty(path)) return;

            bool confirmed = EditorUtility.DisplayDialog("Delete Preset",
                $"Are you sure you want to delete the preset '{presetName}'?\n\nThis permanently removes the asset from your project and cannot be undone.",
                "Delete", "Cancel");

            if (!confirmed) return;

            if (!AssetDatabase.DeleteAsset(path))
            {
                DisplayError($"Could not delete preset '{presetName}'.");
                return;
            }

            AssetDatabase.Refresh();
            PrefabBrushTemplate.InvalidatePresetCache();
            UpdateTemplatesDropdown();
        }

        private void OnPresetBarButtonClicked(string presetName)
        {
#if HARPIA_DEBUG
            Debug.Log($"{DebugLogStart} Preset bar - loading template {presetName}");
#endif
            PrefabBrushTemplate template = PrefabBrushTemplate.LoadTemplate(presetName);
            if (template == null) return;

            _lastLoadedTemplate = template;
            LoadTemplate(template);
        }

        private void OnEditorFocusChanged(bool obj)
        {
#if HARPIA_DEBUG
            Debug.Log($"[Prefab Brush] OnEditorFocusChanged {obj}");
#endif

            DisposeKeysVariables();
            UpdatePrefabList();

            if (!obj) PbPhysicsSimulator.Dispose();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange obj)
        {
#if HARPIA_DEBUG
            Debug.Log($"OnPlayModeStateChanged {obj} - Has instance {instance != null}", this);
#endif
            //Statics survive play mode transitions without domain reload - clear scene reference caches
            PbPhysicsSimulator.ClearStartTransforms();
            PbSpecialEffects.ClearAll(null);
            PbAttractorManager.Dispose();
            PbBoundsManager.DisposeBounds();

            if (obj == PlayModeStateChange.EnteredEditMode)
            {
                //If the window opened during play mode, the GUI was never built - rebuild now
                //so the user doesn't have to close and reopen the window
                if (notAvailableInPlayModeLabel != null)
                {
                    rootVisualElement.Clear();
                    notAvailableInPlayModeLabel = null;

                    //Avoid re-registering twice: CreateGUI will register this callback again
                    EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;

                    //Delay one editor tick so the play mode transition (and its serialization) is fully done
                    EditorApplication.delayCall += () =>
                    {
                        if (this == null) return;
                        CreateGUI();
                    };
                    return;
                }

                if (instance != null) return;
            }

            ResetStaticVariables();
            ExitTool();
        }

        private void OnEditorUpdate()
        {
            PbPhysicsSimulator.Update(deltaTime);
            PbEraseWithPhysics.Update(deltaTime);
            PB_ThumbnailGenerator.OnUpdate();
            UpdateBrushRadiusAnimation();
            PbPrecisionModeManager.UpdateShortcutRotationAnimation();
            UpdatePrecisionPreviewVisibility();
        }

        private bool _lastMouseOverSceneView = true;

        /// <summary>
        ///     Hides the precision mode preview while the mouse is outside any Scene View.
        /// </summary>
        private void UpdatePrecisionPreviewVisibility()
        {
            if (!PrefabBrushTool.isUsingTool) return;
            if (GetPaintMode() != PaintMode.Precision) return;

            bool overSceneView = mouseOverWindow is SceneView;
            if (overSceneView == _lastMouseOverSceneView) return; //only act on transitions
            _lastMouseOverSceneView = overSceneView;

            if (overSceneView) PbPrecisionModeManager.ShowObject();
            else PbPrecisionModeManager.HideObject();
        }

        private void OnFocus()
        {
            instance = this;
            if (Application.isPlaying) return; //don't create editor state during play mode
            CreateSerializedObject();

            PrefabBrushObject.Dispose(PbPhysicsSimulator.IsUsingPhysics());
            PbPrecisionModeManager.HideObject();
            UpdateTemplatesDropdown();
            _serializedObject?.UpdateIfRequiredOrScript();
            UpdatePrefabList();
            UpdateShortcuts();

            //UX improvement

            layerMaskField?.SetBackgroundColor(layerMaskField.value != 0 ? Color.clear : errorColorBG);

            _currentTagsSelected = tagMaskField?.GetSelectedChoices();

            PbEraserManager.OnFocus();
            PbEditModeManager.OnFocus();
            UpdateScrollMarginTop();

            if (tagMaskField != null)
            {
                _currentTagsSelected = tagMaskField.GetSelectedChoices();
                tagMaskField.SetBackgroundColor(_currentTagsSelected.Count > 0 ? Color.clear : errorColorBG);
            }

            //Double checks - only create the warning manager once the GUI has been built
            //(after play mode the root may only contain the 'not available' label)
            if (_warningManager == null && rootVisualElement.Q<VisualElement>("warnings-section") != null) _warningManager = new PbWarnings(rootVisualElement);
        }

        private void UpdatePrefabList()
        {
            //Cheap - keep it outside the throttle below so it reacts immediately
            UpdateEmptyStateUI();

            //Time Check
            double time = EditorApplication.timeSinceStartup;
            double diff = time - _lastUpdateListTime;
            if (diff < .5f) return;

            //Null Check
            if (prefabsUiHolder == null) return;

            //Check if the template is null
            if (_temporaryTemplate == null || _temporaryTemplate.prefabs == null) return;

            //Only rebuild if the UI no longer matches the list (count, order or dead elements).
            //This avoids re-instantiating every card (and reloading thumbnails) on focus changes
            bool needsRebuild = prefabsUiHolder.childCount != _temporaryTemplate.prefabs.Count;

            if (!needsRebuild)
                for (int i = 0; i < _temporaryTemplate.prefabs.Count; i++)
                {
                    if (_temporaryTemplate.prefabs[i].IsUIAttachedTo(prefabsUiHolder, i)) continue;
                    needsRebuild = true;
                    break;
                }

            if (needsRebuild)
            {
                prefabsUiHolder.Clear();

                //Instantiate All UI
                foreach (PbPrefabUI prefab in _temporaryTemplate.prefabs) prefab.InstantiateUI();
            }

            ApplyPrefabSearchFilter();

            _lastUpdateListTime = time;
        }

        /// <summary>
        ///     Shows a getting-started guide in the drag and drop area when empty
        /// </summary>
        internal void UpdateEmptyStateUI()
        {
            _dragDropLabel ??= rootVisualElement.Q<Label>("drag-drop-text");
            if (_dragDropLabel == null) return;

            bool isEmpty = _temporaryTemplate == null || _temporaryTemplate.prefabs == null || _temporaryTemplate.prefabs.Count == 0;

            _dragDropLabel.text = isEmpty
                ? "<b>Getting Started</b>\n\n1. Drag & drop prefabs here\n(or select them in the Project window and click 'Add To Prefab List')\n\n2. Click 'Start Brush'\n\n3. Paint in the Scene view"
                : "Drag and Drop Prefabs Here";
        }

        private void ApplyPrefabSearchFilter()
        {
            if (_temporaryTemplate?.prefabs == null) return;

            string search = _prefabSearchField?.value;
            search = string.IsNullOrEmpty(search) ? "" : search.Trim();

            foreach (PbPrefabUI prefab in _temporaryTemplate.prefabs)
            {
                //Empty search shows all
                bool visible = search.Length == 0 ||
                               prefab.GetName().IndexOf(search, StringComparison.InvariantCultureIgnoreCase) >= 0;

                prefab.SetUIVisible(visible);
            }
        }

        //Re-apply thumbnail size to existing cards.
        private void ApplyPrefabThumbSize()
        {
            if (_temporaryTemplate?.prefabs == null) return;
            foreach (PbPrefabUI prefab in _temporaryTemplate.prefabs) prefab?.ApplySize();
        }

        //Apply name visibility to existing cards.
        public void ApplyPrefabNameVisibility()
        {
            if (_temporaryTemplate?.prefabs == null) return;
            foreach (PbPrefabUI prefab in _temporaryTemplate.prefabs) prefab?.ApplyNameVisibility();
        }

        private void OnLostFocus()
        {
            if (Application.isPlaying) return;
#if HARPIA_DEBUG
            Debug.Log($"{DebugLogStart} OnLostFocus -", this);
#endif

            ResetStaticVariables();

            if (advancedSettings != null)
                advancedSettings.SaveValues();

            PB_ModularShortcuts.Dispose();

            //Using tool
            if (!PrefabBrushTool.isUsingTool) PbShortcutManager.Dispose();

            UpdatePrefabList();
            Repaint();
        }

        private void OnAddSelectedPrefabsButton(ClickEvent evt)
        {
            if (_prefabsToAddFromSelection == null) return;
            if (_prefabsToAddFromSelection.Count == 0) return;

#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] OnAddSelectedPrefabsButton {_prefabsToAddFromSelection.Count}", this);
#endif

            AddPrefab(_prefabsToAddFromSelection.ToArray());
        }

        #endregion

        #region CompilationEvents

        private void OnAfterAssemblyReload()
        {
#if HARPIA_DEBUG
            Debug.Log("On After Assembly Reload", this);
#endif

            PbPrecisionModeManager.DisposePrecisionMode();
            PB_TextureMaskHandler.Init(rootVisualElement);
        }

        private void OnCompilationStarted(object context)
        {
            //Stop the tool while Unity compiles to avoid painting with a stale state
            ExitTool();
        }

        private void OnBeforeAssemblyReload()
        {
            PbPrecisionModeManager.DisposePrecisionMode();
            PbPhysicsSimulator.Dispose();
            PbTerrainHandler.ResetTerrainFit();
        }

        #endregion

        #region ModeButtonsCallbacks

        private void OnPivotModeChanged(ChangeEvent<Enum> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] On Pivot Mode changed ");
#endif
            PbAttractorManager.UpdateUI();
        }

        private void OnOverlayVisibilityChanged(bool visible)
        {
            _overlayToggle?.SetValueWithoutNotify(visible);
        }

        private void OnSettingsModeButtonClick(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log("On Settings Mode Button Click", this);
#endif
            _isSettingsOpen = true;
            if (instance != null) instance.advancedSettings?.SetActive(true);
            if (GetPaintMode() == PaintMode.Edit) ExitEditMode();
            else ExitEraserMode();
            paintModePanel?.SetActive(false);
            PbEraserManager.ToggleUI(false);
            PbEditModeManager.ToggleUI(false);
            PbShortcutManager.ClearShortcuts();
            InvalidateShortcutUI();

            //Settings is not a paint mode, so no tab should look selected while it's open.
            _paintModeButton.SetBackgroundColor(Color.clear);
            _eraserModeButton.SetBackgroundColor(Color.clear);
            _editModeButton.SetBackgroundColor(Color.clear);
        }

        private void OnPaintModeButtonClick(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] On Paint Mode Button Click - Last Mode {lastMode}", this);
#endif
            _isSettingsOpen = false;
            Selection.activeObject = null;
            if (GetPaintMode() == PaintMode.Edit) ExitEditMode();
            else ExitEraserMode();

            advancedSettings.SetActive(false);
            paintModePanel.SetActive(true);
            paintModeDropdown.SetValueWithoutNotify(lastMode);

            if (GetPaintMode() == PaintMode.Precision) PbPrecisionModeManager.SetPrefabToPaint();

            UpdateUITool();
        }

        private void OnEraseModeButtonClick(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] On Erase Mode Button Click", this);
#endif

            _isSettingsOpen = false;
            if (GetPaintMode() == PaintMode.Edit) ExitEditMode();
            EnterEraserMode();
        }

        private void OnEditModeButtonClick(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] On Edit Mode Button Click", this);
#endif

            _isSettingsOpen = false;
            if (GetPaintMode() == PaintMode.Edit) return;
            if (GetPaintMode() == PaintMode.Eraser) ExitEraserMode();
            EnterEditMode();
        }

        #endregion

        #region SceneEvents

        private void OnSceneSaved(Scene scene)
        {
#if HARPIA_DEBUG
            Debug.Log($"OnSceneSaved - scene {scene.name}", this);
#endif
        }

        private void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] OnSceneOpened - mode {mode}", this);
#endif
            ExitTool();
        }

        private void OnSceneClosing(Scene scene, bool removingScene)
        {
#if HARPIA_DEBUG
            Debug.Log($"On Scene Closing - removingScene {removingScene}", this);
#endif
        }

        #endregion

        #region PrefabStageEvents

        private void OnPrefabStageDirtied(PrefabStage obj)
        {
            ExitTool();
        }

        private void OnPrefabStageOpened(PrefabStage obj)
        {
            ExitTool();
        }

        private void OnPrefabStageClosing(PrefabStage obj)
        {
            UpdateUITool();
        }

        #endregion

        #region DragAndDrop

        private void OnDragPrefabsLeave(DragLeaveEvent evt)
        {
            //log
#if HARPIA_DEBUG
            Debug.Log("Drag leave");
#endif

            _dragAndDropLabel.text = _dragAndDropOriginalText;
        }

        private void OnDragPrefabsExit(DragExitedEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] Drag exited - Trying to add prefabs - qtd {DragAndDrop.objectReferences.Length}");
#endif
            List<GameObject> toAdd = new();
            List<string> droppedFolders = new();
            foreach (Object o in DragAndDrop.objectReferences)
            {
                //Check If it is a GO
                GameObject originalGO = o as GameObject;
                if (originalGO == null)
                {
                    string path = AssetDatabase.GetAssetPath(o);

                    //Folder check - scan it recursively for prefabs
                    if (!string.IsNullOrEmpty(path) && AssetDatabase.IsValidFolder(path))
                    {
                        droppedFolders.Add(path);
                        continue;
                    }

                    Debug.LogError($"{DebugLogStart} Not a game object at {path}");
                    continue;
                }

                //Find The Prefab Asset
                GameObject assetGo = PrefabBrushTool.GetPrefabAsset(originalGO);

                //If it is a scene object
                if (assetGo == null)
                {
#if HARPIA_DEBUG
                    Debug.LogError($"Could not get prefab asset for {originalGO.gameObject.name}", originalGO);
#endif
                    toAdd.Add(originalGO);
                    continue;
                }

                //It is a prefab asset
                toAdd.Add(assetGo);
            }

            //Handle dropped folders
            if (droppedFolders.Count > 0)
            {
                List<GameObject> folderPrefabs = GetPrefabsInFoldersRecursive(droppedFolders);

#if HARPIA_DEBUG
                Debug.Log($"[{nameof(PrefabBrush)}] Found {folderPrefabs.Count} prefab(s) in {droppedFolders.Count} dropped folder(s)");
#endif

                if (folderPrefabs.Count == 0)
                {
                    if (toAdd.Count == 0) DisplayError($"No prefabs found in the dropped folder(s):\n{string.Join("\n", droppedFolders)}");
                }
                else
                {
                    //Warning popup with confirmation before adding
                    bool confirmed = EditorUtility.DisplayDialog(
                        "Prefab Brush - Add Prefabs From Folder",
                        $"Found {folderPrefabs.Count} prefab(s) in:\n\n{string.Join("\n", droppedFolders)}\n\nDo you want to add them all to the brush?",
                        "Add Prefabs", "Cancel");

                    if (confirmed) toAdd.AddRange(folderPrefabs);
                }
            }

            AddPrefab(toAdd.ToArray());

            if (_dragAndDropLabel != null) _dragAndDropLabel.text = _dragAndDropOriginalText;
        }

        private static List<GameObject> GetPrefabsInFoldersRecursive(List<string> folderPaths)
        {
            List<GameObject> prefabs = new();
            if (folderPaths == null || folderPaths.Count == 0) return prefabs;

            //FindAssets searches the given folders recursively
            string[] guids = AssetDatabase.FindAssets("t:Prefab", folderPaths.ToArray());

            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (prefab == null) continue;
                if (prefabs.Contains(prefab)) continue;
                prefabs.Add(prefab);
            }

            return prefabs;
        }

        private void OnDragAndDropPrefabsEnter(DragEnterEvent dragEnterEvent)
        {
            //log
#if HARPIA_DEBUG
            Debug.Log($"OnDragPerformedEvent {DragAndDrop.objectReferences.Length} {Event.current.type}");
#endif

            if (DragAndDrop.objectReferences.Length == 0) return;

            _dragAndDropLabel.text = $"Drop {DragAndDrop.objectReferences.Length} files here";
        }

        #endregion

        #region MenuItem_TopMenu

        [MenuItem("Tools/Prefab Brush/Documentation", false, 2)]
        private static void OpenDocumentation()
        {
            Application.OpenURL("https://harpiagames.gitbook.io/prefab-brush-documentation/");
        }

        [MenuItem("Tools/Prefab Brush/Rate This asset", false, 12)]
        private static void OpenRatePage()
        {
            PB_Review.OpenReviewLink();
        }

        [MenuItem("Tools/Prefab Brush/Discord", false, 11)]
        private static void OpenOpenDiscord()
        {
            Application.OpenURL("https://discord.gg/Tr952uhsqb");
        }

        [MenuItem("Tools/Prefab Brush/More Tools/Low Poly Color Changer", false, 12)]
        private static void ToolsLowPoly()
        {
            Application.OpenURL("https://assetstore.unity.com/packages/tools/level-design/low-poly-color-changer-easy-color-changing-variations-248562?aid=1100lACye");
        }

        [MenuItem("Tools/Prefab Brush/More Tools/Quick Animations Events", false, 12)]
        private static void ToolsAnimationEvents()
        {
            Application.OpenURL("https://assetstore.unity.com/packages/tools/animation/quick-animation-events-manage-animation-events-easily-311920?clickref=1101lAncWS49&utm_source=partnerize&utm_medium=affiliate&utm_campaign=unity_affiliate");
        }

        [MenuItem("Tools/Prefab Brush/More Tools/Prefab Icons - Icon Creator", false, 12)]
        private static void ToolsIconCreator()
        {
            Application.OpenURL("https://assetstore.unity.com/packages/tools/game-toolkits/icon-creator-generate-fast-easy-complete-icons-generator-198488?aid=1100lACye&utm_campaign=unity_affiliate&utm_medium=affiliate&utm_source=partnerize-linkmaker");
        }

        #endregion

        #region MenuItem_Assets

        // [MenuItem("GameObject/Prefab Brush/Add Prefabs", false)]
        // [MenuItem("Assets/Prefab Brush/Add Prefabs", false)]
        private static void AddPrefabs()
        {
            if (instance == null) ShowWindow();
            GameObject[] selectedGameObjects = Selection.gameObjects;
            instance.AddPrefab(selectedGameObjects);
        }

        [MenuItem("GameObject/Prefab Brush/Use These Prefabs", false)]
        [MenuItem("Assets/Prefab Brush/Use These Prefabs", false)]
        private static void UseThesePrefabs()
        {
            List<GameObject> selectedGameObjects = PrefabBrushTool.GetPrefabs(Selection.objects);

            if (instance == null) ShowWindow();

            instance.OnClearListButton(null);
            instance.AddPrefab(selectedGameObjects.ToArray());
            instance.parentField.value = null;
        }

        [MenuItem("Assets/Prefab Brush/Add Folder Prefabs", false)]
        private static void AddFolderPrefabs()
        {
            string selectedFolder = PB_FolderUtils.GetSelectedPathOrFallback();
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrush)}] AddFolderPrefabs - selectedFolder: {selectedFolder}");
#endif
            if (instance == null) ShowWindow();
            List<GameObject> prefabs = PB_FolderUtils.GetPrefabs(selectedFolder);
            instance.AddPrefab(prefabs.ToArray());
        }

        [MenuItem("Assets/Prefab Brush/Add Folder Prefabs", true)]
        private static bool AddFolderPrefabsValidate()
        {
            string selectedFolder = PB_FolderUtils.GetSelectedPathOrFallback();
            bool hasAnyPrefab = PB_FolderUtils.HasAnyPrefab(selectedFolder);
            return !string.IsNullOrEmpty(selectedFolder) && hasAnyPrefab;
        }

        [MenuItem("GameObject/Prefab Brush/Use These Prefabs", true)]
        [MenuItem("Assets/Prefab Brush/Use These Prefabs", true)]
        private static bool ValidateUseThesePrefabs()
        {
            return PrefabBrushTool.HasAnyPrefab(Selection.objects);
        }

        [MenuItem("GameObject/Prefab Brush/Add Prefabs", true)]
        [MenuItem("Assets/Prefab Brush/Add Prefabs", true)]
        private static bool ValidateAddPrefabs()
        {
            return PrefabBrushTool.HasAnyPrefab(Selection.objects);
        }

        #endregion

        #region OnSceneGUI

        private void OnSceneGUI(SceneView obj)
        {
            if (!EditorApplication.isFocused) return;

            sceneCamera = obj.camera;
            if (!PrefabBrushTool.isUsingTool) return;

            //Scene view check
            bool isMouseOverWindow = PrefabBrushTool.IsMouseOverAnySceneView();
            if (_lastIsMouseOverWindow != isMouseOverWindow)
            {
                if (isMouseOverWindow)
                {
#if HARPIA_DEBUG
                    //Entered the scene view
                    Debug.Log("[Prefab Brush] Entered Scene View", this);
#endif
                    _isMouseOnSceneView = true;
                    SceneView.lastActiveSceneView.Focus();
                }
                else
                {
#if HARPIA_DEBUG
                    //Exited the scene view
                    Debug.Log("[Prefab Brush] Exited Scene View", this);
#endif

                    if (_freeRotation || _freeScale || _freeOffsetPosition || _freeTerrainOffset)
                    {
                        PbNativeMethods.SetMousePos(_shortcutStartMousePosNative);
                        _resetMousePos = true;
                        return;
                    }

                    _isMouseOnSceneView = false;
                    _freeScale = false;
                    _freeRotation = false;
                    _freeOffsetPosition = false;
                    _freeTerrainOffset = false;

                    //Exited the scene view
                    DisposeKeysVariables();

                    PbTerrainHandler.ResetTerrainFit();
                }
            }

            _lastIsMouseOverWindow = isMouseOverWindow;

            //Mouse not over window
            if (!isMouseOverWindow)
            {
                PB_OnSceneGuiFocusInteraction();

                return;
            }

            EventHandlerBoth();

            if (_isShiftDown || _isAltDown || _isCtrlDown)
            {
#if HARPIA_DEBUG
                //Debug.Log($"Returning Here - shift down {_isShiftDown} = alt down {_isAltDown} - ctrl down {_isCtrlDown} - {Event.current.keyCode} - {Event.current.type}");
#endif

                if (_isCtrlDown && Event.current.keyCode == KeyCode.Z && Event.current.type == EventType.KeyUp)
                {
                    PB_UndoManager.PerformUndo();
                    isChangeSizeDown = false;
                }

                PbHandlesExtension.Update(deltaTime);
                return;
            }

            switch (GetPaintMode())
            {
                case PaintMode.Precision:
                    if (currentPrefabs.Count == 0) return;
                    OnSceneGuiPrecisionMode();
                    PbHandlesExtension.Update(deltaTime);
                    PbPhysicsSimulator.DrawArrowHandles();
                    PbAttractorManager.DrawHandles();
                    break;

                case PaintMode.Multiple:
                    if (currentPrefabs.Count == 0) return;
                    OnSceneGUIMultiple();
                    PbHandlesExtension.Update(deltaTime);
                    PbPhysicsSimulator.DrawArrowHandles();
                    break;

                case PaintMode.Eraser:
                    OnSceneGuiEraser();
                    PbHandlesExtension.Update(deltaTime);
                    break;

                case PaintMode.Edit:
                    OnSceneGuiEdit();
                    PbHandlesExtension.Update(deltaTime);
                    break;
            }

            PbSceneFeedback.Draw();
        }

        private void OnSceneGUIMultiple()
        {
            int mouseButton = Event.current.button;

            switch (Event.current.type)
            {
                case EventType.MouseDrag:

                    if (mouseButton is 1 or 2)
                    {
                        isRaycastHit = false;
                        return;
                    }

                    if (isRaycastTagAllowed && mouseButton == 0 && GetPaintMode() == PaintMode.Multiple)
                    {
                        //Radius Check
                        if (brushRadiusSlider.value == 0)
                        {
                            PbHandlesExtension.WriteTextErrorTemp("Brush Radius is 0", lastHitInfo, 1f);
                            return;
                        }

                        //Parent Check
                        if (GetParentMode() == ParentMode.Fixed_Transform && parentField.value == null)
                        {
                            PbHandlesExtension.WriteTextErrorTemp("No Parent Selected", lastHitInfo, 1f);
                            return;
                        }

                        //Check if has at least one selected prefab
                        if (!PbPrefabUI.HasAnySelected())
                        {
                            PbHandlesExtension.WriteTextErrorTemp("No Prefab Selected\nSelect at least one prefab from your list ", lastHitInfo, 1f);
                            if (EditorApplication.timeSinceStartup >= nextNoPrefabSelectedWarningTime)
                            {
                                nextNoPrefabSelectedWarningTime = EditorApplication.timeSinceStartup + 2d;
                                Debug.LogWarning("[Prefab Brush] No Prefab Selected - Select at least one prefab from your list. Just click on the prefab to select it and a yellow border will appear around it.");
                            }

                            return;
                        }

                        PB_PressurePen.Update();
                        UpdateMouseRaycast();

                        int callTimes = (int)brushRadiusSlider.value;
                        if (callTimes <= 0) callTimes = 1;
                        for (int i = 0; i < callTimes; i++) PaintDrag();
                    }

                    break;

                case EventType.MouseDown:

                    if (mouseButton is 1 or 2)
                    {
                        isRaycastHit = false;
                        return;
                    }

                    UpdateMouseRaycast();

                    if (isRaycastTagAllowed && Event.current.button == 0)
                    {
                        PbMultipleModeManager.OnPaintStart();
                        PB_PressurePen.OnMouseDown();
                    }

                    UseCurrentEventPB();
                    break;

                case EventType.MouseUp:
                    if (mouseButton == 0)
                    {
                        PB_UndoManager.RegisterUndo();
                        //PrefabBrushObject.Dispose(false);
                        PB_PressurePen.OnMouseUp();
                        _review.IncrementUseCount();
                        PbBoundsManager.DisposeBounds();
                    }

                    break;

                case EventType.Used:
                    UseCurrentEventPB();
                    break;

                case EventType.MouseMove:
                    if (Event.current.control || Event.current.command || Event.current.shift) break;
                    UpdateMouseRaycast();

                    break;

                case EventType.Repaint:

                    if (layerMaskField.value == 0)
                    {
                        PbHandlesExtension.WriteTempTextAtMousePos("Layer Mask Is Nothing", PbHandlesExtension.ErrorColor, 4);
                        return;
                    }

                    if (tagMaskField.value == 0)
                    {
                        PbHandlesExtension.WriteTempTextAtMousePos("Tag Mask Is Nothing", PbHandlesExtension.ErrorColor, 4);
                        return;
                    }

                    if (!isRaycastHit)
                    {
                        PbHandlesExtension.WriteNoRaycastHit(deltaTime);
                        break;
                    }

                    PbPrecisionModeManager.DrawHitPoint(lastHitInfo);

                    DrawPrefabCircleMultiple();
                    PB_SnappingManager.DrawGrid(lastHitInfo, false);

                    if (showBoundsToggle.value)
                    {
                        float d = Vector3.Distance(sceneCamera.transform.position, lastHitInfo.point) + 2f;
                        PrefabBrushObject.DrawBoundsCircles(lastHitInfo.point, d, PbEraserManager.eraserRadiusSlider.value, true);
                    }

                    break;

                case EventType.KeyDown:
                    OnKeyDownBrushMode();
                    break;
            }
        }

        private void OnSceneGuiEraser()
        {
            int mouseButton = Event.current.button;

            switch (Event.current.type)
            {
                case EventType.Repaint:

                    if (PbEraserManager.eraserMask.value == 0)
                    {
                        PbHandlesExtension.WriteTempTextAtMousePos("Eraser Layer Mask Is None", PbHandlesExtension.ErrorColor, 4);
                        return;
                    }

                    if (PbEraserManager.eraserTagMask.value == 0)
                    {
                        PbHandlesExtension.WriteTempTextAtMousePos("Eraser Tag Mask Is None", PbHandlesExtension.ErrorColor, 4);
                        return;
                    }

                    if (PbEraserManager.eraserRadiusSlider.value == 0)
                    {
                        PbHandlesExtension.WriteTextErrorTemp("Eraser Radius is 0", lastHitInfo);
                        return;
                    }

                    if (!isRaycastHit)
                    {
                        PbHandlesExtension.WriteNoRaycastHit(deltaTime);
                        return;
                    }

                    PbEraserManager.DrawCircleEraser(lastHitInfo, PbEraserManager.eraserRadiusSlider.value);
                    PrefabBrushTool.DrawGuideLines(lastHitInfo);
                    break;

                case EventType.MouseDrag:
                    UpdateMouseRaycast();
                    if (mouseButton is 1 or 2)
                    {
                        isRaycastHit = false;
                    }
                    else if (mouseButton == 0)
                    {
                        PbEraserManager.Eraser(lastHitInfo, PbEraserManager.eraserRadiusSlider.value);
                        UseCurrentEventPB();
                    }

                    break;

                case EventType.MouseMove:
                    if (Event.current.control || Event.current.command || Event.current.shift) break;
                    UpdateMouseRaycast();
                    break;

                case EventType.MouseDown:
                    UpdateShortcuts();
                    if (mouseButton is 1 or 2)
                    {
                        isRaycastHit = false;
                    }
                    else if (mouseButton == 0)
                    {
                        if (focusedWindow.GetType() != typeof(SceneView)) return;
                        mouse0DownPosition = Event.current.mousePosition;
                        PbEraserManager.ResetStroke();
                        UseCurrentEventPB();
                    }

                    break;

                case EventType.MouseUp:
                    if (mouseButton == 0)
                    {
                        PB_UndoManager.RegisterUndo();
                        RaycastMode getMode = GetRaycastMode();
                        if (getMode == RaycastMode.Mesh) PB_MeshBatcher.Dispose();
                    }

                    break;

                case EventType.KeyDown:
                    OnKeyDownEraserMode();
                    break;

                case EventType.Used:
                    UseCurrentEventPB();
                    break;
            }
        }

        private void OnSceneGuiEdit()
        {
            int mouseButton = Event.current.button;

            switch (Event.current.type)
            {
                case EventType.Repaint:

                    if (PbEditModeManager.editMask.value == 0)
                    {
                        PbHandlesExtension.WriteTempTextAtMousePos("Editable Layer Mask Is None", PbHandlesExtension.ErrorColor, 4);
                        return;
                    }

                    if (PbEditModeManager.editTagMask.value == 0)
                    {
                        PbHandlesExtension.WriteTempTextAtMousePos("Editable Tag Mask Is None", PbHandlesExtension.ErrorColor, 4);
                        return;
                    }

                    if (!PbEditModeManager.HasAnyOperationEnabled())
                    {
                        PbHandlesExtension.WriteTempTextAtMousePos("No Edit Operation Enabled\nEnable Align With Ground, Change Offset, Change Size or Rotate", PbHandlesExtension.ErrorColor, 4);
                        return;
                    }

                    if (PbEditModeManager.alignWithGroundToggle.value && PbEditModeManager.groundLayerMask.value == 0)
                    {
                        PbHandlesExtension.WriteTempTextAtMousePos("Ground Layer Is None", PbHandlesExtension.ErrorColor, 4);
                        return;
                    }

                    if (PbEditModeManager.editRadiusSlider.value == 0)
                    {
                        PbHandlesExtension.WriteTextErrorTemp("Edit Radius is 0", lastHitInfo);
                        return;
                    }

                    if (!isRaycastHit)
                    {
                        PbHandlesExtension.WriteNoRaycastHit(deltaTime);
                        return;
                    }

                    PbEditModeManager.DrawCircleEdit(lastHitInfo, PbEditModeManager.editRadiusSlider.value);
                    PrefabBrushTool.DrawGuideLines(lastHitInfo);
                    break;

                case EventType.MouseDrag:
                    UpdateMouseRaycast();
                    if (mouseButton is 1 or 2)
                    {
                        isRaycastHit = false;
                    }
                    else if (mouseButton == 0)
                    {
                        if (isRaycastHit) PbEditModeManager.EditBrush(lastHitInfo, PbEditModeManager.editRadiusSlider.value);
                        UseCurrentEventPB();
                    }

                    break;

                case EventType.MouseMove:
                    if (Event.current.control || Event.current.command || Event.current.shift) break;
                    UpdateMouseRaycast();
                    break;

                case EventType.MouseDown:
                    UpdateShortcuts();
                    if (mouseButton is 1 or 2)
                    {
                        isRaycastHit = false;
                    }
                    else if (mouseButton == 0)
                    {
                        if (focusedWindow != null && focusedWindow.GetType() != typeof(SceneView)) return;
                        mouse0DownPosition = Event.current.mousePosition;
                        PbEditModeManager.OnStrokeStart();
                        UpdateMouseRaycast();
                        if (isRaycastHit) PbEditModeManager.EditBrush(lastHitInfo, PbEditModeManager.editRadiusSlider.value);
                        UseCurrentEventPB();
                    }

                    break;

                case EventType.MouseUp:
                    if (mouseButton == 0) PbEditModeManager.OnStrokeEnd();

                    break;

                case EventType.KeyDown:
                    OnKeyDownEditMode();
                    break;

                case EventType.Used:
                    UseCurrentEventPB();
                    break;
            }
        }

        private void OnSceneGuiPrecisionMode()
        {
            int mouseButton = Event.current.button;

            switch (Event.current.type)
            {
                case EventType.MouseDrag:
                    if (mouseButton is 1 or 2) isRaycastHit = false;
                    break;

                case EventType.MouseDown:

                    UpdateShortcuts();
                    if (mouseButton is 1 or 2)
                    {
                        isRaycastHit = false;
                        PbTerrainHandler.ResetTerrainFit();
                        return;
                    }

                    UseCurrentEventPB();
                    if (mouseButton == 0)
                    {
                        _successPainted = false;
                        if (focusedWindow != null && focusedWindow.GetType() != typeof(SceneView)) return;

                        if (!PbPrecisionModeManager.HasObject()) return;

                        if (!IsParentOk())
                        {
                            PbHandlesExtension.WriteTextErrorTemp("Check Parent Settings", lastHitInfo, .8f);
                            return;
                        }

                        if (!isRaycastHit)
                        {
                            Debug.LogError($"{DebugLogStart} No raycast hit. Check your allowed layers and tags. ");
                            return;
                        }

                        if (!IsAngleValid(lastHitInfo.normal))
                        {
                            PbHandlesExtension.WriteTextErrorTemp("Invalid Angle", lastHitInfo, .8f);
                            return;
                        }

                        if (PbPrecisionModeManager.IsScaleZero())
                        {
                            PbHandlesExtension.WriteTextErrorTemp("Scale Is Zero", lastHitInfo, .8f);
                            return;
                        }

                        Transform p = GetParent();
                        if (IsParentScaleOk(p))
                            _successPainted = PbPrecisionModeManager.PaintPrefab(p);
                        else
                            Debug.LogError($"{DebugLogStart} Could not add prefab due parenting issues, check you parent settings.  If you are using Both mode raycast and Hit Surface Parent, trying setting your raycast mode to Physical_Collider. This problem will be better handling in future versions");

                        mouse0DownPosition = Event.current.mousePosition;
                    }

                    break;

                case EventType.MouseUp:
                    if (mouseButton == 0 && _successPainted)
                    {
                        PB_UndoManager.RegisterUndo();
                        PbPrecisionModeManager.SetPrefabToPaint();
                        _isMouse0Down = false;
                    }

                    break;

                case EventType.Used:
                    UseCurrentEventPB();
                    break;

                case EventType.MouseMove:

                    PbTerrainHandler.ResetTerrainFit();
                    if (Event.current.control || Event.current.command || Event.current.shift) break;

                    if (_freeRotation)
                    {
                        GetMouseDelta();
                        PbPrecisionModeManager.UpdateFreeRotation(Event.current.delta);
                        _lastMousePos = Event.current.mousePosition;
                        PbPrecisionModeManager.UpdateTerrainFit();
                        return;
                    }

                    if (_freeOffsetPosition)
                    {
                        GetMouseDelta();
                        PbPrecisionModeManager.UpdateFreeOffset(Event.current.delta);
                        _lastMousePos = Event.current.mousePosition;
                        PbPrecisionModeManager.UpdateTerrainFit();
                        return;
                    }

                    if (_freeScale)
                    {
                        bool _resetMousePosOld = _resetMousePos;
                        GetMouseDelta();
                        if (!_resetMousePosOld) PbPrecisionModeManager.UpdateFreeScale(Event.current.delta);
                        PbPrecisionModeManager.UpdateTerrainFit();
                        return;
                    }

                    if (_freeTerrainOffset)
                    {
                        bool _resetMousePosOld = _resetMousePos;
                        GetMouseDelta();
                        if (!_resetMousePosOld) PbPrecisionModeManager.UpdateTerrainFitOffset(Event.current.delta);
                        PbPrecisionModeManager.UpdateTerrainFit();
                        return;
                    }

                    UpdateMouseRaycast();

                    //Lets check vertex snapping
                    if (PB_SnappingManager.IsUsingVertexSnap())
                    {
                        Ray r = PrefabBrushTool.GetMouseGuiRay();
                        bool anyClose = PB_SnappingManager.IsAnyVertexClose(firstRaycastHitPoint, r, out Vector3 vertex);
                        if (anyClose) lastHitInfo.point = vertex;
                    }

                    //Let's check the attractor
                    if (PbAttractorManager.HasAnyAttractorClose(lastHitInfo.point, out PrefabBrushAttractor foundAttractor)) lastHitInfo.point = foundAttractor.GetAttractPosition();

                    PbPrecisionModeManager.UpdateTerrainFit();

                    break;

                case EventType.Repaint:

                    //PB_MeshBatcher.DebugDrawCurrentMesh();

                    if (layerMaskField.value == 0)
                    {
                        PbHandlesExtension.WriteTempTextAtMousePos("Layer Mask Is None", PbHandlesExtension.ErrorColor, 4);
                        return;
                    }

                    if (tagMaskField.value == 0)
                    {
                        PbHandlesExtension.WriteTempTextAtMousePos("Tag Mask Is None", PbHandlesExtension.ErrorColor, 4);
                        return;
                    }

                    if (!isRaycastHit)
                    {
                        PbPrecisionModeManager.SetCurrentObjectActive(false);
                        if (mouseButton != 2 && mouseButton != 1 && !_isMouse1Down) PbHandlesExtension.WriteNoRaycastHit(deltaTime);

                        return;
                    }

                    PbVertexFinder.DrawCloseVertex(lastHitInfo);

                    if (!_freeRotation && !_freeScale && !_freeOffsetPosition)
                        PB_SnappingManager.DrawGrid(lastHitInfo, false);

                    PbPrecisionModeManager.SetCurrentObjectActive(true);
                    PbPrecisionModeManager.DrawTemporaryPrefab(lastHitInfo);
                    PbPrecisionModeManager.DrawFreeOffsetLine(lastHitInfo);
                    PbHandlesExtension.WriteAngle(lastHitInfo);
                    PbPrecisionModeManager.DrawHitPoint(lastHitInfo);
                    break;

                case EventType.KeyDown:
                    OnKeyDownPrecisionMode();
                    break;

                case EventType.MouseLeaveWindow:
                    PbPrecisionModeManager.HideObject();
                    break;

                case EventType.MouseEnterWindow:
                    PbPrecisionModeManager.ShowObject();
                    break;

                case EventType.ScrollWheel:

                    if (GetPaintMode() != PaintMode.Precision) return;

                    //Scroll wheel rotate object
                    float scrollValue = Event.current.delta.y * advancedSettings.scrollRotationSpeed.value;

                    if (isXDown)
                    {
                        PbPrecisionModeManager.RotateCurrentObject(new Vector3(scrollValue, 0, 0));
                        UseCurrentEventPB();
                    }
                    else if (isYDown)
                    {
                        PbPrecisionModeManager.RotateCurrentObject(new Vector3(0, scrollValue, 0));
                        UseCurrentEventPB();
                    }
                    else if (isZDown)
                    {
                        PbPrecisionModeManager.RotateCurrentObject(new Vector3(0, 0, scrollValue));
                        UseCurrentEventPB();
                    }
                    else if (isChangeSizeDown)
                    {
                        scrollValue *= .01f;
                        PbPrecisionModeManager.AddScale(scrollValue);
                        UseCurrentEventPB();
                    }
                    else if (isAdjustDistanceFromGroundDown)
                    {
                        float heightScrollValue = Event.current.delta.y * advancedSettings.scrollHeightSpeed.value;
                        PbPrecisionModeManager.AdjustDistanceY(heightScrollValue);
                        UseCurrentEventPB();
                    }

                    PbPrecisionModeManager.UpdateTerrainFit();

                    break;
            }
        }

        private Vector2 GetMouseDelta()
        {
            if (_resetMousePos)
            {
                _resetMousePos = false;
                return Vector2.zero;
            }

            return Event.current.mousePosition - _lastMousePos;
        }

        private void PB_OnSceneGuiFocusInteraction()
        {
            if (VisualElementsExtension.focusElement == null) return;
            if (Event.current.type != EventType.Repaint) return;

            VisualElement focus = VisualElementsExtension.focusElement;
            if (focus == brushRadiusSlider || focus == advancedSettings.brushBaseColor || focus == advancedSettings.brushBorderColor)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                PrefabBrushTool.DrawCircle(hitInfo, GetDisplayedBrushRadius(), true);
                return;
            }

            if (focus == clippingToleranceSlider)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                float d = Vector3.Distance(sceneCamera.transform.position, hitInfo.point) + 2f;
                PrefabBrushObject.DrawBoundsCircles(hitInfo.point, d, clippingToleranceSlider.value, true);
                return;
            }

            if (focus == scaleField.maxField)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                PbPrecisionModeManager.DrawTemporaryPrefab(hitInfo, scaleField.maxField.value);
                return;
            }

            if (focus == scaleField.minField)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                PbPrecisionModeManager.DrawTemporaryPrefab(hitInfo, scaleField.minField.value);
                return;
            }

            if (focus == offsetField.fixedField)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                PrefabBrushTool.DrawDottedLines(hitInfo, offsetField.fixedField.value);
                PbPrecisionModeManager.DrawTemporaryPrefab(hitInfo, offsetField.fixedField.value);
                return;
            }

            if (focus == _showWorldLines || focus == worldLinesDistance)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                PrefabBrushTool.DrawGuideLines(hitInfo);
                return;
            }

            if (focus == PbEraserManager.eraserRadiusSlider || focus == advancedSettings.eraserColor)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                PbEraserManager.DrawCircleEraser(hitInfo, PbEraserManager.eraserRadiusSlider.value);
                return;
            }

            if (focus == PbEraserManager.eraserClippingRadiusSlider)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                float d = Vector3.Distance(sceneCamera.transform.position, hitInfo.point) + 2f;
                PrefabBrushObject.DrawBoundsCircles(hitInfo.point, d, PbEraserManager.eraserRadiusSlider.value, false);
                return;
            }

            if (focus == PbEditModeManager.editRadiusSlider)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                PbEditModeManager.DrawCircleEdit(hitInfo, PbEditModeManager.editRadiusSlider.value);
                return;
            }

            PbGridManager gridManager = PB_SnappingManager._grid;
            if (focus == gridManager.gridSnapValueField || focus == advancedSettings.gridColor || focus == gridManager.gridOffsetField || focus == gridManager.gridRotation)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                PB_SnappingManager.DrawGrid(hitInfo, true);
                return;
            }

            if (focus == PbPhysicsSimulator.impulseFieldVec3.fixedField || focus == PbPhysicsSimulator.fixedButton)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                PbPhysicsSimulator.DrawArrowHandles(PbPhysicsSimulator.impulseFieldVec3.fixedField.value, hitInfo.point);
                return;
            }

            if (focus == PbPhysicsSimulator.impulseFieldVec3.minField || focus == PbPhysicsSimulator.minButton)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                PbPhysicsSimulator.DrawArrowHandles(PbPhysicsSimulator.impulseFieldVec3.minField.value, hitInfo.point);
                return;
            }

            if (focus == PB_SnappingManager._vertexSnapMinDistance)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                PbPhysicsSimulator.DrawSphereHandles(PB_SnappingManager._vertexSnapMinDistance.value, hitInfo.point);
                return;
            }

            if (focus == PbPhysicsSimulator.impulseFieldVec3.maxField || focus == PbPhysicsSimulator.maxButton)
            {
                RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                PbPhysicsSimulator.DrawArrowHandles(PbPhysicsSimulator.impulseFieldVec3.maxField.value, hitInfo.point);
                return;
            }

            if (focus == PB_FakePlaneManger.fakePlaneYPosField)
            {
                PB_FakePlaneManger.DrawFakePlane();
                return;
            }

            if (focus == PbTerrainHandler.Deformation.DeformationSize || focus == PbTerrainHandler.Deformation.DeformationSmoothness || focus == PbTerrainHandler.Deformation.DeformationOffset)
            {
                PbTerrainHandler.ResetTerrainFit();
                lastHitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, GetRaycastMode(), layerMaskField.value);
                if (lastHitInfo.distance > 0)
                {
                    PbPrecisionModeManager.DrawTemporaryPrefab(lastHitInfo);
                    PbPrecisionModeManager.UpdateTerrainFit(true);
                }
            }
        }

        #endregion

        #region KeyDownEvents

        private void OnKeyDownEraserMode()
        {
            if (PB_ModularShortcuts.increaseRadius.IsShortcut())
                PbEraserManager.IncreaseRadius(BrushSizeIncrement);
            else if (PB_ModularShortcuts.decreaseRadius.IsShortcut()) PbEraserManager.IncreaseRadius(-BrushSizeIncrement);
        }

        private void OnKeyDownEditMode()
        {
            if (PB_ModularShortcuts.increaseRadius.IsShortcut())
                PbEditModeManager.IncreaseRadius(BrushSizeIncrement);
            else if (PB_ModularShortcuts.decreaseRadius.IsShortcut()) PbEditModeManager.IncreaseRadius(-BrushSizeIncrement);
        }

        private void OnKeyDownPrecisionMode()
        {
            if (_isMouse1Down) return; //Right mouse is down
            if (!PbPrecisionModeManager.HasObject()) return;
            PaintMode currentMode = GetPaintMode();

            if (currentMode is PaintMode.Precision && PB_ModularShortcuts.rotateRight.IsShortcut())
            {
                Vector3 rotY = PbPrecisionModeManager.AddToRotation(precisionModeRotationAngle.value);
                PbHandlesExtension.WriteVector3(rotY, lastHitInfo, "Rotation", "°");
                PbTerrainHandler.ResetTerrainFit();
                PbPrecisionModeManager.UpdateTerrainFit();
            }

            else if (currentMode is PaintMode.Precision && PB_ModularShortcuts.rotateLeft.IsShortcut())
            {
                Vector3 rotY2 = PbPrecisionModeManager.AddToRotation(-precisionModeRotationAngle.value);
                PbHandlesExtension.WriteVector3(rotY2, lastHitInfo, "Rotation", "°");
                PbTerrainHandler.ResetTerrainFit();
                PbPrecisionModeManager.UpdateTerrainFit();
            }

            else if (currentMode is PaintMode.Precision && PB_ModularShortcuts.randomRotation.IsShortcut())
            {
                RotationTypes rotationMode = rotationField.GetMode();
                if (rotationMode != RotationTypes.Random)
                {
                    PbHandlesExtension.WriteTextErrorTemp("Random Rotation is only available\nwhen using Random Rotation Mode", lastHitInfo, 1f);
                }
                else
                {
                    Vector3 randomRot = rotationField.GetValue(true);
                    PbPrecisionModeManager.SetRotation(randomRot);
                    PbHandlesExtension.WriteVector3(randomRot, lastHitInfo, "Rotation", "°");
                }
            }

            else if (currentMode is PaintMode.Precision && PB_ModularShortcuts.randomScale.IsShortcut())
            {
                Vector3ModeUniform scaleMode = scaleField.GetModeUniform();
                if (scaleMode is Vector3ModeUniform.Random or Vector3ModeUniform.Random_Uniform)
                {
                    Vector3 randomRot = scaleField.GetValue(true, lastHitInfo);
                    PbPrecisionModeManager.SetScale(randomRot);
                    PbHandlesExtension.WriteVector3(randomRot, lastHitInfo, "Scale", "°");
                }
                else
                {
                    PbHandlesExtension.WriteTextErrorTemp("Random Scale is only available\nwhen using Random Scale Mode", lastHitInfo, 1f);
                }
            }

            else if (PB_ModularShortcuts.decreaseRadius.IsShortcut())
            {
                Vector3 newSize = PbPrecisionModeManager.IncreaseSize(-.1f);
                PbHandlesExtension.WriteTempText("Size: ", newSize, lastHitInfo);
            }

            else if (PB_ModularShortcuts.increaseRadius.IsShortcut())
            {
                Vector3 newSize2 = PbPrecisionModeManager.IncreaseSize(.1f);
                PbHandlesExtension.WriteTempText("Size: ", newSize2, lastHitInfo);
            }

            else if (currentMode is PaintMode.Precision && PB_ModularShortcuts.normalizeSize.IsShortcut())
            {
                Vector3 normalizedSize = PbPrecisionModeManager.NormalizeSize();
                PbHandlesExtension.WriteTempText("Size: ", normalizedSize, lastHitInfo);
            }

            else if (currentMode is PaintMode.Precision && !_isShiftDown && PB_ModularShortcuts.nextPrefab.IsShortcut())
            {
                if (CurrentPrefabsCount == 1)
                {
                    PbHandlesExtension.WriteTextErrorTemp("Only one prefab in the list", lastHitInfo);
                }
                else
                {
                    PbPrefabUI prefab = GetNextPrefab(PbPrecisionModeManager.PrefabToPaint);
                    PbPrecisionModeManager.SetPrefabToPaint(prefab);
                    PbHandlesExtension.WriteTempText($"Changed Prefab to:\n{prefab.GetName()}");
                }
            }

            else if (currentMode is PaintMode.Precision && !_isShiftDown && PB_ModularShortcuts.previousPrefab.IsShortcut())
            {
                if (CurrentPrefabsCount == 1)
                {
                    PbHandlesExtension.WriteTextErrorTemp("Only one prefab in the list", lastHitInfo);
                }
                else
                {
                    PbPrefabUI prefab = GetNextPrefab(PbPrecisionModeManager.PrefabToPaint, true);
                    PbPrecisionModeManager.SetPrefabToPaint();
                    PbHandlesExtension.WriteTempText($"Changed Prefab to:\n{prefab.GetName()}");
                }
            }
            else if (currentMode is PaintMode.Precision && PB_ModularShortcuts.freePosition.IsShortcut())
            {
                if (!_freeOffsetPosition) RegisterMousePositions();
                _freeOffsetPosition = true;
                _lastMousePos = Event.current.mousePosition;
                string val = PbHandlesExtension.Vec3ToReadable(PbPrecisionModeManager.GetCurrentPositionVec3());
                PbHandlesExtension.WriteTempText($"Free Offset Enabled\n{val}");
            }

            else if (currentMode is PaintMode.Precision && PB_ModularShortcuts.freeScale.IsShortcut())
            {
                if (!_freeScale) RegisterMousePositions();

                _freeScale = true;
                _lastMousePos = Event.current.mousePosition;
                string val = PbHandlesExtension.Vec3ToReadable(PbPrecisionModeManager.GetCurrentScaleVec3());
                PbHandlesExtension.WriteTempText($"Free Scale Enabled\n{val}");
            }
            else if (currentMode is PaintMode.Precision && PB_ModularShortcuts.freeRotation.IsShortcut())
            {
                if (!_freeRotation) RegisterMousePositions();
                _freeRotation = true;
                _lastMousePos = Event.current.mousePosition;
                string val = PbHandlesExtension.Vec3ToReadable(PbPrecisionModeManager.GetCurrentRotationVec3());
                PbHandlesExtension.WriteTempText($"Free Rotation Enabled\n{val}");
            }
            else if (currentMode is PaintMode.Precision && PB_ModularShortcuts.nextPivot.IsShortcut())
            {
                PbAttractorManager.OnNextPivot(null);
            }
            else if (currentMode is PaintMode.Precision && PB_ModularShortcuts.previousPivot.IsShortcut())
            {
                PbAttractorManager.OnPreviousPivot(null);
            }

            else if (currentMode is PaintMode.Precision && PB_ModularShortcuts.terrainFitOffset.IsShortcut())
            {
                if (!PbTerrainHandler.Deformation.IsOn)
                {
                    PbHandlesExtension.WriteTextErrorTemp("Terrain Fit Offset is only available\nwhen Terrain Fit Deformation is on", lastHitInfo, 2.5f);
                }
                else
                {
                    if (!_freeTerrainOffset) RegisterMousePositions();
                    _freeTerrainOffset = true;
                    _lastMousePos = Event.current.mousePosition;
                    string val = PbTerrainHandler.Deformation.Offset.ToString("f2");
                    PbHandlesExtension.WriteTempText($"Terrain Offset Enabled\n{val}");
                }
            }

#if HARPIA_DEBUG
            else
            {
                Debug.Log($"here {PB_ModularShortcuts.terrainFitOffset.IsShortcut()} {PB_ModularShortcuts.terrainFitOffset.GetKeyText()} {Event.current.keyCode}");
            }
#endif

            void RegisterMousePositions()
            {
                _shortcutStartMousePosUnity = Event.current.mousePosition;
                _shortcutStartMousePosNative = PbNativeMethods.GetMousePos();
            }
        }

        private void OnKeyDownBrushMode()
        {
            if (PB_ModularShortcuts.exitTool.IsShortcut())
                ExitTool();
            else if (PB_ModularShortcuts.increaseRadius.IsShortcut())
                IncreaseBrushSize(BrushSizeIncrement);
            else if (PB_ModularShortcuts.decreaseRadius.IsShortcut()) IncreaseBrushSize(-BrushSizeIncrement);
        }

        #endregion
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PrefabBrushTool
    {
        private const string FoldoutStatePrefsPrefix = "PB_FoldoutState_";
        public static bool isUsingTool;
        private static Color BrushColor1 => instance.advancedSettings.brushBorderColor.value;
        private static Color BrushColor2 => instance.advancedSettings.brushBaseColor.value;
        private static Color BrushColorError => instance.advancedSettings.invalidLocationColor.value;

        public static string GetColorfulText(string s, Color white)
        {
            return $"<color=#{ColorUtility.ToHtmlStringRGBA(white)}>{s}</color>";
        }

        public static void InitAllFoldouts(VisualElement root)
        {
            UQueryBuilder<Foldout> foldouts = root.Query<Foldout>();
            foreach (Foldout foldout in foldouts.ToList())
            {
                foldout.StylizeFoldout();
                foldout.RegisterGlobalFoldoutState();
            }
        }

        //Persists the open/closed state of each foldout globally via EditorPrefs
        private static void RegisterGlobalFoldoutState(this Foldout f)
        {
            if (string.IsNullOrEmpty(f.name)) return;

            string key = FoldoutStatePrefsPrefix + f.name;
            f.value = EditorPrefs.GetBool(key, f.value);

            f.RegisterValueChangedCallback(evt =>
            {
                //Ignore ChangeEvent<bool> bubbled up from child toggles/foldouts
                if (!ReferenceEquals(evt.target, f)) return;
                EditorPrefs.SetBool(key, evt.newValue);
            });
        }

        private static void StylizeFoldout(this Foldout f)
        {
            Toggle toggle = f.Q<Toggle>();
            Color color = new(1, 1, 1, .03f);
            toggle.SetBackgroundColor(color);
            toggle.style.marginLeft = 0;
            toggle.style.marginRight = 0;
        }

        public static T[] Find<T>(bool includeInactive) where T : Object
        {
#if UNITY_2022_2_OR_NEWER
            return Object.FindObjectsByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<T>(includeInactive);
#endif
        }

        public static T Find<T>(this VisualElement root, string name, string propName) where T : VisualElement
        {
            SerializedObject obj = instance._serializedObject;

            if (obj == null) Debug.LogError("[Prefab Brush] Serialized Object is null");

            //Find the visual element
            T retValue;
            if (!string.IsNullOrEmpty(name)) retValue = root.Q<T>(name);
            else retValue = root.Q<T>();

#if HARPIA_DEBUG
            if (retValue == null) Debug.LogError($"[Prefab Brush] Could not find VISUAL ELEMENT {nameof(T)} with name {name}");
#endif

            //Check if the serialized prop name is valid
            if (!string.IsNullOrEmpty(propName))
            {
                bool foundProp = obj.FindProperty(propName) != null;
                if (!foundProp)
                {
#if HARPIA_DEBUG
                    Debug.LogError($"[Prefab Brush] Could not find property {propName} in the template serialized object");
#endif
                    return retValue;
                }
            }

            //Bind the prop
            if (!string.IsNullOrEmpty(propName))
            {
                SerializedProperty serializedProperty = obj.FindProperty(propName);
                switch (retValue)
                {
                    case FloatField ff:
                        ff.BindProperty(serializedProperty);
                        break;
                    case Vector3Field vector3Field:
                        vector3Field.BindProperty(serializedProperty);
                        break;
                    case Slider slider:
                        slider.BindProperty(serializedProperty);
                        break;
                    case IntegerField integerField:
                        integerField.BindProperty(serializedProperty);
                        break;
                    case Toggle toggle:
                        toggle.BindProperty(serializedProperty);
                        break;
                    case ObjectField objectField:
                        objectField.BindProperty(serializedProperty);
                        break;
                    case SliderInt sliderInt:
                        sliderInt.BindProperty(serializedProperty);
                        break;
                    case ColorField cf:
                        cf.BindProperty(serializedProperty);
                        break;
                    case TextField tf:
                        tf.BindProperty(serializedProperty);
                        break;
                    case LayerField lf:
                        lf.BindProperty(serializedProperty);
                        break;
                    case MaskField mf:
                        mf.BindProperty(serializedProperty);
                        break;
                    case Vector2Field vf:
                        vf.BindProperty(serializedProperty);
                        break;
                    case Vector2IntField vif:
                        vif.BindProperty(serializedProperty);
                        break;
                    case MinMaxSlider minMax:
                        minMax.BindProperty(serializedProperty);
                        break;
                    case DropdownField dp:
                        dp.BindProperty(serializedProperty);
                        break;
                    case Foldout fp:
                        fp.BindProperty(serializedProperty);
                        break;
                    default:
#if HARPIA_DEBUG
                        Debug.LogError($"[Prefab Brush] Could not bind property to field {name}. Ret type {retValue.GetType().Name}");
#endif
                        break;
                }
            }

            return retValue;
        }

#if HARPIA_DEBUG
        [MenuItem("Tools/Prefab Brush/Debug/View Temporary Object")]
        public static void ViewTemporaryObject()
        {
            EditorUtility.OpenPropertyEditor(instance._temporaryTemplate);
        }
#endif

        public static bool RaycastPhysicsGUI(float maxDistance, int mask, out RaycastHit hit, Ray r)
        {
            //Raycast with GUI
            return Physics.Raycast(r.origin, r.direction, out hit, maxDistance, mask, QueryTriggerInteraction.UseGlobal);
        }

        public static Ray GetMouseGuiRay()
        {
            return HandleUtility.GUIPointToWorldRay(Event.current.mousePosition);
        }

        public static bool RaycastToWorldPoint(Camera c, Vector3 refPoint, int layerMask, out RaycastHit hit, RaycastMode mode, out Ray ray)
        {
            Transform transform = c.transform;
            Vector3 position = transform.position;
            ray = new Ray { origin = position, direction = (refPoint - position).normalized };

            float maxDistance = Vector3.Distance(position, refPoint) + 0.2f;

            //Mesh mode
            if (mode == RaycastMode.Mesh)
            {
                bool meshModeHit = PbMeshRaycaster.Raycast(ray, PB_MeshBatcher.BatchForRaycast(), out MeshRaycastResult result);

                if (meshModeHit)
                {
                    hit = result.ToHitInfo();
                    if (PB_FakePlaneManger.TestClosesPosition(ray, hit, out RaycastHit outHit)) hit = outHit;
                    return true;
                }

                //Plane hit check
                bool planeModeHit = PB_FakePlaneManger.Raycast(ray, out float _, out hit);
                if (planeModeHit) return true;

                hit = new RaycastHit();
                return false;
            }

            //Physics mode
            //Check if the ray hits any collider
            bool physicsModeHit = Physics.Raycast(ray.origin, ray.direction, out hit, maxDistance, layerMask, QueryTriggerInteraction.UseGlobal);
            if (physicsModeHit)
            {
                if (PB_FakePlaneManger.TestClosesPosition(ray, hit, out RaycastHit outHit)) hit = outHit;
                return true;
            }

            //Check if the ray hits the fake plane
            bool planeModeHit2 = PB_FakePlaneManger.Raycast(ray, out float _, out hit);
            if (planeModeHit2) return true;

            //No hit
            hit = new RaycastHit();
            return false;
        }

        public static void DrawGuideLines(RaycastHit hitInfo)
        {
            if (!instance._showWorldLines.value) return;

            Handles.zTest = CompareFunction.LessEqual;
            float distance = instance.worldLinesDistance.value;
            float size2 = 3f;

            Vector3 drawPoint = PB_SnappingManager.TryToGetPositionOnGrid(hitInfo.point);

            Vector3 p = drawPoint + Vector3.up * 0.02f;

            Handles.color = Color.red;
            Handles.DrawDottedLine(p, p + Vector3.right * distance, size2);
            Handles.DrawDottedLine(p, p - Vector3.right * distance, size2);

            Handles.color = Color.green;
            Handles.DrawDottedLine(p, p + Vector3.up * distance, size2);
            Handles.DrawDottedLine(p, p - Vector3.up * distance, size2);

            Handles.color = Color.blue;
            Handles.DrawDottedLine(p, p + Vector3.forward * distance, size2);
            Handles.DrawDottedLine(p, p - Vector3.forward * distance, size2);
        }

        public static void DrawCircle(RaycastHit hitInfo, float radius, bool validAngle)
        {
            const float hiddenColorMultiplier = 0.7f;
            //add a small offset for better visualization
            hitInfo.point += hitInfo.normal * 0.02f;

            //Draw a solid circle
            Handles.zTest = CompareFunction.LessEqual;
            Handles.color = validAngle ? BrushColor2 : BrushColorError;
            Handles.DrawSolidDisc(hitInfo.point, hitInfo.normal, radius);

            Handles.color = BrushColor1;
            Handles.DrawWireDisc(hitInfo.point, hitInfo.normal, radius, 5f);
            Handles.DrawLine(hitInfo.point, hitInfo.point + hitInfo.normal * radius / 2f, 2f);

            Handles.zTest = CompareFunction.Greater;
            Handles.color = (validAngle ? BrushColor2 : BrushColorError) * hiddenColorMultiplier;
            Handles.DrawSolidDisc(hitInfo.point, hitInfo.normal, radius);

            Handles.color = BrushColor1 * hiddenColorMultiplier;
            Handles.DrawWireDisc(hitInfo.point, hitInfo.normal, radius, 5f);
            Handles.DrawLine(hitInfo.point, hitInfo.point + hitInfo.normal * radius / 2f, 2f);

            DrawGuideLines(hitInfo);
        }

        public static bool IsMouseOverAnySceneView()
        {
            foreach (object sceneView in SceneView.sceneViews)
            {
                if (sceneView.GetType().ToString() != "UnityEditor.SceneView") continue;
                SceneView sv = (SceneView)sceneView;
                bool isInside = sv.rootVisualElement.localBound.Contains(Event.current.mousePosition);
                if (isInside) return true;
            }

            return false;
        }

        public static Vector3 GetRandomPointInsideDisc(RaycastHit hit, float radius)
        {
            float randomAngleRad = Random.value * Mathf.PI * 2;
            float sin = Mathf.Sin(randomAngleRad);
            float cos = Mathf.Cos(randomAngleRad);
            float radiusRandom = Random.Range(0f, radius);
            Vector3 randomPoint = new Vector3(sin, 0, cos) * radiusRandom;

            //Rotate the point to match the normal
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);

            return hit.point + rotation * randomPoint;
        }

        public static void DrawPoint(Vector3 randomPointInsideDisc)
        {
            Handles.color = Color.yellow;
            Handles.DrawSolidDisc(randomPointInsideDisc, Vector3.up, 0.1f);
        }

        public static bool HasAnyPrefab(Object[] objects)
        {
            if (objects.Length == 0) return false;

            foreach (Object obj in objects)
            {
                if (obj is not GameObject go) continue;
                if (!IsPrefab(go)) continue;
                return true;
            }

            return false;
        }

        public static List<GameObject> GetPrefabs(Object[] objects)
        {
            if (objects.Length == 0)
            {
#if HARPIA_DEBUG
                Debug.LogError($"{DebugLogStart} objects array is null");
#endif
                return null;
            }

            List<GameObject> foundPrefabs = new();

            foreach (Object obj in objects)
            {
                //Check if object is GameObject
                if (obj is not GameObject go) continue;

                //Check if its prefab
                if (!IsPrefab(go)) continue;

                // GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(go);
                GameObject source = GetPrefabAsset(go);

                //source
                if (source == null) source = go;
                if (foundPrefabs.Contains(source)) continue;

                foundPrefabs.Add(source);
            }

            if (foundPrefabs.Count == 0) Debug.LogError($"{DebugLogStart} No prefabs selected");

            return foundPrefabs;
        }

        public static bool IsPrefab(GameObject o)
        {
            if (PrefabUtility.GetPrefabAssetType(o) == PrefabAssetType.NotAPrefab) return false;
            //if (!PrefabUtility.IsAnyPrefabInstanceRoot(o)) return false;
            return true;
        }

        public static GameObject GetPrefabAsset(GameObject o)
        {
            if (!IsPrefab(o)) return o;

            bool isVariant = PrefabUtility.IsPartOfVariantPrefab(o);
            if (isVariant)
            {
                GameObject nearestPrefabInstanceRoot = PrefabUtility.GetNearestPrefabInstanceRoot(o);
                string variantPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(nearestPrefabInstanceRoot);

#if HARPIA_DEBUG
//                Debug.Log($"[{nameof(PrefabBrushTool)}] Getting Prefab Variant {nearestPrefabInstanceRoot.gameObject.name} at path {variantPath}", o);
#endif
                return PrefabUtility.GetCorrespondingObjectFromSourceAtPath(nearestPrefabInstanceRoot, variantPath);
            }

            GameObject obj = PrefabUtility.GetCorrespondingObjectFromOriginalSource(o);
            if (obj != null) return obj;

            GameObject asset = PrefabUtility.GetCorrespondingObjectFromSource(o);
            if (asset != null) return asset;

            return null;
        }

        public static RaycastHit GetCenterRay()
        {
            return GetCenterRay(instance.sceneCamera, instance.GetRaycastMode(), ~1);
        }

        public static RaycastHit GetCenterRay(Camera cam, RaycastMode mode, int mask)
        {
            Transform camTransform = cam.transform;
            Vector3 camPosition = camTransform.position;
            Vector3 camForward = camTransform.forward;

            Ray ray = new() { origin = camPosition, direction = camForward };

            RaycastHit hitInfo = new() { normal = Vector3.up, point = camPosition.y < 0 ? camPosition + camForward * 4f : PB_FakePlaneManger.RaycastIntoY0(ray), distance = 0 };

            if (mode == RaycastMode.Mesh)
            {
                bool hit = PbMeshRaycaster.Raycast(ray, PB_MeshBatcher.BatchForRaycast(), out MeshRaycastResult result);
                if (hit) hitInfo = result.ToHitInfo();
            }

            else if (Physics.Raycast(ray.origin, ray.direction, out RaycastHit hitInfo2, cam.farClipPlane, mask, QueryTriggerInteraction.UseGlobal))
            {
                hitInfo = hitInfo2;
            }

            return hitInfo;
        }

        public static void DrawDottedLines(RaycastHit hitInfo, Vector3 positionOffsetValue)
        {
            float size = 3;

            Handles.zTest = CompareFunction.LessEqual;

            Handles.DrawDottedLine(hitInfo.point, hitInfo.point + positionOffsetValue, size);

            Handles.color = Color.red;
            Handles.DrawDottedLine(hitInfo.point, hitInfo.point + new Vector3(positionOffsetValue.x, 0, 0), size);

            Handles.color = Color.green;
            Handles.DrawDottedLine(hitInfo.point, hitInfo.point + new Vector3(0, positionOffsetValue.y, 0), size);

            Handles.color = Color.blue;
            Handles.DrawDottedLine(hitInfo.point, hitInfo.point + new Vector3(0, 0, positionOffsetValue.z), size);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float RoundTo(float value, float multipleOf)
        {
            return Mathf.Round(value / multipleOf) * multipleOf;
        }

        public static Vector3 RoundTo(Vector3 value, float multipleOf)
        {
            return new Vector3(RoundTo(value.x, multipleOf), RoundTo(value.y, multipleOf), RoundTo(value.z, multipleOf));
        }

        public static string GetStringFormat(float newValue)
        {
            string format = newValue < 1 && newValue != 0 ? "f2" : "f1";
            return newValue.ToString(format);
        }

        public static void EnableAutoRefresh()
        {
            bool changed = false;
            foreach (object sceneView in SceneView.sceneViews)
            {
                SceneView sv = (SceneView)sceneView;
                if (!sv.hasFocus) continue;
                SceneView.SceneViewState state = sv.sceneViewState;
                if (state.alwaysRefresh && state.alwaysRefreshEnabled) continue;

                //Need to enable this to enable auto refresh
                if (!state.fxEnabled)
                {
                    state.fxEnabled = true;
                    state.SetAllEnabled(false);
                }

                state.alwaysRefresh = true;

                changed = true;
            }

            if (changed) Debug.Log($"{DebugLogStart} Changed Scene view alwaysRefresh to true. Prefab Brush needs this to work properly.");
        }

        // ReSharper disable Unity.PerformanceAnalysis
        public static List<Rigidbody> GetSelectedRigidbodies()
        {
            List<Rigidbody> rigidbodies = new();
            foreach (Transform transform in Selection.transforms)
                if (transform.TryGetComponent(out Rigidbody rb))
                {
                    if (!PbPhysicsSimulator.HasPhysicalCollider(rb.gameObject)) continue;
                    rigidbodies.Add(rb);
                }

            return rigidbodies;
        }

        public static Vector3 MultiplyVec3(Vector3 a, Vector3 b)
        {
            float x = a.x * b.x;
            float y = a.y * b.y;
            float z = a.z * b.z;

            return new Vector3(x, y, z);
        }

        public static Vector3 EvaluateLocalScale(Vector3 parentLossyScale, Vector3 desiredScale)
        {
            return new Vector3(desiredScale.x / parentLossyScale.x, desiredScale.y / parentLossyScale.y, desiredScale.z / parentLossyScale.z);
        }

        //Do not delete, used for the pen pressure
        public static float Lerp(Vector2 minMax, float t)
        {
            return Mathf.Lerp(minMax.x, minMax.y, t);
        }

        public static bool IsVector3Uniform(Vector3 p)
        {
            return Mathf.Approximately(p.x, p.y) && Mathf.Approximately(p.y, p.z);
        }

        public static List<string> GetTagsChoices()
        {
            string[] tags = InternalEditorUtility.tags;
            return tags.ToList();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsLayerValid(int gameObjectLayer, LayerMaskField field)
        {
            return field.value == (field.value | (1 << gameObjectLayer));
        }
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class VisualElementsExtension
    {
        public static VisualElement focusElement;

        public static void SetBackgroundColor(this VisualElement e, Color c)
        {
            if (c == Color.clear)
            {
                e.style.backgroundColor = new StyleColor(StyleKeyword.Null);
                return;
            }

            e.style.backgroundColor = c;
        }

        public static void ChangeColorOnHover(this VisualElement e, Color hoverColor)
        {
            e.RegisterCallback<MouseOverEvent>(_ => { e.SetBackgroundColor(hoverColor); });

            e.RegisterCallback<MouseOutEvent>(_ => { e.SetBackgroundColor(Color.clear); });
        }

        public static void RegisterEditorPrefs(this FloatField e, string keyStart, float defaultValue)
        {
            string key = keyStart + e.name;
            e.SetValueWithoutNotify(EditorPrefs.GetFloat(key, defaultValue));
            e.RegisterCallback<FocusOutEvent>(_ => EditorPrefs.SetFloat(key, e.value));
        }

        public static List<string> GetSelectedChoices(this MaskField field)
        {
            //Everything

            if (field.value == -1) return field.choices;

            //Get the value in bits
            List<string> selectedChoices = new();
            string binary = Convert.ToString(field.value, 2);
            for (int i = 0; i < binary.Length; i++)
            {
                char c = binary[i];
                if (c == '1') selectedChoices.Add(field.choices[binary.Length - i - 1]);
            }

            return selectedChoices;
        }

        public static void SetBackgroundTexture(this VisualElement e, Texture n)
        {
#if HARPIA_DEBUG
            if (n == null) Debug.LogError($"Texture is null for {e.name}");
#endif
            e.style.backgroundImage = (StyleBackground)n;
        }

        public static void SetBackgroundTexture(this VisualElement e, Texture2D n)
        {
#if HARPIA_DEBUG
            if (e == null) Debug.LogError("visual element is null");
            if (n == null) Debug.LogError($"Texture2D is null for {e.name}");
#endif
            e.style.backgroundImage = n;
        }

        public static void Destroy(this VisualElement e)
        {
            if (e == null) return;
            if (e.parent == null) return;
            e.parent.Remove(e);
        }

        public static Texture GetBackgroundTexture(this VisualElement e)
        {
            Background img = e.style.backgroundImage.value;
            if (img == null) return null;
            if (img.texture != null) return img.texture;
            if (img.sprite != null) return img.sprite.texture;
            if (img.renderTexture != null) return img.renderTexture;

            return null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void SetActive(this VisualElement e, bool n)
        {
            e.style.display = n ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public static void SetVisible(this VisualElement e, bool n)
        {
            e.style.visibility = new StyleEnum<Visibility>(n ? Visibility.Visible : Visibility.Hidden);
        }

        public static bool IsActive(this VisualElement e)
        {
            return e.style.display == DisplayStyle.Flex;
        }

        public static void SetBorderColor(this VisualElement element, Color c, float width = 2f)
        {
            element.style.borderBottomWidth = width;
            element.style.borderTopWidth = width;
            element.style.borderLeftWidth = width;
            element.style.borderRightWidth = width;

            element.style.borderBottomColor = c;
            element.style.borderTopColor = c;
            element.style.borderLeftColor = c;
            element.style.borderRightColor = c;
        }

        public static void SetBorderRadius(this VisualElement element, float r)
        {
            element.style.borderBottomLeftRadius = r;
            element.style.borderBottomRightRadius = r;
            element.style.borderTopLeftRadius = r;
            element.style.borderTopRightRadius = r;
        }

        public static void SetBorderPadding(this VisualElement element, float r)
        {
            element.style.paddingBottom = r;
            element.style.paddingTop = r;
            element.style.paddingLeft = r;
            element.style.paddingRight = r;
        }

        public static void BorderColorOnHover(this VisualElement e, Color c)
        {
            e.RegisterCallback<MouseEnterEvent>(_ => e.SetBorderColor(c));
            e.RegisterCallback<MouseOutEvent>(_ => e.SetBorderColor(Color.clear));
        }

        public static void SetMinValue(this FloatField e, float minValue)
        {
            e.isDelayed = false;
            e.RegisterValueChangedCallback(evt =>
            {
#if HARPIA_DEBUG
                Debug.Log($"[{nameof(VisualElementExtensions)}] SetMinValue - current value {evt.newValue} | min value {minValue}");
#endif
                if (evt.newValue < minValue) e.SetValueWithoutNotify(minValue);
            });
        }

        public static void RegisterFocusEvents_PB(this VisualElement element)
        {
            element.RegisterCallback<FocusInEvent>(_ =>
            {
#if HARPIA_DEBUG
                Debug.Log($"[{nameof(VisualElementExtensions)}] RegisterFocusEvents_PB - current focus on {element.name}");
#endif
                focusElement = element;
            });

            element.RegisterCallback<FocusOutEvent>(_ =>
            {
                if (focusElement == null) return;
                if (focusElement == element) focusElement = null;
            });
        }
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PB_TextureMaskHandler
    {
        private static VisualElement terrainPanel;
        public static Toggle useTextureMaskToggle;

        private static Dictionary<Texture, bool> allowedTextures;
        private static VisualElement texturesHolder;

        public static void Init(VisualElement root)
        {
            VisualElement terrainRoot = root.Q<VisualElement>("texture-mask-section");

            terrainPanel = terrainRoot.Q<VisualElement>("allowed-textures-section");
            useTextureMaskToggle = terrainRoot.Find<Toggle>("use-texture-mask-toggle", PrefabBrushTemplate.UseTextureMask);

            texturesHolder = terrainRoot.Q<VisualElement>("allowed-textures-holder");
            texturesHolder.Clear();

            useTextureMaskToggle.RegisterValueChangedCallback(OnUseTextureMaskToggle);

            UpdateUITerrain(false);
        }

        private static void OnUseTextureMaskToggle(ChangeEvent<bool> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[Prefab Brush] Texture Toggle Changed toggle value changed {evt.newValue}");
#endif

            bool e = instance.GetRaycastMode() == RaycastMode.Physical_Collider;
            terrainPanel.SetActive(evt.newValue && e);
            UpdateUITerrain();
        }

        public static void UpdateUITerrain(bool showWarnings = true)
        {
            if (!PbTerrainHandler.HasAnyTerrain())
            {
                useTextureMaskToggle.SetActive(false);
                terrainPanel.SetActive(false);
                return;
            }

            //Check paint mode - texture mask makes no sense in precision mode (single object)

            //Check if raycast mode is Physical Collider
            bool raycastMode = instance.GetRaycastMode() == RaycastMode.Physical_Collider;
            if (!raycastMode)
            {
                if (showWarnings)
                {
                    Debug.LogWarning($"{DebugLogStart} Texture Mask can only be used in Raycast Mode with Physical Collider option.");
                    DisplayError("Texture Mask can only be used in Raycast Mode with Physical Collider option.");
                }

                terrainPanel.SetActive(false);
                useTextureMaskToggle.SetActive(false);
                return;
            }

            useTextureMaskToggle.SetActive(true);
            terrainPanel.SetActive(useTextureMaskToggle.value);

            AddAllowedTexture(PbTerrainHandler.GetTerrainTexturesFromActive(), texturesHolder.childCount == 0);
        }

        private static void AddAllowedTexture(IEnumerable<Texture> textures, bool selected)
        {
            textures ??= new List<Texture>();

            if (!textures.Any())
            {
                texturesHolder.Clear();
                texturesHolder.Add(new Label("No textures found in terrains"));
                return;
            }

            foreach (Texture texture in textures) AddAllowedTexture(texture, selected);
        }

        private static void AddAllowedTexture(Texture newTexture, bool selected)
        {
            if (newTexture == null) return;

            allowedTextures ??= new Dictionary<Texture, bool>();
            if (allowedTextures.ContainsKey(newTexture)) return;

            const float notSelectedOpacity = .3f;
            const float selectedOpacity = 1f;

            const int size = 35;
            VisualElement textureElement = new()
            {
                style =
                {
                    width = size,
                    height = size,
                    marginLeft = 2,
                    marginRight = 2,
                    opacity = selected ? selectedOpacity : notSelectedOpacity
                }
            };
            textureElement.SetBorderRadius(1f);
            textureElement.SetBorderColor(selected ? Color.yellow : Color.clear);

            //hover
            textureElement.SetBackgroundTexture(newTexture);

            //Click event
            textureElement.RegisterCallback<ClickEvent>(e =>
            {
                VisualElement element = e.target as VisualElement;
                bool isSelected = element.style.opacity.value == 1f;
                isSelected = !isSelected;
                element.style.opacity = isSelected ? selectedOpacity : notSelectedOpacity;
                element.SetBorderRadius(1f);
                element.SetBorderColor(isSelected ? Color.yellow : Color.clear);

                //tooltip
                element.tooltip = newTexture.name + "\n";
                element.tooltip += isSelected ? "Selected" : "Not Selected";
                allowedTextures[newTexture] = isSelected;

#if HARPIA_DEBUG
                Debug.Log($"[Prefab Brush] Texture clicked {newTexture.name} | allowedTexturesLength {allowedTextures.Count}");
#endif
            });

            RegisterContextMenu(textureElement);
            texturesHolder.Add(textureElement);
            allowedTextures.Add(newTexture, selected);
        }

        private static void RegisterContextMenu(VisualElement textureElement)
        {
            GenericMenu menu = new();

            menu.AddItem(new GUIContent("Reveal In Project"), false, () =>
            {
                Texture2D texture = textureElement.style.backgroundImage.value.texture;
                EditorUtility.FocusProjectWindow();
                Selection.activeObject = texture;
            });

            textureElement.RegisterCallback<ContextClickEvent>(_ => { menu.ShowAsContext(); });
        }

        public static bool IsTextureValid(Vector3 hitPoint)
        {
            if (!useTextureMaskToggle.value) return true;
            if (allowedTextures == null) return true;
            if (!PbTerrainHandler.HasAnyTerrain()) return true;

            List<Texture> texturesUnderMouse = PbTerrainHandler.GetTexturesFromActiveTerrainAtPosition(hitPoint);
            if (texturesUnderMouse.Count == 0) return true;
#if HARPIA_DEBUG
            //  string allNames = string.Join(", ", textures.Select(x => x.name));
            //  Debug.Log($"[Prefab Brush] Texture Under mouse {textures.Count} {allNames}");
#endif

            foreach (Texture textureUnderMouse in texturesUnderMouse)
            {
                bool hasKey = allowedTextures.TryGetValue(textureUnderMouse, out bool selected);
                if (!hasKey) continue;
                if (selected) return true;
            }

            return false;
        }

        public static void Dispose()
        {
            texturesHolder.Clear();
            allowedTextures?.Clear();
        }

        public static void AddTextures(List<Texture> textures, bool selected)
        {
            if (textures == null) return;
            if (textures.Count == 0) return;
            foreach (Texture texture in textures) AddAllowedTexture(texture, selected);
        }

        public static List<Texture> GetAllowedTextures()
        {
            if (allowedTextures == null) return null;
            return allowedTextures.Where(x => x.Value).Select(x => x.Key).ToList();
        }
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PB_MeshBatcher
    {
        private const float maxDistance = 100;
        private static Mesh combinedMeshRaycast;
        private static Mesh combinedMeshVertexFinder;
        private static List<MeshFilter> validList;
        private static Vector3 cachedCameraPos;

#if HARPIA_DEBUG
        private static Material _debugMat;
#endif

        /// <summary>
        ///     Expands MeshFilters into one CombineInstance per submesh (multi-material safe).
        /// </summary>
        private static CombineInstance[] BuildCombineInstances(MeshFilter[] filters)
        {
            List<CombineInstance> list = new(filters.Length);

            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null) continue;

                Mesh m = mf.sharedMesh;
                if (m == null) continue;

                Matrix4x4 matrix = mf.transform.localToWorldMatrix;
                int subCount = m.subMeshCount;

                for (int sub = 0; sub < subCount; sub++)
                    list.Add(new CombineInstance
                    {
                        mesh = m,
                        subMeshIndex = sub,
                        transform = matrix
                    });
            }

            return list.ToArray();
        }

        /// <summary>
        ///     Same as above but for a List input, avoiding an extra ToArray() allocation.
        /// </summary>
        private static CombineInstance[] BuildCombineInstances(List<MeshFilter> filters)
        {
            List<CombineInstance> list = new(filters.Count);

            for (int i = 0; i < filters.Count; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null) continue;

                Mesh m = mf.sharedMesh;
                if (m == null) continue;

                Matrix4x4 matrix = mf.transform.localToWorldMatrix;
                int subCount = m.subMeshCount;

                for (int sub = 0; sub < subCount; sub++)
                    list.Add(new CombineInstance
                    {
                        mesh = m,
                        subMeshIndex = sub,
                        transform = matrix
                    });
            }

            return list.ToArray();
        }

        //Used for vertex snapping
        public static Mesh BatchForVertex()
        {
            if (combinedMeshVertexFinder != null && !CameraMovedTooFar()) return combinedMeshVertexFinder;

            //Get the valid objects
            if (NeedToFindMeshesAgain())
            {
                MeshFilter[] allFilters = GetMeshFilters();
                validList ??= new List<MeshFilter>(allFilters.Length);
                validList.Clear();
                foreach (MeshFilter filter in allFilters)
                    if (IsValidForVertexFinding(filter))
                        validList.Add(filter);
            }

            //Distance check
            cachedCameraPos = instance.sceneCamera.transform.position;
            MeshFilter[] distanceList = FilterByDistance(validList);

            //batch (one CombineInstance per submesh so multi-material meshes work)
            CombineInstance[] combine = BuildCombineInstances(distanceList);

            //create new mesh - merge all submeshes into one (we don't care about materials here)
            if (combinedMeshVertexFinder != null)
            {
                PbVertexFinder.Dispose();
                Object.DestroyImmediate(combinedMeshVertexFinder);
            }

            combinedMeshVertexFinder = new Mesh { indexFormat = IndexFormat.UInt32 };
            combinedMeshVertexFinder.CombineMeshes(combine, true, true, false);

#if HARPIA_DEBUG
            if (distanceList.Length == 0) Debug.LogError("Error batcher list is empty");
            Debug.Log($"[PB Mesh Batcher] Generating new mesh {distanceList.Length}");
#endif

            return combinedMeshVertexFinder;
        }

        private static bool NeedToFindMeshesAgain()
        {
            if (validList == null) return true;
            if (validList.Count == 0) return true;

            return false;
        }

        private static bool CameraMovedTooFar()
        {
            Vector3 camPos = instance.sceneCamera.transform.position;
            const float minDistance = maxDistance / 2f;
            const float minDistanceSQR = minDistance * minDistance;
            float cameraOffset = (camPos - cachedCameraPos).sqrMagnitude;
            return cameraOffset > minDistanceSQR;
        }

        private static MeshFilter[] FilterByDistance(List<MeshFilter> meshFilters)
        {
            if (meshFilters.Count == 0)
            {
#if HARPIA_DEBUG
                Debug.LogError("[Prefab Brush] Mesh Batcher - Error batcher list is empty");
#endif
                return Array.Empty<MeshFilter>();
            }

            const int maxMeshFilters = 1000;
            int count = meshFilters.Count;

            //When every mesh is kept, distance ordering has no effect on the combined mesh.
            //Avoid two temporary arrays and a full sort for the common small-scene case.
            if (count <= maxMeshFilters) return meshFilters.ToArray();

            Vector3 camPos = instance.sceneCamera.transform.position;
            float[] sqrDistances = new float[count];
            MeshFilter[] sorted = new MeshFilter[count];
            for (int i = 0; i < count; i++)
            {
                MeshFilter filter = meshFilters[i];
                sorted[i] = filter;
                sqrDistances[i] = (filter.transform.position - camPos).sqrMagnitude;
            }

            Array.Sort(sqrDistances, sorted);

            MeshFilter[] distanceList = new MeshFilter[maxMeshFilters];
            Array.Copy(sorted, distanceList, maxMeshFilters);
            return distanceList;
        }

        private static bool IsValidForBoth(MeshFilter meshFilter, List<string> allowedTags, LayerMaskField layerMaskField)
        {
            if (meshFilter.sharedMesh == null) return false;

            GameObject go = meshFilter.gameObject;

            //Layer Check
            if (!PrefabBrushTool.IsLayerValid(go.layer, layerMaskField)) return false;

            //Tag check
            string tag = go.tag;
            if (!instance.IsTagAllowed(tag, allowedTags))
            {
                PbHandlesExtension.WriteTextErrorTemp($"Tag not allowed: {tag}", instance.lastHitInfo);
                return false;
            }

            //Renderer check
            if (!go.TryGetComponent(typeof(Renderer), out Component rend)) return false;
            if (rend is not MeshRenderer renderer) return false;

            if (!renderer.enabled) return false;
#if UNITY_6000_0_OR_NEWER
            if (!renderer.isLOD0) return false; // We only want the first LOD
#endif
            return true;
        }

        private static bool IsValidForVertexFinding(MeshFilter meshFilter)
        {
            return IsValidForBoth(meshFilter, PB_SnappingManager.GetAllowedTags(), PB_SnappingManager._vertexSnappingLayersField);
        }

        //Used by vertex placing
        public static Mesh BatchForRaycast()
        {
            if (combinedMeshRaycast != null && !CameraMovedTooFar()) return combinedMeshRaycast;

            //get all mesh filter
            if (NeedToFindMeshesAgain())
            {
                MeshFilter[] meshFilters = GetMeshFilters();
                validList ??= new List<MeshFilter>(meshFilters.Length);
                validList.Clear();
                foreach (MeshFilter filter in meshFilters)
                    if (IsValidForMeshRaycast(filter))
                        validList.Add(filter);

                if (!PB_FakePlaneManger.IsUsingFakePlane() && validList.Count == 0)
                {
                    PbHandlesExtension.WriteTempTextAtMousePos("Check your tags and layers\nNo valid objects found", PbHandlesExtension.ErrorColor, 10, 1.5f);
                    Debug.LogError("[Prefab Brush] PB Mesh Raycaster - Error validList list is empty - Is there any object inside the layer and tag mask?");
                    return null;
                }
            }

            //distance check
            cachedCameraPos = instance.sceneCamera.transform.position;
            MeshFilter[] distanceList = FilterByDistance(validList);

            if (distanceList.Length == 0)
            {
                Debug.LogError("[Prefab Brush] PB Mesh Raycaster - Error batcher list is empty");
                return null;
            }

            //batch (one CombineInstance per submesh so multi-material meshes work)
            CombineInstance[] combine = BuildCombineInstances(distanceList);

            //create new mesh
            if (combinedMeshRaycast != null) Object.DestroyImmediate(combinedMeshRaycast);
            combinedMeshRaycast = new Mesh { indexFormat = IndexFormat.UInt32 }; //32 bits to support large meshes
            combinedMeshRaycast.CombineMeshes(combine, true, true, false);
            PbMeshRaycaster.UpdateMesh(combinedMeshRaycast);

            return combinedMeshRaycast;
        }

        private static MeshFilter[] GetMeshFilters()
        {
            return PrefabBrushTool.Find<MeshFilter>(false);
        }

        private static bool IsValidForMeshRaycast(MeshFilter meshFilter)
        {
            if (instance._currentTagsSelected == null || instance._currentTagsSelected.Count == 0)
            {
#if HARPIA_DEBUG
                Debug.LogError("[Prefab Brush] No tags list");
#endif
                //Lets force tags init
                instance.OnTagMaskChanged(null);

                if (instance._currentTagsSelected.Count == 0)
                {
                    Debug.LogError("[Prefab Brush] No tags found, please check your allowed tags field");
                    return true;
                }
            }

            return IsValidForBoth(meshFilter, instance._currentTagsSelected, instance.layerMaskField);
        }

        public static void AddMeshToVertexBatch(GameObject m)
        {
#if HARPIA_DEBUG
            Debug.Log($"[PB Mesh Batcher] Add Mesh To Vertex Batch {combinedMeshVertexFinder == null}");
#endif

            if (combinedMeshVertexFinder == null) return;

            //Get the valid filters
            MeshFilter[] allFilters = m.GetComponentsInChildren<MeshFilter>();
            List<MeshFilter> validFilters = new();
            foreach (MeshFilter meshFilter in allFilters)
            {
                if (!IsValidForVertexFinding(meshFilter)) continue;
                validFilters.Add(meshFilter);
            }

            if (validFilters.Count == 0) return;

            int beforeVerticesLength = combinedMeshVertexFinder.vertices.Length;

            // Build the new combine list:
            //  [0]   = the existing combined mesh (already merged into one submesh)
            //  [1..] = one entry per submesh of every newly added mesh
            List<CombineInstance> combineList = new();

            combineList.Add(new CombineInstance
            {
                mesh = combinedMeshVertexFinder,
                subMeshIndex = 0,
                transform = Matrix4x4.identity
            });

            foreach (MeshFilter filter in validFilters)
            {
                Mesh sm = filter.sharedMesh;
                if (sm == null) continue;
                Matrix4x4 matrix = filter.transform.localToWorldMatrix;

                for (int sub = 0; sub < sm.subMeshCount; sub++)
                {
                    combineList.Add(new CombineInstance
                    {
                        mesh = sm,
                        subMeshIndex = sub,
                        transform = matrix
                    });
#if HARPIA_DEBUG
                    Debug.Log($"[PB Mesh Batcher] Adding new combineInstances {filter.name} (sub {sub})");
#endif
                }
            }

            Mesh newCombinedMesh = new() { indexFormat = IndexFormat.UInt32 };
            newCombinedMesh.CombineMeshes(combineList.ToArray(), true, true, false);

            if (combinedMeshVertexFinder != null) Object.DestroyImmediate(combinedMeshVertexFinder);
            combinedMeshVertexFinder = newCombinedMesh;

            if (beforeVerticesLength == combinedMeshVertexFinder.vertices.Length)
            {
                //Combine failed for some reason
                //DisposeVertex();
                //return;
            }

            //we need this to re-send data to the GPU
            PbVertexFinder.Dispose();
        }

        //Called by precision mode
        public static void AddMeshToBatch(GameObject mesh)
        {
            if (instance.GetRaycastMode() != RaycastMode.Mesh) return;
            if (!instance.precisionModeAddMeshToBatch.value) return;

#if HARPIA_DEBUG
            int vertexCount = combinedMeshRaycast == null ? 0 : combinedMeshRaycast.vertexCount;
#endif

            MeshFilter[] allFilters = mesh.GetComponentsInChildren<MeshFilter>();
            List<MeshFilter> validFilters = new();

            foreach (MeshFilter meshFilter in allFilters)
            {
                if (!IsValidForMeshRaycast(meshFilter)) continue;
                validFilters.Add(meshFilter);
            }

            if (validFilters.Count == 0) return;

            // Build the new combine list:
            //  [0]   = the existing combined mesh (if any)
            //  [1..] = one entry per submesh of every newly added mesh
            List<CombineInstance> combineList = new();

            if (combinedMeshRaycast != null)
                combineList.Add(new CombineInstance
                {
                    mesh = combinedMeshRaycast,
                    subMeshIndex = 0,
                    transform = Matrix4x4.identity
                });

            foreach (MeshFilter filter in validFilters)
            {
                Mesh sm = filter.sharedMesh;
                if (sm == null) continue;
                Matrix4x4 matrix = filter.transform.localToWorldMatrix;

                for (int sub = 0; sub < sm.subMeshCount; sub++)
                {
                    combineList.Add(new CombineInstance
                    {
                        mesh = sm,
                        subMeshIndex = sub,
                        transform = matrix
                    });
#if HARPIA_DEBUG
                    if (sm == null) Debug.LogError("[Prefab Brush] Combine instance is null");
#endif
                }
            }

            Mesh newCombinedMesh = new() { indexFormat = IndexFormat.UInt32 };
            newCombinedMesh.CombineMeshes(combineList.ToArray(), true, true, false);

            if (combinedMeshRaycast != null) Object.DestroyImmediate(combinedMeshRaycast);
            combinedMeshRaycast = newCombinedMesh;

            PbMeshRaycaster.Dispose();

#if HARPIA_DEBUG
            Debug.Log($"[PB Mesh Batcher] Adding new mesh {validFilters.Count}");
            Assert.IsFalse(vertexCount == combinedMeshRaycast.vertexCount, $"Vertex count is the same {vertexCount}");
#endif
        }

        public static void Dispose(bool clearList = false)
        {
            //destroy mesh
            if (combinedMeshRaycast != null) Object.DestroyImmediate(combinedMeshRaycast);

            combinedMeshRaycast = null;
            DisposeVertex();

            if (validList != null) validList.Clear();

            PbMeshRaycaster.Dispose();
        }

        public static Mesh BatchObject(GameObject gameObject)
        {
            //get all the mesh filter
            MeshFilter[] meshFilters = gameObject.GetComponentsInChildren<MeshFilter>(false);
            List<MeshFilter> validMeshFilters = new();

            foreach (MeshFilter filter in meshFilters)
            {
                if (filter.sharedMesh == null) continue;

                if (!filter.gameObject.TryGetComponent(typeof(Renderer), out Component r)) continue;

                MeshRenderer renderer = (MeshRenderer)r;

                if (!renderer.enabled) continue;

                validMeshFilters.Add(filter);
            }

            //batch (one CombineInstance per submesh so multi-material meshes work)
            CombineInstance[] combine = BuildCombineInstances(validMeshFilters);

            //create new mesh - merge all submeshes into one
            Mesh newCombinedMesh = new() { indexFormat = IndexFormat.UInt32 };
            newCombinedMesh.CombineMeshes(combine, true, true, false);

            return newCombinedMesh;
        }

        private static void DisposeVertex()
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PB_MeshBatcher)}] Dispose Vertex");
#endif
            if (combinedMeshVertexFinder != null) Object.DestroyImmediate(combinedMeshVertexFinder);
            combinedMeshVertexFinder = null;
            PbVertexFinder.Dispose();
        }

#if HARPIA_DEBUG
        public static void DebugDrawCurrentMesh()
        {
            if (combinedMeshRaycast == null) return;
            if (combinedMeshRaycast.vertexCount == 0) return;

            _debugMat ??= new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));

            Gizmos.DrawMesh(combinedMeshRaycast, Vector3.zero, Quaternion.identity);
            //Graphics.DrawMesh(combinedMeshRaycast,Vector3.zero, quaternion.identity ,_debugMat, 0);
        }
#endif
    }

    [Serializable]
    public class PbPrefabUI
    {
        private const string XMLFileName = "PrefabBrushPrefabXML";
        public const string UiName = "PrefabUI";

        //Base card/icon size, scaled by slider.
        public const float BaseCardWidth = 75f;

        //Square icon box fits thumbnails.
        public const float BaseIconHeight = 75f;

        public GameObject prefabToPaint;

        public bool selected;
        public PrefabAttributes customProps;
        private VisualElement _attractorIconElement;
        private VisualElement _colliderIconElement;
        private VisualElement _customPivotIconElement;
        private VisualElement _customPropsIcon;
        private Button _deleteButton;
        private Label _nameLabel;

        private VisualElement _parentElement;
        private VisualElement _rigidbodyIconElement;
        private TemplateContainer _rootElement;

        public VisualElement iconElement;

        [NonSerialized]
        public Texture2D loadedIcon;

        public PbPrefabUI(GameObject prefab)
        {
            prefabToPaint = prefab;
            InstantiateUI();
            customProps = new PrefabAttributes();
        }

        private VisualElement parent => instance.prefabsUiHolder;

        //Apply size scale to card.
        public void ApplySize()
        {
            if (_rootElement == null) return;
            VisualElement card = _rootElement.Q<VisualElement>("prefab");
            if (card != null) card.style.width = BaseCardWidth * SizeScale;
            if (iconElement != null) iconElement.style.height = BaseIconHeight * SizeScale;
        }

        //Show or hide name label.
        public void ApplyNameVisibility()
        {
            _nameLabel?.SetActive(ShowName);
        }

        private void LoadIcon()
        {
            if (loadedIcon == null)
            {
                LoadThumbnail();
                return;
            }

            iconElement.SetBackgroundTexture(loadedIcon);
        }

        public void InstantiateUI()
        {
            _tree ??= LoadVisualTreeAsset(XMLFileName, ref _visualTreeGuid);
            _parentElement = parent;

            _rootElement = _tree.Instantiate();
            _rootElement.RegisterCallback<ClickEvent>(OnPrefabClick);

            _parentElement.Add(_rootElement);
            _rootElement.name = UiName;

            iconElement = _rootElement.Q<VisualElement>("icon");
#if UNITY_2022_2_OR_NEWER
            iconElement.style.backgroundPositionY = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Top));
#endif

            //Unity In Editor Icons
            if (_customPropsIconUnity == null) _customPropsIconUnity = EditorGUIUtility.IconContent("d_SceneViewTools").image as Texture2D;
            if (_rigidbodyIconUnity == null) _rigidbodyIconUnity = EditorGUIUtility.IconContent("d_Rigidbody Icon").image as Texture2D;
            if (_colliderIconUnity == null) _colliderIconUnity = EditorGUIUtility.IconContent("d_BoxCollider Icon").image as Texture2D;
            if (_attractorIconUnity == null) _attractorIconUnity = EditorGUIUtility.IconContent("ToolHandlePivot").image as Texture2D;
            if (_customPivotIconUnity == null) _customPivotIconUnity = EditorGUIUtility.IconContent("d_AvatarPivot").image as Texture2D;

            _customPropsIcon = _rootElement.Q<VisualElement>("custom-props-icon-pencil");
            _customPropsIcon.SetBackgroundTexture(_customPropsIconUnity);
            _customPropsIcon.SetActive(false);

            _colliderIconElement = _rootElement.Q<VisualElement>("icon-collider");
            _colliderIconElement.SetBackgroundTexture(_colliderIconUnity);
            _colliderIconElement.SetActive(false);

            _attractorIconElement = _rootElement.Q<VisualElement>("attractor-icon");
            _attractorIconElement.SetBackgroundTexture(_attractorIconUnity);
            _attractorIconElement.SetActive(false);

            _customPivotIconElement = _rootElement.Q<VisualElement>("custom-pivot-icon");
            _customPivotIconElement.SetBackgroundTexture(_customPivotIconUnity);
            _customPivotIconElement.SetActive(false);

            LoadIcon();

            _nameLabel = _rootElement.Q<Label>("name");
            _nameLabel.text = GetName();
            ApplyNameVisibility();

            _deleteButton = _rootElement.Q<Button>("remove");
            _deleteButton.RegisterCallback<ClickEvent>(OnDeleteButton);
            _deleteButton.SetActive(false);

            _rootElement.RegisterCallback<MouseEnterEvent>(OnMouseEnter);
            _rootElement.RegisterCallback<MouseLeaveEvent>(OnMouseLeave);
            _rootElement.SetBorderColor(Color.clear);

            _rootElement.RegisterCallback<ContextClickEvent>(OnContextClick);

            _rigidbodyIconElement = _rootElement.Q<VisualElement>("rigidbody-icon");
            _rigidbodyIconElement.SetBackgroundTexture(_rigidbodyIconUnity);

            if (prefabToPaint == null) _rootElement.SetBackgroundColor(errorColorBG);

            if (selected) Select();

            ApplySize();

            UpdateUIPrefab();
        }

        public void SetUIVisible(bool visible)
        {
            _rootElement?.SetActive(visible);
        }

        public void UpdateUIPrefab()
        {
            if (_customPropsIcon == null) return;
            if (prefabToPaint == null) return;

            bool hasCustomProps = customProps != null && customProps.HasAnyChange();
            _customPropsIcon.SetActive(hasCustomProps);

            //name
            _nameLabel.text = GetName();

            //Rb
            bool hasRigidbody = PbPhysicsSimulator.HasValidRigidbody(prefabToPaint);
            _rigidbodyIconElement.SetActive(hasRigidbody);

            //Collider
            bool hasCollider = PbPhysicsSimulator.HasPhysicalCollider(prefabToPaint);
            _colliderIconElement.SetActive(hasCollider);

            //Has attractor
            bool hasAttractor = PbAttractorManager.HasAttractor(prefabToPaint);
            _attractorIconElement.SetActive(hasAttractor);

            //Has custom pivot
            bool hasCustomPivot = PbAttractorManager.HasCustomPivot(prefabToPaint);
            _customPivotIconElement.SetActive(hasCustomPivot);

            //Tooltip
            string tooltip = prefabToPaint.name + "\n";
            if (hasCustomProps) tooltip += "\nHas custom properties";
            if (hasRigidbody) tooltip += "\nHas a Non Kinematic Rigidbody";
            if (hasCollider) tooltip += "\nHas a Physical Collider";
            if (hasAttractor) tooltip += "\nHas a Pivot Attractor";
            if (hasCustomPivot) tooltip += "\nHas a Custom Pivot";

            _rootElement.tooltip = tooltip;
            _rootElement.SetBorderColor(selected ? Color.yellow : Color.clear);
            LoadIcon();
        }

        private void OnPrefabClick(ClickEvent evt)
        {
            if (instance == null)
            {
                Debug.LogError("[Prefab Brush] Instance is null. Please close and re open prefab brush");
                return;
            }

#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbPrefabUI)}] PrefabBrushPrefab OnPrefabClick is selected {selected} {instance.GetPaintMode()}");
#endif

            PbAttractorManager.Dispose();

            if (prefabToPaint == null)
            {
                Debug.LogError($"[{nameof(PbPrefabUI)}] Prefab Is Null.");
                return;
            }

            if (instance.GetPaintMode() == PaintMode.Precision) _lastPrefabClickedPrecision = this;
            UpdateUIPrefab();

            switch (instance.GetPaintMode())
            {
                case PaintMode.Precision:
                    SetSelectedCard(this);
                    PbPrecisionModeManager.SetPrefabToPaint(this);
                    instance._warningManager.RemoveWarning(PbWarnings.WarningType.NoPrefabSelected);
                    break;

                case PaintMode.Multiple:
                    if (selected) Deselect();
                    else Select();

                    if (!HasAnySelected())
                        instance._warningManager.ShowWarning(PbWarnings.WarningType.NoPrefabSelected, null);
                    else
                        instance._warningManager.RemoveWarning(PbWarnings.WarningType.NoPrefabSelected);

                    break;
            }

            if (!PrefabBrushTool.isUsingTool) instance.OnStartButton(null);
        }

        private static void SetSelectedCard(PbPrefabUI newValue)
        {
            PaintMode mode = instance.GetPaintMode();

            if (mode == PaintMode.Multiple)
            {
                newValue.selected = true;
                newValue.UpdateUIPrefab();
                return;
            }

            //Precision Mode
            PbMultipleModeManager.DeselectAllPrefabs();
            _lastSelectedCard = newValue;
            _lastSelectedCard.selected = true;
            _lastSelectedCard.UpdateUIPrefab();
        }

        private void OnMouseLeave(MouseLeaveEvent evt)
        {
            _deleteButton.SetActive(false);
            if (prefabToPaint == null) _rootElement.SetBackgroundColor(errorColorBG);
            else _rootElement.SetBackgroundColor(Color.clear);
        }

        private void OnMouseEnter(MouseEnterEvent evt)
        {
            _deleteButton.SetActive(true);
            _rootElement.SetBackgroundColor(new Color(0f, 0f, 0f, 0.39f));
        }

        private void LoadThumbnail()
        {
            SetThumbnail(PB_ThumbnailGenerator._defaultThumbPrefabUnity, false);
            PB_ThumbnailGenerator.GenerateThumbnail(this);
        }

        private void OnDeleteButton(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbPrefabUI)}] On Delete Button");
#endif

            DisposeIcon();
            Remove(this);
            _rootElement?.RemoveFromHierarchy();
            if (instance == null) return;
            instance.FocusHiddenElement();
            instance.UpdateEmptyStateUI();
        }

        public string GetGuid()
        {
            if (prefabToPaint == null) return "";

            string path = AssetDatabase.GetAssetPath(prefabToPaint);
            return AssetDatabase.AssetPathToGUID(path);
        }

        public static void Dispose(List<PbPrefabUI> currentList)
        {
            if (currentList != null && instance == null)
                foreach (PbPrefabUI ui in currentList)
                {
                    if (ui == null) continue;
                    ui.DisposeIcon();
                }

            if (_lastSelectedCard != null && instance.GetPaintMode() == PaintMode.Precision)
                _lastSelectedCard.Deselect();

            _lastSelectedCard = null;
        }

        private void DisposeIcon()
        {
            if (loadedIcon == null) return;

            //Cached thumbnails are shared between cards and owned by the generator - don't destroy those
            if (!PB_ThumbnailGenerator.OwnsTexture(loadedIcon)) Object.DestroyImmediate(loadedIcon);
            loadedIcon = null;
        }

        public void Select()
        {
            SetSelectedCard(this);
        }

        public static PbPrefabUI GetSelectedPrefab()
        {
            if (_lastSelectedCard != null) return _lastSelectedCard;
            if (_lastPrefabClickedPrecision != null) return _lastPrefabClickedPrecision;
            return null;
        }

        public static bool HasAnySelected()
        {
            return instance.currentPrefabs.Any(e => e.selected);
        }

        public static int GetSelectedCount()
        {
            if (instance == null || instance.currentPrefabs == null) return 0;
            return instance.currentPrefabs.Count(e => e.selected);
        }

        /// <summary>
        ///     True when this prefab's card is alive and at the expected position in the holder
        /// </summary>
        public bool IsUIAttachedTo(VisualElement holder, int expectedIndex)
        {
            if (_rootElement == null) return false;
            if (_rootElement.parent != holder) return false;
            return holder.IndexOf(_rootElement) == expectedIndex;
        }

        public static void SelectFirst()
        {
            if (_lastPrefabClickedPrecision != null)
            {
                _lastPrefabClickedPrecision.Select();
                return;
            }

            List<PbPrefabUI> list = instance.currentPrefabs;
            if (list.Count == 0) return;

            PbMultipleModeManager.DeselectAllPrefabs();

            list[0].Select();
        }

        public void Deselect()
        {
            selected = false;
            UpdateUIPrefab();
        }

        public static void SelectAll()
        {
            foreach (PbPrefabUI prefab in instance.currentPrefabs)
                prefab.Select();
        }

        public void SetBackgroundColor(Color c)
        {
            _rootElement.SetBackgroundColor(c);
        }

        public bool AllowsPhysicsPlacement()
        {
            if (prefabToPaint == null) return false;
            if (!PbPhysicsSimulator.HasValidRigidbody(prefabToPaint)) return false;
            if (!PbPhysicsSimulator.HasPhysicalCollider(prefabToPaint)) return false;
            return true;
        }

        public void SetThumbnail(Texture2D thumbnail, bool isLoadedFromAssetPreview)
        {
            if (thumbnail == null) return;

            //Textures coming from the generator are stable readable copies owned by its cache
            if (isLoadedFromAssetPreview) loadedIcon = thumbnail;

            iconElement.SetBackgroundTexture(thumbnail);
        }

        public VisualElement GetVisualRoot()
        {
            return _rootElement;
        }

        public bool IsOnUI()
        {
            if (_rootElement == null) return false;
            if (_rootElement.panel == null) return false;
            if (_rootElement.parent == null) return false;
            return true;
        }

#pragma warning disable UDR0001
        private static VisualTreeAsset _tree;
        private static string _visualTreeGuid;

        private static Texture2D _customPropsIconUnity;
        private static Texture2D _rigidbodyIconUnity;
        private static Texture2D _colliderIconUnity;
        private static Texture2D _attractorIconUnity;
        private static Texture2D _customPivotIconUnity;

        private static PbPrefabUI _contextSelected;
        private static PbPrefabUI _lastSelectedCard;
        private static PbPrefabUI _lastPrefabClickedPrecision;
#pragma warning restore UDR0001
#pragma warning disable UDR0001
        public static float SizeScale = 1f;
        public static bool ShowName = true;
#pragma warning restore UDR0001

        #region ContextMenu

        private void OnContextClick(ContextClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbPrefabUI)}] OnContextClick ");
#endif

            _contextSelected = this;
            PaintMode mode = instance.GetPaintMode();

            //Create the menu
            GenericMenu menu = new();

            //Add the options
            menu.AddItem(new GUIContent($"{GetName()}"), false, null);
            menu.AddItem(new GUIContent("Custom Props"), false, OnCustomSpawnProps);

            if (!selected)
                menu.AddItem(new GUIContent("Select this"), false, Select);
            else
                menu.AddItem(new GUIContent("Deselect"), false, Deselect);

            if (mode == PaintMode.Multiple)
            {
                menu.AddSeparator("");
                menu.AddItem(new GUIContent("Select All"), false, PbMultipleModeManager.SelectAllPrefabs);
                menu.AddItem(new GUIContent("Deselect All"), false, PbMultipleModeManager.DeselectAllPrefabs);
            }

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Rename"), false, OnRename);
            menu.AddItem(new GUIContent("Show Prefab In Project"), false, OnShowPrefab);
            //menu.AddItem(new GUIContent("Show Prefab In Inspector"), false, OnShowInInspector);

            if (PrefabBrushTool.IsPrefab(prefabToPaint))
                menu.AddItem(new GUIContent("Open Prefab"), false, OnOpenPrefab);

            menu.AddItem(new GUIContent("Remove From List"), false, OnRemoveFromList);

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Move Left"), false, onMoveLeft);
            menu.AddItem(new GUIContent("Move Right"), false, OnMoveRight);
            menu.AddItem(new GUIContent("Move To First"), false, OnMoveToFirst);
            menu.AddItem(new GUIContent("Move To Last"), false, OnMoveToLast);

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Reload Thumbnail"), false, OnReloadThumbnail);

            //Show the menu
            menu.ShowAsContext();
        }

        private void OnReloadThumbnail()
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbPrefabUI)}] On Reload Thumbnail");
#endif
            //Drop the memory + disk cache for this prefab and regenerate
            PB_ThumbnailGenerator.InvalidateThumbnail(prefabToPaint);
            DisposeIcon();
            LoadIcon();
        }

        private void onMoveLeft()
        {
            instance.MovePrefabCard(this, true);
        }

        private void OnMoveRight()
        {
            instance.MovePrefabCard(this, false);
        }

        private void OnMoveToFirst()
        {
            instance.MovePrefabCardTo(this, 0);
        }

        private void OnMoveToLast()
        {
            instance.MovePrefabCardTo(this, instance.currentPrefabs.Count - 1);
        }

        private void OnRename()
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbPrefabUI)}] On Rename");
#endif

            //Show input dialog
            string newName = PbEditorInputDialog.Show("Rename Prefab", "Enter the new name:", GetName(), "Rename");

            if (string.IsNullOrEmpty(newName)) return;

            if (string.IsNullOrWhiteSpace(newName))
            {
                DisplayError("Invalid Name! Try another name.");
                return;
            }

            customProps ??= new PrefabAttributes();
            customProps.customName = newName;

            //update the serialized object
            instance._serializedObject.UpdateIfRequiredOrScript();

            UpdateUIPrefab();
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbPrefabUI)}]PrefabBrushPrefab OnRename {prefabToPaint.name} to {newName}");
#endif
        }

        public string GetName()
        {
            if (prefabToPaint == null) return "Null Prefab";
            if (customProps == null) return prefabToPaint.name;

            if (string.IsNullOrEmpty(customProps.customName)) return prefabToPaint.name;
            return customProps.customName;
        }

        private void OnOpenPrefab()
        {
            string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(prefabToPaint);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            AssetDatabase.OpenAsset(asset);
            EditorApplication.ExecuteMenuItem("Window/General/Inspector");
        }

        private void OnShowInInspector()
        {
            Selection.activeObject = prefabToPaint;
            EditorApplication.ExecuteMenuItem("Window/General/Inspector");
        }

        private void OnCustomSpawnProps()
        {
            int index = instance.currentPrefabs.IndexOf(this);
            CustomPrefabProps.Show(this, index);
        }

        private void OnRemoveFromList()
        {
            OnDeleteButton(null);
        }

        private void OnShowPrefab()
        {
#if HARPIA_DEBUG
            Debug.Log("[Prefab Brush] Clicked on show prefab in project");
#endif

            if (_contextSelected == null) return;
            if (_contextSelected.prefabToPaint == null) return;

            EditorGUIUtility.PingObject(_contextSelected.prefabToPaint);

            string path = AssetDatabase.GetAssetPath(_contextSelected.prefabToPaint);
            path = Path.GetDirectoryName(path);
            PB_FolderUtils.ShowFolder(path);
        }

        #endregion
    }

    [Serializable]
    public class PrefabAttributes
    {
        public string customName;
        public bool useCustomPivotMode;
        public PrefabBrush.PivotMode pivotMode;

        public bool useCustomOffset;
        public Vector3Mode offsetMode;
        public Vector3 offsetMinValue = Vector3.one * -.2f;
        public Vector3 offsetMaxValue = Vector3.one * 0.2f;
        public Vector3 offsetFixedValue = Vector3.zero;

        public bool useCustomRotationMode;
        public RotationTypes rotationMode;
        public Vector3 rotationMinValue = Vector3.zero;
        public Vector3 rotationMaxValue = Vector3.up * 360f;
        public Vector3 fixedRotation = Vector3.zero;

        public bool useCustomScale;

        public Vector3ModeUniform scaleMode;
        public Vector3 scaleMinValue = Vector3.one * 0.8f;
        public Vector3 scaleMaxValue = Vector3.one * 1.2f;

        public Vector3 scaleMaxUniformValue = Vector3.one;
        public Vector3 scaleMinUniformValue = Vector3.one;

        public Vector3 fixedScale = Vector3.one;
        private Vector3 _currentRandomOffset;
        private Vector3 _currentRandomRotation;

        private Vector3 _currentRandomScale;
        private Vector3 _currentRotationOffset;

        public bool HasAnyChange()
        {
            return useCustomOffset || useCustomPivotMode || useCustomRotationMode || useCustomScale;
        }

        public void SetScale(Vector3ModeElement e)
        {
            useCustomScale = e.useToggle?.value ?? false;
            scaleMode = (Vector3ModeUniform)e.enumField.value;
            scaleMinValue = e.minField.value;
            scaleMaxValue = e.maxField.value;
            fixedScale = e.fixedField.value;

            scaleMaxUniformValue = e.maxFieldUniform.value.x * Vector3.one;
            scaleMinUniformValue = e.minFieldUniform.value.x * Vector3.one;
        }

        public void SetRotation(RotationTypeElement e)
        {
            useCustomRotationMode = e.useToggle?.value ?? false;
            rotationMode = (RotationTypes)e.enumField.value;
            rotationMinValue = e.minField.value;
            rotationMaxValue = e.maxField.value;
            fixedRotation = e.fixedField.value;
        }

        public void SetOffset(Vector3ModeElement e)
        {
            useCustomOffset = e.useToggle?.value ?? false;
            offsetMode = (Vector3Mode)e.enumField.value;
            offsetMinValue = e.minField.value;
            offsetMaxValue = e.maxField.value;
            offsetFixedValue = e.fixedField.value;
        }

        public void SetPivotMode(bool value, PrefabBrush.PivotMode p)
        {
            useCustomPivotMode = value;
            pivotMode = p;
        }

        public Vector3 GetOffset()
        {
            if (offsetMode == Vector3Mode.Fixed) return offsetFixedValue;

            if (_currentRandomOffset != Vector3.zero) return _currentRandomOffset;
            _currentRandomOffset = GetRandomVec3(offsetMinValue, offsetMaxValue);

            return _currentRandomOffset;
        }

        public Vector3 GetRotation()
        {
            switch (rotationMode)
            {
                case RotationTypes.Fixed:
                    return fixedRotation;
                case RotationTypes.Scene_Camera_Rotation:
                    return RotationTypeElement.CalculateSceneCameraRotation() + _currentRotationOffset;
            }

            if (_currentRandomRotation != Vector3.zero) return _currentRandomRotation;
            _currentRandomRotation = GetRandomVec3(rotationMinValue, rotationMaxValue);

            return _currentRandomRotation;
        }

        public Vector3 GetScale()
        {
            if (scaleMode == Vector3ModeUniform.Fixed) return fixedScale;

            if (scaleMode == Vector3ModeUniform.Random_Uniform) return Vector3.one * Random.Range(scaleMinUniformValue.x, scaleMaxUniformValue.x);

            if (_currentRandomScale != Vector3.zero) return _currentRandomScale;
            _currentRandomScale = GetRandomVec3(scaleMinValue, scaleMaxValue);

            return _currentRandomScale;
        }

        private Vector3 GetRandomVec3(Vector3 min, Vector3 max)
        {
            float x = Random.Range(min.x, max.x);
            float y = Random.Range(min.y, max.y);
            float z = Random.Range(min.z, max.z);
            return new Vector3(x, y, z);
        }

        public void Dispose()
        {
            _currentRandomOffset = Vector3.zero;
            _currentRandomRotation = Vector3.zero;
            _currentRandomScale = Vector3.zero;
        }

        public void AddToRotation(float value)
        {
            switch (rotationMode)
            {
                case RotationTypes.Fixed:
                    fixedRotation += Vector3.up * value;
                    return;
                case RotationTypes.Scene_Camera_Rotation:
                    _currentRotationOffset += Vector3.up * value;
                    return;
                default:
                    _currentRandomRotation += Vector3.up * value;
                    break;
            }
        }
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class CustomPrefabProps
    {
        private static Label labelName;

        private static VisualElement _customPropsPanel;
        private static VisualElement _iconStatic;

        private static Vector3ModeElement _offsetField;
        private static RotationTypeElement _rotationField;
        private static Vector3ModeElement _scaleField;

        private static PbPrefabUI _selectedPbPrefabObj;
        private static Toggle _useCustomPivotToggle;
        private static DefaultEnumField _customPivotEnum;
        private static Button _prefabScaleButton;

        public static void Init(VisualElement root)
        {
            _customPropsPanel = root.Q<VisualElement>("custom-props-section");

            _iconStatic = root.Q<VisualElement>("custom-props-icon");
#if UNITY_2022_2_OR_NEWER
            _iconStatic.style.backgroundPositionY = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Top));
#endif
            _iconStatic.SetBackgroundTexture(Texture2D.blackTexture);

            labelName = root.Q<Label>("custom-props-prefab-name");

            _offsetField = new Vector3ModeElement(root, "custom-props-offset-type", "custom-props-offset-fixed", "custom-props-offset-max", "custom-props-offset-min", "custom-props-offset-toggle", false, PrefabBrushTemplate.CustomPropsOffsetMode, PrefabBrushTemplate.CustomPropsOffsetFixed, PrefabBrushTemplate.CustomPropsOffsetMax, PrefabBrushTemplate.CustomPropsOffsetMin, null, null, null);

            _rotationField = new RotationTypeElement(root, "custom-props-rotation-type", "custom-props-rotation-fixed", "custom-props-rotation-max", "custom-props-rotation-min", "custom-props-rotation-toggle", PrefabBrushTemplate.CustomPropsRotationMode, PrefabBrushTemplate.CustomPropsRotationFixed, PrefabBrushTemplate.CustomPropsRotationMax, PrefabBrushTemplate.CustomPropsRotationMin, null);

            _scaleField = new Vector3ModeElement(root, "custom-props-scale-type", "custom-props-scale-fixed", "custom-props-scale-max", "custom-props-scale-min", "custom-props-scale-toggle", true, PrefabBrushTemplate.CustomPropsScaleMode, PrefabBrushTemplate.CustomPropsScaleFixed, PrefabBrushTemplate.CustomPropsScaleMax, PrefabBrushTemplate.CustomPropsScaleMin, null, PrefabBrushTemplate.CustomPropsScaleMaxUniform, PrefabBrushTemplate.CustomPropsScaleMinUniform);

            _prefabScaleButton = _customPropsPanel.Q<Button>("custom-prop-scale-use-prefab");
            _prefabScaleButton.RegisterCallback<ClickEvent>(OnUsePrefabScale);

            _customPropsPanel.Q<Button>("custom-props-scale-multiply-max").RegisterCallback<ClickEvent>(_ => OnMultiplyScale(_scaleField.maxField));
            _customPropsPanel.Q<Button>("custom-props-scale-multiply-min").RegisterCallback<ClickEvent>(_ => OnMultiplyScale(_scaleField.minField));

            Button prefabRotationButton = _customPropsPanel.Q<Button>("custom-prop-rot-use-prefab");
            prefabRotationButton.RegisterCallback<ClickEvent>(OnUsePrefabRotation);

            root.Q<Button>("custom-props-back").RegisterCallback<ClickEvent>(OnBackClick);

            _useCustomPivotToggle = root.Q<Toggle>("custom-props-pivot-toggle");
            _customPivotEnum = root.Q<DefaultEnumField>("custom-props-pivot-type");
            _customPivotEnum.Init(PrefabBrush.PivotMode.MeshPivot);
            _customPivotEnum.BindProperty(instance._serializedObject.FindProperty(PrefabBrushTemplate.CustomPivotMode));

            _useCustomPivotToggle.RegisterValueChangedCallback(evt =>
            {
                _customPivotEnum.SetActive(evt.newValue);
                if (_selectedPbPrefabObj == null) return;
                OnAnyChange();
            });

            _customPivotEnum.RegisterValueChangedCallback(_ =>
            {
                if (_selectedPbPrefabObj == null) return;
                OnAnyChange();
            });

            _scaleField.RegisterEventAll(OnAnyChange);
            _rotationField.RegisterEventAll(OnAnyChange);
            _offsetField.RegisterEventAll(OnAnyChange);

            _customPropsPanel.SetActive(false);
        }

        private static void OnMultiplyScale(Vector3Field scaleInput)
        {
#if HARPIA_DEBUG
            Debug.Log("Clicked multiply max");
#endif
            Vector3 scale = _selectedPbPrefabObj.prefabToPaint.transform.lossyScale;

            if (scale.magnitude == 0)
            {
                DisplayError("Prefab Scale is 0");
                return;
            }

            float x = scale.x * scaleInput.value.x;
            float y = scale.y * scaleInput.value.y;
            float z = scale.z * scaleInput.value.z;
            scaleInput.value = new Vector3(x, y, z);
        }

        private static void OnUsePrefabRotation(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(CustomPrefabProps)}] Clicked use prefab rotation");
#endif

            _rotationField.fixedField.value = _selectedPbPrefabObj.prefabToPaint.transform.rotation.eulerAngles;

            //log
            string log = $"{DebugLogStart} Prefab Rotation: {_rotationField.fixedField.value}";
            Debug.Log(log, _selectedPbPrefabObj.prefabToPaint);
        }

        private static void OnUsePrefabScale(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log("Clicked use prefab scale");
#endif

            _scaleField.fixedField.value = _selectedPbPrefabObj.prefabToPaint.transform.lossyScale;
        }

        private static void OnAnyChange()
        {
            if (_selectedPbPrefabObj == null) return;
            PrefabAttributes props = _selectedPbPrefabObj.customProps;

            props.SetRotation(_rotationField);
            props.SetOffset(_offsetField);
            props.SetScale(_scaleField);
            props.Dispose();

            props.SetPivotMode(_useCustomPivotToggle.value, (PrefabBrush.PivotMode)_customPivotEnum.value);

            PbPrecisionModeManager.currentScaleProps = 1;

            _selectedPbPrefabObj.UpdateUIPrefab();
        }

        private static void OnBackClick(ClickEvent evt)
        {
            _customPropsPanel.SetActive(false);
            instance.paintModePanel.SetActive(true);
        }

        public static void Show(PbPrefabUI obj, int index)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(CustomPrefabProps)}] Showing custom props for {obj.prefabToPaint.name} - Index {index}", obj.prefabToPaint);
#endif

            instance.ExitTool();

            _selectedPbPrefabObj = obj;
            if (obj.loadedIcon != null)
            {
                _iconStatic.SetBackgroundTexture(obj.loadedIcon);
                _iconStatic.SetActive(true);
                _iconStatic.SetVisible(true);
                _iconStatic.SetEnabled(true);
            }
            else
            {
                _iconStatic.SetActive(false);
            }

            instance.paintModePanel.SetActive(false);
            _customPropsPanel.SetActive(true);

            labelName.text = "Custom Properties: " + obj.GetName();

            PrefabAttributes p = obj.customProps;

            _offsetField.SetValues(p.useCustomOffset, (int)p.offsetMode, p.offsetMinValue, p.offsetMaxValue, p.offsetFixedValue, false);
            _rotationField.SetValues(p.useCustomRotationMode, (int)p.rotationMode, p.rotationMinValue, p.rotationMaxValue, p.fixedRotation, false);
            _scaleField.SetValues(p.useCustomScale, (int)p.scaleMode, p.scaleMinValue, p.scaleMaxValue, p.fixedScale, true);

            SerializedObject s = instance._serializedObject;

            //prefabs.Array.data[0].customProps.useCustomOffset

            //Offset
            _offsetField.useToggle.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.useCustomOffset"));
            _offsetField.minField.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.offsetMinValue"));
            _offsetField.maxField.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.offsetMaxValue"));
            _offsetField.fixedField.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.offsetFixedValue"));
            _offsetField.enumField.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.offsetMode"));

            //Rotation
            _rotationField.useToggle.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.useCustomRotationMode"));
            _rotationField.minField.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.rotationMinValue"));
            _rotationField.maxField.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.rotationMaxValue"));
            _rotationField.fixedField.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.fixedRotation"));

            //Scale
            _scaleField.useToggle.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.useCustomScale"));
            _scaleField.minField.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.scaleMinValue"));
            _scaleField.maxField.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.scaleMaxValue"));
            _scaleField.fixedField.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.fixedScale"));
            _scaleField.enumField.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.scaleMode"));

            //Uniform fields
            _scaleField.maxFieldUniform.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.scaleMaxUniformValue"));
            _scaleField.minFieldUniform.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.scaleMinUniformValue"));

            //pivot
            _useCustomPivotToggle.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.useCustomPivotMode"));
            _customPivotEnum.BindProperty(s.FindProperty($"prefabs.Array.data[{index}].customProps.pivotMode"));

            _useCustomPivotToggle.value = p.useCustomPivotMode;
            _customPivotEnum.value = p.pivotMode;
            _customPivotEnum.SetActive(p.useCustomPivotMode);
            _prefabScaleButton.tooltip = "Prefab Scale: " + _selectedPbPrefabObj.prefabToPaint.transform.lossyScale;
        }

        public static void Hide()
        {
            _customPropsPanel.SetActive(false);

            //Edit mode is a fully separated mode: never re-show the paint panel while on it
            instance.paintModePanel.SetActive(instance.GetPaintMode() != PaintMode.Edit);
        }
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PB_UndoManager
    {
        private const string baseUndoMsg = "Prefab Brush - ";
        private const string undoMessage = baseUndoMsg + "Painted Game Objects";
        private static List<GameObject> _currentUndoList;
        private static double _lastUndoTime;

        private static string _lastGroupName;
        //private const string undoMessageTransform = baseUndoMsg + "Saved Transforms";

        public static void AddToUndo(GameObject o)
        {
            _currentUndoList ??= new List<GameObject>();
            _currentUndoList.Add(o);
        }

        public static void AddTerrainDataToUndo(TerrainData data)
        {
            if (data == null) return;
            int undoID = Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(data, baseUndoMsg + "Modified Terrain Data");
            Undo.CollapseUndoOperations(undoID);
        }

        public static void RegisterUndo()
        {
            if (_currentUndoList == null) return;
            if (_currentUndoList.Count == 0) return;

            Undo.RecordObject(_currentUndoList[0], undoMessage);
            int undoID = Undo.GetCurrentGroup();

            int undoCount = 0;
            foreach (GameObject go in _currentUndoList)
            {
                if (go == null) continue;
                Undo.RegisterCreatedObjectUndo(go, undoMessage);
                Undo.CollapseUndoOperations(undoID);
                undoCount++;
            }

            Undo.SetCurrentGroupName($"Prefab Brush Undo - Object Count:{undoCount} - ID: {undoID}");

#if HARPIA_DEBUG
            //Debug.Log($"[{nameof(PB_UndoManager)}] RegisterUndo - {undoCount} objects - Undo ID {undoID}");
#endif

            Undo.FlushUndoRecordObjects();
            _currentUndoList.Clear();
        }

        public static bool IsUndoMessage(string msg)
        {
            return msg.Contains(baseUndoMsg);
        }

        public static void DestroyAndRegister(GameObject objectToEraser)
        {
            int undoID = Undo.GetCurrentGroup();
            Undo.DestroyObjectImmediate(objectToEraser);
            Undo.CollapseUndoOperations(undoID);
        }

        public static void RegisterUndoTransforms(IEnumerable<Rigidbody> selectedRigidbodies, string message)
        {
            if (selectedRigidbodies == null) return;

            Transform[] allTransforms = selectedRigidbodies.Select(rb => rb.transform).ToArray();
            if (allTransforms.Length == 0) return;

            Undo.RecordObjects(allTransforms, "Prefab Brush " + message);
        }

        public static void PerformUndo()
        {
            //Return in some cases
            if (_lastUndoTime == EditorApplication.timeSinceStartup) return;

#if UNITY_2022_2_OR_NEWER
            bool isPrecessing = Undo.isProcessing;
            if (isPrecessing) return;
#endif

#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PB_UndoManager)}] Perform undo | Name: {Undo.GetCurrentGroupName()}");
#endif

            //Check if undo is not working
            string currentGroupName = Undo.GetCurrentGroupName();
            if (currentGroupName == _lastGroupName)
            {
                instance.ExitTool();

                //Get current control
                GUIUtility.hotControl = 0;
                GUIUtility.keyboardControl = 0;
                GUIUtility.ExitGUI();

                //log
                Debug.LogError($"{DebugLogStart} Exiting the tool to undo the last operation. Some Unity Versions undo through code does not works. We are working to fix this.");
                return;
            }

            //Save the last undo time
            _lastUndoTime = EditorApplication.timeSinceStartup;
            _lastGroupName = currentGroupName;
        }

        public static bool IsLastUndoTimeGreaterThan(double time)
        {
            return EditorApplication.timeSinceStartup - _lastUndoTime > time;
        }
    }

    public static class EditorPrefsExtension
    {
        public static void SaveColor(string key, Color c)
        {
            EditorPrefs.SetFloat(key + "_r", c.r);
            EditorPrefs.SetFloat(key + "_g", c.g);
            EditorPrefs.SetFloat(key + "_b", c.b);
            EditorPrefs.SetFloat(key + "_a", c.a);
        }

        public static Color GetColor(string key, Color defaultValue)
        {
            if (!EditorPrefs.HasKey(key + "_r")) return defaultValue;

            float r = EditorPrefs.GetFloat(key + "_r");
            float g = EditorPrefs.GetFloat(key + "_g");
            float b = EditorPrefs.GetFloat(key + "_b");
            float a = EditorPrefs.GetFloat(key + "_a");

            return new Color(r, g, b, a);
        }

        public static void DeleteColorKey(string pbBrushBaseColor)
        {
            EditorPrefs.DeleteKey(pbBrushBaseColor + "_r");
            EditorPrefs.DeleteKey(pbBrushBaseColor + "_g");
            EditorPrefs.DeleteKey(pbBrushBaseColor + "_b");
            EditorPrefs.DeleteKey(pbBrushBaseColor + "_a");
        }
    }

    public abstract class PB_Vector3Element
    {
        public DefaultEnumField enumField;
        public Vector3Field fixedField;
        private Vector3 lastRandomValue;
        public Vector3Field maxField;
        public Vector3Field minField;
        public Toggle useToggle;

        public virtual void RegisterEventAll(Action action)
        {
            enumField.RegisterValueChangedCallback(_ => action());
            minField.RegisterValueChangedCallback(_ => action());
            maxField.RegisterValueChangedCallback(_ => action());
            fixedField.RegisterValueChangedCallback(_ => action());
            useToggle?.RegisterValueChangedCallback(_ => action());
        }

        protected void AddManipulators(Vector3Field f)
        {
            if (f == null) return;
            f.AddManipulator(new ContextualMenuManipulator(evt =>
            {
                evt.menu.AppendAction("( 0, 0, 0)", _ => f.value = new Vector3(0, 0, 0), DropdownMenuAction.AlwaysEnabled);
                evt.menu.AppendAction("(.8, .8, .8)", _ => f.value = new Vector3(0.8f, 0.8f, 0.8f), DropdownMenuAction.AlwaysEnabled);
                evt.menu.AppendAction("( 1, 1, 1)", _ => f.value = new Vector3(1, 1, 1), DropdownMenuAction.AlwaysEnabled);
                evt.menu.AppendAction("(1.2, 1.2, 1.2)", _ => f.value = new Vector3(1.2f, 1.2f, 1.2f), DropdownMenuAction.AlwaysEnabled);
                evt.menu.AppendAction("( 2, 2, 2)", _ => f.value = new Vector3(2, 2, 2), DropdownMenuAction.AlwaysEnabled);
            }));
        }

        protected void Init(VisualElement root, string enumFieldParam, string fixedFieldParam, string maxFieldParam, string minFieldParam, string useToggleParam, string enumFieldSerializableName, string fixedFieldSerializableName, string maxFieldSerializableName, string minFieldSerializableName, string useToggleSerializableName)
        {
            enumField = root.Q<DefaultEnumField>(enumFieldParam);
            enumField.BindProperty(instance._serializedObject.FindProperty(enumFieldSerializableName));

            fixedField = root.Find<Vector3Field>(fixedFieldParam, fixedFieldSerializableName);
            maxField = root.Find<Vector3Field>(maxFieldParam, maxFieldSerializableName);
            minField = root.Find<Vector3Field>(minFieldParam, minFieldSerializableName);

            AddManipulators(fixedField);
            AddManipulators(minField);
            AddManipulators(maxField);

            if (!string.IsNullOrEmpty(useToggleParam))
            {
                useToggle = root.Find<Toggle>(useToggleParam, useToggleSerializableName);
                useToggle.RegisterValueChangedCallback(OnUseToggleValueChanged);
            }
        }

        public abstract Vector3 GetValue(bool canGenerateRandom, RaycastHit ray);

        protected void OnUseToggleValueChanged(ChangeEvent<bool> evt)
        {
            bool value = useToggle?.value ?? true;
            enumField.SetActive(value);
            UpdateUIVec3Element();
        }

        public abstract void UpdateUIVec3Element();

        protected Vector3 GetRandomValue(bool canGenerateRandom)
        {
            if (!canGenerateRandom) return lastRandomValue;
            Vector3 min = minField.value;
            Vector3 max = maxField.value;
            lastRandomValue = new Vector3(Random.Range(min.x, max.x), Random.Range(min.y, max.y), Random.Range(min.z, max.z));
            return lastRandomValue;
        }
    }

    public class RotationTypeElement : PB_Vector3Element
    {
        public readonly Vector3Field lookAtForwardFix;
        public readonly ObjectField lookAtReferenceTransform;
        private readonly VisualElement lookAtSection;

        public RotationTypeElement(VisualElement root, string enumField, string fixedField, string maxField, string minField, string toggle, string enumFieldSerializableName, string fixedFieldSerializableName, string maxFieldSerializableName, string minFieldSerializableName, string useToggleSerializableName)
        {
            Init(root, enumField, fixedField, maxField, minField, toggle, enumFieldSerializableName, fixedFieldSerializableName, maxFieldSerializableName, minFieldSerializableName, useToggleSerializableName);
            this.enumField.Init(RotationTypes.Fixed);
            this.enumField.RegisterValueChangedCallback(OnEnumValueChanged);

            lookAtSection = root.Q<VisualElement>("rotation-look-at-section");
            lookAtReferenceTransform = lookAtSection.Find<ObjectField>("rotation-look-at-transform", PrefabBrushTemplate.LookAtRotObject);
            lookAtSection.SetActive(false);

            lookAtForwardFix = lookAtSection.Find<Vector3Field>("look-at-forward-fix", PrefabBrushTemplate.LookAtForwardFix);

            //Add context menu with 1,0,0  0,1,0 and 0,0,1
            lookAtForwardFix.AddManipulator(new ContextualMenuManipulator(evt =>
            {
                evt.menu.AppendAction("Set to (90,0,0)", _ => lookAtForwardFix.value = new Vector3(90, 0, 0));
                evt.menu.AppendAction("Set to (0,90,0)", _ => lookAtForwardFix.value = new Vector3(0, 90, 0));
                evt.menu.AppendAction("Set to (0,0,90)", _ => lookAtForwardFix.value = new Vector3(0, 0, 90));

                evt.menu.AppendAction("Set to (-90,0,0)", _ => lookAtForwardFix.value = new Vector3(-90, 0, 0));
                evt.menu.AppendAction("Set to (0,-90,0)", _ => lookAtForwardFix.value = new Vector3(0, -90, 0));
                evt.menu.AppendAction("Set to (0,0,-90)", _ => lookAtForwardFix.value = new Vector3(0, 0, -90));
            }));

            Button useSelectedBtn = lookAtSection.Q<Button>("look-at-use-selected-btn");
            useSelectedBtn.RegisterCallback<ClickEvent>(_ =>
            {
                if (Selection.activeTransform != null)
                    lookAtReferenceTransform.value = Selection.activeTransform.gameObject;
                else
                    EditorUtility.DisplayDialog("Prefab Brush", "No transform selected. Please select a GameObject in the hierarchy to use this feature.", "OK");
            });
        }

        private void OnEnumValueChanged(ChangeEvent<Enum> evt)
        {
            instance._warningManager?.RemoveWarning(PbWarnings.WarningType.RaycastLayerNoneDelete);

            bool toggleValue = useToggle?.value ?? true;

            int modeInt = Convert.ToInt32(enumField.value);

            enumField.SetActive(toggleValue);
            enumField.value = (RotationTypes)modeInt;

            bool enableFixed = modeInt == (int)Vector3Mode.Fixed && toggleValue;
            fixedField.SetActive(enableFixed);

            bool enableMax = modeInt == (int)Vector3Mode.Random && toggleValue;
            maxField.SetActive(enableMax);

            bool enableMin = modeInt == (int)Vector3Mode.Random && toggleValue;
            minField.SetActive(enableMin);

            lookAtSection.SetActive(modeInt == (int)RotationTypes.Look_At_Object);

            switch (modeInt)
            {
                case (int)RotationTypes.Scene_Camera_Rotation:
                    PbPrecisionModeManager.UpdateCurrentRotation(Vector3.zero);
                    break;

                case (int)RotationTypes.Look_At_Object:
                {
                    //beta warning
                    const string skipLookAtObjBetaWarning = "prefab-brush-skip-look-at-rot-beta-warning";
                    if (!EditorPrefs.GetBool(skipLookAtObjBetaWarning, false))
                    {
                        bool option = EditorUtility.DisplayDialog("Prefab Brush",
                            "Attention: Look_At_Object rotation mode still in beta and may not work correctly. ",
                            "Ok. Don't show me this again", "Ok");
                        if (option) EditorPrefs.SetBool(skipLookAtObjBetaWarning, true);
                    }

                    break;
                }
            }
        }

        public override Vector3 GetValue(bool canGenerateRandom, RaycastHit ray)
        {
            Debug.LogError("Use the other GetValue method with GameObject parameter");
            return Vector3.zero;
        }

        public Vector3 GetValue(bool canGenerateRandom)
        {
            int mode = Convert.ToInt16(enumField.value);
            RotationTypes currentMode = (RotationTypes)mode;

            switch (mode)
            {
                case (int)RotationTypes.Fixed: return fixedField.value;
                case (int)RotationTypes.Random: return GetRandomValue(canGenerateRandom);
            }

            Debug.LogError($"[{nameof(RotationTypeElement)}] GetValue: Mode {currentMode} not valid.");

            return Vector3.zero;
        }

        public static Vector3 CalculateSceneCameraRotation()
        {
            Camera cam = instance.sceneCamera;
            Vector3 posOnCamera = cam.WorldToScreenPoint(instance.lastHitInfo.point);
            posOnCamera = new Vector3(posOnCamera.x / cam.pixelWidth, posOnCamera.y / cam.pixelHeight, 0);
            float x = (posOnCamera.x - .5f) * cam.fieldOfView;
            Vector3 camOriginalRot = cam.transform.rotation.eulerAngles;
            return new Vector3(0, x + camOriginalRot.y / Mathf.PI, 0);
        }

        public void TrySetValue(RotationTypes desiredMode, Vector3 newVal)
        {
            RotationTypes current = (RotationTypes)enumField.value;
            if (current != desiredMode) return;
            fixedField.SetValueWithoutNotify(newVal);
        }

        public override void UpdateUIVec3Element()
        {
            OnEnumValueChanged(null);
        }

        public RotationTypes GetMode()
        {
            return (RotationTypes)enumField.value;
        }

        public void SetValues(bool isUsing, int mode, Vector3 minValue, Vector3 maxValue, Vector3 fixedValue, bool useUniform)
        {
            minField.SetValueWithoutNotify(minValue);
            maxField.SetValueWithoutNotify(maxValue);
            fixedField.SetValueWithoutNotify(fixedValue);
            enumField.SetValueWithoutNotify(useUniform ? (Vector3ModeUniform)mode : (Vector3Mode)mode);
            UpdateUIVec3Element();
        }
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public class Vector3ModeElement : PB_Vector3Element
    {
        private static Texture linkedIcon;
        private static Texture unlinkedIcon;
        private readonly bool allowUniform;
        public readonly Vector3Field maxFieldUniform;
        public readonly Vector3Field minFieldUniform;

        private VisualElement _constrainedElementFixed;
        private VisualElement _constrainedElementMax;
        private VisualElement _constrainedElementMin;

        private Button buttonFixedField;
        private Button buttonMaxField;
        private Button buttonMinField;

        public bool proportionsFixed;
        public bool proportionsMax;
        public bool proportionsMin;

        public Vector3ModeElement(VisualElement root, string enumField, string fixedField, string maxField, string minField, string useToggle, bool allowUniform, string enumFieldSerializableName, string fixedFieldSerializableName, string maxFieldSerializableName, string minFieldSerializableName, string useToggleSerializableName, string maxFieldUniformSerializableName, string minFieldUniformSerializableName)
        {
            Init(root, enumField, fixedField, maxField, minField, useToggle, enumFieldSerializableName, fixedFieldSerializableName, maxFieldSerializableName, minFieldSerializableName, useToggleSerializableName);

            this.allowUniform = allowUniform;

            if (this.allowUniform)
            {
                string maxFieldName = maxField + "-uniform";
                string minFieldName = minField + "-uniform";

                maxFieldUniform = root.Find<Vector3Field>(maxFieldName, maxFieldUniformSerializableName);
                minFieldUniform = root.Find<Vector3Field>(minFieldName, minFieldUniformSerializableName);

#if HARPIA_DEBUG
                if (maxFieldUniform == null) Debug.LogError($"Could not find field {maxFieldName}");
                if (minFieldUniform == null) Debug.LogError($"Could not find field {minFieldName}");
#endif

                minFieldUniform.RegisterValueChangedCallback(OnUniformFieldChanged);
                maxFieldUniform.RegisterValueChangedCallback(OnUniformFieldChanged);
            }

            this.enumField.Init(this.allowUniform ? Vector3ModeUniform.Fixed : Vector3Mode.Fixed);
            this.enumField.RegisterValueChangedCallback(OnEnumValueChanged);

            OnUseToggleValueChanged(null);
            UpdateUIVec3Element();

            AddManipulators(maxFieldUniform);
            AddManipulators(minFieldUniform);
        }

        private void OnUniformFieldChanged(ChangeEvent<Vector3> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"{DebugLogStart} Changed uniform field");
#endif

            Vector3 old = evt.previousValue;
            Vector3 newValue = evt.newValue;
            if (old == newValue && newValue.x == newValue.y && newValue.y == newValue.z) return;

            Vector3Field field = (Vector3Field)evt.target;

            //Z
            if (old.x != newValue.x)
            {
                field.value = Vector3.one * newValue.x;
                PbPrecisionModeManager.UpdateTransformValues();
                return;
            }

            //Y
            if (old.y != newValue.y)
            {
                field.value = Vector3.one * newValue.y;
                PbPrecisionModeManager.UpdateTransformValues();
                return;
            }

            //z
            field.value = Vector3.one * newValue.z;
            PbPrecisionModeManager.UpdateTransformValues();
        }

        private void UpdateConstrainedUI(VisualElement e, bool value)
        {
            const string tooltipEnable = "Enable Constrained Proportions";
            const string tooltipDisable = "Disable Constrained Proportions";

            if (linkedIcon == null)
            {
                linkedIcon = EditorGUIUtility.IconContent("d_Linked").image;
                unlinkedIcon = EditorGUIUtility.IconContent("d_Unlinked").image;
            }

            e.SetBackgroundTexture(value ? linkedIcon : unlinkedIcon);
            e.tooltip = value ? tooltipDisable : tooltipEnable;
        }

        public void AddProportions(string elementNameFixed, string elementNameMax, string elementNameMin, VisualElement root)
        {
            _constrainedElementFixed = root.Q<VisualElement>(elementNameFixed);
            UpdateConstrainedUI(_constrainedElementFixed, proportionsFixed);

            _constrainedElementMax = root.Q<VisualElement>(elementNameMax);
            UpdateConstrainedUI(_constrainedElementMax, proportionsMax);

            _constrainedElementMin = root.Q<VisualElement>(elementNameMin);
            UpdateConstrainedUI(_constrainedElementMin, proportionsMin);

            _constrainedElementFixed.RegisterCallback<ClickEvent>(_ =>
            {
                proportionsFixed = !proportionsFixed;
                UpdateConstrainedUI(_constrainedElementFixed, proportionsFixed);
            });

            _constrainedElementMax.RegisterCallback<ClickEvent>(_ =>
            {
                proportionsMax = !proportionsMax;
                UpdateConstrainedUI(_constrainedElementMax, proportionsMax);
            });

            _constrainedElementMin.RegisterCallback<ClickEvent>(_ =>
            {
                proportionsMin = !proportionsMin;
                UpdateConstrainedUI(_constrainedElementMin, proportionsMin);
            });

            fixedField.RegisterValueChangedCallback(evt =>
            {
                if (!proportionsFixed) return;
                fixedField.SetValueWithoutNotify(GetConstrainedValue(evt.previousValue, evt.newValue));
            });

            maxField.RegisterValueChangedCallback(evt =>
            {
                if (!proportionsMax) return;
                maxField.SetValueWithoutNotify(GetConstrainedValue(evt.previousValue, evt.newValue));
            });

            minField.RegisterValueChangedCallback(evt =>
            {
                if (!proportionsMin) return;
                minField.SetValueWithoutNotify(GetConstrainedValue(evt.previousValue, evt.newValue));
            });

            Vector3 GetConstrainedValue(Vector3 oldValue, Vector3 newValue)
            {
                if (oldValue is { x: 0f, y: 0f, z: 0f })
                {
                    float firstDiff = newValue.x + newValue.y + newValue.z;
                    return Vector3.one * firstDiff;
                }

                bool isX = oldValue.x != newValue.x;
                bool isY = oldValue.y != newValue.y;
                bool isZ = oldValue.z != newValue.z;
                if (isX && isY && isZ) return newValue;

                float increase = 1;

                if (isX) increase = newValue.x / oldValue.x;
                if (isY) increase = newValue.y / oldValue.y;
                if (isZ) increase = newValue.z / oldValue.z;

                if (isX) newValue = new Vector3(newValue.x, newValue.y * increase, newValue.z * increase);
                if (isY) newValue = new Vector3(newValue.x * increase, newValue.y, newValue.z * increase);
                if (isZ) newValue = new Vector3(newValue.x * increase, newValue.y * increase, newValue.z);

                if (float.IsNaN(newValue.x) || float.IsInfinity(newValue.x)) return oldValue;
                if (float.IsNaN(newValue.y) || float.IsInfinity(newValue.y)) return oldValue;
                if (float.IsNaN(newValue.z) || float.IsInfinity(newValue.z)) return oldValue;

                const float round = 0.001f;
                newValue = new Vector3(PrefabBrushTool.RoundTo(newValue.x, round), PrefabBrushTool.RoundTo(newValue.y, round), PrefabBrushTool.RoundTo(newValue.z, round));

                return newValue;
            }
        }

        public void SetButtons(Button fixedButton, Button minButton, Button maxButton)
        {
            buttonFixedField = fixedButton;
            buttonMaxField = maxButton;
            buttonMinField = minButton;

            OnUseToggleValueChanged(null);
            UpdateUIVec3Element();
        }

        private void OnEnumValueChanged(ChangeEvent<Enum> evt)
        {
#if HARPIA_DEBUG
            // Debug.Log($"[{nameof(Vector3ModeElement)}] {nameof(OnEnumValueChanged)} ");
#endif

            bool toggleValue = useToggle?.value ?? true;

            int modeInt = Convert.ToInt32(enumField.value);

            enumField.SetActive(toggleValue);

            bool enableFixed = modeInt == (int)Vector3Mode.Fixed && toggleValue;
            fixedField.SetActive(enableFixed);
            buttonFixedField?.SetActive(enableFixed);

            bool enableMax = modeInt == (int)Vector3Mode.Random && toggleValue;
            maxField.SetActive(enableMax);
            buttonMaxField?.SetActive(enableMax);

            bool enableMin = modeInt == (int)Vector3Mode.Random && toggleValue;
            minField.SetActive(enableMin);
            buttonMinField?.SetActive(enableMin);

            if (allowUniform)
            {
                bool enableUniform = modeInt == 2 && toggleValue;
                maxFieldUniform.SetActive(enableUniform);
                minFieldUniform.SetActive(enableUniform);
            }
        }

        public override Vector3 GetValue(bool canGenerateRandom, RaycastHit ray)
        {
            int mode = Convert.ToInt16(enumField.value);

            switch (mode)
            {
                //Fixed
                case (int)Vector3Mode.Fixed:
                    return fixedField.value;
                //Random
                case (int)Vector3ModeUniform.Random:
                {
                    return GetRandomValue(canGenerateRandom);
                }
                default:
                {
                    //Random Uniform
                    float randomValue = Random.Range(minFieldUniform.value.x, maxFieldUniform.value.x);
                    return new Vector3(randomValue, randomValue, randomValue);
                }
            }
        }

        public Vector3 GetValueFixed()
        {
            return fixedField.value;
        }

        public void RegisterFocusEvents()
        {
            minField.RegisterFocusEvents_PB();
            maxField.RegisterFocusEvents_PB();
            fixedField.RegisterFocusEvents_PB();
        }

        public void TrySetValue(Vector3Mode desiredMode, Vector3 newVal)
        {
            Vector3Mode current = (Vector3Mode)enumField.value;
            if (current != desiredMode) return;
            fixedField.SetValueWithoutNotify(newVal);
        }

        public void SetValues(bool isUsing, int mode, Vector3 minValue, Vector3 maxValue, Vector3 fixedValue, bool useUniform)
        {
            minField.SetValueWithoutNotify(minValue);
            maxField.SetValueWithoutNotify(maxValue);
            fixedField.SetValueWithoutNotify(fixedValue);
            enumField.SetValueWithoutNotify(useUniform ? (Vector3ModeUniform)mode : (Vector3Mode)mode);
            if (useToggle != null) useToggle.SetValueWithoutNotify(isUsing);

            UpdateUIVec3Element();
        }

        public void SerializeFor(SerializedObject o, IBindable b)
        {
            b.BindProperty(o);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3Mode GetMode()
        {
            return (Vector3Mode)enumField.value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3ModeUniform GetModeUniform()
        {
            return (Vector3ModeUniform)enumField.value;
        }

        public void SetActive(bool b)
        {
            if (b)
            {
                enumField.SetActive(true);
                useToggle?.SetActive(true);
                UpdateUIVec3Element();
                return;
            }

            minField.SetActive(false);
            maxField.SetActive(false);
            fixedField.SetActive(false);
            enumField.SetActive(false);
            useToggle?.SetActive(false);

            buttonFixedField?.SetActive(false);
            buttonMaxField?.SetActive(false);
            buttonMinField?.SetActive(false);
        }

        public sealed override void UpdateUIVec3Element()
        {
            OnEnumValueChanged(null);
        }

        public void SetConstrainedProportions(bool constrainedScaleFixed, bool constrainedScaleMin, bool constrainedScaleMax)
        {
            proportionsFixed = constrainedScaleFixed;
            proportionsMin = constrainedScaleMin;
            proportionsMax = constrainedScaleMax;

            UpdateConstrainedUI(_constrainedElementFixed, proportionsFixed);
            UpdateConstrainedUI(_constrainedElementMax, proportionsMax);
            UpdateConstrainedUI(_constrainedElementMin, proportionsMin);
        }
    }

    public class PB_AdvancedSettings
    {
        private const string ShowPrefabNamePrefsKey = "PB-show-prefab-name";
        public readonly ColorField brushBaseColor;
        public readonly ColorField brushBorderColor;
        private readonly Label cacheFolderSizeLabel;
        private readonly Toggle cacheThumbnailsToggle;
        public readonly ColorField eraserColor;
        public readonly ColorField gridColor;
        public readonly ColorField invalidLocationColor;
        private readonly Color originalBrushBaseColor1;
        private readonly Color originalBrushBorderColor1;
        private readonly Color originalEraserColor1;
        private readonly Color originalGridColor1;
        private readonly Color originalInvalidLocationColor1;
        public readonly FloatField scrollHeightSpeed;
        public readonly FloatField scrollRotationSpeed;
        private readonly Toggle showPrefabNameToggle;

        private VisualElement settingsPanel;

        public PB_AdvancedSettings(VisualElement root)
        {
            settingsPanel = root.Q("settings-section");

            brushBaseColor = settingsPanel.Q<ColorField>("settings-brush-color");
            brushBorderColor = settingsPanel.Q<ColorField>("settings-brush-border-color");
            eraserColor = settingsPanel.Q<ColorField>("settings-eraser-color");
            gridColor = settingsPanel.Q<ColorField>("settings-grid-color");
            invalidLocationColor = settingsPanel.Q<ColorField>("settings-invalid-location-color");

            originalBrushBaseColor1 = brushBaseColor.value;
            originalBrushBorderColor1 = brushBorderColor.value;
            originalEraserColor1 = eraserColor.value;
            originalGridColor1 = gridColor.value;
            originalInvalidLocationColor1 = invalidLocationColor.value;

            brushBaseColor.RegisterFocusEvents_PB();
            brushBorderColor.RegisterFocusEvents_PB();
            eraserColor.RegisterFocusEvents_PB();
            gridColor.RegisterFocusEvents_PB();
            invalidLocationColor.RegisterFocusEvents_PB();

            scrollRotationSpeed = settingsPanel.Find<FloatField>("settings-scroll-rotation", PrefabBrushTemplate.ScrollRotationSpeed);
            scrollRotationSpeed.SetMinValue(0.01f);
            scrollRotationSpeed.RegisterEditorPrefs("PB", 1);

            scrollHeightSpeed = new FloatField("Y Offset Scroll Speed")
            {
                name = "settings-scroll-height",
                tooltip = "How fast the Y Offset scrollwheel changes height in precision mode. Independent from rotation speed."
            };
            foreach (string ussClass in scrollRotationSpeed.GetClasses()) scrollHeightSpeed.AddToClassList(ussClass);
            scrollHeightSpeed.SetMinValue(0.01f);
            scrollHeightSpeed.RegisterEditorPrefs("PB", 0.1f);
            scrollHeightSpeed.RegisterFocusEvents_PB();
            scrollRotationSpeed.parent.Insert(scrollRotationSpeed.parent.IndexOf(scrollRotationSpeed) + 1, scrollHeightSpeed);

            brushBaseColor.value = EditorPrefsExtension.GetColor("pb_brush_base_color", brushBaseColor.value);
            brushBorderColor.value = EditorPrefsExtension.GetColor("pb_brush_border_color", brushBorderColor.value);
            eraserColor.value = EditorPrefsExtension.GetColor("pb_eraser_color", eraserColor.value);
            gridColor.value = EditorPrefsExtension.GetColor("pb_grid_color", gridColor.value);
            invalidLocationColor.value = EditorPrefsExtension.GetColor("pb_invalid_location_color", invalidLocationColor.value);

            //Show prefab name toggle, persisted.
            showPrefabNameToggle = settingsPanel.Q<Toggle>("settings-show-prefab-name");
            if (showPrefabNameToggle != null)
            {
                bool showName = EditorPrefs.GetBool(ShowPrefabNamePrefsKey, true);
                PbPrefabUI.ShowName = showName;
                showPrefabNameToggle.SetValueWithoutNotify(showName);
                showPrefabNameToggle.RegisterValueChangedCallback(evt =>
                {
                    EditorPrefs.SetBool(ShowPrefabNamePrefsKey, evt.newValue);
                    PbPrefabUI.ShowName = evt.newValue;
                    instance?.ApplyPrefabNameVisibility();
                });
            }

            Button resetButton = settingsPanel.Q<Button>("settings-reset");
            resetButton.RegisterCallback<ClickEvent>(OnResetButton);

            //Caching foldout - the "Cache thumbnails" toggle drives the disk cache.
            cacheThumbnailsToggle = settingsPanel.Q<Toggle>("settings-cache-thumbnails");
            if (cacheThumbnailsToggle != null)
            {
                cacheThumbnailsToggle.SetValueWithoutNotify(PB_ThumbnailGenerator.CacheThumbnailsEnabled);
                cacheThumbnailsToggle.RegisterValueChangedCallback(evt => PB_ThumbnailGenerator.CacheThumbnailsEnabled = evt.newValue);
            }

            cacheFolderSizeLabel = settingsPanel.Q<Label>("cache-folder-size");
            UpdateCacheFolderSizeLabel();

            settingsPanel.Q<Button>("cache-open-folder")?.RegisterCallback<ClickEvent>(_ => PB_ThumbnailGenerator.OpenCacheFolder());
            settingsPanel.Q<Button>("cache-clear-folder")?.RegisterCallback<ClickEvent>(_ =>
            {
                PB_ThumbnailGenerator.ClearThumbnailsCache();
                UpdateCacheFolderSizeLabel();
            });

            //Actions foldout - Reset Hidden Warnings (Reset Settings is wired above).
            settingsPanel.Q<Button>("settings-reset-warnings")?.RegisterCallback<ClickEvent>(_ => PbWarnings.ResetHiddenWarnings());

            SetActive(false);
        }

        private void UpdateCacheFolderSizeLabel()
        {
            if (cacheFolderSizeLabel == null) return;
            cacheFolderSizeLabel.text = $"Cache size: {PB_ThumbnailGenerator.GetCacheFolderSizeReadable()}";
        }

        public void SetActive(bool n)
        {
            if (settingsPanel == null) settingsPanel = instance.rootVisualElement.Q<VisualElement>("settings-section");

            settingsPanel.SetActive(n);
        }

        private void OnResetButton(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log("Resetting PB settings");
#endif
            //show confirmation dialog
            bool r = EditorUtility.DisplayDialog("Reset Prefab Brush Settings", "Are you sure you want to reset all Prefab Brush settings to their default values?", "Yes", "No");

            if (!r) return;

            DeleteKeys();

            brushBaseColor.value = originalBrushBaseColor1;
            brushBorderColor.value = originalBrushBorderColor1;
            eraserColor.value = originalEraserColor1;
            gridColor.value = originalGridColor1;
            invalidLocationColor.value = originalInvalidLocationColor1;

            PbPrefabUI.ShowName = true;
            showPrefabNameToggle?.SetValueWithoutNotify(true);
            instance?.ApplyPrefabNameVisibility();
        }

        public void SaveValues()
        {
            if (brushBaseColor != null) EditorPrefsExtension.SaveColor("pb_brush_base_color", brushBaseColor.value);
            if (brushBorderColor != null) EditorPrefsExtension.SaveColor("pb_brush_border_color", brushBorderColor.value);
            if (eraserColor != null) EditorPrefsExtension.SaveColor("pb_eraser_color", eraserColor.value);
            if (gridColor != null) EditorPrefsExtension.SaveColor("pb_grid_color", gridColor.value);
            if (invalidLocationColor != null) EditorPrefsExtension.SaveColor("pb_invalid_location_color", invalidLocationColor.value);
        }

        private static void DeleteKeys()
        {
            EditorPrefsExtension.DeleteColorKey("pb_brush_base_color");
            EditorPrefsExtension.DeleteColorKey("pb_brush_border_color");
            EditorPrefsExtension.DeleteColorKey("pb_eraser_color");
            EditorPrefsExtension.DeleteColorKey("pb_grid_color");
            EditorPrefsExtension.DeleteColorKey("pb_invalid_location_color");
            EditorPrefs.DeleteKey(ShowPrefabNamePrefsKey);
        }

        private static void RegisterEvent(FloatField baseField, Slider target)
        {
            baseField.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue < .1f)
                {
                    baseField.SetValueWithoutNotify(.1f);
                    return;
                }

                target.highValue = evt.newValue;
                float v = Mathf.Clamp(target.value, target.lowValue, target.highValue);
                target.SetValueWithoutNotify(v);
            });
        }
    }

    public class PB_EditorInputSliderMinMax : EditorWindow
    {
        public float _max;
        public float _min;
        public string prefsKey;
        private bool initializedPosition;
        private Vector3 ret;
        private bool shouldClose;
        private Slider targetSlider1;

        private void OnGUI()
        {
            if (shouldClose)
            {
                Close();
                return;
            }

            Event e = Event.current;
            if (e.type == EventType.KeyDown)
                switch (e.keyCode)
                {
                    case KeyCode.Escape:
                        shouldClose = true;
                        break;

                    case KeyCode.Return:
                    case KeyCode.KeypadEnter:
                        ApplyAndClose();
                        break;
                }

            Rect rect = EditorGUILayout.BeginVertical();

            EditorGUILayout.Space(12);

            //High Value
            _max = EditorGUILayout.FloatField("Max Value", _max);
            EditorGUILayout.Space(12);
            if (_max < 0.001f) _max = 0.001f;
            if (_max <= _min) _max = _min + 0.001f;

            //Low Value
            _min = EditorGUILayout.FloatField("Min Value", _min);
            if (_min < 0.001f) _min = 0.001f;
            if (_min >= _max) _min = _max - 0.001f;

            EditorGUILayout.Space(12);

            Rect r = EditorGUILayout.GetControlRect();
            r.width /= 2;
            if (GUI.Button(r, "Cancel"))
            {
                shouldClose = true;
                return;
            }

            r.x += r.width;
            if (GUI.Button(r, "Update Slider Values"))
            {
                ApplyAndClose();
                return;
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.EndVertical();

            // Force change size of the window
            if (rect.width != 0 && minSize != rect.size) minSize = maxSize = rect.size;

            if (!initializedPosition)
            {
                Vector2 mousePos = GUIUtility.GUIToScreenPoint(Event.current.mousePosition);
                position = new Rect(mousePos.x + 32, mousePos.y, position.width, position.height);
                initializedPosition = true;
            }
        }

        private void ApplyAndClose()
        {
            if (_min > _max)
            {
                EditorUtility.DisplayDialog("Error", "Min value must be less than Max value", "Ok");
                return;
            }

            if (_max < _min)
            {
                EditorUtility.DisplayDialog("Error", "Max value must be greater than Min value", "Ok");
                return;
            }

            targetSlider1.lowValue = _min;
            targetSlider1.highValue = _max;
            targetSlider1.value = Mathf.Clamp(targetSlider1.value, targetSlider1.lowValue, targetSlider1.highValue);

            if (!string.IsNullOrEmpty(prefsKey))
            {
                EditorPrefs.SetFloat(prefsKey + "_min", _min);
                EditorPrefs.SetFloat(prefsKey + "_max", _max);
            }

            shouldClose = true;
        }

        public static void LoadSliderMinMaxValues(Slider target, string prefsKey)
        {
            string minKey = prefsKey + "_min";
            string maxKey = prefsKey + "_max";

            if (EditorPrefs.HasKey(minKey)) target.lowValue = EditorPrefs.GetFloat(minKey);
            if (EditorPrefs.HasKey(maxKey)) target.highValue = EditorPrefs.GetFloat(maxKey);
        }

        public static void Show(string title, Slider value, string prefsKey)
        {
            PB_EditorInputSliderMinMax currentWindow = CreateInstance<PB_EditorInputSliderMinMax>();

#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PB_EditorInputSliderMinMax)}] Showing window");
#endif

            currentWindow.targetSlider1 = value;
            currentWindow._min = value.lowValue;
            currentWindow._max = value.highValue;
            currentWindow.prefsKey = prefsKey;

            currentWindow.titleContent = new GUIContent(title);
            currentWindow.ShowModal();
        }
    }

    public static class PB_ShaderProps
    {
        public static readonly int Epsilon = Shader.PropertyToID("epsilon");
        public static readonly int WorldToLocalMatrix = Shader.PropertyToID("worldToLocalMatrix");
        public static readonly int VertexBuffer = Shader.PropertyToID("vertexBuffer");
        public static readonly int TriangleBuffer = Shader.PropertyToID("triangleBuffer");
        public static readonly int ResultHits = Shader.PropertyToID("resultHits");
        public static readonly int RayOrigin = Shader.PropertyToID("rayOrigin");
        public static readonly int RayDirection = Shader.PropertyToID("rayDirection");
        public static readonly int ResultNormals = Shader.PropertyToID("resultNormals");
        public static readonly int ClosestPoint = Shader.PropertyToID("closestPoint");
        public static readonly int DistanceToCamera = Shader.PropertyToID("hitDistanceToCamera");
        public static readonly int MinDistance = Shader.PropertyToID("minDistance");

        public static void FindShader(string shaderName, ref ComputeShader computeShader)
        {
            //find an asset called raycastShaderName
            string[] guids = AssetDatabase.FindAssets(shaderName);

            if (guids.Length == 0)
            {
                Debug.LogError($"{DebugLogStart} {shaderName} shader not found");
                return;
            }

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            computeShader = AssetDatabase.LoadAssetAtPath<ComputeShader>(path);
        }
    }

    public readonly struct MeshRaycastResult
    {
        private readonly Vector3 position;
        private readonly Vector3 normal;
        private readonly float distance;

        //constructor
        public MeshRaycastResult(Vector3 position, Vector3 normal, float distance)
        {
            this.position = position;
            this.normal = normal;
            this.distance = distance;
        }

        public RaycastHit ToHitInfo()
        {
            RaycastHit hit = new() { point = position, normal = normal, distance = distance };
            return hit;
        }
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PB_PressurePen
    {
        public enum PenPressureUseMode
        {
            Affect_Brush_Strength,
            Affect_Brush_Radius
        }

        private const string usePressureKey = "PB-use-pressure";
        private const string penPressureModeKey = "PB-pressure-mode";

        private static DefaultEnumField penPressureMode;
        private static Toggle usePressureToggle;

        private static Vector2 radiusMinMax;
        private static Vector2 strengthMinMax;
        private static float oldStrength;
        private static float oldBrushRadius;

        public static void Init(VisualElement root)
        {
            usePressureToggle = root.Find<Toggle>("use-pressure-toggle", PrefabBrushTemplate.UsePenToogle);

            penPressureMode = root.Q<DefaultEnumField>("pen-pressure-mode");
            penPressureMode.Init(PenPressureUseMode.Affect_Brush_Radius);
            penPressureMode.BindProperty(instance._serializedObject.FindProperty(PrefabBrushTemplate.PenPressureMode));

#if !UNITY_2022_1_OR_NEWER
            penPressureMode.SetActive(false);
            usePressureToggle.SetActive(false);
#else
            Label msg = root.Q<Label>("pen-pressure-message");
            msg.SetActive(false);

            usePressureToggle.value = EditorPrefs.GetBool(usePressureKey, false);
            usePressureToggle.RegisterValueChangedCallback(OnToggleChanged);
            usePressureToggle.SetActive(true);

            penPressureMode.Init(PenPressureUseMode.Affect_Brush_Radius);
            penPressureMode.SetValueWithoutNotify((PenPressureUseMode)EditorPrefs.GetInt(penPressureModeKey, (int)PenPressureUseMode.Affect_Brush_Strength));
            penPressureMode.RegisterValueChangedCallback(OnDropdownChanged);

            Slider sliderRadius = instance.brushRadiusSlider;
            Slider strengthSlider = instance.sliderBrushStrength;

            radiusMinMax = new Vector2(sliderRadius.lowValue, sliderRadius.highValue);
            strengthMinMax = new Vector2(strengthSlider.lowValue, strengthSlider.highValue);
#endif
        }

        private static void OnDropdownChanged(ChangeEvent<Enum> changeEvent)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PB_PressurePen)}] Changed dropdown");
#endif

            EditorPrefs.SetInt(penPressureModeKey, (int)(PenPressureUseMode)changeEvent.newValue);
        }

        private static void OnToggleChanged(ChangeEvent<bool> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"Toggle changed to {evt.newValue}");
#endif
            EditorPrefs.SetBool(usePressureKey, usePressureToggle.value);
            penPressureMode.SetActive(usePressureToggle.value);
        }

        public static void Update()
        {
#if UNITY_2022_1_OR_NEWER
            if (!usePressureToggle.value) return;

            float pressure = Event.current.pressure * Event.current.pressure;
            PenPressureUseMode mode = (PenPressureUseMode)penPressureMode.value;

            PbHandlesExtension.WriteTempText("Pressure: " + pressure.ToString("f3"));

            switch (mode)
            {
                case PenPressureUseMode.Affect_Brush_Radius:
                    instance.brushRadiusSlider.value = PrefabBrushTool.Lerp(radiusMinMax, pressure);
                    break;
                case PenPressureUseMode.Affect_Brush_Strength:
                    instance.sliderBrushStrength.value = PrefabBrushTool.Lerp(strengthMinMax, pressure);
                    break;
            }
#endif
        }

        public static void OnMouseDown()
        {
#if !UNITY_2022_1_OR_NEWER
            return;
#else
            if (!usePressureToggle.value) return;
            oldBrushRadius = instance.brushRadiusSlider.value;
            oldStrength = instance.sliderBrushStrength.value;
#endif
        }

        public static void OnMouseUp()
        {
#if !UNITY_2022_1_OR_NEWER
            return;
#else
            if (!usePressureToggle.value) return;
            instance.brushRadiusSlider.value = oldBrushRadius;
            instance.sliderBrushStrength.value = oldStrength;
#endif
        }
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PB_ModularShortcuts
    {
        private const string KeyStart = "pb-shortcut-";
        private const string TapKeyText = "Tap Desired Key";
        private static VisualElement holder;

        public static ShortcutData increaseRadius;
        public static ShortcutData decreaseRadius;
        public static ShortcutData rotateRight;
        public static ShortcutData rotateLeft;
        public static ShortcutData randomRotation;
        public static ShortcutData randomScale;
        public static ShortcutData nextPrefab;
        public static ShortcutData previousPrefab;
        public static ShortcutData normalizeSize;
        public static ShortcutData changeMode;
        public static ShortcutData multiModeShortcut;
        public static ShortcutData precisionModeShortcut;
        public static ShortcutData eraserModeShortcut;
        public static ShortcutData editModeShortcut;
        public static ShortcutData exitTool;
        public static ShortcutData freeRotation;
        public static ShortcutData freePosition;
        public static ShortcutData freeScale;
        public static ShortcutData nextPivot;
        public static ShortcutData previousPivot;
        public static ShortcutData terrainFitOffset;

        public static ShortcutData rotationXShortcut;
        public static ShortcutData rotationYShortcut;
        public static ShortcutData rotationZShortcut;
        public static ShortcutData changeScaleShortcut;
        public static ShortcutData yDisplacementShortcut;

        private static List<ShortcutData> allShortCuts;
        private static ShortcutData selectedData1;
        private static Label selectedButton;

        private static readonly Dictionary<KeyCode, string> cautionShortcuts = new()
        {
            { KeyCode.W, "This key is used on the SceneView to move the camera" },
            { KeyCode.A, "This key is used on the SceneView to move the camera" },
            { KeyCode.S, "This key is used on the SceneView to move the camera" },
            { KeyCode.D, "This key is used on the SceneView to move the camera" },
            { KeyCode.Alpha2, "This key toggle 3D /3 2D mode" }
            // { KeyCode.V, "This code is used on the scene to move objects" },
            // { KeyCode.Z, "This code is used on the scene to toggle gizmos on Pivot / Center" },
            // { KeyCode.X, "This code is used on the scene to toggle gizmos on Local / World view" },
        };

        public static int Revision { get; private set; }

        public static void Init(VisualElement root)
        {
            holder = root.Q<VisualElement>("modular-shortcuts-holder");

            increaseRadius = new ShortcutData("Increase Size", KeyCode.Equals);
            ShowShortcut(increaseRadius);
            decreaseRadius = new ShortcutData("Decrease Size", KeyCode.Minus);
            ShowShortcut(decreaseRadius);

            rotateRight = new ShortcutData("Rotate Right", KeyCode.Period);
            ShowShortcut(rotateRight, true);
            rotateLeft = new ShortcutData("Rotate Left", KeyCode.Comma);
            ShowShortcut(rotateLeft);

            randomRotation = new ShortcutData("Random Rotation", KeyCode.M);
            ShowShortcut(randomRotation);

            randomScale = new ShortcutData("Random Scale", KeyCode.N);
            ShowShortcut(randomScale);

            nextPrefab = new ShortcutData("Next Prefab", KeyCode.Q);
            ShowShortcut(nextPrefab, true);

            previousPrefab = new ShortcutData("Previous Prefab", KeyCode.E);
            ShowShortcut(previousPrefab);

            // FREE TRANSFORM -----------------------

            freeRotation = new ShortcutData("Free Rotation", KeyCode.R);
            ShowShortcut(freeRotation, false, "Allows you to free rotate your object in precision mode");

            freePosition = new ShortcutData("Free Offset", KeyCode.T);
            ShowShortcut(freePosition, false, "Allows you to free change the offset position of your object in precision mode");

            freeScale = new ShortcutData("Free Scale", KeyCode.G);
            ShowShortcut(freeScale, false, "Allows you to free change the scale of your object in precision mode");

            // TERRAIN FIT --------------------------

            terrainFitOffset = new ShortcutData("Terrain Fit Offset", KeyCode.H);
            ShowShortcut(terrainFitOffset, false, "While using terrain fit, allows you to change the  offset of the terrain with the mouse");

            // FREE TRANSFORM -----------------------

            nextPivot = new ShortcutData("Next Pivot", KeyCode.Alpha3);
            ShowShortcut(nextPivot, true, "In precision mode, go to the next pivot of the object");

            previousPivot = new ShortcutData("Previous Pivot", KeyCode.Alpha1);
            ShowShortcut(previousPivot, false, "In precision mode, go to the previous pivot of the object");

            normalizeSize = new ShortcutData("Normalize Size", KeyCode.L);
            ShowShortcut(normalizeSize, true, "Set the object size to 1,1,1");

            changeMode = new ShortcutData("Change Mode", KeyCode.B);
            ShowShortcut(changeMode);

            multiModeShortcut = new ShortcutData("Multi Mode", KeyCode.U);
            ShowShortcut(multiModeShortcut, false, "Switch directly to Multiple placement mode");

            precisionModeShortcut = new ShortcutData("Precision Mode", KeyCode.P);
            ShowShortcut(precisionModeShortcut, false, "Switch directly to Precision placement mode");

            eraserModeShortcut = new ShortcutData("Eraser Mode", KeyCode.I);
            ShowShortcut(eraserModeShortcut, false, "Switch directly to Eraser mode");

            editModeShortcut = new ShortcutData("Edit Mode", KeyCode.O);
            ShowShortcut(editModeShortcut, false, "Switch directly to Edit mode (realign placed objects to the ground)");

            exitTool = new ShortcutData("Exit Tool", KeyCode.Escape);
            ShowShortcut(exitTool);

            rotationXShortcut = new ShortcutData("Rotate X with ScrollWheel", KeyCode.X);
            ShowShortcut(rotationXShortcut, true);

            rotationYShortcut = new ShortcutData("Rotate Y with ScrollWheel", KeyCode.Y);
            ShowShortcut(rotationYShortcut);

            rotationZShortcut = new ShortcutData("Rotate Z with ScrollWheel", KeyCode.Z);
            ShowShortcut(rotationZShortcut);

            changeScaleShortcut = new ShortcutData("Terrain Fit Offset with Mouse", KeyCode.C);
            ShowShortcut(changeScaleShortcut, true);

            yDisplacementShortcut = new ShortcutData("Y Offset with ScrollWheel", KeyCode.V);
            ShowShortcut(yDisplacementShortcut);

            root.Q<Button>("reset-shortcuts").RegisterCallback<ClickEvent>(ResetShortcuts);
            root.Q<Button>("keycode-button").RegisterCallback<ClickEvent>(OpenKeycodeDoc);
        }

        private static void ShowShortcut(ShortcutData data, bool addSpace = false, string tooltip = null)
        {
            allShortCuts ??= new List<ShortcutData>();
            allShortCuts.Add(data);

            VisualElement newShortcutUI = new() { style = { flexDirection = FlexDirection.Row, marginTop = addSpace ? 5 : 0 } };
            if (!string.IsNullOrEmpty(tooltip)) newShortcutUI.tooltip = tooltip;

            Label shortcutName = new(data.shortCutName) { style = { width = new StyleLength(new Length(180, LengthUnit.Pixel)), marginLeft = new StyleLength(new Length(3, LengthUnit.Pixel)) } };
            newShortcutUI.Add(shortcutName);

            DefaultEnumField keycodeField = new() { style = { flexGrow = 1 } };

            data.shortCutField = keycodeField;
            keycodeField.Init(data.GetSavedShortcut());
            keycodeField.RegisterValueChangedCallback(e => OnShortcutEnumChanged(data, keycodeField, e));
            newShortcutUI.Add(keycodeField);

            //Button Get Key
            Label getKeyButton = new()
            {
                text = TapKeyText,
                style =
                {
                    backgroundColor = new StyleColor(new Color(0.4039216f, 0.4039216f, 0.4039216f, .5f)),
                    borderBottomLeftRadius = new StyleLength(new Length(3f, LengthUnit.Pixel)),
                    borderTopLeftRadius = new StyleLength(new Length(3f, LengthUnit.Pixel)),
                    borderBottomRightRadius = new StyleLength(new Length(3f, LengthUnit.Pixel)),
                    borderTopRightRadius = new StyleLength(new Length(3f, LengthUnit.Pixel)),
                    paddingRight = new StyleLength(new Length(3f, LengthUnit.Pixel)),
                    paddingLeft = new StyleLength(new Length(3f, LengthUnit.Pixel)),
                    fontSize = 12,
                    marginBottom = 1,
                    marginTop = 1
                }
            };

            getKeyButton.SetBorderColor(new Color(0.1294118f, 0.1294118f, 0.1294118f, 0.5f), 1f);

            getKeyButton.RegisterCallback<ClickEvent>(e => OnAssignKeyButton(data, e));

            newShortcutUI.Add(getKeyButton);
            newShortcutUI.ChangeColorOnHover(new Color(1, 1, 1, .3f));

            holder.Add(newShortcutUI);
        }

        private static void OnAssignKeyButton(ShortcutData data, ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PB_ModularShortcuts)}] On assign key button for {data.shortCutName}");
#endif
            Label pressedButton = (Label)evt.target;

            if (selectedButton != null)
            {
                if (pressedButton == selectedButton)
                {
                    Dispose();
                    return;
                }

                selectedButton.text = TapKeyText;
            }

            selectedButton = pressedButton;
            selectedData1 = data;
            selectedButton.text = "Waiting For Input...";
        }

        private static void OnShortcutEnumChanged(ShortcutData data, DefaultEnumField keycodeField, ChangeEvent<Enum> changeEvent)
        {
            KeyCode keyCode = (KeyCode)keycodeField.value;
            string key = KeyStart + data.shortCutName;

#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PB_ModularShortcuts)}] Changed shortcut {data.shortCutName} | new value {keyCode} | key = {key} ");
#endif
            Dispose();

            //Check if it can use
            if (cautionShortcuts.TryGetValue(keyCode, out string shortcut))
            {
                DisplayError($"Cannot use shortcut {keyCode.ToString()}: {shortcut}");
                Fallback();
                return;
            }

            //Find same shortcut
            foreach (ShortcutData allShortCut in allShortCuts)
            {
                if (allShortCut == data) continue;
                if ((KeyCode)allShortCut.shortCutField.value != keyCode) continue;

                DisplayError($"Shortcut Conflict! This shortcut \"{keyCode}\" is already being used by shortcut \"{allShortCut.shortCutName}\". Please select another one");
                Fallback();
                return;
            }

            EditorPrefs.SetInt(key, (int)keyCode);
            Revision++;
            instance?.RefreshShortcutUI();

            void Fallback()
            {
                KeyCode oldValue = (KeyCode)changeEvent.previousValue;
                keycodeField.SetValueWithoutNotify(oldValue);
            }
        }

        public static void Dispose()
        {
            if (selectedButton != null) selectedButton.text = TapKeyText;
            selectedData1 = null;
            selectedButton = null;
        }

        private static void OpenKeycodeDoc(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log("Clicked on open keycode docs");
#endif
            Application.OpenURL("https://docs.unity3d.com/ScriptReference/KeyCode.html");
        }

        private static void ResetShortcuts(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log("Clicked to reset shortcuts");
#endif

            bool r = EditorUtility.DisplayDialog("Prefab Brush - Reset Shortcuts", "Are you sure you want to reset all shortcuts? This action cannot be undone.", "Ok", "Cancel");

            if (!r) return;

            Dispose();

            foreach (ShortcutData data in allShortCuts) data.ResetShortcut();

            Revision++;
            instance?.RefreshShortcutUI();
        }

        public static void UpdateAssignKey()
        {
            if (selectedData1 == null) return;
            KeyCode key = Event.current.keyCode;
            if (key == KeyCode.None) return;

            selectedData1.shortCutField.value = key;
            Dispose();
        }

        public class ShortcutData
        {
            private readonly KeyCode _defaultShortcut;
            public readonly string shortCutName;
            public DefaultEnumField shortCutField;

            public ShortcutData(string shortCutName, KeyCode shortCut)
            {
                _defaultShortcut = shortCut;

                this.shortCutName = shortCutName;
            }

            private string EditorPrefsKey => KeyStart + shortCutName;

            public KeyCode GetSavedShortcut()
            {
                return (KeyCode)EditorPrefs.GetInt(EditorPrefsKey, (int)_defaultShortcut);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool IsShortcut()
            {
                return IsShortcut(Event.current.keyCode);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool IsShortcut(KeyCode code)
            {
                return (KeyCode)shortCutField.value == code && code != KeyCode.None;
            }

            public void ResetShortcut()
            {
                EditorPrefs.DeleteKey(EditorPrefsKey);
                shortCutField.SetValueWithoutNotify(_defaultShortcut);
            }

            public string GetKeyText()
            {
                KeyCode value = (KeyCode)shortCutField.value;
                switch (value)
                {
                    case KeyCode.Escape: return "esc";
                    case KeyCode.Plus: return "+";
                    case KeyCode.Minus: return "-";
                    case KeyCode.Greater: return ">";
                    case KeyCode.Less: return "<";
                    case KeyCode.Backslash: return @"\";
                    case KeyCode.Dollar: return "$";
                    case KeyCode.Hash: return "#";
                    case KeyCode.DoubleQuote: return @"""";
                    case KeyCode.Question: return "?";
                    case KeyCode.Equals: return "=";
                    case KeyCode.Period: return ".";
                    case KeyCode.Comma: return ",";
                }

                string SplitCamelCase(string input)
                {
                    return Regex.Replace(input, "([A-Z])", " $1", RegexOptions.Compiled).Trim();
                }

                return SplitCamelCase(value.ToString());
            }
        }
    }

    public static class PB_FolderUtils
    {
        public static string GetSelectedPathOrFallback()
        {
            string path = "";
            foreach (Object obj in Selection.GetFiltered(typeof(Object), SelectionMode.Assets))
            {
                path = AssetDatabase.GetAssetPath(obj);
                bool fileExists = File.Exists(path);
                bool isNull = string.IsNullOrEmpty(path);
#if HARPIA_DEBUG
                Debug.Log($"[{nameof(PB_FolderUtils)}] Found path {path}| fileExists {fileExists} | isNull {isNull} | Obj {obj.name}");
#endif
                if (isNull || !fileExists) continue;
                path = Path.GetDirectoryName(path);
                break;
            }

            return path;
        }

        public static void ShowFolder(string path)
        {
            EditorUtility.FocusProjectWindow();

            Object folder = AssetDatabase.LoadAssetAtPath(path, typeof(object));

            if (folder == null)
            {
                Debug.Log($"{DebugLogStart} Could not find folder: {path}");
                return;
            }

            Type pt = Type.GetType("UnityEditor.ProjectBrowser,UnityEditor");
            object ins = pt.GetField("s_LastInteractedProjectBrowser", BindingFlags.Static | BindingFlags.Public).GetValue(null);
            MethodInfo showDirMeth = pt.GetMethod("ShowFolderContents", BindingFlags.NonPublic | BindingFlags.Instance);
            Object obj = AssetDatabase.LoadAssetAtPath(path, typeof(Object));

            if (obj == null)
            {
                Debug.LogError("[Prefab Brush] Could not find any folder tab");
                return;
            }

            try
            {
                //ShowFolderContents takes an int InstanceID up to Unity 6.3 and an EntityId from 6.4 on.
                //Invoke does no numeric conversion, so the boxed argument has to match the reflected parameter type exactly.
                ulong id = GetObjectID(obj);
#if UNITY_6000_4_OR_NEWER
                object idArg;
                if (showDirMeth.GetParameters()[0].ParameterType == typeof(EntityId)) idArg = EntityId.FromULong(id);
                else idArg = (int) id;
#else
                object idArg = (int) id;
#endif
                showDirMeth.Invoke(ins, new object[] { idArg, true });
            }
            catch (ArgumentException e)
            {
#if HARPIA_DEBUG
                Debug.LogError($"[Prefab Brush] Error ArgumentException .{e.Message}");
#endif
            }
            catch (Exception e2)
            {
#if HARPIA_DEBUG
                Debug.LogError($"[Prefab Brush] Error Exception .{e2.Message}");
#endif
            }
        }

        public static bool HasAnyPrefab(string selectedFolder)
        {
            string[] assets = AssetDatabase.FindAssets("t:Prefab", new[] { selectedFolder });
            return assets.Length > 0;
        }

        public static List<GameObject> GetPrefabs(string selectedFolder)
        {
            if (string.IsNullOrEmpty(selectedFolder)) return new List<GameObject>();

            string[] assets = AssetDatabase.FindAssets("t:Prefab", new[] { selectedFolder });

            List<GameObject> objects = new();

            foreach (string s in assets)
            {
                if (string.IsNullOrEmpty(s)) continue;
                string path = AssetDatabase.GUIDToAssetPath(s);
                GameObject obj = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (obj == null) continue;
                objects.Add(obj);
            }

            return objects;
        }
    }

    public static class PB_SnappingManager
    {
        public enum SnapModeEnum
        {
            None,
            Grid_Snapping,
            Vertex_Snapping
        }

        private static Color GridColor => instance.advancedSettings.gridColor.value;

        public static void Init(VisualElement root, SerializedObject obj)
        {
            _snapModeDropdown = root.Q<DefaultEnumField>("snap-mode-dropdown");
            _snapModeDropdown.Init(SnapModeEnum.None);
            _snapModeDropdown.BindProperty(obj.FindProperty(PrefabBrushTemplate.SnapMode));
            _snapModeDropdown.RegisterValueChangedCallback(OnSnapModeChanged);

            _grid = new PbGridManager(root);

            //Vertex snapping stuff
            _vertexSnappingSection = root.Q<VisualElement>("vertex-snapping-section");

            //Note: don't assign default values to these bound fields here, it would overwrite
            //the temporary template on every domain reload. Defaults (-1) come from the template fields.
            _vertexSnappingLayersField = _vertexSnappingSection.Find<LayerMaskField>("vertex-snapping-layer-mask", PrefabBrushTemplate.VertexSnapLayerMask);
            _vertexSnappingLayersField.RegisterValueChangedCallback(OnVertexSnappingLayerMaskChanged);

            _vertexSnappingTags = _vertexSnappingSection.Find<MaskField>("vertex-snapping-tag-mask", PrefabBrushTemplate.VertexSnapTagMask);
            _vertexSnappingTags.RegisterValueChangedCallback(OnVertexSnappingTagMaskChanged);
            _vertexSnappingTags.choices = PrefabBrushTool.GetTagsChoices();

            _vertexSnapMinDistance = root.Find<FloatField>("vertex-snapping-snap-distance", PrefabBrushTemplate.VertexSnapDistance);
            _vertexSnapMinDistance.SetMinValue(0.0001f);
            _vertexSnapMinDistance.RegisterFocusEvents_PB();
        }

        private static void OnVertexSnappingTagMaskChanged(ChangeEvent<int> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PB_SnappingManager)}] Vertex snapping tag mask changed");
#endif
            PbVertexFinder.Dispose();
            PB_MeshBatcher.Dispose();
        }

        private static void OnVertexSnappingLayerMaskChanged(ChangeEvent<int> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PB_SnappingManager)}] Vertex snapping layer mask changed");
#endif
            PbVertexFinder.Dispose();
        }

        private static void OnSnapModeChanged(ChangeEvent<Enum> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PB_SnappingManager)}] Snap mode changed");
#endif
            UpdateUI();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool CanUseGrid()
        {
            return instance.GetPaintMode() is not (PaintMode.Eraser or PaintMode.Edit);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector3 GetGridOffsetVector()
        {
            return _grid.GetGridOffsetVector();
        }

        public static void DrawGrid(RaycastHit hitInfo, bool forceDraw)
        {
            _grid.DrawGrid(hitInfo, forceDraw, CanUseGrid(), IsUsingGridSnap());
        }

        public static void UpdateUI()
        {
            bool canUseGrid = CanUseGrid();
            bool isUsingGrid = IsUsingGridSnap();
            bool isUsingVertex = IsUsingVertexSnap();

            //UI
            _grid.UpdateUI(canUseGrid, isUsingGrid);
            _vertexSnappingSection.SetActive(isUsingVertex);
        }

        public static bool IsUsingVertexSnap()
        {
            return GetSnapMode() == SnapModeEnum.Vertex_Snapping;
        }

        public static void LoadTemplate(PrefabBrushTemplate lastLoadedTemplate)
        {
            _snapModeDropdown.value = lastLoadedTemplate.snapMode;
            _vertexSnappingTags.value = lastLoadedTemplate.vertexSnapTagMask;
            _vertexSnappingLayersField.value = lastLoadedTemplate.vertexSnapLayerMask;
            _vertexSnapMinDistance.value = lastLoadedTemplate.vertexSnapDistance;

            _grid.LoadTemplate(lastLoadedTemplate);
        }

        public static Vector3 TryToGetPositionOnGrid(Vector3 refPos)
        {
            if (!IsUsingGridSnap()) return refPos;

            return _grid.GetPointOnGrid(refPos, true, true);
        }

        public static bool IsUsingGridSnap()
        {
            return GetSnapMode() == SnapModeEnum.Grid_Snapping;
        }

        private static SnapModeEnum GetSnapMode()
        {
            return (SnapModeEnum)_snapModeDropdown.value;
        }

        public static bool IsAnyVertexClose(Vector3 hitPoint, Ray r, out Vector3 result)
        {
            bool find = PbVertexFinder.GetClosestVertex(hitPoint, _vertexSnapMinDistance.value, r, PB_MeshBatcher.BatchForVertex(), Matrix4x4.identity, out result);
            return find;
        }

        public static List<string> GetAllowedTags()
        {
            return _vertexSnappingTags.GetSelectedChoices();
        }

#pragma warning disable UDR0001

        private static Vector3 _gridPos;
        private static DefaultEnumField _snapModeDropdown;
        public static LayerMaskField _vertexSnappingLayersField;
        public static MaskField _vertexSnappingTags;

        private static VisualElement _vertexSnappingSection;
        public static FloatField _vertexSnapMinDistance;
        private static List<Vector3> _currentGridPoints;
        internal static PbGridManager _grid;
#pragma warning restore UDR0001
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PB_FakePlaneManger
    {
        private static Toggle fakePlaneNoRaycastToggle;
        public static FloatField fakePlaneYPosField;
        private static Plane _planeYZero;
        private static float _lastPlaneProsY = float.NegativeInfinity;
        private static Toggle _closestSurfaceToggle;

        private static void OnFakePlaneToggle(ChangeEvent<bool> evt)
        {
            bool v = fakePlaneNoRaycastToggle.value;
            fakePlaneYPosField.SetActive(v);
            _closestSurfaceToggle.SetActive(v);
        }

        public static void Init(VisualElement root)
        {
            VisualElement parent = root.Q<VisualElement>("fake-plane-section");

            fakePlaneNoRaycastToggle = parent.Find<Toggle>("no-hit-y-pos-toggle", PrefabBrushTemplate.UseFakePlaneIfNoHit);
            fakePlaneYPosField = parent.Find<FloatField>("fake-plane-y-pos", PrefabBrushTemplate.FakePlaneYPosition);

            fakePlaneYPosField.SetValueWithoutNotify(0);
            fakePlaneYPosField.RegisterFocusEvents_PB();

            _closestSurfaceToggle = root.Find<Toggle>("fake-plane-prio", PrefabBrushTemplate.FakePlanePriority);

            fakePlaneNoRaycastToggle.RegisterValueChangedCallback(OnFakePlaneToggle);
            OnFakePlaneToggle(null);
        }

        public static void UpdateUI()
        {
            bool v = fakePlaneNoRaycastToggle.value;
            fakePlaneYPosField.SetActive(v);
            _closestSurfaceToggle.SetActive(v);
        }

        private static Plane GetFakePlane()
        {
            //if (Math.Abs(_lastPlaneProsY - fakePlaneYPosField.value) < .00001f) return _planeYZero;
            _lastPlaneProsY = fakePlaneYPosField.value;
            Vector3 planeCenter = new(0, _lastPlaneProsY, 0);
            _planeYZero = new Plane(Vector3.up, planeCenter);
            return _planeYZero;
        }

        public static bool Raycast(Ray ray, out float distance, out RaycastHit hitInfo)
        {
            hitInfo = new RaycastHit();
            distance = -1;
            if (!fakePlaneNoRaycastToggle.value) return false;

            Plane planeYZero = GetFakePlane();
            bool hit = planeYZero.Raycast(ray, out distance);
            if (!hit) return false;

            hitInfo.point = ray.GetPoint(distance);
            hitInfo.normal = planeYZero.normal;
            return true;
        }

        public static bool IsUsingFakePlane()
        {
            return fakePlaneNoRaycastToggle.value;
        }

        public static void DrawFakePlane()
        {
            Camera sceneCamera = instance.sceneCamera;
            RaycastMode raycastMode = instance.GetRaycastMode();
            LayerMaskField layerMaskField = instance.layerMaskField;

            RaycastHit hitInfo = PrefabBrushTool.GetCenterRay(sceneCamera, raycastMode, layerMaskField.value);

            bool hit = hitInfo.point.x != float.MaxValue;
            if (!hit) return;

            Vector3 center = hitInfo.point;
            const float size = 20;
            float yPos = fakePlaneYPosField.value;

            Vector3[] rectVertices = { new(center.x - size, yPos, center.z - size), new(center.x + size, yPos, center.z - size), new(center.x + size, yPos, center.z + size), new(center.x - size, yPos, center.z + size) };

            Color faceColor = new(1f, 1f, 1f, 0.3f);
            Handles.zTest = CompareFunction.Less;
            Handles.DrawSolidRectangleWithOutline(rectVertices, faceColor, Color.red);
        }

        public static Vector3 RaycastIntoY0(Ray ray)
        {
            //crete a fake plane at y 0
            Plane plane = new(Vector3.up, Vector3.zero);
            if (!plane.Raycast(ray, out float f)) return Vector3.zero;
            return ray.GetPoint(f);
        }

        private static bool CheckForClosestHit()
        {
            if (!fakePlaneNoRaycastToggle.value) return false;
            return _closestSurfaceToggle.value;
        }

        /// <returns>True when the out plane hit should be used</returns>
        public static bool TestClosesPosition(Ray r, RaycastHit inHit, out RaycastHit outHit)
        {
            outHit = inHit;
            if (!CheckForClosestHit()) return false;

            float originalDistance = inHit.distance;

            //Test plane hit
            bool planeHit = Raycast(r, out float distance, out RaycastHit planeHitInfo);
            if (!planeHit) return false;

            if (originalDistance < distance) return false;
            outHit = planeHitInfo;
            return true;
        }
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PB_ThumbnailGenerator
    {
        private const int minPreviewSize = 256;

        private const string CacheEnabledPrefsKey = "PB-cache-thumbnails";

        public static Texture2D _defaultThumbPrefabUnity;

        private static Queue<ThumbnailRequestModel> loadQueue = new();
        private static Dictionary<GameObject, Texture2D> _thumbnails = new();
        private static readonly HashSet<Texture2D> _ownedTextures = new();
        private static ThumbnailRequestModel currentLoading;
        private static ulong _instanceID;
        private static Texture2D currentTex;
        private static bool _isRunningUpdate;
        private static string _cacheFolderPath;

        //When disabled, thumbnails are still generated on demand but never read from or written
        //to the disk cache.
        public static bool CacheThumbnailsEnabled
        {
            get => EditorPrefs.GetBool(CacheEnabledPrefsKey, true);
            set => EditorPrefs.SetBool(CacheEnabledPrefsKey, value);
        }

        //Thumbnails are cached as PNGs inside the project's Library folder, so they survive
        //domain reloads and editor restarts without polluting the Assets folder.
        private static string GetCacheFolder()
        {
            if (string.IsNullOrEmpty(_cacheFolderPath))
                _cacheFolderPath = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "Library", "PrefabBrushThumbnails");
            return _cacheFolderPath;
        }

        //Opens the thumbnails cache folder in the OS file explorer, creating it if needed.
        public static void OpenCacheFolder()
        {
            try
            {
                string folder = GetCacheFolder();
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                EditorUtility.RevealInFinder(folder);
            }
            catch (Exception e)
            {
                Debug.LogError($"{DebugLogStart} Could not open the thumbnails cache folder: {e.Message}");
            }
        }

        public static long GetCacheFolderSizeBytes()
        {
            try
            {
                string folder = GetCacheFolder();
                if (!Directory.Exists(folder)) return 0;

                long total = 0;
                foreach (string file in Directory.GetFiles(folder, "*.png")) total += new FileInfo(file).Length;
                return total;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        //Human readable cache size (e.g. "12.3 MB").
        public static string GetCacheFolderSizeReadable()
        {
            long bytes = GetCacheFolderSizeBytes();
            if (bytes <= 0) return "0 KB";

            string[] units = { "B", "KB", "MB", "GB" };
            double size = bytes;
            int unit = 0;
            while (size >= 1024 && unit < units.Length - 1)
            {
                size /= 1024;
                unit++;
            }

            return $"{size:0.#} {units[unit]}";
        }

        public static void Init()
        {
            _thumbnails ??= new Dictionary<GameObject, Texture2D>();
            loadQueue ??= new Queue<ThumbnailRequestModel>();

            if (_defaultThumbPrefabUnity != null) return;
            _defaultThumbPrefabUnity = AssetPreview.GetMiniTypeThumbnail(typeof(GameObject));
        }

        public static void Dispose()
        {
            _isRunningUpdate = false;
            loadQueue?.Clear();
            currentLoading = null;
        }

        public static bool OwnsTexture(Texture2D tex)
        {
            return tex != null && _ownedTextures.Contains(tex);
        }

        public static void ClearThumbnailsCache()
        {
            //Stop any pending generation
            loadQueue?.Clear();
            currentLoading = null;

            //Memory cache
            foreach (Texture2D tex in _ownedTextures)
                if (tex != null)
                    Object.DestroyImmediate(tex);

            _ownedTextures.Clear();
            _thumbnails.Clear();

            //Disk cache
            int deletedCount = 0;
            try
            {
                string folder = GetCacheFolder();
                if (Directory.Exists(folder))
                {
                    deletedCount = Directory.GetFiles(folder, "*.png").Length;
                    Directory.Delete(folder, true);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"{DebugLogStart} Could not delete the thumbnails cache folder: {e.Message}");
            }

            //Regenerate the thumbnails of the prefabs currently on the UI
            if (instance != null && instance._temporaryTemplate != null && instance.currentPrefabs != null)
                foreach (PbPrefabUI prefab in instance.currentPrefabs)
                {
                    prefab.loadedIcon = null;
                    if (!prefab.IsOnUI()) continue;
                    prefab.SetThumbnail(_defaultThumbPrefabUnity, false);
                    GenerateThumbnail(prefab);
                }

            Debug.Log($"{DebugLogStart} Thumbnails cache cleared - {deletedCount} file(s) deleted");
        }

        public static void InvalidateThumbnail(GameObject go)
        {
            if (go == null) return;

            //Remove from the memory cache. The texture itself is intentionally not destroyed,
            //another prefab card may still be displaying it.
            _thumbnails.Remove(go);

            //Remove from the disk cache
            try
            {
                string file = GetCacheFilePath(go);
                if (file != null && File.Exists(file)) File.Delete(file);
            }
            catch (Exception)
            {
                // ignored
            }
        }

        private static string GetCacheFilePath(GameObject go)
        {
            string assetPath = AssetDatabase.GetAssetPath(go);
            if (string.IsNullOrEmpty(assetPath)) return null;

            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid)) return null;

            return Path.Combine(GetCacheFolder(), guid + ".png");
        }

        private static Texture2D TryLoadFromDisk(GameObject go)
        {
            if (!CacheThumbnailsEnabled) return null;

            try
            {
                string file = GetCacheFilePath(go);
                if (file == null || !File.Exists(file)) return null;

                //Regenerate if the prefab changed after the thumbnail was cached
                string assetPath = AssetDatabase.GetAssetPath(go);
                if (File.GetLastWriteTimeUtc(file) < File.GetLastWriteTimeUtc(assetPath)) return null;

                byte[] bytes = File.ReadAllBytes(file);
                Texture2D tex = new(2, 2) { hideFlags = HideFlags.HideAndDontSave };
                if (!tex.LoadImage(bytes))
                {
                    Object.DestroyImmediate(tex);
                    return null;
                }

                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void SaveToDisk(GameObject go, Texture2D readableTex)
        {
            if (!CacheThumbnailsEnabled) return;

            try
            {
                string file = GetCacheFilePath(go);
                if (file == null) return;

                Directory.CreateDirectory(GetCacheFolder());
                File.WriteAllBytes(file, readableTex.EncodeToPNG());
            }
            catch (Exception)
            {
                // ignored - a cache write failure should never break the tool
            }
        }

        //The texture returned by AssetPreview can be evicted by Unity at any time,
        //so we keep our own readable copy (also needed for the PNG disk cache).
        private static Texture2D CreateReadableCopy(Texture2D source)
        {
            RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;

            Texture2D copy = new(source.width, source.height) { hideFlags = HideFlags.HideAndDontSave };
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            copy.Apply();

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            return copy;
        }

        private static void CacheThumbnail(GameObject go, Texture2D tex)
        {
            _thumbnails.Remove(go);
            _thumbnails.Add(go, tex);
            _ownedTextures.Add(tex);
        }

        public static void OnUpdate()
        {
            //Nothing to load
            if (loadQueue.Count == 0 && currentLoading == null)
            {
                Dispose();
                return;
            }

            if (currentLoading != null)
            {
                if (currentLoading.go == null)
                {
                    ClearUpdate();
                    return;
                }

                //GetAssetPreview returns null while the preview is still rendering,
                //so keep asking until it's ready
                if (currentTex == null) currentTex = AssetPreview.GetAssetPreview(currentLoading.go);

                if (currentTex == null)
                {
                    //Still rendering
                    //The int overload of IsLoadingAssetPreview is obsolete from Unity 6.4 on.
#if UNITY_6000_4_OR_NEWER
                    if (AssetPreview.IsLoadingAssetPreview(currentLoading.go.GetEntityId())) return;
#else
                    if (AssetPreview.IsLoadingAssetPreview((int)_instanceID)) return;
#endif

                    //Finished but no preview available

                    ClearUpdate();
                    return;
                }

                //Loaded successfully
                Texture2D copy = CreateReadableCopy(currentTex);
                CacheThumbnail(currentLoading.go, copy);
                SaveToDisk(currentLoading.go, copy);

                //Set the thumbnail
                currentLoading.ui.SetThumbnail(copy, true);

                ClearUpdate();
                return;
            }

            //Get The next item in the queue
            currentLoading = loadQueue.Dequeue();
            if (currentLoading == null || currentLoading.go == null || (_thumbnails.ContainsKey(currentLoading.go) && _thumbnails[currentLoading.go] != null))
            {
                ClearUpdate();
                return;
            }

            //Get the instance id of the current gameobject
            _thumbnails.Remove(currentLoading.go);
            _instanceID = GetObjectID(currentLoading.go);

            //Start the loading of the asset preview
            currentTex = AssetPreview.GetAssetPreview(currentLoading.go);
            return;

            void ClearUpdate()
            {
                currentLoading = null;
                _instanceID = 0;
                currentTex = null;
            }
        }

        public static void GenerateThumbnail(PbPrefabUI ui)
        {
            GameObject go = ui.prefabToPaint;
            if (go == null) return;

            //Already Loaded
            if (_thumbnails.TryGetValue(go, out Texture2D cached) && cached != null)
            {
                ui.SetThumbnail(cached, true);
                return;
            }

            //Disk cache - instant, survives domain reloads and editor restarts
            Texture2D fromDisk = TryLoadFromDisk(go);
            if (fromDisk != null)
            {
                CacheThumbnail(go, fromDisk);
                ui.SetThumbnail(fromDisk, true);
                return;
            }

            //Is Loading
            foreach (ThumbnailRequestModel request in loadQueue)
                if (request.go == go)
                    return;

            _thumbnails.Remove(go);
            loadQueue.Enqueue(new ThumbnailRequestModel { go = go, ui = ui });

            int size = Mathf.Max(minPreviewSize, _thumbnails.Count + 1);
            AssetPreview.SetPreviewTextureCacheSize(size);

#if HARPIA_DEBUG
//            Debug.Log($"[{nameof(PB_ThumbnailGenerator)}] Loading Thumbnail {go.name} | Queue size {_thumbnails.Count}");
#endif

            if (_isRunningUpdate) return;
            _isRunningUpdate = true;
        }

        private class ThumbnailRequestModel
        {
            public GameObject go;
            public PbPrefabUI ui;
        }
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    internal class PB_Review
    {
        private const string CounterPrefsKey = "PrefabBrush-ReviewCounter";
        private const int UnlockActionsCount = 45;
        private const int MaxUnlockActionsCount = UnlockActionsCount + 12; //After this number of actions, the review button will no longer be shown
        private const string ReviewLink = "https://assetstore.unity.com/packages/tools/utilities/prefab-brush-easy-object-placement-tool-level-designer-260560?clickref=1101lCdKqaSD&utm_source=partnerize&utm_medium=affiliate&utm_campaign=unity_affiliate#reviews";
        private readonly Button reviewButton;

        public PB_Review(VisualElement root)
        {
            reviewButton = root.Q<Button>("btn-review");
            int counter = EditorPrefs.GetInt(CounterPrefsKey, 0);
            bool enabled = counter <= MaxUnlockActionsCount && counter >= UnlockActionsCount;
            reviewButton.style.display = enabled ? DisplayStyle.Flex : DisplayStyle.None;
            reviewButton.clicked += OpenReviewLink;

            //Add a context menu to hide
            reviewButton.RegisterCallback<ContextClickEvent>(evt =>
            {
                GenericMenu menu = new();
                menu.AddItem(new GUIContent("Hide Review Button"), false, () =>
                {
                    reviewButton.style.display = DisplayStyle.None;
                    EditorPrefs.SetInt(CounterPrefsKey, MaxUnlockActionsCount + 1);
                });
                menu.ShowAsContext();
                evt.StopPropagation();
            });
        }

        internal static void OpenReviewLink()
        {
            Application.OpenURL(ReviewLink);
        }

        public void IncrementUseCount()
        {
            int count = EditorPrefs.GetInt(CounterPrefsKey, 0);
            count++;
            EditorPrefs.SetInt(CounterPrefsKey, count);
            if (count < UnlockActionsCount) return;

            bool enabled = count <= MaxUnlockActionsCount;

            if (reviewButton != null)
                reviewButton.style.display = enabled ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}