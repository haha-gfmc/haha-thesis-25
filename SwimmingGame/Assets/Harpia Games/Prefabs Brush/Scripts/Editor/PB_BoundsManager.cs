//Available on the asset store at
//https://assetstore.unity.com/packages/tools/utilities/prefab-brush-easy-object-placement-tool-260560?aid=1100lACye&utm_campaign=unity_affiliate&utm_medium=affiliate&utm_source=partnerize-linkmaker
//Harpia Games Studio - 2026
// Copyright (c) Harpia Games. All rights reserved.

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

// ReSharper disable LoopCanBeConvertedToQuery

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PbBoundsManager
    {
        private static PrefabBrushObject[] _allPlacedObjects;

        public static void DisposeBounds()
        {
#if HARPIA_DEBUG
            //       Debug.LogError("Disposing bounds manager");
#endif
            _allPlacedObjects = null;
        }

        public static bool IntersectsWithAny(GameObject go, float ctExistingOnes, float ctAddedOnes, List<PrefabBrushObject> addedOnes)
        {
#if HARPIA_DEBUG
            //Profiler.BeginSample("PB_BoundsManager.IntersectsWithAny");
#endif
            if (_allPlacedObjects == null)
            {
                _allPlacedObjects = PrefabBrushTool.Find<PrefabBrushObject>(false);
                foreach (PrefabBrushObject o in _allPlacedObjects) o.InitCachedBounds();
            }

            //Init added ones
            foreach (PrefabBrushObject o in addedOnes) o.InitCachedBoundsIfNeeded();

            //New go
            Bounds newGoBounds = PrefabBrushObject.GetBoundsStatic(go.transform);

            //Create the job
            int finalLength = _allPlacedObjects.Length + addedOnes.Count;
            NativeArray<float> inObjectsBounds = new(finalLength, Allocator.TempJob);
            NativeArray<float> inClippingTolerances = new(finalLength, Allocator.TempJob);
            NativeArray<Vector3> inPositions = new(finalLength, Allocator.TempJob);
            NativeArray<bool> results = new(finalLength, Allocator.TempJob);

            BoundsCheckJob job = new()
            {
                newObjectPosition = newGoBounds.center,
                newObjectBounds = newGoBounds,

                inObjectsRadius = inObjectsBounds,
                inPositions = inPositions,
                inClippingTolerances = inClippingTolerances,

                outResults = results
            };

            //Populate the job data
            for (int i = 0; i < addedOnes.Count; i++)
            {
                int index = i;
                //Effective radius applies custom clipping
                job.inObjectsRadius[index] = addedOnes[i].GetEffectiveClippingRadius(ctAddedOnes);
                job.inPositions[index] = addedOnes[i].transform.position;
                job.inClippingTolerances[index] = ctAddedOnes;
            }

            for (int i = 0; i < _allPlacedObjects.Length; i++)
            {
                int index = i + addedOnes.Count;
                //Effective radius applies custom clipping
                job.inObjectsRadius[index] = _allPlacedObjects[i].GetEffectiveClippingRadius(ctExistingOnes);
                job.inPositions[index] = _allPlacedObjects[i].GetCenter();
                job.inClippingTolerances[index] = ctExistingOnes;
            }

            //Run the job over every entry
            JobHandle handle = job.Schedule(finalLength, 64);
            handle.Complete();

            //Dispose everything
            inObjectsBounds.Dispose();
            inPositions.Dispose();

            bool ret = false;

            for (int i = 0; i < results.Length; i++)
            {
                if (!results[i]) continue;
                ret = true;
                break;
            }

            inClippingTolerances.Dispose();
            results.Dispose();

#if HARPIA_DEBUG
            //Profiler.EndSample();
#endif

            return ret;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static PrefabBrushObject.RadiusBounds GetRadiusBound(Bounds go)
        {
            return new PrefabBrushObject.RadiusBounds(go);
        }

        public static void DrawBounds(Bounds bounds, bool b)
        {
            //Debug.LogError("Drwa bounds");
        }
    }

    [BurstCompile]
    public struct BoundsCheckJob : IJobParallelFor
    {
        [ReadOnly]
        public Bounds newObjectBounds;

        [ReadOnly]
        public Vector3 newObjectPosition;

        [ReadOnly]
        public NativeArray<float> inObjectsRadius;

        [ReadOnly]
        public NativeArray<Vector3> inPositions;

        [ReadOnly]
        public NativeArray<float> inClippingTolerances;

        [WriteOnly]
        public NativeArray<bool> outResults;

        public void Execute(int index)
        {
            float effectiveRadius = inObjectsRadius[index];
            float clippingTolerance = inClippingTolerances[index];
            outResults[index] = Intersects(newObjectPosition, newObjectBounds.extents.magnitude, inPositions[index], effectiveRadius, clippingTolerance);
        }

        /// <param name="clippingTolerance">0 to 1, where 1 is no tolerance</param>
        /// <param name="effectiveR2">Other object radius, override already applied</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool Intersects(Vector3 p1, float r1, Vector3 p2, float effectiveR2, float clippingTolerance)
        {
            //New object scales by tolerance
            float sum = r1 * clippingTolerance + effectiveR2;
            float radiusSumSqr = sum * sum;
            return (p1 - p2).sqrMagnitude < radiusSumSqr;
        }
    }
}