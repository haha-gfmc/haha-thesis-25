using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0005:Domain Reload Analyzer")]
    public class PbWarnings
    {
        public enum WarningType
        {
            MissingColliderOnTerrain,
            ColliderOnTerrainDisabled,
            MeshRaycastWithTerrain,
            NoSceneView,
            NoPrefabsAdded,
            RaycastLayerNone,
            RaycastLayerNoneDelete,
            TagsNone,
            NoPrefabSelected,
            NoParentSelected,
            NoPhysicsCompatiblePrefab
        }

        private const string WarningPrefsKey = "PB_Warning_";

        //Keyed by (type, reference) so a warning type can show for multiple objects
        private readonly Dictionary<(WarningType type, Object reference), VisualElement> _shownWarnings;
        private readonly VisualElement _warningsContainer;
        private readonly VisualElement _warningsSection;

        public PbWarnings(VisualElement root)
        {
            _shownWarnings = new Dictionary<(WarningType, Object), VisualElement>();
            _warningsSection = root.Q<VisualElement>("warnings-section");
            _warningsContainer = _warningsSection?.Q<VisualElement>("warnings-holder") ?? _warningsSection;

            //The GUI may not be built yet (e.g. window focused during/right after play mode)
            if (_warningsContainer == null) return;

            _warningsSection.style.display = DisplayStyle.None;
        }

        private void ClearAll()
        {
            _shownWarnings.Clear();
            if (_warningsContainer == null) return;
            _warningsContainer.Clear();
            _warningsSection.SetActive(false);
            ScheduleLayoutRefresh();
        }

        private bool CanShowWarning(WarningType t)
        {
            return EditorPrefs.GetBool(WarningPrefsKey + t, true);
        }

        private void SetWarningVisibility(WarningType t, bool isVisible)
        {
            EditorPrefs.SetBool(WarningPrefsKey + t, isVisible);
        }

        /// <summary>
        ///     Re-enables all warnings previously hidden via "Hide Forever".
        /// </summary>
        public static void ResetHiddenWarnings()
        {
            foreach (object t in Enum.GetValues(typeof(WarningType))) EditorPrefs.DeleteKey(WarningPrefsKey + t);

            PrefabBrush.instance?._warningManager?.RefreshWarnings();
        }

        private void RemoveRow((WarningType type, Object reference) key)
        {
            if (!_shownWarnings.TryGetValue(key, out VisualElement row)) return;

            _warningsContainer.Remove(row);
            _shownWarnings.Remove(key);

            if (_shownWarnings.Count == 0)
            {
                ClearAll();
                return;
            }

            ScheduleLayoutRefresh();
        }

        /// <summary>
        ///     Reconciles warnings whose validity depends on Scene View and terrain state.
        ///     This keeps rows accurate when the scene changes outside of the Prefab Brush UI.
        /// </summary>
        public void RefreshWarnings()
        {
            PrefabBrush brush = PrefabBrush.instance;
            if (_warningsContainer == null || brush == null) return;

            SynchronizeWarning(WarningType.NoSceneView, SceneView.lastActiveSceneView == null);

            PrefabBrush.RaycastMode raycastMode = brush.GetRaycastMode();
            bool usesTerrainColliders = raycastMode is PrefabBrush.RaycastMode.Physical_Collider or PrefabBrush.RaycastMode.Both;
            SynchronizeWarning(WarningType.MeshRaycastWithTerrain,
                raycastMode == PrefabBrush.RaycastMode.Mesh && PbTerrainHandler.HasAnyTerrain());

            if (!usesTerrainColliders)
            {
                RemoveWarning(WarningType.MissingColliderOnTerrain);
                RemoveWarning(WarningType.ColliderOnTerrainDisabled);
            }
            else
            {
                PbTerrainHandler.HasTerrainsWithoutCollider(out List<Terrain> terrainsWithoutCollider);
                SynchronizeObjectWarnings(WarningType.MissingColliderOnTerrain, terrainsWithoutCollider);

                PbTerrainHandler.HasTerrainsWithDisabledCollider(out List<Terrain> terrainsWithDisabledCollider);
                SynchronizeObjectWarnings(WarningType.ColliderOnTerrainDisabled, terrainsWithDisabledCollider);
            }

            PrefabBrush.PaintMode paintMode = brush.GetPaintMode();
            bool isPaintMode = paintMode is PrefabBrush.PaintMode.Multiple or PrefabBrush.PaintMode.Precision;

            //This warning is raised when the user tries to start with an empty list. Keep it visible
            //after the start attempt resets the tool to inactive, until prefabs are actually added.
            if (brush.CurrentPrefabsCount > 0) RemoveWarning(WarningType.NoPrefabsAdded);
            SynchronizeWarning(WarningType.RaycastLayerNone,
                isPaintMode && brush.layerMaskField != null && brush.layerMaskField.value == 0);
            SynchronizeWarning(WarningType.TagsNone,
                isPaintMode && brush.tagMaskField != null && brush.tagMaskField.GetSelectedChoices().Count == 0);
            SynchronizeWarning(WarningType.NoParentSelected,
                isPaintMode && brush.GetParentMode() == PrefabBrush.ParentMode.Fixed_Transform &&
                (brush.parentField == null || brush.parentField.value == null));
            SynchronizeWarning(WarningType.NoPrefabSelected,
                PrefabBrushTool.isUsingTool && paintMode == PrefabBrush.PaintMode.Multiple &&
                brush.CurrentPrefabsCount > 0 && !PbPrefabUI.HasAnySelected());
            SynchronizeWarning(WarningType.RaycastLayerNoneDelete,
                paintMode == PrefabBrush.PaintMode.Eraser && PbEraserManager.eraserMask != null && PbEraserManager.eraserMask.value == 0);
            SynchronizeWarning(WarningType.NoPhysicsCompatiblePrefab, PbPhysicsSimulator.ShouldShowNoPhysicsWarning());
        }

        private void SynchronizeWarning(WarningType type, bool shouldShow)
        {
            if (shouldShow) ShowWarning(type, null);
            else RemoveWarning(type);
        }

        private void SynchronizeObjectWarnings(WarningType type, List<Terrain> validReferences)
        {
            HashSet<Object> validObjects = new(validReferences);
            List<(WarningType, Object)> staleKeys = new();

            foreach (KeyValuePair<(WarningType type, Object reference), VisualElement> pair in _shownWarnings)
                if (pair.Key.type == type && !validObjects.Contains(pair.Key.reference))
                    staleKeys.Add(pair.Key);

            foreach ((WarningType, Object) staleKey in staleKeys) RemoveRow(staleKey);
            foreach (Terrain terrain in validReferences) ShowWarning(type, terrain);
        }

        private void ScheduleLayoutRefresh()
        {
            _warningsSection?.schedule.Execute(() => PrefabBrush.instance?.UpdateScrollMarginTop()).ExecuteLater(0);
        }

        public void ShowWarning(WarningType t, Object reference)
        {
            if (_warningsContainer == null) return;
            if (!CanShowWarning(t)) return;

            (WarningType, Object) key = (t, reference);
            if (_shownWarnings.ContainsKey(key)) return;

            VisualElement warningRow = new()
            {
                style =
                {
                    flexDirection = new StyleEnum<FlexDirection>(FlexDirection.Row)
                }
            };

            Image warningIcon = new()
            {
                image = EditorGUIUtility.IconContent("console.warnicon.sml").image,
                pickingMode = PickingMode.Ignore,
                style =
                {
                    width = 16,
                    height = 16,
                    flexShrink = 0,
                    marginLeft = 4,
                    alignSelf = new StyleEnum<Align>(Align.Center)
                }
            };
            warningRow.Add(warningIcon);

            VisualElement labelSection = new()
            {
                style =
                {
                    flexGrow = 1
                }
            };

            // Message
            Label warningLabel = new()
            {
                pickingMode = PickingMode.Ignore,
                style =
                {
                    flexWrap = new StyleEnum<Wrap>(Wrap.Wrap),
                    fontSize = new StyleLength(11),
                    unityFontStyleAndWeight = new StyleEnum<FontStyle>(FontStyle.Italic),
                    flexGrow = 1,
                    unityTextAlign = new StyleEnum<TextAnchor>(TextAnchor.MiddleLeft),
                    paddingLeft = 10,
                    textOverflow = new StyleEnum<TextOverflow>(TextOverflow.Ellipsis),
                    whiteSpace = new StyleEnum<WhiteSpace>(WhiteSpace.Normal),
                    paddingTop = 3,
                    paddingBottom = 3
                }
            };

            labelSection.Add(warningLabel);
            warningRow.Add(labelSection);

            //Button action
            Button actionButton = new()
            {
                style =
                {
                    backgroundColor = new Color(0.55f, 0.42f, 0.07f),
                    color = Color.white
                }
            };
            warningRow.Add(actionButton);

            switch (t)
            {
                case WarningType.MissingColliderOnTerrain:
                    warningLabel.text = $"The terrain ({reference.name}) in the scene is missing a collider.";
                    warningRow.tooltip = "Without a Terrain Collider, brush raycasts can't hit this terrain. Click 'Add Collider' to fix.";
                    actionButton.text = "Add Collider";
                    actionButton.SetActive(true);
                    actionButton.clicked += () =>
                    {
                        if (reference is Terrain terrainMissing && terrainMissing != null)
                        {
                            TerrainCollider newCollider = Undo.AddComponent<TerrainCollider>(terrainMissing.gameObject);
                            newCollider.terrainData = terrainMissing.terrainData;
                            EditorGUIUtility.PingObject(terrainMissing);
                        }

                        RemoveRow(key);
                    };
                    break;

                case WarningType.ColliderOnTerrainDisabled:
                    warningLabel.text = $"The terrain ({reference.name}) in the scene has a disabled collider.";
                    warningRow.tooltip = "A disabled Terrain Collider blocks brush raycasts. Click 'Enable Collider' to enable it.";
                    actionButton.text = "Enable Collider";
                    actionButton.SetActive(true);
                    actionButton.clicked += () =>
                    {
                        if (reference is Terrain terrainDisabled && terrainDisabled != null && terrainDisabled.TryGetComponent(out TerrainCollider terrainCollider))
                        {
                            Undo.RecordObject(terrainCollider, "Enable Terrain Collider");
                            terrainCollider.enabled = true;
                            EditorGUIUtility.PingObject(terrainDisabled);
                        }

                        RemoveRow(key);
                    };
                    break;

                case WarningType.MeshRaycastWithTerrain:
                    warningLabel.text = "Mesh Raycast mode is not compatible with Terrains.";
                    warningRow.tooltip = "Terrain surfaces are ignored in Mesh Raycast mode. Switch the raycast mode to Physical Collider.";
                    actionButton.SetActive(false);
                    break;

                case WarningType.NoSceneView:
                    warningLabel.text = "No Scene View is available. Please open a Scene View.";
                    warningRow.tooltip = "The Prefab Brush needs a Scene View. Open one via Window > General > Scene.";
                    actionButton.SetActive(false);
                    break;

                case WarningType.NoPrefabsAdded:
                    warningLabel.text = "No prefabs have been added to the Prefab Brush.";
                    warningRow.tooltip = "Nothing to paint yet. Add at least one prefab to the Prefab Brush.";
                    actionButton.SetActive(false);
                    break;

                case WarningType.RaycastLayerNone:
                    warningLabel.text = "The selected Raycast Layer is set to 'Nothing'.";
                    warningRow.tooltip = "With no layers selected, brush raycasts hit nothing. Click 'Set To Everything' to fix.";
                    actionButton.text = "Set To Everything";
                    actionButton.SetActive(true);
                    actionButton.clicked += () => { PrefabBrush.instance.layerMaskField.value = -1; };
                    break;

                case WarningType.TagsNone:
                    warningLabel.text = "No tags have been selected for placement filtering.";
                    warningRow.tooltip = "With no tags selected, nothing passes the tag filter. Click 'Select All Tags' to fix.";
                    actionButton.text = "Select All Tags";
                    actionButton.SetActive(true);
                    actionButton.clicked += () => { PrefabBrush.instance.tagMaskField.value = -1; };
                    break;

                case WarningType.NoPhysicsCompatiblePrefab:
                    warningLabel.text = "No physics-compatible prefab in your list. Temporary Rigidbodies and Colliders will be added automatically.";
                    warningRow.tooltip = "No prefab has a Non-Kinematic Rigidbody and Non-Trigger Collider. Temporary components are added, then restored.";
                    actionButton.SetActive(false);
                    break;

                case WarningType.NoParentSelected:
                    warningLabel.text = "Parent Mode is 'Fixed Transform' but no parent is assigned.";
                    warningRow.tooltip = "Assign a parent Transform in the Parenting section, or switch Parent Mode to 'No Parent'.";
                    actionButton.text = "Set To No Parent";
                    actionButton.SetActive(true);
                    actionButton.clicked += () => { PrefabBrush.instance.parentModeDropdown.value = PrefabBrush.ParentMode.No_Parent; };
                    break;

                case WarningType.NoPrefabSelected:
                    warningLabel.text = "No prefab is currently selected.";
                    warningRow.tooltip = "Nothing is painted until a prefab is selected. Click a prefab card to select it.";
                    actionButton.SetActive(false);
                    break;

                case WarningType.RaycastLayerNoneDelete:
                    warningLabel.text = "The selected Eraser Raycast Layer is set to 'Nothing'.";
                    warningRow.tooltip = "With no layers selected, eraser raycasts hit nothing. Click 'Set To Everything' to fix.";
                    actionButton.text = "Set To Everything";
                    actionButton.SetActive(true);
                    actionButton.clicked += () => { PbEraserManager.eraserMask.value = -1; };
                    break;

                default:
                    actionButton.SetActive(false);
#if HARPIA_DEBUG
                    Debug.LogError("[Prefab Brush] Warning type not handled. " + t);
#endif
                    break;
            }

            Button hideButton = new();
            hideButton.text = "X";
            hideButton.style.marginLeft = 10;
            hideButton.style.backgroundColor = new Color(0.55f, 0.42f, 0.07f);
            hideButton.style.color = Color.white;
            hideButton.tooltip = "Dismiss this warning.\n\nRight-click for the option to hide this warning type forever.";

            hideButton.clicked += () => RemoveRow(key);

            //add a context menu to hide forever
            GenericMenu menu = new();
            menu.AddItem(new GUIContent("Hide forever"), false, () =>
            {
                SetWarningVisibility(t, false);
                RemoveWarning(t);
            });

            hideButton.RegisterCallback<MouseDownEvent>(evt =>
            {
                if (evt.button != 1) return; // Right-click
                menu.ShowAsContext();
                evt.StopPropagation();
            });

            warningRow.Add(hideButton);
            _warningsSection.SetActive(true);

            _warningsContainer.Add(warningRow);
            _shownWarnings.Add(key, warningRow);

            ScheduleLayoutRefresh();
        }

        public void RemoveWarning(WarningType t)
        {
            List<(WarningType, Object)> keysToRemove = new();
            foreach (KeyValuePair<(WarningType type, Object reference), VisualElement> pair in _shownWarnings)
                if (pair.Key.type == t)
                    keysToRemove.Add(pair.Key);

            foreach ((WarningType, Object) key in keysToRemove) RemoveRow(key);
        }

        public void RemoveAll()
        {
            ClearAll();
        }
    }
}