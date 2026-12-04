//Available on the asset store at
//https://assetstore.unity.com/packages/tools/utilities/prefab-brush-easy-object-placement-tool-260560?aid=1100lACye&utm_campaign=unity_affiliate&utm_medium=affiliate&utm_source=partnerize-linkmaker
//Harpia Games Studio - 2026
// Copyright (c) Harpia Games. All rights reserved.

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Harpia.PrefabBrush
{
    public static class PbMultipleModeManager
    {
        /// <summary>
        ///     The added game objects when the user holds the mouse
        /// </summary>
        private static readonly List<PrefabBrushObject> AddedGameObjects = new();

        private static RaycastHit Hit => PrefabBrush.instance.lastHitInfo;
        private static float Radius => PrefabBrush.instance.brushRadiusSlider.value;
        private static bool IsHit => PrefabBrush.instance.isRaycastHit;

        public static void DisposeAddedGameObjects()
        {
            AddedGameObjects.Clear();
        }

        public static void PaintPrefabMultiple(RaycastHit raycastHit, PbPrefabUI prefabToSpawn, Ray r)
        {
            if (prefabToSpawn == null)
            {
                Debug.LogError($"{PrefabBrush.DebugLogStart} No Prefab to spawn. Please Check your Prefabs list");
                PbHandlesExtension.WriteTempText("Select at least 1 object on your prefab list", 2f, 5);
                return;
            }

            //Let's check if the parent is ok
            PrefabBrush pb = PrefabBrush.instance;
            Transform parent = pb.GetParent();
            if (!PrefabBrush.instance.IsParentScaleOk(parent)) return;

            Vector3 hitPoint = raycastHit.point;
            bool hasSnapTarget = false;

            //Vertex Snap Check
            if (PB_SnappingManager.IsUsingVertexSnap())
            {
                hasSnapTarget = PB_SnappingManager.IsAnyVertexClose(raycastHit.point, r, out Vector3 vertex);
                hitPoint = hasSnapTarget ? vertex : raycastHit.point;
            }

            //Grid Snap Check
            else if (PB_SnappingManager.IsUsingGridSnap())
            {
                hitPoint = PB_SnappingManager.TryToGetPositionOnGrid(hitPoint);
                hasSnapTarget = (hitPoint - raycastHit.point).sqrMagnitude > 0.0001f;
            }

            //Instantiate prefab instance
            GameObject prefab = prefabToSpawn.prefabToPaint;
            if (prefab == null)
            {
                Debug.LogError($"{PrefabBrush.DebugLogStart} Could not instantiate prefab because the selected Prefab Brush card has a missing prefab reference. " +
                               "Remove the missing entry from the Prefabs list, then add a valid prefab asset from the Project window.");
                return;
            }

            GameObject go = PrefabUtility.InstantiatePrefab(prefab) as GameObject;

            if (go == null)
            {
                string assetPath = AssetDatabase.GetAssetPath(prefab);
                PrefabAssetType assetType = PrefabUtility.GetPrefabAssetType(prefab);
                bool isPersistent = EditorUtility.IsPersistent(prefab);
                string sourcePath = string.IsNullOrEmpty(assetPath) ? "<no asset path>" : assetPath;

                Debug.LogError(
                    $"{PrefabBrush.DebugLogStart} Could not instantiate prefab.\n" +
                    $"Prefab: {prefab.name}\n" +
                    $"Asset path: {sourcePath}\n" +
                    $"Prefab asset type: {assetType}\n" +
                    $"Persistent Project asset: {isPersistent}\n\n" +
                    "Prefab Brush can only paint a valid prefab asset. Re-add this prefab from the Project window; " +
                    "if it is a scene object, create a prefab asset from it first.",
                    prefab);
                return;
            }

            PrefabAttributes props = prefabToSpawn.customProps;
            Vector3 offset = props.useCustomOffset ? props.GetOffset() : pb.offsetField.GetValue(true, raycastHit);

            //scale
            Vector3 scale = props.useCustomScale ? props.GetScale() : PrefabBrushTool.MultiplyVec3(pb.scaleField.GetValue(true, raycastHit), prefabToSpawn.prefabToPaint.transform.lossyScale);
            if (PrefabBrush.instance.IsParentOk() && parent != null)
            {
                scale = PrefabBrushTool.EvaluateLocalScale(parent.lossyScale, scale);
                go.transform.SetParent(parent);
            }

            go.transform.localScale = scale;

            //Position
            PrefabBrush.PivotMode pivotMode = props.useCustomPivotMode ? props.pivotMode : pb.GetPivotMode();
            go.transform.position = hitPoint + offset + PrefabBrush.instance.GetLocalPosition(go.gameObject, pivotMode);

            //Fix the position with the custom pivot - need to do this after scaling it
            if (pivotMode == PrefabBrush.PivotMode.Prefab_Brush_Pivot_Component) go.transform.position += PbAttractorManager.GetFirstPivotOffset(go);

            //Rotation
            PrefabBrush.RotationTypes rotationMode = props.useCustomRotationMode ? props.rotationMode : pb.rotationField.GetMode();
            Quaternion finalRot = PbRotationHelper.GetFinalRot(go, Vector3.zero, Quaternion.identity, rotationMode, true, Vector3.zero);
            go.transform.rotation = finalRot;
            props.Dispose();

            //Let's check if the new bounds intersects with any other bounds

            float clippingTolerance = 1f - PrefabBrush.instance.clippingToleranceSlider.value;
            bool intersection = PbBoundsManager.IntersectsWithAny(go, clippingTolerance, clippingTolerance * 1.25f, AddedGameObjects);

            if (intersection)
            {
                Object.DestroyImmediate(go);
                return;
            }

            //Finally
            PrefabBrushObject pbo = PrefabBrush.RegisterObject(go);

            if (PrefabBrush.instance.addToClippingCheckToggle.value)
                AddedGameObjects.Add(pbo);

            pbo.InitCachedBoundsIfNeeded();
            PB_UndoManager.AddToUndo(go);

            if (PrefabBrush.instance.vfxObject.UseSpecialEffects)
                //EditorApplication.delayCall += () => PrefabBrush.instance.vfxObject.ShowEffect(go);
                PrefabBrush.instance.vfxObject.ShowEffect(go);

            PbSceneFeedback.PlayPlacementPulse(hitPoint, raycastHit.normal);
            if (hasSnapTarget) PbSceneFeedback.UpdateSnapMagnet(raycastHit.point, hitPoint, raycastHit.normal);
        }

        public static void OnPaintStart()
        {
            AddedGameObjects.Clear();

            if (!IsHit) return;

            if (!PrefabBrush.instance.IsParentOk()) return;

            PrefabBrush.instance.randomPointInsideDisc = PrefabBrushTool.GetRandomPointInsideDisc(Hit, Radius);
        }

        public static void SelectAllPrefabs()
        {
            foreach (PbPrefabUI prefab in PrefabBrush.instance.currentPrefabs)
                prefab.Select();
        }

        public static void DeselectAllPrefabs()
        {
            foreach (PbPrefabUI prefab in PrefabBrush.instance.currentPrefabs)
                prefab.Deselect();
        }

        public static void AddShortcuts()
        {
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.increaseRadius);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.decreaseRadius);
        }
    }
}