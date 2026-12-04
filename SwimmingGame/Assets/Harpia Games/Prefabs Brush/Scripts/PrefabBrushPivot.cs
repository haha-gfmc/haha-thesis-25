using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Harpia.PrefabBrush
{
    [AddComponentMenu("Prefab Brush/Prefab Brush Pivot")]
    [HelpURL("https://app.gitbook.com/o/Hg6tmpfw4KGYAWpZ4sAT/s/StnSJtFVa8qAPtMowHno/detailed-guide/custom-pivots-attractors-and-snap")]
    public class PrefabBrushPivot : MonoBehaviour
    {
#if UNITY_EDITOR

        [Tooltip("The root object of the prefab brush this pivot belongs to")]
        public GameObject rootObject;

        [SerializeField]
        [Tooltip("When placing, this pivot aligns with any attractor whose name is in this list")]
        public string[] attractedBy;

        [SerializeField]
        [Tooltip("The name of this pivot, just for reference")]
        public string pivotName = "";

        public Vector3 pivotOffset;

        private PrefabBrushObject parent;
        private MeshRenderer _meshRenderer;

        private void OnValidate()
        {
            hideFlags = HideFlags.DontSaveInBuild;

            if (_meshRenderer == null) _meshRenderer = GetComponentInParent<MeshRenderer>();
        }

        public bool IsAttractedBy(PrefabBrushAttractor prefabBrushPivot)
        {
            if (attractedBy == null) return false;
            return attractedBy.Contains(prefabBrushPivot.AttractorName);
        }

        public bool SameParent(PrefabBrushAttractor currentAttractor)
        {
            if (parent == null) parent = GetComponentInParent<PrefabBrushObject>();
            return parent == currentAttractor.GetParent();
        }

        public string[] GetAttractedByArray()
        {
            return attractedBy;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AttractTo(PrefabBrushAttractor attractor)
        {
            transform.position = attractor.GetAttractPosition() + transform.position - GetPivotPosition();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 GetPivotPosition()
        {
            return transform.TransformPoint(pivotOffset);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetPivotPosition(Vector3 worldPos)
        {
            pivotOffset = transform.InverseTransformPoint(worldPos);
        }

        public void FindRootGameObject()
        {
            if (rootObject != null) return;

            PrefabBrushObject parentPbo = BetterGetComponentInParent<PrefabBrushObject>();
            if (parentPbo != null)
            {
                rootObject = parentPbo.gameObject;
                return;
            }

            MeshRenderer meshRenderer = BetterGetComponentInParent<MeshRenderer>();
            if (meshRenderer != null)
            {
                rootObject = meshRenderer.gameObject;
                return;
            }

            rootObject = transform.root.gameObject;
        }

        private T BetterGetComponentInParent<T>() where T : Component
        {
            T comp = GetComponent<T>();
            return comp != null ? comp : GetComponentInParent<T>();
        }

        public void SnapToClosestVertex()
        {
            MeshRenderer msr = GetComponent<MeshRenderer>();
            if (msr == null)
            {
                Debug.LogWarning($"[{nameof(PrefabBrushPivot)}] No MeshRenderer found on {gameObject.name}");
                return;
            }

            MeshFilter mf = msr.GetComponent<MeshFilter>();
            if (mf == null)
            {
                Debug.LogWarning($"[{nameof(PrefabBrushPivot)}] No MeshFilter found on {gameObject.name}");
                return;
            }

            Mesh mesh = mf.sharedMesh;
            if (mesh == null)
            {
                Debug.LogWarning($"[{nameof(PrefabBrushPivot)}] No shared Mesh found on {gameObject.name}");
                return;
            }

            Vector3 closestVertex = Vector3.zero;
            Vector3 refPoint = GetPivotPosition();
            float minDistance = float.MaxValue;
            bool found = false;

            foreach (Vector3 vertex in mesh.vertices)
            {
                Vector3 worldVertex = msr.transform.TransformPoint(vertex);
                float sqrDistance = (refPoint - worldVertex).sqrMagnitude;
                if (sqrDistance < minDistance)
                {
                    minDistance = sqrDistance;
                    closestVertex = worldVertex;
                    found = true;
                }
            }

            if (found) SetPivotPosition(closestVertex);
        }

        public Vector3 GetOffsetToRootGameObject()
        {
            if (rootObject == null) return Vector3.zero;
            if (rootObject == gameObject) return Vector3.zero;
            return rootObject.transform.position - transform.position;
        }

        public void SetObjectPositionByPivot(Vector3 pivotPosition)
        {
            if (rootObject == null) return;

            Vector3 offsetToPivot = rootObject.transform.position - GetPivotPosition();
            rootObject.transform.position = pivotPosition + offsetToPivot;
        }

        private void Reset()
        {
            FindRootGameObject();
        }
#endif
    }
}