using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

// Part of PolyPaint, a vertex colour painting tool for Unity by @artofsully

namespace PolyPaint
{

// Window open/close
[EditorToolbarElement(Id, typeof(SceneView))]
public class OpenButton : EditorToolbarButton
{
    public const string Id = "PolyPaint/OpenButton";

    public OpenButton()
    {
        text = "PolyPaint";
        tooltip = "Toggle PolyPaint vertex colour painter.";
        style.alignSelf = Align.Center;
        RefreshIcon();
        schedule.Execute(RefreshIcon).Every(Polling.RefreshIntervalMs);
        clicked += Toggle;
    }

    // Retry every tick if the AssetDatabase wasn't ready at construction
    private void RefreshIcon()
    {
        if (icon != null) return;
        Texture2D texture = IconLoader.LoadBundledTexture("PolyPaint_Icon");
        if (texture != null) icon = texture;
    }

    private static void Toggle()
    {
        if (EditorWindow.HasOpenInstances<Window>())
            EditorWindow.GetWindow<Window>().Close();
        else
            Window.OpenWindow();
    }
}


// Polling cadence for toolbar buttons that mirror PolyPaint window state
internal static class Polling
{
    public const long RefreshIntervalMs = 150;
}

// Shared sizing for PolyPaint overlay buttons
internal static class OverlayLayout
{
    public const float RowHeight = 22f;
    public const float GroupGap = 4f;
    public const float LabelGap = 4f;

    // Labelled button section
    public static VisualElement CreateLabelledSection(string labelText, bool horizontal, out VisualElement buttonContainer)
    {
        VisualElement container = new();
        container.style.flexDirection = horizontal ? FlexDirection.Row : FlexDirection.Column;
        container.style.alignItems = Align.Center;
        container.style.justifyContent = Justify.Center;
        container.style.alignSelf = Align.Center;

        Label label = new(labelText);
        label.style.unityTextAlign = TextAnchor.MiddleCenter;
        label.style.marginTop = 0;
        label.style.marginBottom = horizontal ? 0 : 1;
        label.style.marginLeft = horizontal ? LabelGap : 0;
        label.style.marginRight = horizontal ? LabelGap : 0;
        label.style.paddingTop = 0;
        label.style.paddingBottom = 0;
        container.Add(label);

        buttonContainer = new VisualElement();
        buttonContainer.style.flexDirection = horizontal ? FlexDirection.Row : FlexDirection.Column;
        buttonContainer.style.alignItems = Align.Center;
        container.Add(buttonContainer);

        return container;
    }

    // Adds an element to a row as its own group
    public static void AddGroup(VisualElement row, bool horizontal, VisualElement element)
    {
        if (row.childCount > 0)
        {
            if (horizontal) element.style.marginLeft = GroupGap;
            else element.style.marginTop = GroupGap;
        }
        row.Add(element);
    }

    // Wraps children in a connected button strip
    public static VisualElement CreateButtonStrip(bool horizontal, params VisualElement[] children)
    {
        VisualElement strip = new();
        strip.style.flexDirection = horizontal ? FlexDirection.Row : FlexDirection.Column;
        strip.style.alignSelf = Align.Center;
        foreach (VisualElement child in children)
        {
            if (!horizontal)
            {
                child.style.marginTop = 0;
                child.style.marginBottom = 0;
            }
            strip.Add(child);
        }
        if (horizontal) EditorToolbarUtility.SetupChildrenAsButtonStrip(strip);
        return strip;
    }
}

// Elements that need to redraw themselves when the overlay switches between horizontal and vertical docks
internal interface IOverlayOrientationAware
{
    void ApplyOrientation(bool horizontal);
}

// Tracks the current overlay orientation and notifies registered elements when it changes
internal static class OverlayLayoutState
{
    private static readonly List<IOverlayOrientationAware> _elements = new();
    public static bool Horizontal { get; private set; } = true;

    public static void Register(IOverlayOrientationAware element)
    {
        _elements.Add(element);
        element.ApplyOrientation(Horizontal);
    }

    public static void Unregister(IOverlayOrientationAware element) => _elements.Remove(element);

    public static void SetHorizontal(bool horizontal)
    {
        if (Horizontal == horizontal) return;
        Horizontal = horizontal;
        for (int elementIndex = _elements.Count - 1; elementIndex >= 0; elementIndex--)
            _elements[elementIndex].ApplyOrientation(horizontal);
    }
}

// Tracks whether the mouse is currently over any PolyPaint overlay element
internal static class OverlayHover
{
    private static int _hoverCount;
    public static bool PointerInside => _hoverCount > 0;

    public static void Attach(VisualElement element)
    {
        element.RegisterCallback<MouseEnterEvent>(OnEnter);
        element.RegisterCallback<MouseLeaveEvent>(OnLeave);
        element.RegisterCallback<DetachFromPanelEvent>(OnDetach);
    }

    private static void OnEnter(MouseEnterEvent evt) => _hoverCount++;
    private static void OnLeave(MouseLeaveEvent evt) { if (_hoverCount > 0) _hoverCount--; }
    private static void OnDetach(DetachFromPanelEvent evt) { if (_hoverCount > 0) _hoverCount--; }
}

// Coloured square mirroring the PolyPaint window border state
[EditorToolbarElement(Id, typeof(SceneView))]
public class StateIndicator : VisualElement
{
    public const string Id = "PolyPaint/StateIndicator";

    private const float SquareSize = 12f;
    private const float SideMargin = 4f;

    public StateIndicator()
    {
        style.width = SquareSize;
        style.height = SquareSize;
        style.marginLeft = SideMargin;
        style.marginRight = SideMargin;
        style.alignSelf = Align.Center;
        schedule.Execute(Refresh).Every(Polling.RefreshIntervalMs);
        Refresh();
    }

    private void Refresh()
    {
        style.backgroundColor = Window.CurrentStateColour;
    }
}

// Icon toggle mirroring a PolyPaint bool
public abstract class ToggleBase : EditorToolbarToggle
{
    private readonly string _bundledIconName;
    private bool _lastKnownProSkin;

    protected ToggleBase(string bundledIconName, string tooltipText)
    {
        tooltip = tooltipText;
        _bundledIconName = bundledIconName;
        _lastKnownProSkin = EditorGUIUtility.isProSkin;
        RefreshIcon();
        this.RegisterValueChangedCallback(OnValueChanged);
        schedule.Execute(Refresh).Every(Polling.RefreshIntervalMs);
        Refresh();
    }

    private void OnValueChanged(ChangeEvent<bool> evt)
    {
        Window window = Window.ActiveWindow;
        if (window == null)
        {
            // Window closed mid-click, snap back without re-firing
            SetValueWithoutNotify(false);
            return;
        }
        Apply(window, evt.newValue);
    }

    // Only re-pull when the tint has gone missing or the skin flipped
    private void RefreshIcon()
    {
        bool skinChanged = EditorGUIUtility.isProSkin != _lastKnownProSkin;
        if (icon != null && !skinChanged) return;
        _lastKnownProSkin = EditorGUIUtility.isProSkin;
        Texture2D fresh = IconLoader.LoadBundledIconTinted(_bundledIconName);
        if (fresh != null) icon = fresh;
    }

    private void Refresh()
    {
        Window window = Window.ActiveWindow;
        SetEnabled(window != null && IsAvailable(window));
        SetValueWithoutNotify(window != null && IsActive(window));
        RefreshIcon();
    }

    protected abstract bool IsAvailable(Window window);
    protected abstract bool IsActive(Window window);
    protected abstract void Apply(Window window, bool on);
}


[EditorToolbarElement(Id, typeof(SceneView))]
public class DebugMaterialToggle : ToggleBase
{
    public const string Id = "PolyPaint/ToggleDebugMaterial";

    public DebugMaterialToggle()
        : base("PolyPaint_Icon_DebugMaterial", Window.BuildShortcutTooltip("Debug Material", "Toggle a temporary material onto the selected mesh(es) that visualises vertex colours or normals based on the current paint mode.", Window.ShortcutToggleDebugMaterial)) { }

    protected override bool IsAvailable(Window window) => window.ToolsAvailable;
    protected override bool IsActive(Window window) => window.DebugMaterialActive;
    protected override void Apply(Window window, bool on) => window.SetDebugMaterialActive(on);
}

[EditorToolbarElement(Id, typeof(SceneView))]
public class IsolatedToggle : ToggleBase
{
    public const string Id = "PolyPaint/ToggleIsolated";

    public IsolatedToggle()
        : base("PolyPaint_Icon_Isolated", Window.BuildShortcutTooltip("Isolated", "Hide all other objects in the Scene viewport except your selection.", Window.ShortcutToggleIsolated)) { }

    protected override bool IsAvailable(Window window) => window.ToolsAvailable;
    protected override bool IsActive(Window window) => window.IsolatedActive;
    protected override void Apply(Window window, bool on) => window.SetIsolatedActive(on);
}

[EditorToolbarElement(Id, typeof(SceneView))]
public class VertexCloudToggle : ToggleBase
{
    public const string Id = "PolyPaint/ToggleVertexCloud";

    public VertexCloudToggle()
        : base("PolyPaint_Icon_VertexCloud", Window.BuildShortcutTooltip("Vertex Cloud", "Display dots in the Scene viewport that represent vertex positions and colours.", Window.ShortcutToggleVertexCloud)) { }

    protected override bool IsAvailable(Window window) => window.ToolsAvailable;
    protected override bool IsActive(Window window) => window.VertexCloudActive;
    protected override void Apply(Window window, bool on) => window.SetVertexCloudActive(on);
}

// Radio-style target toggles
[EditorToolbarElement(Id, typeof(SceneView))]
public class TargetVertexToggle : ToggleBase
{
    public const string Id = "PolyPaint/TargetVertex";

    public TargetVertexToggle()
        : base("PolyPaint_Icon_TargetVertex", Window.BuildShortcutTooltip("Vertex", "affect all verts within the brush size.", Window.ShortcutTargetVertex)) { }

    protected override bool IsAvailable(Window window) => window.ToolsAvailable;
    protected override bool IsActive(Window window) => window.TargetVertexActive;
    protected override void Apply(Window window, bool on)
    {
        window.SetTargetVertex();
        SetValueWithoutNotify(true);
    }
}

[EditorToolbarElement(Id, typeof(SceneView))]
public class TargetEdgeToggle : ToggleBase
{
    public const string Id = "PolyPaint/TargetEdge";

    public TargetEdgeToggle()
        : base("PolyPaint_Icon_TargetEdge", Window.BuildShortcutTooltip("Edge", "affect all verts that make up the edges within the brush size.", Window.ShortcutTargetEdge)) { }

    protected override bool IsAvailable(Window window) => window.ToolsAvailable;
    protected override bool IsActive(Window window) => window.TargetEdgeActive;
    protected override void Apply(Window window, bool on)
    {
        window.SetTargetEdge();
        SetValueWithoutNotify(true);
    }
}

[EditorToolbarElement(Id, typeof(SceneView))]
public class TargetFaceToggle : ToggleBase
{
    public const string Id = "PolyPaint/TargetFace";

    public TargetFaceToggle()
        : base("PolyPaint_Icon_TargetFace", Window.BuildShortcutTooltip("Face", "affect all verts that make up faces within the brush size.", Window.ShortcutTargetFace)) { }

    protected override bool IsAvailable(Window window) => window.ToolsAvailable;
    protected override bool IsActive(Window window) => window.TargetFaceActive;
    protected override void Apply(Window window, bool on)
    {
        window.SetTargetFace();
        SetValueWithoutNotify(true);
    }
}

// Radio pair for shared-verts merge vs split
[EditorToolbarElement(Id, typeof(SceneView))]
public class SharedVertsMergeToggle : ToggleBase
{
    public const string Id = "PolyPaint/SharedVertsMerge";

    public SharedVertsMergeToggle()
        : base("PolyPaint_Icon_SharedVertsMerge", Window.BuildShortcutTooltip("Merge Shared Verts", "verts that share a world position are painted as one. Operations spread across the triangles that share them.")) { }

    protected override bool IsAvailable(Window window) => window.ToolsAvailable;
    protected override bool IsActive(Window window) => window.SharedVertsMerged;
    protected override void Apply(Window window, bool on)
    {
        window.SetSharedVertsMerged(true);
        SetValueWithoutNotify(true);
    }
}

[EditorToolbarElement(Id, typeof(SceneView))]
public class SharedVertsSplitToggle : ToggleBase
{
    public const string Id = "PolyPaint/SharedVertsSplit";

    public SharedVertsSplitToggle()
        : base("PolyPaint_Icon_SharedVertsSplit", Window.BuildShortcutTooltip("Split Shared Verts", "verts that share a world position are painted separately.")) { }

    protected override bool IsAvailable(Window window) => window.ToolsAvailable;
    protected override bool IsActive(Window window) => !window.SharedVertsMerged;
    protected override void Apply(Window window, bool on)
    {
        window.SetSharedVertsMerged(false);
        SetValueWithoutNotify(true);
    }
}

[EditorToolbarElement(Id, typeof(SceneView))]
public class EyedropperToggle : ToggleBase
{
    public const string Id = "PolyPaint/Eyedropper";

    public EyedropperToggle()
        : base("PolyPaint_Icon_Eyedropper", Window.BuildShortcutTooltip("Eyedropper", "Sample a vertex colour from the Scene viewport.", Window.ShortcutBrushEyedropper)) { }

    protected override bool IsAvailable(Window window) => window.BrushEyedropperAvailable;
    protected override bool IsActive(Window window) => window.BrushEyedropperActive;
    protected override void Apply(Window window, bool on) => window.SetBrushEyedropperActive(on);
}

// Show group overlay
[EditorToolbarElement(Id, typeof(SceneView))]
public class ShowGroup : VisualElement, IOverlayOrientationAware
{
    public const string Id = "PolyPaint/ShowGroup";

    public ShowGroup()
    {
        style.alignItems = Align.Center;
        style.overflow = Overflow.Visible;

        OverlayLayoutState.Register(this);
        RegisterCallback<DetachFromPanelEvent>(_ => OverlayLayoutState.Unregister(this));
    }

    public void ApplyOrientation(bool horizontal)
    {
        Clear();
        style.flexDirection = horizontal ? FlexDirection.Row : FlexDirection.Column;
        style.minHeight = horizontal ? OverlayLayout.RowHeight : new StyleLength(StyleKeyword.Null);

        VisualElement section = OverlayLayout.CreateLabelledSection("Show", horizontal, out VisualElement row);
        OverlayLayout.AddGroup(row, horizontal, new DebugMaterialToggle());
        OverlayLayout.AddGroup(row, horizontal, new IsolatedToggle());
        OverlayLayout.AddGroup(row, horizontal, new VertexCloudToggle());
        Add(section);
    }
}

// Brush group overlay
[EditorToolbarElement(Id, typeof(SceneView))]
public class BrushGroup : VisualElement, IOverlayOrientationAware
{
    public const string Id = "PolyPaint/BrushGroup";

    public BrushGroup()
    {
        style.alignItems = Align.Center;
        style.overflow = Overflow.Visible;

        OverlayLayoutState.Register(this);
        RegisterCallback<DetachFromPanelEvent>(_ => OverlayLayoutState.Unregister(this));
    }

    public void ApplyOrientation(bool horizontal)
    {
        Clear();
        style.flexDirection = horizontal ? FlexDirection.Row : FlexDirection.Column;
        style.minHeight = horizontal ? OverlayLayout.RowHeight : new StyleLength(StyleKeyword.Null);

        VisualElement section = OverlayLayout.CreateLabelledSection("Brush", horizontal, out VisualElement row);

        VisualElement targetStrip = OverlayLayout.CreateButtonStrip(horizontal,
            new TargetVertexToggle(),
            new TargetEdgeToggle(),
            new TargetFaceToggle());

        VisualElement sharedStrip = OverlayLayout.CreateButtonStrip(horizontal,
            new SharedVertsMergeToggle(),
            new SharedVertsSplitToggle());

        OverlayLayout.AddGroup(row, horizontal, targetStrip);
        OverlayLayout.AddGroup(row, horizontal, sharedStrip);
        OverlayLayout.AddGroup(row, horizontal, new EyedropperToggle());

        Add(section);
    }
}

[Overlay(typeof(SceneView), "PolyPaint", "PolyPaint", defaultLayout = Layout.HorizontalToolbar)]
[Icon("Assets/PolyPaint/Textures/Icons/PolyPaint_Icon.png")]
public class PaintOverlay : ToolbarOverlay
{
    public PaintOverlay() : base(
        StateIndicator.Id,
        OpenButton.Id,
        ShowGroup.Id,
        BrushGroup.Id)
    {
        layoutChanged += OnLayoutChanged;
    }

    // Attach hover tracking and sync initial orientation once the strip is built
    public override VisualElement CreatePanelContent()
    {
        VisualElement content = base.CreatePanelContent();
        if (content != null) OverlayHover.Attach(content);
        OverlayLayoutState.SetHorizontal(layout != Layout.VerticalToolbar);
        return content;
    }

    private void OnLayoutChanged(Layout newLayout) => OverlayLayoutState.SetHorizontal(newLayout != Layout.VerticalToolbar);
}

}
