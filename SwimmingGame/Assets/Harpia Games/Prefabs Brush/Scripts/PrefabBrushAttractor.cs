using System.Runtime.CompilerServices;
using UnityEngine;
using Object = UnityEngine.Object;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Harpia.PrefabBrush
{
    [AddComponentMenu("Prefab Brush/Prefab Brush Attractor")]
    [HelpURL("https://app.gitbook.com/o/Hg6tmpfw4KGYAWpZ4sAT/s/StnSJtFVa8qAPtMowHno/detailed-guide/custom-pivots-attractors-and-snap")]
    public class PrefabBrushAttractor : MonoBehaviour
    {
#if UNITY_EDITOR
        [SerializeField]
        private string attractorName = "";

        [SerializeField]
        [Tooltip("Local offset from the attractor where the pivot is placed. Set it using scene handles.")]
        internal Vector3 localOffset = Vector3.zero;

        public string AttractorName => attractorName;

        [SerializeField]
        [Min(0.01f)]
        public float attractorRadius = 0.25f;

        public float AttractionRadiusSQR => attractorRadius * attractorRadius;

        private PrefabBrushObject parent;

        private void OnValidate()
        {
            hideFlags = HideFlags.DontSaveInBuild;
        }

        public Object GetParent()
        {
            if (parent == null) parent = GetComponentInParent<PrefabBrushObject>();
            return parent;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string GetAttractorName()
        {
            return attractorName;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetRadius()
        {
            return attractorRadius;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 GetAttractPosition()
        {
            return transform.TransformPoint(localOffset);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetLocalOffset(Vector3 worldPos)
        {
            localOffset = transform.InverseTransformPoint(worldPos);
        }

        [ContextMenu("Duplicate Component")]
        private void DuplicateComponent()
        {
            GameObject o;
            PrefabBrushAttractor newC = (o = gameObject).AddComponent<PrefabBrushAttractor>();
            newC.attractorName = attractorName;
            newC.localOffset = localOffset;
            newC.attractorRadius = attractorRadius;
            EditorUtility.SetDirty(o);
        }
#endif
    }
}