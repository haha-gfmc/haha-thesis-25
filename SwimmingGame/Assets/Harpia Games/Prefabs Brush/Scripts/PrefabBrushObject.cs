//Available on the asset store at
//https://assetstore.unity.com/packages/tools/utilities/prefab-brush-easy-object-placement-tool-260560?aid=1100lACye&utm_campaign=unity_affiliate&utm_medium=affiliate&utm_source=partnerize-linkmaker
//Harpia Games Studio - 2026
// Copyright (c) Harpia Games. All rights reserved.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
#endif

// ReSharper disable ConvertIfStatementToConditionalTernaryExpression

namespace Harpia.PrefabBrush
{
    /// <summary>
    ///     This script allows any game object to be interacted with by the Prefab Brush.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Prefab Brush/Prefab Brush Object", 1)]
    [SuppressMessage("Domain reload", "UDR0002:Domain Reload Analyzer")]
    public class PrefabBrushObject : MonoBehaviour
    {
#if UNITY_EDITOR

        private static float _clippingSliderValuePlacing = 1;
        private static float _clippingSliderValueErasing = 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void StaticInit()
        {
            _clippingSliderValuePlacing = 1;
            _clippingSliderValueErasing = 1;
        }

        public struct RadiusBounds
        {
            public Vector3 pivot;
            public float clippingRadiusPlacing;
            public float clippingRadiusErasing;
            public readonly float originalRadius;

            public RadiusBounds(Bounds cachedBounds)
            {
                originalRadius = (cachedBounds.extents.x + cachedBounds.extents.z) / 2f;
                clippingRadiusPlacing = originalRadius * _clippingSliderValuePlacing;
                clippingRadiusErasing = originalRadius * _clippingSliderValueErasing;

#if HARPIA_DEBUG
                // Debug.Assert(clippingSliderValuePlacing < 0, "clippingSliderValuePlacing is <= 0");
                // Debug.Assert(originalRadius < 0, "originalRadius is <= 0");
                // Debug.Assert(clippingRadiusPlacing < 0, "clippingRadiusPlacing is <= 0");
                // Debug.Assert(clippingRadiusErasing < 0, "clippingRadiusErasing is <= 0");
#endif

                pivot = cachedBounds.center;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal bool Intersects(Vector3 pointPoint, float radius2, bool isDeleting)
            {
                return Intersects(pivot, isDeleting ? clippingRadiusErasing : clippingRadiusPlacing, pointPoint, radius2);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private bool Intersects(Vector3 p1, float r1, Vector3 p2, float r2)
            {
                float sum = r1 + r2;
                float radiusSumSqr = sum * sum;
                return (p1 - p2).sqrMagnitude < radiusSumSqr;
            }
        }

        //Transforms
        private Vector3 _lastBoundsPosition;
        private Vector3 _lastBoundsScale;
        private Quaternion _lastBoundsRotation;

        //Bounds
        private RadiusBounds _cachedRadiusBounds;
        private Bounds _cachedBounds;

        [SerializeField]
        private bool drawGizmos;

        [Tooltip("Radius of the gizmo sphere handler. Only used when 'Draw Gizmos Sphere Handler' is enabled.")]
        [Min(0.001f)]
        [SerializeField]
        private float handlerRadius = 0.001f;

        [Tooltip("Allow this object to be erased by the Prefab Brush.")]
        public bool erasable = true;

        [Tooltip("When enabled, ignores the global clipping tolerance slider and uses the custom 'Clipping Size' below.")]
        public bool overrideClippingSize;

        [Tooltip("Custom clipping radius (world units) around the center. Requires Override Clipping Size; needs no renderer.")]
        [Min(0f)]
        public float clippingSize = 1f;

        [Tooltip("When enabled, blocks placing a new object that would overlap an existing one, preventing clipping.")]
        internal bool meshClippingChecks = true;

#pragma warning disable UDR0001
        private static PrefabBrushObject[] _brushObjectsCache;
        private static List<PrefabBrushObject> _toDispose;
#pragma warning restore UDR0001

        [SerializeField]
        [HideInInspector]
        private MeshCollider addedCollider;

        [SerializeField]
        [HideInInspector]
        private Rigidbody addedBody;

        private bool _hasCachedBounds;

        /// <summary>
        ///     Initializes the PrefabBrushObject, called by the painter when a new object is painted.
        /// </summary>
        /// <param name="isUsingPhysics">
        ///     When painting with physics, adds a collider and rigidbody to this object.
        /// </param>
        /// <param name="makeErasable">If this object can be erasable by the erase mode</param>
        /// <param name="clippingTest">If this object should be evaluated when checking the clipping </param>
        public void Init(bool makeErasable, bool clippingTest)
        {
            erasable = makeErasable;
            meshClippingChecks = clippingTest;

            hideFlags = HideFlags.DontSaveInBuild;

            InitCachedBounds();
        }

        private void Start()
        {
            //Lets destroy this object to release memory
            Destroy(this);
        }

        private void DrawBoundsEraser2(Vector3 hitPos, float drawBoundsDistanceSqr, float radiusInterectValue, bool usePlacingRadius)
        {
            float distanceSqr = (transform.position - hitPos).sqrMagnitude;
            if (distanceSqr > drawBoundsDistanceSqr) return;

            bool intersects = _cachedRadiusBounds.Intersects(hitPos, radiusInterectValue, usePlacingRadius);
            Handles.zTest = CompareFunction.LessEqual;
            //Objects overriding their clipping tolerance ignore the slider, so highlight them in cyan.
            if (intersects)
                Handles.color = Color.red;
            else
                Handles.color = overrideClippingSize ? Color.cyan : Color.yellow;
            Transform transform1 = transform;
            float r = usePlacingRadius ? _cachedRadiusBounds.clippingRadiusPlacing : _cachedRadiusBounds.clippingRadiusErasing;
            Handles.DrawWireArc(_cachedRadiusBounds.pivot, transform1.up, transform1.right, 360, r);
        }

        public static void DrawBoundsCircles(Vector3 hitPos, float drawBoundsDistance, float radiusIntersectValue, bool usePlacingRadius)
        {
            PrefabBrushObject[] all = GetBrushObjects();
            drawBoundsDistance = Mathf.Clamp(drawBoundsDistance, 20f, 130f);
            drawBoundsDistance *= drawBoundsDistance;
            for (int index = 0; index < all.Length; index++)
            {
                PrefabBrushObject brushObject = all[index];
                if (brushObject == null) continue;
                //Always show objects overriding their clipping tolerance so they remain visible in the focus preview.
                if (!brushObject.erasable && !brushObject.overrideClippingSize) continue;
                brushObject.DrawBoundsEraser2(hitPos, drawBoundsDistance, radiusIntersectValue, usePlacingRadius);
            }
        }

        private void OnValidate()
        {
            hideFlags = HideFlags.DontSaveInBuild;
        }

        public static PrefabBrushObject[] GetBrushObjects()
        {
            if (_brushObjectsCache == null) ForceInit();
            return _brushObjectsCache;
        }

        public static Bounds GetBoundsStatic(Transform obj)
        {
            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();

            if (renderers.Length == 0) return new Bounds(obj.position, Vector3.zero);

            Bounds bounds = renderers[0].bounds;
            for (int index = 1; index < renderers.Length; index++)
            {
                Renderer renderer = renderers[index];
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }

        public RadiusBounds GetBoundsSphere()
        {
            if (transform.localScale == _lastBoundsScale &&
                transform.position == _lastBoundsPosition &&
                transform.rotation == _lastBoundsRotation)
                return _cachedRadiusBounds;

            InitCachedBounds();

            return _cachedRadiusBounds;
        }

        public Bounds GetBounds()
        {
            if (transform.localScale == _lastBoundsScale &&
                transform.position == _lastBoundsPosition &&
                transform.rotation == _lastBoundsRotation)
                return _cachedBounds;

            InitCachedBounds();

            return _cachedBounds;
        }

        private void OnDrawGizmosSelected()
        {
            if (!enabled) return;

            if (!drawGizmos) return;

            //Draw the bounds
            if (_cachedRadiusBounds.clippingRadiusPlacing == 0 || _cachedBounds.size.sqrMagnitude == 0) InitCachedBounds();

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(_cachedRadiusBounds.pivot, _cachedRadiusBounds.originalRadius);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(_cachedRadiusBounds.pivot, _cachedRadiusBounds.clippingRadiusPlacing);

            Gizmos.color = Color.blue;
            Gizmos.DrawWireCube(_cachedBounds.center, _cachedBounds.size);
        }

        public void InitCachedBoundsIfNeeded()
        {
            if (_hasCachedBounds) return;
            InitCachedBounds();
        }

        [ContextMenu("Initialize Cached Bounds")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void InitCachedBounds()
        {
            _cachedBounds = GetBoundsStatic(transform);

            Transform t = transform;
            Vector3 pos = t.position;

            _cachedRadiusBounds = new RadiusBounds(_cachedBounds);

            if (overrideClippingSize)
            {
                //Absolute radius, ignores object bounds
                _cachedRadiusBounds.clippingRadiusPlacing = clippingSize;
                _cachedRadiusBounds.clippingRadiusErasing = clippingSize;
            }

            _lastBoundsPosition = pos;
            _lastBoundsScale = t.localScale;
            _lastBoundsRotation = t.rotation;
            _hasCachedBounds = true;
        }

        public static bool HasPhysicalCollider(GameObject o)
        {
            if (o == null) return false;
            //Copy this method to prefabBrushObject
            foreach (Collider collider in o.GetComponentsInChildren<Collider>())
            {
                if (!collider.enabled) continue;
                if (collider.isTrigger) continue;
                return true;
            }

            return false;
        }

        private static bool HasValidRigidbody(GameObject o)
        {
            //Copy this method to prefabBrushObject
            foreach (Rigidbody rigidbody in o.GetComponentsInChildren<Rigidbody>())
                if (!rigidbody.isKinematic)
                    return true;

            return false;
        }

        public static void Dispose(bool removePhysicalComponents = true)
        {
            if (removePhysicalComponents && _toDispose != null)
            {
                bool removed = false;
                foreach (PrefabBrushObject o in _toDispose)
                {
                    if (o == null) continue;
                    o.DisposeObject();
                    removed = true;
                }

                _toDispose.Clear();
                if (removed) Debug.Log("[Prefab Brush] Colliders and Rigidbodies removed");
                //PB_HandlesExtension.WriteTempText("Colliders and Rigidbodies removed", 1.2f);
#if HARPIA_DEBUG
                Debug.Log("[PrefabBrushObject] Dispose physics objects");
#endif
            }

            if (_brushObjectsCache == null) return;

            foreach (PrefabBrushObject obj in _brushObjectsCache)
            {
                if (obj == null) continue;
                obj.DisposeObject();
            }

            _brushObjectsCache = null;

#if HARPIA_DEBUG
            Debug.Log("[PrefabBrushObject] Dispose _brushObjectsCache");
#endif
        }

        private void DisposeObject()
        {
            if (addedCollider != null) DestroyImmediate(addedCollider);
            if (addedBody != null) DestroyImmediate(addedBody);
        }

        public static void ForceInit()
        {
#if HARPIA_DEBUG
            Debug.Log("[PrefabBrushObject]FindObjectsByType - Forcing Init of brush objects cache");
#endif
#if UNITY_2022_2_OR_NEWER
            _brushObjectsCache = FindObjectsByType<PrefabBrushObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#else
            _brushObjectsCache = FindObjectsOfType<PrefabBrushObject>();
#endif
            foreach (PrefabBrushObject brushObject in _brushObjectsCache) brushObject.InitCachedBounds();
        }

        public static void SetClippingSize(float value, bool isPlacing)
        {
            if (isPlacing)
            {
                if (Math.Abs(_clippingSliderValuePlacing - value) < .001f) return;
                _clippingSliderValuePlacing = value;
            }
            else
            {
                if (Math.Abs(_clippingSliderValueErasing - value) < 0.001f) return;
                _clippingSliderValueErasing = value;
            }

            PrefabBrushObject[] all = GetBrushObjects();
            foreach (PrefabBrushObject brushObject in all)
            {
                if (brushObject == null) continue;
                brushObject.UpdateClippingSize(isPlacing);
            }
        }

        private void UpdateClippingSize(bool isPlacing)
        {
            // Objects overriding the clipping size ignore the global tolerance slider.
            if (overrideClippingSize)
            {
                //Absolute radius, ignores object bounds
                _cachedRadiusBounds.clippingRadiusPlacing = clippingSize;
                _cachedRadiusBounds.clippingRadiusErasing = clippingSize;
                return;
            }

            if (isPlacing)
            {
                _cachedRadiusBounds.clippingRadiusPlacing = _cachedRadiusBounds.originalRadius * _clippingSliderValuePlacing;
                return;
            }

            _cachedRadiusBounds.clippingRadiusErasing = _cachedRadiusBounds.originalRadius * _clippingSliderValueErasing;
        }

        public bool BoundsIntersect(Vector3 raycastHitPoint, float radius, bool isDeleting)
        {
            //Debug.Log($"Bounds interects isPlacing {isPlacing} - meshClippingChecks {meshClippingChecks}");
            if (!meshClippingChecks) return false;
            if (_cachedBounds.center == Vector3.zero && _cachedBounds.size == Vector3.zero) InitCachedBounds();
            return _cachedRadiusBounds.Intersects(raycastHitPoint, radius, isDeleting);
        }

        public static void SetClippingSize(Slider clippingToleranceSlider, Slider clippingsliderValueErase)
        {
            _clippingSliderValuePlacing = 1 - clippingToleranceSlider.value;
            _clippingSliderValueErasing = 1 - clippingsliderValueErase.value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Bounds GetCachedBounds()
        {
            return _cachedBounds;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetBoundsRadius()
        {
            return _cachedRadiusBounds.originalRadius;
        }

        /// <summary>Effective placing-clip radius, honoring the custom override.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetEffectiveClippingRadius(float placingTolerance)
        {
            //Override ignores the global tolerance slider
            if (overrideClippingSize) return _cachedRadiusBounds.clippingRadiusPlacing;
            return _cachedRadiusBounds.originalRadius * placingTolerance;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 GetCenter()
        {
            return _cachedBounds.center;
        }

        public static T[] Find<T>(bool includeInactive) where T : Object
        {
#if UNITY_2022_2_OR_NEWER
            return FindObjectsByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#else
            return UnityEngine.Object.FindObjectsOfType<T>(includeInactive);
#endif
        }

        //End
#endif
    }
}