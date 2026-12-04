//Available on the asset store at
//https://assetstore.unity.com/packages/tools/utilities/prefab-brush-easy-object-placement-tool-260560?aid=1100lACye&utm_campaign=unity_affiliate&utm_medium=affiliate&utm_source=partnerize-linkmaker
//Harpia Games Studio - 2026
// Copyright (c) Harpia Games. All rights reserved.

using System.Diagnostics.CodeAnalysis;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PbVertexFinder
    {
        private const string VertexShaderName = "PrefabBrush_VertexFinder";
        private static int _kernelIndexVertex;
        private static uint _threadGroupSizeX;
        private static uint _threadGroupSizeY;
        private static uint _threadGroupSizeZ;

        private static ComputeBuffer _trianglesBuffer;
        private static ComputeBuffer _vertexBuffer;
        private static ComputeBuffer _resultClosestPointsBuffer;
        private static ComputeBuffer _resultDistancesToCameraBuffer;

        private static Vector3[] _resultClosestPointsArray;
        private static float[] _resultDistanceToCameraArray;

        private static ComputeShader _vertexShader;
        private static int _sizeX1;

        //We need the ray, so we do not get invisible vertices
        public static bool GetClosestVertex(Vector3 hitPoint, float minDistance, Ray r, Mesh m, Matrix4x4 matrix, out Vector3 result)
        {
            InitVertex();

            if (m == null || m.vertexCount == 0)
            {
                result = Vector3.zero;
                return false;
            }

#if HARPIA_DEBUG
            Profiler.BeginSample("Prefab Brush - Vertex Finder");
#endif

            //Inputs
            if (_vertexBuffer == null)
            {
#if HARPIA_DEBUG
                Debug.Log($"[{nameof(PbVertexFinder)}] Initializing vertex Shader - {m.vertexCount} vertices");
#endif

                Vector3[] vertices = m.vertices;
                int[] triangles = m.triangles;

                _vertexShader.SetFloat(PB_ShaderProps.Epsilon, Mathf.Epsilon);
                _vertexShader.SetMatrix(PB_ShaderProps.WorldToLocalMatrix, matrix);

                _vertexBuffer = new ComputeBuffer(vertices.Length, sizeof(float) * 3);
                _vertexBuffer.SetData(vertices);
                _vertexShader.SetBuffer(_kernelIndexVertex, PB_ShaderProps.VertexBuffer, _vertexBuffer);

                _trianglesBuffer = new ComputeBuffer(triangles.Length, sizeof(int));
                _trianglesBuffer.SetData(triangles);
                _vertexShader.SetBuffer(_kernelIndexVertex, PB_ShaderProps.TriangleBuffer, _trianglesBuffer);

                int length = triangles.Length / 3;

                _resultDistanceToCameraArray = new float[length];
                _resultDistancesToCameraBuffer = new ComputeBuffer(length, sizeof(float));
                _resultDistancesToCameraBuffer.SetData(_resultDistanceToCameraArray);
                _vertexShader.SetBuffer(_kernelIndexVertex, PB_ShaderProps.DistanceToCamera, _resultDistancesToCameraBuffer);

                _resultClosestPointsArray = new Vector3[length];
                _resultClosestPointsBuffer = new ComputeBuffer(length, sizeof(float) * 3);
                _resultClosestPointsBuffer.SetData(_resultClosestPointsArray);
                _vertexShader.SetBuffer(_kernelIndexVertex, PB_ShaderProps.ClosestPoint, _resultClosestPointsBuffer);

                _sizeX1 = Mathf.CeilToInt((float)length / _threadGroupSizeX + 1);
            }

            _vertexShader.SetVector(PB_ShaderProps.RayOrigin, r.origin);
            _vertexShader.SetVector(PB_ShaderProps.RayDirection, r.direction);
            _vertexShader.SetFloat(PB_ShaderProps.MinDistance, minDistance);

            //Error here
            _vertexShader.Dispatch(_kernelIndexVertex, _sizeX1, (int)_threadGroupSizeY, (int)_threadGroupSizeZ);

            _resultClosestPointsBuffer.GetData(_resultClosestPointsArray);
            _resultDistancesToCameraBuffer.GetData(_resultDistanceToCameraArray);

            float maxDistanceToCamera = Vector3.Distance(r.origin, hitPoint) + 0.1f;
            int resultIndex = -1;
            for (int index = _resultClosestPointsArray.Length - 1; index >= 0; index--)
            {
                Vector3 point = _resultClosestPointsArray[index];
                if (point.x >= 9_000_000) continue;

                float distance = _resultDistanceToCameraArray[index];

                if (distance < maxDistanceToCamera)
                {
                    maxDistanceToCamera = distance;
                    resultIndex = index;
                }
            }

            //No vertex found
            if (resultIndex == -1)
            {
                result = Vector3.zero;
                return false;
            }

            result = _resultClosestPointsArray[resultIndex];

#if HARPIA_DEBUG
            Profiler.EndSample();
#endif

            return true;
        }

        public static void Dispose()
        {
            _trianglesBuffer?.Dispose();
            _vertexBuffer?.Dispose();
            _resultClosestPointsBuffer?.Dispose();
            _resultDistancesToCameraBuffer?.Dispose();

            _resultClosestPointsArray = null;
            _resultDistanceToCameraArray = null;
            _trianglesBuffer = null;
            _vertexBuffer = null;
            _resultClosestPointsBuffer = null;
            _resultDistancesToCameraBuffer = null;
            _sizeX1 = 0;
        }

        private static void InitVertex()
        {
            if (_vertexShader != null) return;

            PB_ShaderProps.FindShader(VertexShaderName, ref _vertexShader);
            _kernelIndexVertex = _vertexShader.FindKernel("FindVertexCS");
            _vertexShader.GetKernelThreadGroupSizes(_kernelIndexVertex, out _threadGroupSizeX, out _threadGroupSizeY, out _threadGroupSizeZ);

#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbVertexFinder)}] {_vertexShader.name} index {_kernelIndexVertex} ");
#endif
        }

        public static void DrawCloseVertex(RaycastHit lastHitInfo)
        {
            if (!PB_SnappingManager.IsUsingVertexSnap()) return;
            if (_resultClosestPointsArray == null || _resultClosestPointsArray.Length == 0) return;

            const float maxDistance = 10f;
            const int limit = 4000; //limit number of gizmos drawn, since handels draw is expensive 
            int drawn = 0;
            Handles.color = Color.cyan;
            for (int index = 0; index < _resultClosestPointsArray.Length; index++)
            {
                Vector3 p = _resultClosestPointsArray[index];
                float sqrDistance = (lastHitInfo.point - p).sqrMagnitude;
                if (sqrDistance > maxDistance * maxDistance) continue;

                Handles.DrawLine(p, p + new Vector3(0, .2f, 0));
                if (++drawn >= limit) break;
            }
        }
    }
}