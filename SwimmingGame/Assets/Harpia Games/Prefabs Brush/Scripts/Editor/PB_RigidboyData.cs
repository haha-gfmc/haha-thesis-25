//Available on the asset store at
//https://assetstore.unity.com/packages/tools/utilities/prefab-brush-easy-object-placement-tool-260560?aid=1100lACye&utm_campaign=unity_affiliate&utm_medium=affiliate&utm_source=partnerize-linkmaker
//Harpia Games Studio - 2026
// Copyright (c) Harpia Games. All rights reserved.

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;

namespace Harpia.PrefabBrush
{
    [Serializable]
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public struct RigidbodyData
    {
        [SerializeField]
        private Rigidbody rb;

        private GameObject _targetObject;

        [FormerlySerializedAs("OriginalIsKinematic")]
        [SerializeField]
        private bool originalIsKinematic;

        private bool? _originalConvave;

        [FormerlySerializedAs("OriginalCollisionMode")]
        [SerializeField]
        private CollisionDetectionMode originalCollisionMode;

        [SerializeField]
        private int originalLayer;

        /// <summary>
        ///     A dictionary to store the original layers of colliders
        /// </summary>
        private Dictionary<Collider, int> _colliderOriginalLayers;

        /// <summary>
        ///     This body was added by prefab brush, to make it interact with physics
        /// </summary>
        private Rigidbody _addedBody;

        private Collider _addedCollider;

        /// <summary>
        ///     Used to save the previous configuration of the rigidbody before applying the brush settings
        /// </summary>
        public static List<RigidbodyData> allRigidbodies = new();

        /// <summary>
        ///     Fast lookup of the rigidbodies currently wrapped by RigidbodyData
        /// </summary>
        private static readonly HashSet<Rigidbody> TrackedBodies = new();

        public static bool IsTracked(Rigidbody body)
        {
            return body != null && TrackedBodies.Contains(body);
        }

        /// <summary>
        ///     Attention: This method will also add a Rigidbody component if none is found!
        /// </summary>
        public static void AddRigidbodyToList(GameObject go, Rigidbody targetBody, int desiredLayer, bool isNewSpawned, PbPhysicsSimulator.AffectMode affectMode)
        {
            if (go == null) return;

            if (targetBody == null) targetBody = go.GetComponent<Rigidbody>();
            if (targetBody != null && targetBody.isKinematic) return; //No physics should be applied to kinematic rigidbodies

#if HARPIA_DEBUG
            Debug.Log($"[Prefab Brush] Add Rigidbody {go.gameObject.name}");
#endif

            //Cache the data
            RigidbodyData data = new(go, targetBody, desiredLayer, isNewSpawned, affectMode);
            allRigidbodies.Add(data);
            if (data.rb != null) TrackedBodies.Add(data.rb);
        }

        private RigidbodyData(GameObject body, Rigidbody targetBody, int desiredLayer, bool isNewSpawed, PbPhysicsSimulator.AffectMode affectMode)
        {
            _addedBody = null;
            _addedCollider = null;
            _originalConvave = null;

            //Lets check if we need to add a rigidbody
            if (targetBody == null)
            {
                _addedBody = body.AddComponent<Rigidbody>();
                rb = _addedBody;

                //Add the collider
                if (_addedBody.GetComponent<Collider>() == null)
                {
                    //Lets find the first mesh renderer
                    MeshRenderer firstMeshRenderer = null;
                    firstMeshRenderer = body.GetComponentInChildren<MeshRenderer>();
                    if (firstMeshRenderer != null)
                    {
                        _addedCollider = body.AddComponent<MeshCollider>();
                        MeshFilter meshFilter = firstMeshRenderer.GetComponent<MeshFilter>();
                        MeshCollider addedMeshCol = (MeshCollider)_addedCollider;
                        if (meshFilter != null) addedMeshCol.sharedMesh = meshFilter.sharedMesh;
                        addedMeshCol.convex = true;
                    }

                    //If no mesh renderer found, add a box collider
                    else
                    {
                        _addedCollider = body.AddComponent<BoxCollider>();
                    }
                }
                else if (_addedBody.TryGetComponent(out MeshCollider ms))
                {
                    _originalConvave = ms.convex;
                    //unity concave mesh collider is not supported when used with dynamic rigidbody gameobjects
                    ms.convex = true;
                }
            }

            //Else use the existing one
            else
            {
                rb = targetBody;
            }

            //Cache original values
            originalCollisionMode = rb.collisionDetectionMode;
            originalIsKinematic = rb.isKinematic;
            originalLayer = rb.gameObject.layer;
            _targetObject = body;

            //Cheange the layer
            if (desiredLayer >= 0) rb.gameObject.layer = desiredLayer;

            //Cache the colliders original layers
            _colliderOriginalLayers = new Dictionary<Collider, int>();
            Collider[] colliders = body.GetComponentsInChildren<Collider>();
            foreach (Collider col in colliders)
            {
                GameObject colGo = col.gameObject;
                _colliderOriginalLayers[col] = colGo.layer;
                if (desiredLayer >= 0) colGo.layer = desiredLayer;
            }

            //Apply the changes
            bool rbIsKinematic = !(isNewSpawed || affectMode == PbPhysicsSimulator.AffectMode.All);

            rb.isKinematic = rbIsKinematic;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            if (!rb.isKinematic)
            {
                rb.angularVelocity = Vector3.zero;
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = Vector3.zero;
#else
            rb.velocity = Vector3.zero;
#endif
            }
        }

        public void RestoreRigidBody()
        {
            if (rb != null) TrackedBodies.Remove(rb);

            //Restore colliders layers
            if (_colliderOriginalLayers != null)
                foreach (KeyValuePair<Collider, int> kvp in _colliderOriginalLayers)
                {
                    Collider colliderKey = kvp.Key;
                    if (colliderKey == null) continue;
                    colliderKey.gameObject.layer = kvp.Value;
                    EditorUtility.SetDirty(colliderKey);
                }

            if (rb != null)
            {
                rb.collisionDetectionMode = originalCollisionMode;
                rb.isKinematic = originalIsKinematic;
                rb.gameObject.layer = originalLayer;
            }

            if (_addedBody != null) Object.DestroyImmediate(_addedBody);
            if (_addedCollider != null) Object.DestroyImmediate(_addedCollider);
            else if (_originalConvave.HasValue && _targetObject.TryGetComponent(out MeshCollider ms)) ms.convex = _originalConvave.Value;

            allRigidbodies.Remove(this);
            EditorUtility.SetDirty(_targetObject);
        }

        /// <summary>
        ///     Counts the rigidbodies currently being simulated and how many of them are asleep
        /// </summary>
        public static void GetSleepCounts(out int total, out int asleep)
        {
            total = 0;
            asleep = 0;

            foreach (RigidbodyData data in allRigidbodies)
            {
                if (data.rb == null || data.rb.isKinematic) continue;
                total++;
                if (data.rb.IsSleeping()) asleep++;
            }
        }

        public static void Dispose()
        {
            if (allRigidbodies == null) return;
            while (allRigidbodies.Count > 0)
            {
                if (allRigidbodies[0].rb == null)
                {
                    allRigidbodies.RemoveAt(0);
                    continue;
                }

                allRigidbodies[0].RestoreRigidBody();
            }

            TrackedBodies.Clear();
        }
    }
}