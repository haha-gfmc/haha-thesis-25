using System.Diagnostics.CodeAnalysis;
using UnityEngine;
using UnityEngine.Profiling;

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PbMeshRaycaster
    {
        private const string RaycastShaderName = "PrefabBrush_MeshRaycaster";
        private static int _kernelIndexRaycast;
        private static uint _threadGroupSizeX;
        private static uint _threadGroupSizeY;
        private static uint _threadGroupSizeZ;

        private static ComputeShader _raycastShader;

        private static ComputeBuffer _trianglesBuffer;
        private static ComputeBuffer _vertexBuffer;
        private static ComputeBuffer _resultBufferHits;
        private static ComputeBuffer _resultNormalsBuffer;
        private static float[] _hitDistances;
        private static Vector3[] _resultNormals;
        private static int _sizeX1;

        public static bool Raycast(Ray r, Mesh batchMesh, out MeshRaycastResult result)
        {
            InitRaycast();

            if (batchMesh == null || batchMesh.vertexCount == 0)
            {
                result = new MeshRaycastResult();
                return false;
            }

#if HARPIA_DEBUG
            Profiler.BeginSample("Prefab Brush - Mesh Raycaster");
#endif

            //Inputs
            if (_vertexBuffer == null)
            {
#if HARPIA_DEBUG
                Debug.Log($"[PB Mesh Raycaster] Initializing raycastShader - {batchMesh.vertexCount} vertices");
#endif

                UpdateMesh(batchMesh);
            }

            _raycastShader.SetVector(PB_ShaderProps.RayOrigin, r.origin);
            _raycastShader.SetVector(PB_ShaderProps.RayDirection, r.direction);

            _raycastShader.Dispatch(_kernelIndexRaycast, _sizeX1, (int)_threadGroupSizeY, (int)_threadGroupSizeZ);

            _resultBufferHits.GetData(_hitDistances);
            _resultNormalsBuffer.GetData(_resultNormals);

            float maxDistance = Mathf.Infinity;
            int resultIndex = -1;
            for (int index = _hitDistances.Length - 1; index >= 0; index--)
            {
                float distance = _hitDistances[index];
                if (distance >= 1_000_000) continue;
                if (distance < maxDistance)
                {
                    maxDistance = distance;
                    resultIndex = index;
                }
            }

            //No collision ray
            if (resultIndex == -1)
            {
                result = new MeshRaycastResult();
                return false;
            }

            Vector3 pos = r.origin + r.direction * maxDistance;

            result = new MeshRaycastResult(pos, _resultNormals[resultIndex], maxDistance);

#if HARPIA_DEBUG
            Profiler.EndSample();
#endif

            return true;
        }

        public static void Dispose()
        {
            _trianglesBuffer?.Dispose();
            _vertexBuffer?.Dispose();
            _resultBufferHits?.Dispose();
            _resultNormalsBuffer?.Dispose();

            _hitDistances = null;
            _trianglesBuffer = null;
            _vertexBuffer = null;
            _resultBufferHits = null;
            _resultNormalsBuffer = null;
            _sizeX1 = 0;
        }

        private static void InitRaycast()
        {
            if (_raycastShader != null) return;

            PB_ShaderProps.FindShader(RaycastShaderName, ref _raycastShader);
            _kernelIndexRaycast = _raycastShader.FindKernel("MeshRaycastCS");
            _raycastShader.GetKernelThreadGroupSizes(_kernelIndexRaycast, out _threadGroupSizeX, out _threadGroupSizeY, out _threadGroupSizeZ);
        }

        public static void UpdateMesh(Mesh batchMesh)
        {
            if (batchMesh == null) return;

            if (batchMesh.vertexCount < 3)
            {
                Debug.LogError($"{PrefabBrush.DebugLogStart} PB MeshRaycaster - Error - Combined Mesh has less than 3 vertices");
                return;
            }

            Vector3[] vertices = batchMesh.vertices;
            int[] triangles = batchMesh.triangles;

            //A rebuilt combined mesh needs rebuilt GPU buffers. Releasing first prevents
            //orphaned ComputeBuffers when the raycast batch changes during an editor session.
            Dispose();
            InitRaycast();

            _raycastShader.SetFloat(PB_ShaderProps.Epsilon, Mathf.Epsilon);
            _raycastShader.SetMatrix(PB_ShaderProps.WorldToLocalMatrix, Matrix4x4.identity);

            _vertexBuffer = new ComputeBuffer(vertices.Length, sizeof(float) * 3);
            _vertexBuffer.SetData(vertices);
            _raycastShader.SetBuffer(_kernelIndexRaycast, PB_ShaderProps.VertexBuffer, _vertexBuffer);

            _trianglesBuffer = new ComputeBuffer(triangles.Length, sizeof(int));
            _trianglesBuffer.SetData(triangles);
            _raycastShader.SetBuffer(_kernelIndexRaycast, PB_ShaderProps.TriangleBuffer, _trianglesBuffer);

            _hitDistances = new float[triangles.Length / 3];
            _resultBufferHits = new ComputeBuffer(_hitDistances.Length, sizeof(float));
            _resultBufferHits.SetData(_hitDistances);
            _raycastShader.SetBuffer(_kernelIndexRaycast, PB_ShaderProps.ResultHits, _resultBufferHits);

            _resultNormals = new Vector3[_hitDistances.Length];
            _resultNormalsBuffer = new ComputeBuffer(_hitDistances.Length, sizeof(float) * 3);
            _resultNormalsBuffer.SetData(_resultNormals);
            _raycastShader.SetBuffer(_kernelIndexRaycast, PB_ShaderProps.ResultNormals, _resultNormalsBuffer);

            _sizeX1 = Mathf.CeilToInt((float)_hitDistances.Length / _threadGroupSizeX + 1);
        }
    }
}