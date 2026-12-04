using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PbPrecisionModeManager
    {
        //A shortcut changes the target rotation in a single editor event. Keep repainting until
        //the preview reaches that target so the visual transition does not advance in chunks.
        private const float RotationSettleAngle = 0.05f;
        private const float MaxRotationInterpolationDelta = 1f / 60f;
        private const float ShortcutRotationLerpSpeed = 35f;

        /// <summary>
        ///     This object is the parent of the temporary preview object
        /// </summary>
        private static GameObject _tempGo;

        private static GameObject _prefabToPaint;
        private static GameObject _lastPlacedObject;

        private static Vector3 _currentScale = Vector3.one;
        public static float currentScaleProps = 1;
        private static Vector3 _currentOffset = Vector3.zero;
        private static Vector3 _freeOffsetPosition;

        /// <summary>
        ///     Scrollwheel height offset, kept separate from the template offset so it can optionally persist
        /// </summary>
        private static float _scrollYOffset;

        //Rotations
        private static Vector3 _shortcutRotation = Vector3.zero;
        private static Quaternion _freeRotationValue;
        internal static float freeScale = 1f;
        internal static bool resetAfterPlace = true;
        private static Bounds _lastDrawBounds;
        public static double lastPaintTime;
        private static bool _isShortcutRotationAnimating;
        public static PbPrefabUI SelectedPrefabUI { get; private set; }

        private static bool KeepOffsets => PrefabBrush.instance != null
                                           && PrefabBrush.instance.keepPrecisionOffsetsToggle != null
                                           && PrefabBrush.instance.keepPrecisionOffsetsToggle.value;

        private static RaycastHit Hit => PrefabBrush.instance.lastHitInfo;
        private static float DeltaTime => PrefabBrush.deltaTime;
        private static bool AlignWithHit => PrefabBrush.instance.toggleAlignToHit.value;

        private static bool RandomPrefabAfterPlace => PrefabBrush.instance.precisionModeChangePrefabToggle.value;

        public static GameObject PrefabToPaint
        {
            get
            {
                if (_prefabToPaint != null) return _prefabToPaint;
                SetPrefabToPaint(PrefabBrush.instance.GetRandomPrefab(true));
                return _prefabToPaint;
            }
        }

        /// <summary>
        ///     Restores the precision offsets saved in the template
        /// </summary>
        public static void LoadOffsetsFromTemplate(PrefabBrushTemplate template)
        {
            if (template == null) return;
            _shortcutRotation = template.precisionRotationOffset;
            _scrollYOffset = template.precisionHeightOffset;
        }

        /// <summary>
        ///     Mirrors the current precision offsets into the temporary template,
        ///     so saving the template also saves them
        /// </summary>
        private static void SaveOffsetsToTemplate()
        {
            PrefabBrushTemplate template = PrefabBrush.instance == null ? null : PrefabBrush.instance._temporaryTemplate;
            if (template == null) return;
            template.precisionRotationOffset = _shortcutRotation;
            template.precisionHeightOffset = _scrollYOffset;
        }

        public static void DrawTemporaryPrefab(RaycastHit hitPoint, Vector3 size = default, bool lerp = true)
        {
            if (_tempGo == null) return;

            PrefabAttributes props = SelectedPrefabUI.customProps;
            float lerpSpeed = PB_SnappingManager.IsUsingGridSnap() ? 40 : 20;
            Transform meshObj = _tempGo.transform.GetChild(0);

            //Scale
            Vector3 scale = props.useCustomScale ? props.GetScale() * currentScaleProps : PrefabBrushTool.MultiplyVec3(_currentScale, _prefabToPaint.transform.lossyScale);
            scale *= freeScale;
            scale *= PbSceneFeedback.GetPrecisionPreviewScaleMultiplier();

            //offset

            //Position
            Vector3 hitPointPos = PB_SnappingManager.TryToGetPositionOnGrid(hitPoint.point); //Grid snapping
            if (PB_SnappingManager.IsUsingGridSnap())
                PbSceneFeedback.UpdateSnapMagnet(hitPoint.point, hitPointPos, hitPoint.normal);

            //Align To Hit
            if (AlignWithHit) hitPointPos += Hit.normal * PrefabBrush.instance.alignToHitDistance.value;

            //Lerp the scale
            meshObj.transform.localScale = Vector3.Lerp(meshObj.transform.localScale, scale, DeltaTime * lerpSpeed);

            //Lerp the position
            Vector3 pos;

            //Offset
            Vector3 offset = CalculateFinalOffset(props);

            if (lerp)
            {
                Vector3 currentPos = _tempGo.transform.position;
                Vector3 finalPos = hitPointPos + offset;
                float distanceSqr = (finalPos - currentPos).sqrMagnitude;
                const float maxDistance = 10;

                //Check if the object is too far from the desired position
                if (distanceSqr > maxDistance * maxDistance) pos = finalPos;
                else pos = Vector3.Lerp(currentPos, finalPos, DeltaTime * lerpSpeed);
            }
            else
            {
                pos = hitPointPos + offset;
            }

            _tempGo.transform.position = pos;
            PbSceneFeedback.UpdatePrecisionPreviewPosition(pos, hitPoint.normal);

            //Rotation
            PrefabBrush.RotationTypes rotationType = props.useCustomRotationMode ? props.rotationMode : PrefabBrush.instance.rotationField.GetMode();
#if HARPIA_DEBUG
//            Debug.Log("Free rot value "+ _freeRotationValue);
#endif
            Quaternion finalRot = PbRotationHelper.GetFinalRot(_tempGo, _shortcutRotation, _freeRotationValue, rotationType, false, props.GetRotation());

            //Use a capped delta so an editor stall cannot make a shortcut rotation jump straight
            //to its target on the next repaint.
            float rotationDeltaTime = Mathf.Min(DeltaTime, MaxRotationInterpolationDelta);
            float rotationSpeed = _isShortcutRotationAnimating ? Mathf.Max(lerpSpeed, ShortcutRotationLerpSpeed) : lerpSpeed;
            float rotationLerpFactor = 1f - Mathf.Exp(-rotationSpeed * rotationDeltaTime);
            meshObj.transform.rotation = Quaternion.Slerp(meshObj.transform.rotation, finalRot, rotationLerpFactor);

            if (_isShortcutRotationAnimating && Quaternion.Angle(meshObj.transform.rotation, finalRot) <= RotationSettleAngle)
            {
                meshObj.transform.rotation = finalRot;
                _isShortcutRotationAnimating = false;
            }

            //Set the pivot and local position
            PrefabBrush.PivotMode pivotMode = props.useCustomPivotMode ? props.pivotMode : PrefabBrush.instance.GetPivotMode();
            meshObj.localPosition = PrefabBrush.instance.GetLocalPosition(meshObj.gameObject, pivotMode);

            if (pivotMode == PrefabBrush.PivotMode.Prefab_Brush_Pivot_Component)
            {
                PbAttractorManager.SetCurrentObject(meshObj.gameObject);
                meshObj.transform.position += PbAttractorManager.GetOCurrentOffset();
            }

            //Ensure its enabled
            if (!_tempGo.activeInHierarchy) _tempGo.SetActive(true);

            //Draw
            PrefabBrushTool.DrawDottedLines(hitPoint, offset);
            PrefabBrushTool.DrawGuideLines(hitPoint);

            //Draw the bounds
            if (PrefabBrush.instance.showBoundsToggle.value)
            {
                //Draw bounds here
                //Debug.LogError("Draw bounds here");
            }

            _lastDrawBounds = PrefabBrushObject.GetBoundsStatic(_tempGo.transform);
        }

        private static Vector3 CalculateFinalOffset(PrefabAttributes props)
        {
            Vector3 offset = props.useCustomOffset ? props.GetOffset() : _currentOffset;
            offset += _freeOffsetPosition;
            offset.y += _scrollYOffset;
            return offset;
        }

        public static void UpdateTerrainFit(bool allowOnRepaint = false)
        {
            if (_tempGo == null) return;

            double timeDiff = EditorApplication.timeSinceStartup - lastPaintTime;
            if (timeDiff < 1) return; //Don't update terrain fit if we just painted, to avoid performance issues

            PbTerrainHandler.TerrainFit(_lastDrawBounds, Hit, allowOnRepaint);
        }

        public static void SetPrefabToPaint(PbPrefabUI ui)
        {
            if (ui == null)
            {
#if HARPIA_DEBUG
                Debug.LogError("(SetPrefabToPaint) ui param is null");
#endif
                return;
            }

            _isShortcutRotationAnimating = false;
            Quaternion newObjectRotation = Quaternion.Euler(_shortcutRotation);
            newObjectRotation *= PbRotationHelper.GetRandomRotation();

            if (resetAfterPlace) ResetAll();

            //destroy temp mesh
            if (_tempGo != null)
            {
                newObjectRotation = _tempGo.transform.rotation;
                Object.DestroyImmediate(_tempGo);
            }

            if (_lastPlacedObject != null) newObjectRotation = _lastPlacedObject.transform.rotation;

            SelectedPrefabUI = ui;
            SelectedPrefabUI.Select();

            //Create a new tempMesh
            GameObject meshObj = Object.Instantiate(SelectedPrefabUI.prefabToPaint);
            meshObj.name = "Prefab Brush Preview Mesh";
            meshObj.hideFlags = HideFlags.HideAndDontSave;

            //Create a new Temp GO
            if (_tempGo != null) Object.DestroyImmediate(_tempGo);
            _tempGo = new GameObject { name = "Prefab Brush Preview Object", hideFlags = HideFlags.HideAndDontSave };

            //Set the parent
            meshObj.transform.SetParent(_tempGo.transform);
            meshObj.transform.localPosition = Vector3.zero;
            meshObj.transform.localRotation = Quaternion.identity;
            meshObj.transform.localScale = _currentScale;

            //Update
            _tempGo.transform.position = Hit.point + _currentOffset;
            _tempGo.transform.rotation = newObjectRotation;

            //Update physics
            foreach (Collider col in _tempGo.GetComponentsInChildren<Collider>()) col.enabled = false;
            foreach (Rigidbody rb in _tempGo.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true;

            //Enable temp go
            if (_tempGo != null)
            {
                bool boolVal = false;
                if (EditorWindow.mouseOverWindow != null) boolVal = EditorWindow.mouseOverWindow.GetType() == typeof(SceneView);
                _tempGo.SetActive(boolVal);
            }

            SelectedPrefabUI.customProps.Dispose();
            _prefabToPaint = SelectedPrefabUI.prefabToPaint;

            UpdateTransformValues();
            PbAttractorManager.SetCurrentObject(_tempGo);
            PbSceneFeedback.PlayPrecisionPreviewPop();
        }

        public static void UpdateTransformValues()
        {
            UpdateCurrentScale();
            UpdateCurrentRotation();
            UpdateCurrentOffset();
        }

        public static void SetPrefabToPaint()
        {
#if HARPIA_DEBUG
            Debug.Log("[Precision Mode] Setting prefab to paint...");
#endif
            _lastPlacedObject = null;

            SelectedPrefabUI = PbPrefabUI.GetSelectedPrefab();
            if (SelectedPrefabUI != null) SelectedPrefabUI.Select();

            //Deselect all UI
            foreach (PbPrefabUI prefabs in PrefabBrush.instance.currentPrefabs)
            {
                if (prefabs == SelectedPrefabUI) continue;
                prefabs.Deselect();
            }

            SetPrefabToPaint(SelectedPrefabUI);
        }

        public static bool PaintPrefab(Transform parent)
        {
#if HARPIA_DEBUG
            Debug.Log($"[Precision Mode] Painting prefab... prefabToPaint is null {_prefabToPaint == null}");
#endif

            //Find Prefab To Paint
            if (_prefabToPaint == null)
            {
                SelectedPrefabUI = PbPrefabUI.GetSelectedPrefab();
                if (SelectedPrefabUI != null) _prefabToPaint = SelectedPrefabUI.prefabToPaint;
            }

            if (_prefabToPaint == null)
            {
                Debug.LogError($"{PrefabBrush.DebugLogStart} No prefab to paint, please select one");
                return false;
            }

            //Instantiate
            _lastPlacedObject = PrefabUtility.InstantiatePrefab(_prefabToPaint) as GameObject;
            if (_lastPlacedObject == null) _lastPlacedObject = Object.Instantiate(_prefabToPaint);
            if (_lastPlacedObject == null)
            {
                Debug.LogError($"{PrefabBrush.DebugLogStart} [Code PMM01] Could not instantiate a new Object, Please contact support. harpiagamesstudio@gmail.com");
                return false;
            }

            //Get Reference Object
            if (_tempGo == null) SetPrefabToPaint();
            if (_tempGo == null)
            {
                Debug.LogError($"{PrefabBrush.DebugLogStart} [Code PMM02] Could Not Paint Prefab - Please contact support. harpiagamesstudio@gmail.com");
                return false;
            }

            //Transform
            Transform meshObject = _tempGo.transform.GetChild(0);
            if (meshObject == null) meshObject = _tempGo.transform;
            if (meshObject == null)
            {
                Debug.LogError($"{PrefabBrush.DebugLogStart} [Code PMM03] Could Not Paint Prefab - Please contact support. harpiagamesstudio@gmail.com");
                return false;
            }

            _lastPlacedObject.transform.position = meshObject.transform.position;
            _lastPlacedObject.transform.rotation = meshObject.rotation;

            Vector3 localScale = meshObject.lossyScale;

            //Parenting
            if (parent != null)
            {
                localScale = PrefabBrushTool.EvaluateLocalScale(parent.lossyScale, localScale);
                _lastPlacedObject.transform.SetParent(parent);
            }

            //Scale
            _lastPlacedObject.transform.localScale = localScale;

            //Register
            PrefabBrush.RegisterObject(_lastPlacedObject);
            PbSceneFeedback.PlayPlacementPulse(_lastPlacedObject.transform.position, Hit.normal);

            //Add mesh to batcher
            PB_MeshBatcher.AddMeshToBatch(_lastPlacedObject);
            PB_MeshBatcher.AddMeshToVertexBatch(_lastPlacedObject);

            //Apply Deformation
            //_lastDrawBounds = PrefabBrushObject.GetBoundsStatic(_lastPlacedObject.transform);
            PbTerrainHandler.ApplyDeformationIfNeeded(Hit, _lastDrawBounds);
            lastPaintTime = EditorApplication.timeSinceStartup;

            //Undo
            RegisterUndo();

            //Change prefab
            if (RandomPrefabAfterPlace) SetPrefabToPaint(PrefabBrush.instance.GetRandomPrefab(true));

            Object.DestroyImmediate(_tempGo);

#if HARPIA_DEBUG
            Debug.Log("[Precision Mode] Prefab painted...", _lastPlacedObject);
#endif
            PbAttractorManager.Dispose();

            PrefabBrush.instance.vfxObject?.ShowEffect(_lastPlacedObject);

            return true;
        }

        public static Vector3 AddToRotation(float value)
        {
            PrefabAttributes customProps = SelectedPrefabUI.customProps;
            bool useCustomRotation = customProps.useCustomRotationMode;

            if (float.IsNaN(value) || value == 0) value = 15;
            if (float.IsNaN(_shortcutRotation.y)) _shortcutRotation.y = 0;

            if (useCustomRotation)
            {
                customProps.AddToRotation(value);
                StartShortcutRotationAnimation();
                return customProps.GetRotation();
            }

            float rotationYValue = _shortcutRotation.y + value;
            _shortcutRotation.y = rotationYValue;
            SaveOffsetsToTemplate();
            StartShortcutRotationAnimation();

            return _tempGo.transform.GetChild(0).rotation.eulerAngles;
        }

        public static Vector3 IncreaseSize(float p0)
        {
            PrefabAttributes customProps = SelectedPrefabUI.customProps;
            if (customProps.useCustomScale)
            {
                currentScaleProps += p0;
                currentScaleProps = Mathf.Clamp(currentScaleProps, 0.1f, 1000f);
                return _tempGo.transform.localScale * currentScaleProps;
            }

            _currentScale += _currentScale * p0;

            const float min = 0.05f;
            const float max = 1000f;

            //clamp
            _currentScale = new Vector3(Mathf.Clamp(_currentScale.x, min, max), Mathf.Clamp(_currentScale.y, min, max), Mathf.Clamp(_currentScale.z, min, max));

            PrefabBrush.instance.scaleField.TrySetValue(PrefabBrush.Vector3Mode.Fixed, _currentScale);

            return _currentScale;
        }

        //Called by the shortcuts with scroll
        public static void RotateCurrentObject(Vector3 worldRot)
        {
            _shortcutRotation += worldRot;
            _shortcutRotation = new Vector3(FixRotationValue(_shortcutRotation.x), FixRotationValue(_shortcutRotation.y), FixRotationValue(_shortcutRotation.z));
            SaveOffsetsToTemplate();
            StartShortcutRotationAnimation();

            PrefabBrush brush = PrefabBrush.instance;
            Vector3 displayRotation = _tempGo.transform.GetChild(0).rotation.eulerAngles;
            PbHandlesExtension.WriteVector3(displayRotation, brush.lastHitInfo, "Rotation", "°");
            return;

            float FixRotationValue(float v)
            {
                //v %= 360f;
                v = PrefabBrushTool.RoundTo(v, 0.001f);
                return v;
            }
        }

        public static void AddScale(float p)
        {
            if (_tempGo == null) return;
            if (_tempGo.transform.childCount == 0) return;

            Vector3 newScale = _currentScale + _currentScale * p;

            if (newScale.x <= 0.0001f) return;
            if (newScale.y <= 0.0001f) return;
            if (newScale.z <= 0.0001f) return;

            PrefabBrush brush = PrefabBrush.instance;
            _currentScale = newScale;
            PbHandlesExtension.WriteVector3(_tempGo.transform.GetChild(0).lossyScale, brush.lastHitInfo, "Scale", "");
        }

        private static void RegisterUndo()
        {
            PB_UndoManager.AddToUndo(_lastPlacedObject);
            PB_UndoManager.RegisterUndo();
        }

        public static Vector3 GetNewObjectPosition()
        {
            GameObject go = _lastPlacedObject == null ? _tempGo : _lastPlacedObject;
            return go.transform.position;
        }

        //Called when a prefab is removed; if it's the one being painted, stop painting it
        public static void OnPrefabRemoved(PbPrefabUI removedPrefab)
        {
            if (removedPrefab == null) return;

            bool isSelected = SelectedPrefabUI == removedPrefab;
            bool isPrefabToPaint = _prefabToPaint != null && _prefabToPaint == removedPrefab.prefabToPaint;
            if (!isSelected && !isPrefabToPaint) return;

#if HARPIA_DEBUG
            Debug.Log("[Precision Mode] Removed prefab was the current painting prefab - disposing");
#endif

            DisposePrecisionMode();
            SelectedPrefabUI = null;
        }

        public static void DisposePrecisionMode()
        {
            _isShortcutRotationAnimating = false;

            if (_tempGo != null)
                Object.DestroyImmediate(_tempGo);

            _lastPlacedObject = null;
            _prefabToPaint = null;
            PbPrefabUI.Dispose(null);
            currentScaleProps = 1;

            //Keep the scroll height offset if the user opted in (matches rotation behavior)
            if (!KeepOffsets) _scrollYOffset = 0;

            ResetAll();

            if (_tempGo != null)
                foreach (Transform o in _tempGo.transform)
                    Object.DestroyImmediate(o.gameObject);
        }

        public static void HideObject()
        {
            _isShortcutRotationAnimating = false;
            if (_tempGo != null) _tempGo.gameObject.SetActive(false);
        }

        public static void ShowObject()
        {
            if (_tempGo != null)
            {
                _tempGo.gameObject.SetActive(true);
                return;
            }

            SetPrefabToPaint();
        }

        public static void SetRotation(Vector3 newRotation)
        {
            _shortcutRotation = newRotation;
            SaveOffsetsToTemplate();
            StartShortcutRotationAnimation();
        }

        /// <summary>
        ///     Keeps the Scene View repainting while a shortcut-driven rotation eases to its target.
        /// </summary>
        public static void UpdateShortcutRotationAnimation()
        {
            if (!_isShortcutRotationAnimating) return;

            if (_tempGo == null || !_tempGo.activeInHierarchy)
            {
                _isShortcutRotationAnimating = false;
                return;
            }

            SceneView.RepaintAll();
        }

        private static void StartShortcutRotationAnimation()
        {
            if (_tempGo == null || !_tempGo.activeInHierarchy) return;

            _isShortcutRotationAnimating = true;
            SceneView.RepaintAll();
        }

        public static void AddShortcuts()
        {
            if (PrefabBrush.instance.GetPaintMode() != PrefabBrush.PaintMode.Precision) return;

            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.increaseRadius);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.decreaseRadius);

            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.rotateRight, true);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.rotateLeft);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.randomRotation);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.randomScale);

            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.nextPrefab, true);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.previousPrefab);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.normalizeSize);

            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.nextPivot, true);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.previousPivot);

            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.terrainFitOffset, true);

            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.rotationXShortcut, true, true);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.rotationYShortcut, false, true);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.rotationZShortcut, false, true);

            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.changeScaleShortcut, true, true);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.yDisplacementShortcut, false, true);

            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.changeMode, true);
            PbShortcutManager.ShowShortcuts(PB_ModularShortcuts.exitTool);
        }

        public static Vector3 NormalizeSize()
        {
            _currentScale = Vector3.one;
            if (_tempGo != null) _tempGo.transform.GetChild(0).localScale = _currentScale;
            return _currentScale;
        }

        public static void SetCurrentObjectActive(bool b)
        {
            if (_tempGo == null) return;
            _tempGo.SetActive(b);
        }

        public static void SetCurrentObjectPos(Vector3 point)
        {
            if (_tempGo == null) return;
            _tempGo.transform.position = point;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void UpdateCurrentOffset()
        {
            _currentOffset = PrefabBrush.instance.offsetField.GetValue(true, Hit);

            //Keep the scrollwheel height offset between placements if the user opted in
            if (!KeepOffsets && _scrollYOffset != 0)
            {
                _scrollYOffset = 0;
                SaveOffsetsToTemplate();
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void UpdateCurrentScale()
        {
            _currentScale = PrefabBrush.instance.scaleField.GetValue(true, Hit);
        }

        public static void UpdateCurrentRotation()
        {
            //Keep the scrollwheel rotation between placements if the user opted in
            if (KeepOffsets) return;

            PrefabBrush.RotationTypes rotationMode = PrefabBrush.instance.rotationField.GetMode();
            switch (rotationMode)
            {
                case PrefabBrush.RotationTypes.Fixed:
                    ResetRotations();
                    break;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void UpdateCurrentRotation(Vector3 value)
        {
            _shortcutRotation = value;
            SaveOffsetsToTemplate();
        }

        public static void AdjustDistanceY(float scrollValue)
        {
            _scrollYOffset += scrollValue;
            SaveOffsetsToTemplate();
            Vector3 displayOffset = _currentOffset + new Vector3(0, _scrollYOffset, 0);
            PbHandlesExtension.WriteVector3(displayOffset, PrefabBrush.instance.lastHitInfo, $"Offset {scrollValue}", "");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static GameObject GetDrawingObject()
        {
            return _tempGo;
        }

        public static bool IsScaleZero()
        {
            return _tempGo.transform.GetChild(0).localScale == Vector3.zero;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool HasObject()
        {
            if (_tempGo == null) return false;
            return _tempGo.transform.childCount > 0;
        }

        public static void ResetRotations()
        {
            _shortcutRotation = Vector3.zero;
            SaveOffsetsToTemplate();
        }

        public static void UpdateFreeRotation(Vector2 mouseDelta)
        {
            Transform cameraTransform = PrefabBrush.instance.sceneCamera.transform;
            Transform objectTransform = _tempGo.transform.GetChild(0);

            const float rotationSpeed = 1f;
            float rotSpeed = Mathf.Max(0.1f, rotationSpeed);

            Vector3 rot = mouseDelta * rotSpeed;
            rot.x = -rot.x;
            rot.z = 0;

            Vector3 relativeUp = cameraTransform.TransformDirection(Vector3.up);
            Vector3 relativeRight = cameraTransform.TransformDirection(Vector3.right);

            Vector3 objectRelativeUp = objectTransform.InverseTransformDirection(relativeUp);
            Vector3 objectRelativeRight = objectTransform.InverseTransformDirection(relativeRight);

            Quaternion rotateBy = Quaternion.AngleAxis(rot.x, objectRelativeUp) * Quaternion.AngleAxis(-rot.y, objectRelativeRight);

            _freeRotationValue *= rotateBy;
        }

        public static void UpdateFreeOffset(Vector2 mouseDelta)
        {
            Transform cameraTransform = PrefabBrush.instance.sceneCamera.transform;
            Transform objectTransform = _tempGo.transform.GetChild(0);

            float distanceFromCamera = Vector3.Distance(cameraTransform.position, objectTransform.position);

            Vector3 relativeRight = cameraTransform.TransformDirection(Vector3.right);
            Vector3 objectRelativeRight = objectTransform.InverseTransformDirection(relativeRight);
            Vector3 objectRelativeUp = Vector3.up;

            _freeOffsetPosition += (objectRelativeRight * mouseDelta.x + objectRelativeUp * mouseDelta.y) * (distanceFromCamera * .004f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector3 GetCurrentRotationVec3()
        {
            return _tempGo.transform.GetChild(0).rotation.eulerAngles;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Quaternion GetCurrentFreeRotation()
        {
            return _freeRotationValue;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector3 GetCurrentFreeOffset()
        {
            return _freeOffsetPosition;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float GetCurrentFreeScale()
        {
            return freeScale;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ResetFreeRotation()
        {
            _freeRotationValue = Quaternion.identity;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ResetFreeOffset()
        {
            _freeOffsetPosition = Vector3.zero;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ResetFreeScale()
        {
            freeScale = 1f;
        }

        public static void ResetAll()
        {
            ResetFreeOffset();
            ResetFreeRotation();
            ResetFreeScale();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector3 GetCurrentPositionVec3()
        {
            return _tempGo.transform.position;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void SetScale(Vector3 randomScale)
        {
            _currentScale = randomScale;
        }

        public static void DrawHitPoint(RaycastHit lastHitInfo)
        {
            if (!PrefabBrush.instance.showRaycastHitPoint.value) return;

            // Draw the first sphere with a lower zIndex
            const float radius = .1f;
            Handles.zTest = CompareFunction.LessEqual;
            Handles.color = new Color(0f, 0.96f, 1f, 0.2f);
            Handles.SphereHandleCap(0, lastHitInfo.point, Quaternion.identity, radius, EventType.Repaint);

            //draw a line showing the normal
            Handles.color = new Color(0f, 0.96f, 1f, 0.7f);
            Handles.DrawLine(lastHitInfo.point, lastHitInfo.point + lastHitInfo.normal.normalized * 0.25f, 1f);

            // Draw the second sphere with a higher zIndex
            Handles.zTest = CompareFunction.Greater;
            Handles.color = new Color(0f, 0.96f, 1f, 0.43f);
            Handles.SphereHandleCap(0, lastHitInfo.point, Quaternion.identity, radius, EventType.Repaint);
        }

        public static void UpdateFreeScale(Vector3 mouseDelta)
        {
            if (mouseDelta.x == 0 || Mathf.Approximately(mouseDelta.x, 0)) return;

            //X axis -> right
            float multiplier = mouseDelta.x > 0 ? 1 : -1;

            const float sensitivity = 0.005f;
            freeScale += mouseDelta.magnitude * sensitivity * multiplier;
            if (freeScale < 0.0001f) freeScale = 0.0001f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector3 GetCurrentScaleVec3()
        {
            return _tempGo.transform.GetChild(0).lossyScale;
        }

        public static void DrawFreeOffsetLine(RaycastHit lastHitInfo)
        {
            if (_freeOffsetPosition == Vector3.zero) return;
            if (_tempGo == null) return;

            Handles.color = Color.yellow;
            Vector3 p = lastHitInfo.point;
            Vector3 finalPos = _tempGo.transform.position;
            Handles.DrawDottedLine(p, finalPos, 5f);

            float xMag = finalPos.x - p.x;
            float zMag = finalPos.z - p.z;
            float yMag = finalPos.y - p.y;

            Vector3 upPoint1 = p + Vector3.up * yMag;
            //Vector3 upPoint2 = finalPos - Vector3.up * yMag;
            //Vector3 forwardPoint1 = upPoint1 + Vector3.forward * zMag;
            Vector3 forwardPoint2 = p + Vector3.forward * zMag;

            // X-axis
            Handles.color = Color.red;
            Handles.DrawDottedLine(p, p + Vector3.right * xMag, 5f);
            // Y-axis
            Handles.color = Color.green;
            Handles.DrawDottedLine(p, upPoint1, 5f);

            // Z-axis
            Handles.color = Color.blue;
            Handles.DrawDottedLine(p, forwardPoint2, 5f);
        }

        public static void UpdateTerrainFitOffset(Vector2 currentDelta)
        {
            PbTerrainHandler.Deformation.AddOffset(currentDelta.y * .1f);
        }
    }
}