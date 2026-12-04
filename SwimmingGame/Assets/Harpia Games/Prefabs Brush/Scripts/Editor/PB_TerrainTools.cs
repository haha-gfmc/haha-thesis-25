using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// ReSharper disable InconsistentNaming

namespace Harpia.PrefabBrush
{
    public class PB_TerrainTools
    {
        public enum HeightMode
        {
            Average,
            Min,
            Max
        }

        private float[,] _newHeights;

        private float[,] _oldHeights;

        private int _oldMinX;
        private int _oldMinY;
        private float[,] _originalHeights;

        private TreeInstance[] originalTrees;

        public PB_TerrainTools(Terrain t)
        {
            if (t == null) return;
            CurrentTerrainData = t.terrainData;
            CurrentTerrain = t;
        }

        private float TerrainHeight => CurrentTerrainData.size.y;
        public Terrain CurrentTerrain { get; }

        public TerrainData CurrentTerrainData { get; }

        /// <summary>
        ///     Fills the list with every active terrain whose XZ area overlaps the given bounds.
        /// </summary>
        public static void GetOverlappingTerrains(Bounds bounds, List<Terrain> results)
        {
            results.Clear();

            foreach (Terrain t in Terrain.activeTerrains)
            {
                if (t == null || t.terrainData == null) continue;

                Vector3 terrainPos = t.transform.position;
                Vector3 terrainSize = t.terrainData.size;

                if (bounds.max.x < terrainPos.x || bounds.min.x > terrainPos.x + terrainSize.x) continue;
                if (bounds.max.z < terrainPos.z || bounds.min.z > terrainPos.z + terrainSize.z) continue;

                results.Add(t);
            }
        }

        public void UpdateFit(Vector3 c, Bounds rendererBounds, HeightMode mode, float multiplier = 2, float smooth = 0, float offset = 0, bool applyDeformation = false, bool updateTrees = true)
        {
            if (CurrentTerrainData == null || CurrentTerrain == null)
            {
                Debug.LogWarning($"{PrefabBrush.DebugLogStart} No terrain data found.");
                return;
            }

            rendererBounds.extents = new Vector3(rendererBounds.extents.x * multiplier, rendererBounds.extents.y, rendererBounds.extents.z * multiplier);
            Bounds tempBounds = new(c, rendererBounds.size);

            Vector3 minXZ = new(tempBounds.min.x, 0, tempBounds.min.z);
            Vector3 maxXZ = new(tempBounds.max.x, 0, tempBounds.max.z);
            float terrainHeight = 0;

            if (_originalHeights == null)
            {
                _originalHeights = CurrentTerrainData.GetHeights(0, 0, CurrentTerrainData.heightmapResolution, CurrentTerrainData.heightmapResolution);
                originalTrees = CurrentTerrainData.treeInstances;
            }

            ToTerrainCoordinates(CurrentTerrain, _originalHeights, minXZ, out int minX, out int minY, out Vector3 b1);
            ToTerrainCoordinates(CurrentTerrain, _originalHeights, maxXZ, out int maxX, out int maxY, out Vector3 b2);

            //Lets calculate the average height 

            switch (mode)
            {
                case HeightMode.Average:
                    float sum = 0;
                    int count = 0;
                    for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        sum += _originalHeights[y, x] * TerrainHeight + offset;
                        count++;
                    }

                    terrainHeight = sum / count;
                    break;

                case HeightMode.Max:
                    terrainHeight = rendererBounds.max.y + offset;
                    break;

                case HeightMode.Min:
                    terrainHeight = rendererBounds.min.y + offset;
                    break;
            }

            //Draw the bounds
            Vector3 p1 = new(b1.x, b1.y, b2.z);
            Vector3 p2 = new(b2.x, b1.y, b1.z);
            b2.y = b1.y = p1.y = p2.y = terrainHeight;

            if (Event.current.type == EventType.Repaint)
            {
                Handles.color = Color.blue;
                Handles.zTest = CompareFunction.LessEqual;
                Handles.DrawLine(p1, b1);
                Handles.DrawLine(b1, p2);
                Handles.DrawLine(p2, b2);
                Handles.DrawLine(b2, p1);
            }

            Vector3 position = CurrentTerrain.transform.position;
            float relativeHeight = terrainHeight - position.y;
            float newHeight = Mathf.Clamp(relativeHeight, 0, TerrainHeight);

            int sizeX = Mathf.Abs(maxX - minX) + 1;
            int sizeY = Mathf.Abs(maxY - minY) + 1;
            float finalHeight = Mathf.Clamp01(newHeight / TerrainHeight);

            //Cache the old heights 
            _oldMinX = minX;
            _oldMinY = minY;

            if (_oldHeights == null)
            {
                _oldHeights = new float[sizeY, sizeX];
                for (int y = 0; y < sizeY; y++)
                for (int x = 0; x < sizeX; x++)
                    _oldHeights[y, x] = _originalHeights[minY + y, minX + x];
            }

            bool hasSmoothness = smooth > 0;
            Vector2 center = new(sizeX / 2f, sizeY / 2f);
            float maxDistance = Vector2.Distance(Vector2.zero, center);

            if (_newHeights == null || _newHeights.GetLength(0) != sizeY || _newHeights.GetLength(1) != sizeX)
                _newHeights = new float[sizeY, sizeX];

            for (int y = 0; y < sizeY; y++)
            for (int x = 0; x < sizeX; x++)
            {
                if (!hasSmoothness)
                {
                    _newHeights[y, x] = finalHeight;
                    continue;
                }

                float distanceToCenter = Vector2.Distance(new Vector2(x, y), center);
                float t = distanceToCenter / maxDistance;
                t = Mathf.Clamp01(t - (1 - smooth));
                _newHeights[y, x] = Mathf.Lerp(finalHeight, _oldHeights[y, x], t);
            }

            //Now remove trees

            //Remove details? Seems a complicated proccess
            if (updateTrees)
            {
                originalTrees ??= CurrentTerrainData.treeInstances;
                PB_TreeRemoverJobSystem.RemoveTreesInArea(CurrentTerrain, originalTrees, tempBounds, applyDeformation);
            }

            if (!applyDeformation)
            {
                CurrentTerrainData.SetHeightsDelayLOD(minX, minY, _newHeights);
            }
            else
            {
                CurrentTerrainData.SetHeights(minX, minY, _newHeights);
                Dispose(false);
            }
        }

        public void ResetTerrainIfAvailable()
        {
            if (_oldHeights != null)
            {
                if (CurrentTerrainData != null) CurrentTerrainData.SetHeightsDelayLOD(_oldMinX, _oldMinY, _oldHeights);
                _oldHeights = null;
            }

            if (originalTrees != null)
            {
                if (CurrentTerrainData != null) CurrentTerrainData.SetTreeInstances(originalTrees, true);
                originalTrees = null;
            }
        }

        public void Dispose(bool resetAlso = true)
        {
            if (resetAlso) ResetTerrainIfAvailable();

            _oldHeights = null;
            _oldMinX = 0;
            _oldMinY = 0;
            _originalHeights = null;
            originalTrees = null;
        }

        private static void ToTerrainCoordinates(Terrain t, float[,] _heights, Vector3 worldPos, out int closestX, out int closestY, out Vector3 terrainPos)
        {
            Vector3 terrainPosition = t.transform.position;
            TerrainData data = t.terrainData;
            Vector3 size = data.size;
            int res = data.heightmapResolution;
            _heights ??= data.GetHeights(0, 0, res, res);

            float normalizedX = Mathf.Clamp01((worldPos.x - terrainPosition.x) / size.x);
            float normalizedZ = Mathf.Clamp01((worldPos.z - terrainPosition.z) / size.z);

            int resMinusOne = res - 1;
            closestX = Mathf.RoundToInt(normalizedX * resMinusOne);
            closestY = Mathf.RoundToInt(normalizedZ * resMinusOne);

            float worldX2 = terrainPosition.x + closestX / (float)resMinusOne * size.x;
            float worldY2 = terrainPosition.y + _heights[closestY, closestX] * size.y;
            float worldZ2 = terrainPosition.z + closestY / (float)resMinusOne * size.z;

            terrainPos = new Vector3(worldX2, worldY2, worldZ2);
        }
    }

    public class PB_TreeRemoverJobSystem
    {
        public static void RemoveTreesInArea(Terrain terrain, TreeInstance[] originalTrees, Bounds b, bool isApply)
        {
            if (originalTrees == null || originalTrees.Length == 0)
            {
                Debug.LogWarning($"{PrefabBrush.DebugLogStart} No original trees found to remove.");
                return;
            }

            TerrainData terrainData = terrain.terrainData;
            TreeInstance[] allTrees = terrainData.treeInstances;

            //Add some padding to size
            const float padding = .2f;
            b.size = new Vector3(b.size.x + padding, b.size.y, b.size.z + padding);

            NativeArray<TreeInstance> allTreesNative = new(originalTrees, Allocator.TempJob);
            NativeArray<TreeInstance> finalTrees = new(allTrees.Length, Allocator.TempJob);
            NativeArray<bool> skip = new(allTrees.Length, Allocator.TempJob);

            TreeRemovalJob job = new()
            {
                AllTrees = allTreesNative,
                finalTrees = finalTrees,
                skipTrees = skip,
                bounds = b,
                TerrainPosition = terrain.transform.position,
                TerrainSize = terrainData.size
            };

            JobHandle handle = job.Schedule(allTreesNative.Length, 64);
            handle.Complete();

            if (!isApply)
            {
                terrain.terrainData.SetTreeInstances(finalTrees.ToArray(), false);
            }
            else
            {
                //Lets create a new array with only the trees that are not skipped
                TreeInstance[] newTrees = new TreeInstance[finalTrees.Length];
                int count = 0;
                for (int i = 0; i < finalTrees.Length; i++)
                {
                    if (!skip[i]) continue;
                    newTrees[count] = finalTrees[i];
                    count++;
                }

                //Now rezise
                Array.Resize(ref newTrees, count);
                terrain.terrainData.SetTreeInstances(newTrees, true);
                Debug.Log($"{PrefabBrush.DebugLogStart} Removed {originalTrees.Length - newTrees.Length} trees from terrain.");
            }

            skip.Dispose();
            allTreesNative.Dispose();
            finalTrees.Dispose();
        }

        [BurstCompile]
        private struct TreeRemovalJob : IJobParallelFor
        {
            [ReadOnly]
            public NativeArray<TreeInstance> AllTrees;

            [WriteOnly]
            [NativeDisableParallelForRestriction]
            public NativeArray<TreeInstance> finalTrees;

            [WriteOnly]
            [NativeDisableParallelForRestriction]
            public NativeArray<bool> skipTrees;

            public Bounds bounds;
            public Vector3 TerrainPosition;
            public Vector3 TerrainSize;

            public void Execute(int index)
            {
                TreeInstance tree = AllTrees[index];
                Vector3 treeWorldPos = Vector3.Scale(tree.position, TerrainSize) + TerrainPosition;

                bool containsInX = treeWorldPos.x >= bounds.min.x && treeWorldPos.x <= bounds.max.x;
                bool containsInZ = treeWorldPos.z >= bounds.min.z && treeWorldPos.z <= bounds.max.z;

                //Tree is inside bounds
                if (containsInX && containsInZ)
                {
                    //Set height scale to 0 to hide it - faster than rebuilding the whole array
                    tree.heightScale = 0;
                    finalTrees[index] = tree;
                    skipTrees[index] = true;
                    return;
                }

                skipTrees[index] = true;
                finalTrees[index] = tree;
            }
        }
    }

    /// <summary>
    ///     Next update,
    /// </summary>
    public class PB_DetailsRemoverJobSystem
    {
        public static int[] GetDetailsFromTerrain(Terrain terrain, int layerIndex)
        {
            // Get the detail layer
            TerrainData terrainData = terrain.terrainData;
            int detailWidth = terrainData.detailWidth;
            int detailHeight = terrainData.detailHeight;
            int[,] detailLayer = terrainData.GetDetailLayer(0, 0, detailWidth, detailHeight, layerIndex);
            int[] detailLayerNative = new int[detailWidth * detailHeight];

            for (int y = 0; y < detailHeight; y++)
            for (int x = 0; x < detailWidth; x++)
                detailLayerNative[y * detailWidth + x] = detailLayer[y, x];

            return detailLayerNative;
        }

        public static void RemoveDetailsInArea(Terrain terrain, Bounds bounds, int[] originalData, int detailLayerIndex, bool applyDeformation)
        {
            if (terrain == null) return;

            TerrainData terrainData = terrain.terrainData;
            int detailWidth = terrainData.detailWidth;
            int detailHeight = terrainData.detailHeight;

            // Add some padding to bounds
            const float padding = 0.2f;
            bounds.size = new Vector3(bounds.size.x + padding, bounds.size.y, bounds.size.z + padding);

            // Flatten the 2D array into a 1D array for processing
            NativeArray<int> detailLayerNative = new(originalData.Length, Allocator.TempJob);
            NativeArray<int> modifiedLayerNative = new(originalData.Length, Allocator.TempJob);

            DetailRemovalJob job = new()
            {
                DetailLayer = detailLayerNative,
                ModifiedLayer = modifiedLayerNative,
                Bounds = bounds,
                TerrainPosition = terrain.transform.position,
                TerrainSize = terrainData.size,
                DetailWidth = detailWidth,
                DetailHeight = detailHeight
            };

            JobHandle handle = job.Schedule(detailLayerNative.Length, 64);
            handle.Complete();

            // Convert the 1D array back to a 2D array
            int[,] modifiedLayer = new int[detailHeight, detailWidth];
            for (int y = 0; y < detailHeight; y++)
            for (int x = 0; x < detailWidth; x++)
                modifiedLayer[y, x] = modifiedLayerNative[y * detailWidth + x];

            // Apply the modified detail layer
            terrainData.SetDetailLayer(0, 0, detailLayerIndex, modifiedLayer);

            // Dispose of NativeArrays
            detailLayerNative.Dispose();
            modifiedLayerNative.Dispose();

            Debug.Log($"{PrefabBrush.DebugLogStart} Removed details from layer {detailLayerIndex} within bounds.");
        }

        [BurstCompile]
        private struct DetailRemovalJob : IJobParallelFor
        {
            [ReadOnly]
            public NativeArray<int> DetailLayer;

            [WriteOnly]
            [NativeDisableParallelForRestriction]
            public NativeArray<int> ModifiedLayer;

            public Bounds Bounds;
            public Vector3 TerrainPosition;
            public Vector3 TerrainSize;
            public int DetailWidth;
            public int DetailHeight;

            public void Execute(int index)
            {
                int x = index % DetailWidth;
                int y = index / DetailWidth;

                Vector3 worldPos = new(
                    TerrainPosition.x + x / (float)DetailWidth * TerrainSize.x,
                    0,
                    TerrainPosition.z + y / (float)DetailHeight * TerrainSize.z
                );

                if (Bounds.Contains(worldPos))
                    ModifiedLayer[index] = 0; // Remove detail
                else
                    ModifiedLayer[index] = DetailLayer[index]; // Keep detail
            }
        }
    }
}