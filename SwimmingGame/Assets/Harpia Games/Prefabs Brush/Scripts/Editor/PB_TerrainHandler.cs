//Available on the asset store at
//https://assetstore.unity.com/packages/tools/utilities/prefab-brush-easy-object-placement-tool-260560?aid=1100lACye&utm_campaign=unity_affiliate&utm_medium=affiliate&utm_source=partnerize-linkmaker
//Harpia Games Studio - 2026
// Copyright (c) Harpia Games. All rights reserved.

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

// ReSharper disable InconsistentNaming

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public class PbTerrainHandler
    {
        private static Texture[] _terrainTextures;
        private static Terrain[] _allTerrains;

        public static PB_TerrainDeformation Deformation { get; private set; }

        public static void ShowAlert()
        {
            if (Terrain.activeTerrain == null) return;
            Debug.LogWarning($"{PrefabBrush.DebugLogStart} Attention: " + "Since you have a terrain in your scene, ensure you select the 'Physical Raycast' mode for object placement on 'Raycast mode' dropdown ");
        }

        public static void Init(PrefabBrush prefabBrush, VisualElement root)
        {
            Deformation = new PB_TerrainDeformation(prefabBrush, root);
        }

        private static Vector3Int ConvertToSplatCoordinates(Vector3 pos, Terrain t)
        {
            Vector3 positionOnTerrain = pos - t.transform.position;

            TerrainData terrainData = t.terrainData;
            float indexX = positionOnTerrain.x / terrainData.size.x;
            float indexZ = positionOnTerrain.z / terrainData.size.z;

            int x = Mathf.FloorToInt(terrainData.alphamapWidth * indexX);
            int z = Mathf.FloorToInt(terrainData.alphamapHeight * indexZ);
            return new Vector3Int(x, 0, z);
        }

        /// <summary>
        ///     Calculates the textures at some point
        /// </summary>
        private static List<Texture> GetTexturesAt(Vector3 position, Terrain terrain, float threshold = .01f)
        {
            Vector3Int splatCoordinates = ConvertToSplatCoordinates(position, terrain);

            TerrainData terrainData = terrain.terrainData;

            //Check if the coordinates are valid
            if (splatCoordinates.x < 0 || splatCoordinates.x >= terrainData.alphamapWidth) return new List<Texture>();
            if (splatCoordinates.z < 0 || splatCoordinates.z >= terrainData.alphamapHeight) return new List<Texture>();

            float[,,] alphaMap = terrainData.GetAlphamaps(splatCoordinates.x, splatCoordinates.z, 1, 1);

            List<Texture> textures = new();
            TerrainLayer[] terrainLayers = terrainData.terrainLayers;
            int layerCount = alphaMap.GetLength(2);
            for (int i = 0; i < layerCount; i++)
                if (alphaMap[0, 0, i] > threshold)
                    textures.Add(terrainLayers[i].diffuseTexture);

            return textures;
        }

        private static Texture[] GetTerrainTextures(Terrain t)
        {
            if (t == null || t.terrainData == null || t.terrainData.terrainLayers == null) return null;
            List<Texture> textures = new();
            foreach (TerrainLayer t1 in t.terrainData.terrainLayers)
            {
                if (t1 == null) continue;
                if (t1.diffuseTexture == null) continue;
                textures.Add(t1.diffuseTexture);
            }

            return textures.ToArray();
        }

        public static Texture[] GetTerrainTexturesFromActive()
        {
            return GetTerrainTextures(Terrain.activeTerrain);
        }

        public static void Dispose()
        {
            Deformation?.Dispose();

            //Clear the terrain cache, it is lazily re-found when needed
            _allTerrains = null;
        }

        public static bool HasAnyTerrain()
        {
            return Terrain.activeTerrain != null;
        }

        public static List<Texture> GetTexturesFromActiveTerrainAtPosition(Vector3 hitPoint)
        {
            return Terrain.activeTerrain == null ? new List<Texture>() : GetTexturesAt(hitPoint, Terrain.activeTerrain);
        }

        private static void FindTerrains()
        {
            _allTerrains = PrefabBrushObject.Find<Terrain>(false);
        }

        /// <summary>Forces terrain-dependent editor UI to query the current scene hierarchy.</summary>
        public static void InvalidateTerrainCache()
        {
            _allTerrains = null;
        }

        public static bool HasTerrainsWithoutCollider(out List<Terrain> missingColliderTerrains)
        {
            if (_allTerrains == null) FindTerrains();
            missingColliderTerrains = _allTerrains.Where(t => t.GetComponent<TerrainCollider>() == null).ToList();
            return missingColliderTerrains.Count > 0;
        }

        public static bool HasTerrainsWithDisabledCollider(out List<Terrain> disabledColliderTerrains)
        {
            if (_allTerrains == null) FindTerrains();
            disabledColliderTerrains = _allTerrains.Where(t =>
            {
                TerrainCollider tc = t.GetComponent<TerrainCollider>();
                return tc != null && !tc.enabled;
            }).ToList();
            return disabledColliderTerrains.Count > 0;
        }

        public static void TerrainFit(Bounds b, RaycastHit hit, bool allowOnRepaint = false)
        {
            Deformation.FitTerrain(b, hit, allowOnRepaint);
        }

        public static void ResetTerrainFit()
        {
            double diff = EditorApplication.timeSinceStartup - PbPrecisionModeManager.lastPaintTime;
            if (diff < 1) return; //avoid resetting if the user is still painting

            Deformation?.ResetPlanification();
        }

        public static void UpdateUI()
        {
            Deformation?.UpdateUI();
        }

        public static void ApplyDeformationIfNeeded(RaycastHit hit, Bounds b)
        {
            Deformation?.ApplyDeformationIfNeeded(hit, b);
        }

        public static void LoadTemplate(PrefabBrushTemplate temporaryTemplate)
        {
            Deformation?.LoadFromTemplate(temporaryTemplate);
        }
    }

    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public class PB_TerrainDeformation
    {
        //One PB_TerrainTools per terrain, so the fit works across terrain borders
        private static readonly Dictionary<Terrain, PB_TerrainTools> _terrainTools = new();
        private static readonly List<Terrain> _overlappingTerrains = new();

        public PB_TerrainDeformation(PrefabBrush tool, VisualElement root)
        {
            Script = tool;

            PropsSection = root.Q<VisualElement>("deformation-props-section");
            Foldout = root.Q<Foldout>("terrain-deformation-section");

            UseTerrainFitToggle = root.Find<Toggle>("use-terrain-deformation", PrefabBrushTemplate.UseDeformationToggle);
            UseTerrainFitToggle.RegisterValueChangedCallback(OnUseTerrainFitToggle);

            RemoveTrees = root.Find<Toggle>("remove-trees", PrefabBrushTemplate.RemoveTreesToggle);

            DeformationOffset = root.Find<FloatField>("adaptive-terrian-offset", PrefabBrushTemplate.DeformationOffset);
            DeformationOffset.RegisterFocusEvents_PB();

            DeformationSize = root.Find<Slider>("deformation-size", PrefabBrushTemplate.DeformationSize);
            DeformationSize.RegisterFocusEvents_PB();
            DeformationSize.highValue = 3; //Default value (1) comes from the template field, don't set it here

            DeformationSmoothness = root.Find<Slider>("deformation-smothness", PrefabBrushTemplate.DeformationSmoothness);
            DeformationSmoothness.RegisterFocusEvents_PB();
        }

        public VisualElement PropsSection { get; }

        public Foldout Foldout { get; }

        public PrefabBrush Script { get; }

        public Toggle UseTerrainFitToggle { get; }

        public Toggle RemoveTrees { get; }

        public Slider DeformationSize { get; }

        public Slider DeformationSmoothness { get; }

        public FloatField DeformationOffset { get; }

        public float Size => DeformationSize.value;
        public float Smoothness => DeformationSmoothness.value;

        public float Offset => DeformationOffset.value;
        public bool IsOn => UseTerrainFitToggle.value;

        private void OnUseTerrainFitToggle(ChangeEvent<bool> evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"{PrefabBrush.DebugLogStart} Terrain deformation toggled to: {evt.newValue}");
#endif

            UpdateUI();
        }

        public void LoadFromTemplate(PrefabBrushTemplate template)
        {
            if (template == null) return;
            if (UseTerrainFitToggle != null) UseTerrainFitToggle.value = template.useDeformationToggle;
            if (RemoveTrees != null) RemoveTrees.value = template.removeTrees;
            if (DeformationSize != null) DeformationSize.value = template.deformationSize;
            if (DeformationSmoothness != null) DeformationSmoothness.value = template.deformationSmoothness;
            if (DeformationOffset != null) DeformationOffset.value = template.deformationOffset;
        }

        public void UpdateUI()
        {
            PrefabBrush.PaintMode mode = Script.GetPaintMode();
            bool hasTerrain = PbTerrainHandler.HasAnyTerrain();
            bool isPrecision = mode == PrefabBrush.PaintMode.Precision;

            Foldout.SetActive(isPrecision && hasTerrain);
            if (!isPrecision || !hasTerrain) return;

            PropsSection.SetActive(UseTerrainFitToggle.value);
        }

        public void FitTerrain(Bounds b, RaycastHit hit, bool allowOnRepaint = false)
        {
            if (!UseTerrainFitToggle.value) return;

            EventType evtType = Event.current.type;
            switch (evtType)
            {
                case EventType.MouseMove:
                case EventType.Used:
                    break;
                case EventType.Repaint:
                    if (!allowOnRepaint) return;
                    break;
                default:
                    Debug.LogWarning($"{PrefabBrush.DebugLogStart} Unexpected event type during terrain fit: {evtType}");
                    return;
            }

            Vector3 center = b.center;
            center.y = hit.point.y;

            //Find every terrain under the fit area (same XZ expansion UpdateFit applies internally)
            Bounds overlapBounds = new(center, new Vector3(b.size.x * Size, b.size.y, b.size.z * Size));
            PB_TerrainTools.GetOverlappingTerrains(overlapBounds, _overlappingTerrains);

            //Restore terrains the fit area no longer touches (preview moved across a border)
            foreach (KeyValuePair<Terrain, PB_TerrainTools> kvp in _terrainTools)
            {
                if (_overlappingTerrains.Contains(kvp.Key)) continue;
                kvp.Value.ResetTerrainIfAvailable();
            }

            bool apply = evtType == EventType.Used;

            foreach (Terrain terrain in _overlappingTerrains)
            {
                if (!_terrainTools.TryGetValue(terrain, out PB_TerrainTools tools))
                {
                    tools = new PB_TerrainTools(terrain);
                    _terrainTools.Add(terrain, tools);
                }

                tools.UpdateFit(center, b, PB_TerrainTools.HeightMode.Min, Size, Smoothness, Offset, apply, RemoveTrees.value);
            }
        }

        public void ResetPlanification()
        {
            foreach (PB_TerrainTools tools in _terrainTools.Values) tools.ResetTerrainIfAvailable();
        }

        public void Dispose()
        {
            foreach (PB_TerrainTools tools in _terrainTools.Values) tools.ResetTerrainIfAvailable();

            _terrainTools.Clear();
            _overlappingTerrains.Clear();
        }

        public void ApplyDeformationIfNeeded(RaycastHit hit, Bounds b)
        {
            if (!UseTerrainFitToggle.value) return;
            if (_terrainTools.Count == 0) return;

            //Reset every cached terrain to its original state and register the undo snapshot
            foreach (KeyValuePair<Terrain, PB_TerrainTools> kvp in _terrainTools)
            {
                kvp.Value.Dispose();

                if (kvp.Key == null || kvp.Key.terrainData == null) continue;
                TerrainData data = kvp.Key.terrainData;
                EditorUtility.SetDirty(data);
                PB_UndoManager.AddTerrainDataToUndo(data);
            }

            FitTerrain(b, hit);
        }

        public void AddOffset(float deltaY)
        {
            DeformationOffset.value += deltaY;
        }
    }
}