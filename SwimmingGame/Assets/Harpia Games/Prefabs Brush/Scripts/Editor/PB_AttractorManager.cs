using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Label = UnityEngine.UIElements.Label;
using Button = UnityEngine.UIElements.Button;
using VisualElement = UnityEngine.UIElements.VisualElement;
using ClickEvent = UnityEngine.UIElements.ClickEvent;

#if UNITY_2022_1_OR_NEWER

#else
using UnityEditor.UIElements;
using DefaultEnumField = UnityEditor.UIElements.EnumField; // This works in 2021.3
//using DefaultEnumField = UnityEngine.UIElements.EnumField;
#endif

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PbAttractorManager
    {
        private const float MinDistance = 0.2f;
        private static PrefabBrushAttractor[] _attractors;
        private static PrefabBrushPivot _currentPivot;
        private static GameObject _lastObject;
        private static PrefabBrushAttractor _closestAttractor;
        private static VisualElement _section;
        private static Label _nameLabel;
        private static Label _numberLabel;

        private static int _currentIndex;
        private static PrefabBrushPivot[] _pivotsInChildren;
        private static Button _nextButton;
        private static Button _previousButton;

        public static void Init(VisualElement root)
        {
            _section = root.Q<VisualElement>("custom-pivot-selection");
            _nameLabel = _section.Q<Label>("custom-pivot-selection-name");
            _numberLabel = _section.Q<Label>("custom-pivot-selection-number");
            _previousButton = _section.Q<Button>("custom-pivot-selection-previous");
            _previousButton.RegisterCallback<ClickEvent>(OnPreviousPivot);
            _nextButton = _section.Q<Button>("custom-pivot-selection-next");
            _nextButton.RegisterCallback<ClickEvent>(OnNextPivot);

            UpdateUI();
        }

        public static void OnPreviousPivot(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbAttractorManager)}] OnPreviousPivot ");
#endif

            if (_pivotsInChildren.Length == 0)
            {
                PbHandlesExtension.WriteTextErrorTemp("No Pivots Found", PrefabBrush.instance.lastHitInfo);
                return;
            }

            PrefabBrush.instance.SetPivotMode(PrefabBrush.PivotMode.Prefab_Brush_Pivot_Component);
            _currentIndex--;
            if (_currentIndex < 0) _currentIndex = _pivotsInChildren.Length - 1;
            UpdateUI();
            ShowPivotHandlerMessage();
        }

        private static void ShowPivotHandlerMessage()
        {
            string t = $"{_currentIndex + 1} / {_pivotsInChildren.Length}";
            string pivotName = _currentPivot != null && !string.IsNullOrEmpty(_currentPivot.pivotName) ? "\n" + _currentPivot.pivotName : "";
            PbHandlesExtension.WriteTempText($"Selected Pivot {t}{pivotName}");
        }

        public static void OnNextPivot(ClickEvent evt)
        {
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbAttractorManager)}] OnNextPivot ");
#endif
            if (_pivotsInChildren.Length == 0)
            {
                PbHandlesExtension.WriteTextErrorTemp("No Pivots Found", PrefabBrush.instance.lastHitInfo);
                return;
            }

            //Ensure pivot mode is pivot
            PrefabBrush.instance.SetPivotMode(PrefabBrush.PivotMode.Prefab_Brush_Pivot_Component);

            _currentIndex++;
            if (_currentIndex >= _pivotsInChildren.Length) _currentIndex = 0;
            UpdateUI();
            ShowPivotHandlerMessage();
        }

        public static void UpdateUI()
        {
            PrefabBrush instance = PrefabBrush.instance;
            if (instance == null)
            {
                _section?.SetActive(false);
                return;
            }

            bool show = instance.GetPivotMode() == PrefabBrush.PivotMode.Prefab_Brush_Pivot_Component && instance.GetPaintMode() == PrefabBrush.PaintMode.Precision;

            _section?.SetActive(show);
            if (!show) return;

            if (_currentPivot == null)
            {
                _nameLabel.text = "No Pivot Found";
                _numberLabel.text = " - ";
                _previousButton.SetEnabled(false);
                _nextButton.SetEnabled(false);
                return;
            }

            bool enableButtons = _pivotsInChildren.Length > 1;
            _previousButton?.SetEnabled(enableButtons);
            _nextButton?.SetEnabled(enableButtons);

            _currentPivot = _pivotsInChildren[_currentIndex];
            _nameLabel.text = string.IsNullOrEmpty(_currentPivot.pivotName) ? _currentPivot.name : _currentPivot.pivotName;
            _numberLabel.text = $"{_currentIndex + 1} / {_pivotsInChildren.Length}";
        }

        public static bool HasAnyAttractorClose(Vector3 hitPos, out PrefabBrushAttractor outFoundAttractor)
        {
            outFoundAttractor = null;
            if (_currentPivot == null) return false;

            FindAttractors();
            float currentFoundDistance = Mathf.Infinity;
            _closestAttractor = null;

            foreach (PrefabBrushAttractor currentAttractor in _attractors)
            {
                //Simple Checks
                if (currentAttractor == null) continue;

                //Distance check
                float sqrDistance = Vector3.SqrMagnitude(hitPos - currentAttractor.GetAttractPosition());
                if (sqrDistance > currentFoundDistance) continue;

                _closestAttractor = currentAttractor;
                currentFoundDistance = sqrDistance;
            }

#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbAttractorManager)}] Searching for attractor in {_attractors.Length} - Found Closest {_closestAttractor != null}");
#endif

            if (_closestAttractor == null) return false;

            //Check if within radius
            float radius = _closestAttractor.GetRadius();
            radius *= radius;
            if (currentFoundDistance > radius) return false;

            outFoundAttractor = _closestAttractor;
            return true;
        }

        private static void FindAttractors()
        {
            if (_attractors != null) return;

            _attractors = Object.FindObjectsByType<PrefabBrushAttractor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            //Let's remove the attractors of the same parent
            PrefabBrushAttractor[] childAttractors = _lastObject.GetComponentsInChildren<PrefabBrushAttractor>();

            //Let's keep only the valid attractors
            List<PrefabBrushAttractor> keepList = new(_attractors.Length);

            foreach (PrefabBrushAttractor attractor in _attractors)
            {
                if (!_currentPivot.IsAttractedBy(attractor)) continue;

                bool isChild = false;
                foreach (PrefabBrushAttractor child in childAttractors)
                {
                    if (child != attractor) continue;
                    isChild = true;
                    break;
                }

                if (!isChild) keepList.Add(attractor);
            }

            _attractors = keepList.ToArray();
        }

        public static void DrawHandles()
        {
            if (!PrefabBrush.instance.isRaycastHit) return;

            //Always highlight the active pivot on the preview object so the user knows which one is the anchor
            if (_currentPivot != null)
            {
                Vector3 pivotPos = _currentPivot.GetPivotPosition();
                bool snapped = _closestAttractor != null;

                float r = HandleUtility.GetHandleSize(pivotPos) * 0.12f;
                PrefabBrushPivotEditor.HandlesDrawSphere(pivotPos, r, snapped ? Color.green : Color.cyan);

                string pivotLabel = string.IsNullOrEmpty(_currentPivot.pivotName) ? _currentPivot.name : _currentPivot.pivotName;
                string counter = _pivotsInChildren != null && _pivotsInChildren.Length > 1 ? $" ({_currentIndex + 1}/{_pivotsInChildren.Length})" : "";
                PrefabBrushAttractorEditor.DrawName(pivotPos, "Pivot " + pivotLabel + counter);
            }

            if (_closestAttractor == null) return;

            Handles.color = Color.yellow;
            Handles.DrawWireDisc(PrefabBrush.instance.lastHitInfo.point, Vector3.up, MinDistance);

            Handles.color = Color.green;
            Handles.DrawWireDisc(_closestAttractor.transform.position, Vector3.up, _closestAttractor.GetRadius());

            //Draw the connection from the active pivot to the attractor it snapped to
            if (_currentPivot != null)
            {
                Handles.color = Color.green;
                Handles.DrawDottedLine(_currentPivot.GetPivotPosition(), _closestAttractor.GetAttractPosition(), 4f);
            }
        }

        public static void Dispose()
        {
            _attractors = null;
            _currentPivot = null;
            _lastObject = null;
            _closestAttractor = null;

            //Empty array, not null - the pivot buttons read .Length
            _pivotsInChildren = Array.Empty<PrefabBrushPivot>();
            _currentIndex = 0;
        }

        public static void SetCurrentObject(GameObject tempGo)
        {
            if (_lastObject != null && _lastObject == tempGo) return;
            _lastObject = tempGo;

#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PbAttractorManager)}] Searching for pivot in {tempGo.name}");
#endif

            _currentPivot = null;

            _pivotsInChildren = tempGo.GetComponentsInChildren<PrefabBrushPivot>();
            if (_pivotsInChildren.Length == 0)
            {
                UpdateUI();
                return;
            }

            _currentIndex = Mathf.Clamp(_currentIndex, 0, _pivotsInChildren.Length - 1);
            _currentPivot = _pivotsInChildren[_currentIndex];

#if HARPIA_DEBUG
//            Debug.Log($"[{nameof(PB_AttractorManager)}] Found pivot {currentPivot?.name}", currentPivot);
#endif

            string[] array = _currentPivot.GetAttractedByArray();
            FindAttractors();
            UpdateUI();

            if (array.Length == 0) return;

            foreach (string attractedBy in array)
            {
                if (attractedBy == null) continue;
                bool any = _attractors.Any(attractor => attractor != null && attractedBy == attractor.GetAttractorName());
                if (any) return;
            }

            string list = string.Join(", ", array);
            Debug.LogWarning("Prefab Brush - The pivot is set to be attracted by names that are not in the scene. Please check your pivot.  " + list);
        }

        public static Vector3 CurrentPivotPosition()
        {
            if (_currentPivot == null) return Vector3.zero;
            return _currentPivot.transform.position;
        }

        public static Vector3 GetOCurrentOffset()
        {
            if (_currentPivot == null) return Vector3.zero;
            Vector3 pos1 = _lastObject.transform.position;
            Vector3 pos2 = _currentPivot.GetPivotPosition();
            return pos1 - pos2;
        }

        //-------------------------

        public static bool HasAttractor(GameObject prefabToPaint)
        {
            if (prefabToPaint == null) return false;
            return prefabToPaint.GetComponentInChildren<PrefabBrushAttractor>() != null;
        }

        public static bool HasCustomPivot(GameObject prefabToPaint)
        {
            if (prefabToPaint == null) return false;
            return prefabToPaint.GetComponentInChildren<PrefabBrushPivot>() != null;
        }

        public static Vector3 GetFirstPivotOffset(GameObject go)
        {
            PrefabBrushPivot firstPivot = go.GetComponentInChildren<PrefabBrushPivot>();
            if (firstPivot == null) return Vector3.zero;
            Vector3 pos1 = go.transform.position;
            Vector3 pos2 = firstPivot.transform.position;
            return pos1 - pos2;
        }
    }
}