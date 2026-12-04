using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.UIElements;
using Label = UnityEngine.UIElements.Label;
using VisualElement = UnityEngine.UIElements.VisualElement;

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public static class PbShortcutManager
    {
        private const string ShortcutProfileId = "Prefab Brush Shortcuts";
        private static List<VisualElement> _toAdd;
        private static VisualElement _lastParent;
        private static string _previousProfile;

        public static void ClearShortcuts()
        {
            _toAdd?.Clear();
            if (_lastParent != null) _lastParent.Clear();
        }

        public static void ShowShortcuts(PB_ModularShortcuts.ShortcutData data, bool addSpace = false, bool useScrollWheel = false)
        {
            if (data == null) return;
            VisualElement shortCutElement = new() { style = { flexDirection = FlexDirection.Row, marginTop = addSpace ? 10 : 5 }, pickingMode = PickingMode.Ignore };

            CreateShortcutLabel(data, shortCutElement);

            if (useScrollWheel) AddScrollWheel(shortCutElement);

            Label label = new() { text = data.shortCutName, style = { unityTextAlign = TextAnchor.MiddleLeft }, pickingMode = PickingMode.Ignore };

            shortCutElement.Add(label);

            _toAdd ??= new List<VisualElement>();
            _toAdd.Add(shortCutElement);
        }

        public static void ApplyTo(VisualElement parent)
        {
            parent.Clear();

            if (_toAdd == null) return;
            if (_toAdd.Count == 0) return;

            //No header label needed - the parent is the "Shortcuts" foldout now

            foreach (VisualElement element in _toAdd) parent.Add(element);

            _toAdd.Clear();
        }

        public static void ChangeProfile()
        {
            IShortcutManager sm = ShortcutManager.instance;
            //if (sm == null) return;

            _previousProfile = sm.activeProfileId;
            IEnumerable<string> availableProfileIds = sm.GetAvailableProfileIds();
            if (!availableProfileIds.Contains(ShortcutProfileId)) sm.CreateProfile(ShortcutProfileId);

            sm.activeProfileId = ShortcutProfileId;

            //ID: Tools/Toggle Pivot Orientation      binding: X
            //ID: Tools/Toggle Pivot Position      binding: Z
            sm.RebindShortcut("Tools/Toggle Pivot Orientation", new ShortcutBinding());
            sm.RebindShortcut("Tools/Toggle Pivot Position", new ShortcutBinding());
            sm.RebindShortcut("Tools/Transform", new ShortcutBinding());
            sm.RebindShortcut("Tools/View", new ShortcutBinding());
            sm.RebindShortcut("Tools/Move", new ShortcutBinding());
            sm.RebindShortcut("Tools/Scale", new ShortcutBinding());
            sm.RebindShortcut("Tools/Rect", new ShortcutBinding());

            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

            EditorApplication.quitting -= Dispose;
            EditorApplication.quitting += Dispose;

            AssemblyReloadEvents.beforeAssemblyReload -= Dispose;
            AssemblyReloadEvents.beforeAssemblyReload += Dispose;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange obj)
        {
            Dispose();
        }

        public static void Dispose()
        {
            if (ShortcutManager.instance.activeProfileId != ShortcutProfileId) return;

            if (_previousProfile == ShortcutProfileId || string.IsNullOrEmpty(_previousProfile)) _previousProfile = "Default";

            ShortcutManager.instance.activeProfileId = _previousProfile;
        }

        private static void AddScrollWheel(VisualElement parent)
        {
            Label plus = new() { text = "+", style = { marginRight = 5 } };

            parent.Add(plus);

            Label shortcutLabel = new() { text = "ScrollWheel", style = { unityTextAlign = TextAnchor.MiddleCenter, marginRight = 5 }, pickingMode = PickingMode.Ignore };

            shortcutLabel.SetBorderColor(Color.grey);
            shortcutLabel.SetBorderRadius(5);
            shortcutLabel.SetBorderPadding(2);
            shortcutLabel.style.minWidth = 20;
            shortcutLabel.style.height = 20;

            parent.Add(shortcutLabel);
            _lastParent = parent;
        }

        private static void CreateShortcutLabel(PB_ModularShortcuts.ShortcutData data, VisualElement parent)
        {
            Label shortcutLabel = new() { text = data.GetKeyText(), style = { unityTextAlign = TextAnchor.MiddleCenter, marginRight = 5 }, pickingMode = PickingMode.Ignore };

            shortcutLabel.SetBorderColor(Color.grey);
            shortcutLabel.SetBorderRadius(5);
            shortcutLabel.SetBorderPadding(2);
            shortcutLabel.style.minWidth = 20;
            shortcutLabel.style.height = 20;

            parent.Add(shortcutLabel);
            _lastParent = parent;
        }
    }
}