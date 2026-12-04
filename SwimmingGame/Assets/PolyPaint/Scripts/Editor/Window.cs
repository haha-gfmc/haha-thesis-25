using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;
#if POLYPAINT_PROBUILDER
using ProBuilderMesh = UnityEngine.ProBuilder.ProBuilderMesh;
#endif

// Part of PolyPaint, a vertex colour painting tool for Unity by @artofsully

namespace PolyPaint
{

    public class Window : EditorWindow
    {
        // CONSTANTS

        // General strings / paths
        private const string WindowTitle = "PolyPaint";
        private const string VersionString = "v1.1.0";
        private const string MenuPath = "Tools/PolyPaint";
        private const string EditableMeshSuffix = " (PolyPaint Instance";
        private const string SwatchPrefsKey = "PolyPaint_Swatches";
        private const string SessionInitialisedKey = "PolyPaint_SessionInitialised";
        private const string UrlLinks = "https://links.artofsully.com";
        private const string UrlDocs = "https://polypaint.artofsully.com";
        private const string UrlReleases = "https://assetstore.unity.com/packages/tools/painting/polypaint-vertex-normal-painter-369696#releases";
        private const string DebugMaterialName = "PolyPaint_VertexColourDebug";
        private const string NormalsDebugMaterialName = "PolyPaint_NormalsDebug";

        // Info and warning strings
        private const string ReimportMeshInfo = "Re-import the selected meshes from their project source files, maintaining vertex data where possible.";
        private const string ResetMeshInfo = "Remove the PolyPaint instanced mesh filter and restore the original mesh asset data from the project source files.";
        private const string BakeVertexDataInfo = "Bake PolyPaint vertex colours and normals onto the source project files. This overwrites existing data and cannot be undone, so be careful!";
        private const string BakeVertexDataMissingInfo = "⚠ Install Unity's FBX Exporter package (com.unity.formats.fbx) via Package Manager to enable baking PolyPaint vertex data to external files.";
        private const string BakeVertexDataWarning = "This will overwrite the source FBX files with PolyPaint's new vertex data. If no FBX file exists a new one will be created and become the new source used by PolyPaint going forward. This cannot be undone.";
        private const string ReimportMeshesWarning = "This will re-fetch the selected meshes from their source files on disk, rebuild their PolyPaint instances, and try to preserve any painted vertex data by matching vertex positions. Your Scene will be saved automatically. This cannot be undone.";
        private const string ResetMeshesWarning = "This will discard the PolyPaint instances on the selected meshes and restore their original source assets. All painted vertex data on these meshes will be lost. Your Scene will be saved automatically. This cannot be undone.";
        private const string ResetToDefaultTooltip = "Reset to default.";

        // Object picker control ID for the Selection Set field
        private static readonly int SelectionSetPickerControlID = "PolyPaint.SelectionSetPicker".GetHashCode();

        // Shortcut IDs
        private const string ShortcutToggleTool = "PolyPaint/Toggle Tool";
        private const string ShortcutBrushSizeDecrease = "PolyPaint/Brush Size/Decrease";
        private const string ShortcutBrushSizeIncrease = "PolyPaint/Brush Size/Increase";
        private const string ShortcutModeVertexColour = "PolyPaint/Mode/Vertex Colour";
        private const string ShortcutModeNormals = "PolyPaint/Mode/Normals";
        internal const string ShortcutTargetVertex = "PolyPaint/Target/Vertex";
        internal const string ShortcutTargetEdge = "PolyPaint/Target/Edge";
        internal const string ShortcutTargetFace = "PolyPaint/Target/Face";
        internal const string ShortcutToggleIsolated = "PolyPaint/Toggle Isolated";
        private const string ShortcutToggleWireframe = "PolyPaint/Toggle Wireframe";
        internal const string ShortcutToggleVertexCloud = "PolyPaint/Toggle Vertex Cloud";
        private const string ShortcutSwapPaintAltMode = "PolyPaint/Swap Paint Alt Mode";
        internal const string ShortcutToggleDebugMaterial = "PolyPaint/Toggle Debug Material";
        private const string ShortcutToggleBrushInfo = "PolyPaint/Toggle Brush Info";
        internal const string ShortcutBrushEyedropper = "PolyPaint/Brush Eyedropper";

        // Undo group names for grouped paint operations
        private const string UndoGroupNamePaintStroke = "PolyPaint Paint";
        private const string UndoGroupNameFill = "PolyPaint Fill";
        private const string UndoGroupNameSwap = "PolyPaint Swap";
        private const string UndoGroupNameSnapshotLoad = "PolyPaint Load Snapshot";
        private const string UndoGroupNameGeneric = "PolyPaint Edit";

        // Undo names for tool + state changes
        private const string UndoNameToggleTool = "PolyPaint Toggle Tool";
        private const string UndoNameBrushMode = "PolyPaint Brush Mode";
        private const string UndoNameBrushTarget = "PolyPaint Brush Target";
        private const string UndoNameShading = "PolyPaint Shading";
        private const string UndoNameSharedVerts = "PolyPaint Shared Verts";
        private const string UndoNameBrushStrength = "PolyPaint Brush Strength";
        private const string UndoNameBrushFalloff = "PolyPaint Brush Falloff";
        private const string UndoNamePaintColour = "PolyPaint Paint Colour";
        private const string UndoNameSwapPaintColours = "PolyPaint Swap Colours";
        private const string UndoNameChannelMask = "PolyPaint Channel Mask";
        private const string UndoNameToggleWireframe = "PolyPaint Toggle Wireframe";
        private const string UndoNameToggleBrushInfo = "PolyPaint Toggle Brush Info";
        private const string UndoNameToggleFrontVerts = "PolyPaint Toggle Front Verts Only";
        private const string UndoNameToggleRealtime = "PolyPaint Toggle Realtime";
        private const string UndoNameToggleVertexCloud = "PolyPaint Toggle Vertex Cloud";
        private const string UndoNameToggleMaskOnly = "PolyPaint Toggle Mask Only";
        private const string UndoNameDotSettings = "PolyPaint Vertex Cloud Size";
        private const string UndoNameIgnoreChildren = "PolyPaint Ignore Children";
        private const string UndoNameIgnoreTransparent = "PolyPaint Ignore Transparent";
        private const string UndoNameColourOpTarget = "PolyPaint Target Colour";
        private const string UndoNameColourOpSwap = "PolyPaint Swap Colour";
        private const string UndoNameColourOpTolerance = "PolyPaint Colour Tolerance";
        private const string UndoNameSnapshotAsset = "PolyPaint Snapshot Asset";
        private const string UndoNameSnapshotSelectionSet = "PolyPaint Snapshot Selection Set";
        private const string UndoNameSnapshotSource = "PolyPaint Snapshot Source";
        private const string UndoNameAutosave = "PolyPaint Autosave";
        private const string UndoNameAutosaveInterval = "PolyPaint Autosave Interval";

        // Window size, borders, and padding
        private const float WindowWidth = 330f;
        private const float WindowMinHeight = 200f;
        private const float WindowMaxHeight = 4000f;
        private const float WindowBorderThickness = 3f;
        private const float StateColorIntensity = 0.7f;
        internal const float WindowContentPadding = 5f;
        private const float ToggleStripThickness = 3f;
        private const float DividerPadding = 8f;
        private const float HorizontalDividerPadding = 4f;
        private const float SubPanelSpacing = 4f; // One knob for the gap above and between sub-panels in the Actions and Snapshot sections

        // Brush + tool ranges
        private const float BrushSizeMin = 1f;
        private const float BrushSizeMax = 50f;
        private const float BrushSizeDefault = 10f;
        private const float BrushSizeStep = 1f;
        private const float BrushStrengthDefault = 1f;
        private const float BrushDabSpacingFactor = 0.25f; // Fraction of brush radius between dabs along a stroke
        private const float DrawDistanceMin = 1f;
        private const float DrawDistanceMax = 50f;
        private const float DrawDistanceDefault = 25f;
        private const float DotSizeMin = 0.05f;
        private const float DotSizeMax = 0.5f;
        private const float DotSizeDefault = 0.1f;
        private const float ColourMatchToleranceDefault = 0f;
        private const float AutosaveIntervalMin = 1f;
        private const float AutosaveIntervalMax = 99f;
        private const float AutosaveIntervalDefault = 1f;

        // Brush visual (Scene view brush ring, shadow, info-panel preview)
        private const float BrushSizeScale = 0.1f;
        private const float HighlightDotScale = 1.25f;
        private const int BrushThickness = 3;
        private const float BrushShadowSpread = 2f;
        private const float BrushInfoPanelRingGap = 40f;

        // FG/BG paint swatch preview + RGBA channel toggles
        private const float FgBgScale = 1f;
        private const float RgbaButtonSize = 19f;
        private const float RgbaButtonGap = -1f;

        // Swatches grid + swatch chip sizing
        private const int SwatchTargetColumns = 10;
        private const float SwatchMinSize = 20f;
        private const float SwatchMaxSize = 40f;
        private const float SwatchGap = 3f;
        private const float SwatchesVerticalPadding = 8f;
        private const float PaintSwatchAlphaStripHeight = 6f;
        private const float PaintSwatchCheckerTileSize = 33f;
        private const float SwatchCheckerTileSize = 20f;
        private const float SwatchAlphaStripHeight = 3f;

        // Knob widget
        private const float KnobDisplaySize = 28f;
        private const float KnobArcThickness = 5f;
        private const float KnobArcSeparation = 4f;
        private const float KnobArcStartDeg = 135f;
        private const float KnobArcSweepDeg = 270f;
        private const int KnobArcSegments = 32;
        private const float KnobDragPixelsPerRange = 160f;
        private const float KnobSizeScrollStep = 5f;
        private const float KnobStrengthScrollStep = 0.1f;
        private const float KnobTickThickness = 3f;
        private const float KnobTickInnerRadius = 0f;
        private const float KnobTickLength = 12f;
        private const float KnobEdgeAntialiasPx = 1.5f;
        private const float LabelDragDefaultSensitivity = 0.01f;

        // Marquee / lasso selection drag preview
        private const float SelectionFillAlpha = 0.4f;
        private const float SelectionOutlineAlpha = 1.0f;
        private const float SelectionOutlineThickness = 2f;
        private const float LassoPointMinPx = 2f; // minimum pixel gap between consecutive lasso points

        // Vertex cloud grid and occlusion grid
        private const float DotGridCellSize = 2f;
        private const int OccGridW = 256, OccGridH = 256; // occlusion grid resolution in viewport cells

        // Fanned vertex cloud dots (shared-position groups)
        private const float FanOutPx = 14f; // floor for the fan-out radius
        private const float FanTriggerPx = 16f; // eyedropper cursor-to-center distance to enter fan
        private const float FanMinSeparationDeg = 70f; // minimum angle between adjacent sub-dots
        private const float FanGapPx = 4f; // minimum visual gap between adjacent sub-dot edges
        private const float DotScreenDiameterFactor = 160f; // approx screen diameter per unit of influenceDotSize
        private const float FanPermAcceptRatio = 0.9f; // accept a sibling ordering if within this fraction of the best score

        // Normals
        private const float HardEdgeAngleThresholdDeg = 5f; // siblings within this angle = smooth, above = hard
        private const float PosKeyScale = 1e5f; // quantisation scale for position-key hashing

        // SceneView bottom-centre hint banner
        private const float SceneHintBottomMargin = 10f;

        // Editor poll and idle timing
        private const double PollInterval = 0.1; // poll rate for scene state Unity doesn't notify us about (10fps)
        private const double CameraStoppedGraceSeconds = 0.15; // window after camera motion where dots stay suppressed
        private const double CameraStoppedRepaintDeadline = 0.35; // one-shot post-motion overlay repaint fires inside this window
        private const double AutosaveCountdownRepaintInterval = 1.0; // MM:SS countdown ticks once per second
        private const double SnapshotFlashDuration = 0.6; // how long the save / load snapshot UI flash lasts

        // Camera movement thresholds - drive overlay suppression and GUI position cache invalidation
        private const float CameraMovementAnyPosition = 0.0001f;
        private const float CameraMovementAnyRotation = 0.01f;
        private const float CameraMovementSignificantPosition = 0.05f;
        private const float CameraMovementSignificantRotation = 1.0f;


        // COLOURS + GUI STYLES

        // Standard RGB to luminance weights
        private const float LuminanceR = 0.299f;
        private const float LuminanceG = 0.587f;
        private const float LuminanceB = 0.114f;

        // Vertex + brush
        private static readonly Color NeutralVertexColour = new Color(0.5f, 0.5f, 0.5f, 1f);
        private static readonly Color NormalSmoothColour = Color.cyan;
        private static readonly Color NormalHardColour = Color.magenta;
        private static readonly Color NormalSplitColour = Color.yellow; // Tint for verts that shade smooth but stay topologically split
        private static readonly Color ShadowColour = new Color(0f, 0f, 0f, 0.5f);

        // Action buttons
        private static readonly Color SaveButtonColour = new Color(0.45f, 0.85f, 0.65f);
        private static readonly Color LoadButtonColour = new Color(1f, 0.72f, 0.3f);

        // Tool-state indicator
        private static readonly Color ToolDisabledColour = new Color(1f, 0.2f, 0.2f);
        private static readonly Color ToolWarningColour = new Color(1f, 0.8f, 0f);
        private static readonly Color ToolEnabledColour = new Color(0.3f, 0.9f, 0.3f);

        // Panel borders
        private static readonly Color SubPanelBorderDark = new Color(0.1375f, 0.1375f, 0.1375f);
        private static readonly Color SubPanelBorderLight = new Color(0.6625f, 0.6625f, 0.6625f);
        internal static Color SubPanelBorderColour => EditorGUIUtility.isProSkin ? SubPanelBorderDark : SubPanelBorderLight;

        // Accent - tints knob arcs, falloff preview, selection glyphs, marquee / lasso preview
        private static readonly Color AccentColour = new Color(0.004f, 0.6f, 0.922f, 1f); // #0199eb

        // Skin-adaptive greys
        private static Color PopupBgColour => _cachedIsProSkin ? new Color(0.215f, 0.215f, 0.215f) : new Color(0.87f, 0.87f, 0.87f);
        private static Color PopupBorderColour => _cachedIsProSkin ? new Color(0.0975f, 0.0975f, 0.0975f) : new Color(0.6625f, 0.6625f, 0.6625f);
        private static Color FieldBgColour => _cachedIsProSkin ? new Color(0.165f, 0.165f, 0.165f) : new Color(0.94f, 0.94f, 0.94f);
        private static Color KnobTickColour => IconLoader.IconTintColour;
        private static Color TextPrimary => EditorStyles.label.normal.textColor;
        private static readonly Color[] ChannelColoursDark = { new Color(1f, 0.35f, 0.35f), new Color(0.35f, 1f, 0.35f), new Color(0.4f, 0.6f, 1f), new Color(1f, 1f, 1f) };
        private static readonly Color[] ChannelColoursLight = { new Color(0.75f, 0f, 0f), new Color(0f, 0.6f, 0f), new Color(0f, 0.2f, 0.85f), new Color(0.5f, 0.5f, 0.5f) };
        private static Color[] ChannelColours => _cachedIsProSkin ? ChannelColoursDark : ChannelColoursLight;

        // GUI style cache
        private static GUIStyle _cachedSectionHelpBoxStyle;
        private static GUIStyle _cachedSubPanelContentStyle;
        private static GUIStyle _cachedAlignmentPanelStyle;
        private static GUIStyle _cachedFoldoutHeaderStyle;
        private static GUIStyle _cachedIconButtonPaddedStyle;
        private static GUIStyle _cachedIconToggleButtonPaddedStyle;
        private static GUIStyle _cachedToolToggleButtonStyle;
        private static GUIStyle _cachedLeftAlignedMiniButtonStyle;
        private static GUIStyle _cachedPairedButtonLeftStyle;
        private static GUIStyle _cachedPairedButtonMidStyle;
        private static GUIStyle _cachedPairedButtonRightStyle;
        private static GUIStyle _cachedChannelToggleLabelStyle;
        private static GUIStyle _cachedFooterGreyStyle;
        private static GUIStyle _cachedFooterLinkStyle;
        private static bool _cachedIsProSkin;
        private static readonly Dictionary<string, GUIContent> _iconButtonContentCache = new Dictionary<string, GUIContent>();


        // TYPES

        private enum BrushTarget { Vertex, Edge, Face }
        private enum NormalShadingMode { Smooth, Hard }
        private enum BrushMode { VertexColour, Normals }
        private enum SnapshotSaveSource { CurrentSelection, SelectionSet }

        private struct PaintTarget
        {
            public GameObject gameObject;
            public MeshFilter meshFilter;
#if POLYPAINT_PROBUILDER
            public ProBuilderMesh proBuilderMesh;
#endif
        }

        private struct HoverHit
        {
            public Vector3 hitPointWorld;
        }

        // Spatial hash key used for snapshot point lookups
        private struct GridKey : System.IEquatable<GridKey>
        {
            public int x, y, z;

            public GridKey(int x, int y, int z)
            {
                this.x = x;
                this.y = y;
                this.z = z;
            }

            public bool Equals(GridKey other) => x == other.x && y == other.y && z == other.z;
            public override bool Equals(object obj) => obj is GridKey other && Equals(other);
            public override int GetHashCode()
            {
                unchecked { return ((17 * 31 + x) * 31 + y) * 31 + z; }
            }
        }

        // Per-vertex data cached for dot rendering and the eyedropper
        private struct VertexDot
        {
            public MeshFilter meshFilter;
            public int vertexIndex;
            public Vector3 worldPosition;
            public Vector3 worldNormal;
            public Color colour;
        }

        // Serialised mirror of the mask dicts on a hidden SO so undo/redo snapshots only the mask state
        [System.Serializable]
        private class MaskSerialEntry
        {
            public MeshFilter meshFilter;
            public List<int> indices = new List<int>();
            public List<Vector3Int> positions = new List<Vector3Int>();
        }
        private class MaskUndoStore : ScriptableObject
        {
            public List<MaskSerialEntry> entries = new List<MaskSerialEntry>();
        }


        //  SERIALISED FIELDS

        // Tool + targeting
        [SerializeField] private bool toolEnabled = false;
        [SerializeField] private bool ignoreChildren = false;
        [SerializeField] private bool ignoreTransparent = false;

        // Brush
        [FormerlySerializedAs("brushRadius")] [SerializeField] private float brushSize = BrushSizeDefault;
        [SerializeField] private float brushStrength = BrushStrengthDefault;
        [SerializeField] private AnimationCurve brushFalloffCurve = AnimationCurve.Linear(0f, 1f, 1f, 1f); // no falloff by default
        [SerializeField] private Color paintColour = Color.red;
        [SerializeField] private Color secondaryPaintColour = Color.green;
        [SerializeField] private BrushTarget brushTarget = BrushTarget.Vertex;
        [SerializeField] private bool mergeSharedVerts = true;

        // Brush mode - top-level switch between authoring vertex colours and authoring per-vertex normals
        [SerializeField] private BrushMode brushMode = BrushMode.VertexColour;
        [SerializeField] private NormalShadingMode normalShadingMode = NormalShadingMode.Smooth;

        // Channel masks
        [SerializeField] private bool paintR = true;
        [SerializeField] private bool paintG = true;
        [SerializeField] private bool paintB = true;
        [SerializeField] private bool paintA = true;

        // Visualisation
        [SerializeField] private bool showWireframe = true;
        [SerializeField] private bool showBrushInfo = true;
        [SerializeField] private bool frontVertsOnly = true;
        [SerializeField] private bool showVertexCloud = true;
        [SerializeField] private bool cloudOnlyShowSelection = false;
        [SerializeField] private float vertexColourDotDistance = DrawDistanceDefault;
        [SerializeField] private float influenceDotSize = DotSizeDefault;
        [SerializeField] private bool realtimeVisualisation = true;
        [SerializeField] private bool eyedropperMode = false;

        // Snapshot + history
        [SerializeField] private SnapshotSO pointCloudAsset;
        [SerializeField] private bool autosaveEnabled = false;
        [SerializeField] private float autosaveInterval = AutosaveIntervalDefault; // minutes
        [SerializeField] private SelectionSetSO snapshotSelectionSetAsset; // Selection Set for the Snapshot section
        [SerializeField] private SnapshotSaveSource snapshotSaveSource = SnapshotSaveSource.CurrentSelection;

        // Colour operations
        [SerializeField] private Color targetColour = Color.red;
        [SerializeField] private Color swapColour = Color.green;
        [SerializeField] private float colourMatchTolerance = ColourMatchToleranceDefault;
        [SerializeField] private bool targetColourEyedropperMode = false;
        [SerializeField] private bool swapColourEyedropperMode = false;

        // Selection mask (marquee / lasso)
        [SerializeField] private bool marqueeMode = false;
        [SerializeField] private bool lassoMode = false;
        [SerializeField] private List<MaskSerialEntry> _maskEntriesForReload = new List<MaskSerialEntry>(); // Mask entries mirrored across assembly reload


        //  STATE

        // Session flags
        private bool _toolsSuppressed; // Tracks whether we have suppressed Unity's transform tools while painting is enabled
        private bool _isReloadingAssemblies; // Set during domain reload so OnDisable can skip persistent-state teardown

        // Selection mask storage: positions are the source of truth, indices are the fast per-mesh lookup, kept in sync via SetMaskFromIndices / SetMaskFromPositions / ClearMaskForMesh
        private readonly Dictionary<MeshFilter, HashSet<int>> _selectionMaskByMeshFilter = new Dictionary<MeshFilter, HashSet<int>>();
        private readonly Dictionary<MeshFilter, HashSet<(int, int, int)>> _maskPositionsByMeshFilter = new Dictionary<MeshFilter, HashSet<(int, int, int)>>();
        [System.NonSerialized] private MaskUndoStore _maskUndoStore; // NonSerialized so window undo entries don't capture this field; mask data survives reload via _maskEntriesForReload

        // Active marquee / lasso drag
        private bool _isDraggingSelection;
        private Vector2 _selectionDragStart;
        private Vector2 _selectionDragCurrent;
        private readonly List<Vector2> _lassoPoints = new List<Vector2>();

        // Core paint targets
        private readonly List<PaintTarget> _selectedTargets = new List<PaintTarget>();
#if POLYPAINT_PROBUILDER
        private readonly Dictionary<ProBuilderMesh, List<SnapshotSO.Point>> _pbPaintSnapshotsByMesh = new Dictionary<ProBuilderMesh, List<SnapshotSO.Point>>(); // Per-ProBuilderMesh paint snapshot for reprojection after PB rebuilds
        private readonly Dictionary<ProBuilderMesh, List<SnapshotSO.Point>> _proBuilderNormalSnapshotsByMesh = new Dictionary<ProBuilderMesh, List<SnapshotSO.Point>>(); // Session-only normal snapshot for reprojection after PB rebuilds
        private readonly Dictionary<ProBuilderMesh, (Bounds bounds, int vertexCount, int colourHash, int normalHash)> _pbLastKnownState = new Dictionary<ProBuilderMesh, (Bounds, int, int, int)>(); // Cached bounds, vertex count and attribute hashes for change detection
        private readonly Dictionary<ProBuilderMesh, ProBuilderColourMap> _proBuilderColourMapCache = new Dictionary<ProBuilderMesh, ProBuilderColourMap>(); // Cached mesh-vert to ProBuilder-internal-index mapping for the colour mirror
        private bool _pbReprojectQueued; // Gate for a queued ProBuilder reproject pass
#endif

        // Active Unity Undo group + meshes already registered in it
        private int _undoGroup = -1;
        private string _undoGroupName;
        private bool _undoAnyEdit;
        private readonly HashSet<Mesh> _undoRegisteredMeshes = new HashSet<Mesh>();
        // Every mesh and MeshFilter registered for undo this session
        private readonly HashSet<Mesh> _sessionUndoMeshes = new HashSet<Mesh>();
        private readonly HashSet<MeshFilter> _sessionUndoMeshFilters = new HashSet<MeshFilter>();

        // Active stroke + hover
        private bool _isPainting;
        private bool _hasHover;
        private HoverHit _hoverHit;

        // Brush textures
        private Texture2D _brushRingTex;
        private Color _brushRingTexColour;
        private float _brushRingTexSize = -1f;
        private Texture2D _brushShadowRingTex;
        private float _brushShadowRingTexSize = -1f;
        private Texture2D _falloffPreviewTex;
        private int _falloffPreviewHash;

        // Dot cache + spatial lookup
        private readonly List<VertexDot> _dotCache = new List<VertexDot>();
        private bool __dotCacheDirty = true;
        private readonly Dictionary<(int, int, int), List<int>> _dotGrid = new Dictionary<(int, int, int), List<int>>();
        private readonly Dictionary<(MeshFilter, int), int> _dotIndexMap = new Dictionary<(MeshFilter, int), int>();
        private readonly List<int> _dotCandidates = new List<int>();
        private readonly HashSet<int> _dotCandidateSet = new HashSet<int>();
        private Vector3[] _guiPosCache = null;
        private bool _guiPosCacheDirty = true;

        // Dot position groups (shared-position fanning) - maps (mesh filter, quantised world position) to a list of _dotCache indices sharing that position
        private readonly Dictionary<(MeshFilter, int, int, int), List<int>> _dotPositionGroups = new();
        private List<int>[] _dotGroupForIndex; // Per-dot lookup into the position group it belongs to (parallel to _dotCache), null entry means group of one

        // Group currently fanned by the cursor (eyedropper)
        private List<int> _fannedGroup;
        private Vector2 _fannedGroupCenter;

        // Groups fanned out by the paint brush this frame (Shared Verts = Split)
        private readonly HashSet<List<int>> _brushFannedGroups = new();
        private readonly HashSet<List<int>> _overlayDrawnGroups = new(); // Groups already drawn in the hover overlay this pass
        private readonly HashSet<List<int>> _cloudDrawnGroups = new(); // Groups already drawn in the main cloud loop this pass

        // Visibility cache - true means front-facing AND not occluded
        private readonly Dictionary<MeshFilter, bool[]> _visCache = new Dictionary<MeshFilter, bool[]>();
        // Scratch world + viewport verts, reused across rebuilds to avoid GC churn
        private readonly Dictionary<MeshFilter, Vector3[]> _visWorldScratch = new Dictionary<MeshFilter, Vector3[]>();
        private readonly Dictionary<MeshFilter, Vector3[]> _visViewportScratch = new Dictionary<MeshFilter, Vector3[]>();
        private Vector3 _visCamPos;
        private Quaternion _visCamRot;
        private bool _visCacheDirty = true;

        // Target tracking
        private bool _targetsDirty = true;
        private Matrix4x4[] _cachedTargetMatrices = new Matrix4x4[0];
        private GameObject[] _lastSelectionObjects = new GameObject[0]; // tracks Selection.gameObjects to detect missed selectionChanged events
        private readonly Dictionary<MeshFilter, PaintTarget> _targetByMeshFilter = new Dictionary<MeshFilter, PaintTarget>();

        // Overlay + occlusion
        private readonly HashSet<(int, int)> _overlayDrawnEdges = new HashSet<(int, int)>();
        private readonly HashSet<int> _overlayAffectedVerts = new HashSet<int>();
        private Vector3 _overlaySuppressCamPos;
        private Quaternion _overlaySuppressCamRot;
        private double _cameraMovedTime = -1;
        private readonly float[] _occGrid = new float[OccGridW * OccGridH];

        // Paint buffers
        private readonly HashSet<int> _toPaintBuffer = new();
        private readonly HashSet<(int, int)> _paintProcessedEdges = new();
        private readonly Dictionary<MeshFilter, HashSet<int>> _screenAffectedResult = new();
        private readonly HashSet<(int, int)> _screenAffectedProcessed = new();
        private readonly List<HashSet<int>> _screenAffectedPool = new();
        private readonly List<int> _toPaintScratch = new();

        // Cached mesh.vertices / mesh.triangles / mesh.normals - Unity's accessors copy on every read
        private readonly Dictionary<Mesh, Vector3[]> _meshVertsCache = new();
        private readonly Dictionary<Mesh, int[]> _meshTrisCache = new();
        private readonly Dictionary<Mesh, Vector3[]> _meshNormalsCache = new();

        private readonly Dictionary<Mesh, List<int>[]> _weldSiblingCache = new(); // Weld siblings by coincident vert index

        // Per-vert local-space directions toward incident triangle centroids - orients fan sub-dots
        private readonly Dictionary<Mesh, Vector3[]> _fanDirCache = new();
        private readonly Dictionary<Mesh, float[]> _fanAreaCache = new();

        // Debug material + transfer
        private bool _debugMaterialActive;
        private readonly Dictionary<MeshRenderer, Material[]> _originalMaterials = new Dictionary<MeshRenderer, Material[]>();
        private bool _cloudBeforeEyedropper;
        private bool _cloudBeforeSelectionMode;
        private bool _altMouseDownActive = false;

        // Swatches
        private List<Color> _swatches = new List<Color>();
        private bool _swatchesLoaded = false;
        private int _hoveredSwatchIndex = -1;
        private Rect _hoveredSwatchRect;
        private bool _swatchesFoldoutHovered;
        // FG/BG paint swatch hover - -1 none, 0 foreground, 1 background
        private int _hoveredPaintSwatchSlot = -1;
        private Rect _hoveredPaintSwatchRect;
        private Color _hoveredPaintSwatchColour;

        // Autosave timing + snapshot flash indicator
        private double _lastAutosaveTime;
        private double _lastAutosaveRepaintTime;
        private bool _autosavePanelHovered;
        private double _snapshotFlashTime = -1;
        private Color _snapshotFlashColour = Color.white;
        private Rect _snapshotPanelRect;

        // Easter egg (RGBA channel-click sequence)
        private static readonly byte[] _easterEggSequence = { 0, 3, 2, 2, 3, 1, 3, 2 };
        private const double EasterEggClickTimeout = 3.0;
        private const float EasterEggDuration = 2.5f;
        private const int EasterEggCols = 4;
        private const int EasterEggRows = 5;
        private const int EasterEggFrameCount = 19;
        private const float EasterEggFps = 16f;
        private const float EasterEggSize = 160f;
        private readonly List<byte> _easterEggBuffer = new List<byte>();
        private double _easterEggLastClickTime = -1;
        private double _easterEggStart = -1;
        private Texture2D _easterEggSheet;

        // Window resize + mouse tracking
        private int _pendingResizeCountdown;
        private Vector2 _lastMousePos;
        private Vector2 _lastDabMousePos; // Screen pos of last brush dab in the active stroke
        private bool _cursorInSceneView;
        private bool _justEyedropped;

        // Knob + drag-label live drag state
        private float _dragLabelStartVal;
        private float _dragLabelAcc;
        private float _knobDragStartValue;
        private float _knobDragStartMouseY;

        // Panel fold states
        private bool _showTargets = true;
        private bool _showView = true;
        private bool _showBrush = true;
        private bool _showActions = true;
        private bool _showSnapshot = false;
        private bool _showSwatches = true;
        private float _swatchesRealWidth;
        [SerializeField] private bool _showAdvancedColour = false;
        private bool _advancedColourFoldoutHovered;
        // Cached HSV picker state
        private float _hsvCachedHue = 0f;
        private float _hsvCachedSaturation = 1f;
        private Color _hsvLastWrittenColour = new Color(-1f, -1f, -1f, -1f);


        // Mesh cache helpers

        // drop sibling/fan caches for a mesh whose topology just changed
        private void InvalidateNormalsCaches(Mesh mesh)
        {
            _weldSiblingCache.Remove(mesh);
            _fanDirCache.Remove(mesh);
            _fanAreaCache.Remove(mesh);
            _meshVertsCache.Remove(mesh);
            _meshTrisCache.Remove(mesh);
            _meshNormalsCache.Remove(mesh);
            // Sweep entries whose mesh key was destroyed elsewhere so dead keys don't accumulate across PB rebuilds and mesh swaps
            PruneDeadMeshKeys(_weldSiblingCache);
            PruneDeadMeshKeys(_fanDirCache);
            PruneDeadMeshKeys(_fanAreaCache);
            PruneDeadMeshKeys(_meshVertsCache);
            PruneDeadMeshKeys(_meshTrisCache);
            PruneDeadMeshKeys(_meshNormalsCache);
            _visCacheDirty = true;
        }

        // Uses Unity's == overload so destroyed-but-not-nulled Mesh refs are treated as null
        private static void PruneDeadMeshKeys<TValue>(Dictionary<Mesh, TValue> cache)
        {
            if (cache.Count == 0) return;
            List<Mesh> deadKeys = null;
            foreach (var kvp in cache)
                if (kvp.Key == null)
                {
                    if (deadKeys == null) deadKeys = new List<Mesh>();
                    deadKeys.Add(kvp.Key);
                }
            if (deadKeys == null) return;
            for (int i = 0; i < deadKeys.Count; i++) cache.Remove(deadKeys[i]);
        }

        // Cached read-only views over mesh.vert / mesh.triangles. Callers must not modify the returned array
        private Vector3[] GetCachedVerts(Mesh mesh)
        {
            if (mesh == null) return System.Array.Empty<Vector3>();
            if (_meshVertsCache.TryGetValue(mesh, out Vector3[] verts) && verts.Length == mesh.vertexCount) return verts;
            verts = mesh.vertices;
            _meshVertsCache[mesh] = verts;
            return verts;
        }

        private int[] GetCachedTris(Mesh mesh)
        {
            if (mesh == null) return System.Array.Empty<int>();
            if (_meshTrisCache.TryGetValue(mesh, out int[] triangles) && _meshVertsCache.TryGetValue(mesh, out Vector3[] verts) && verts.Length == mesh.vertexCount) return triangles;
            triangles = mesh.triangles;
            _meshTrisCache[mesh] = triangles;
            return triangles;
        }

        private Vector3[] GetCachedNormals(Mesh mesh)
        {
            if (mesh == null) return System.Array.Empty<Vector3>();
            if (_meshNormalsCache.TryGetValue(mesh, out Vector3[] normals) && normals.Length == mesh.vertexCount) return normals;
            normals = mesh.normals;
            _meshNormalsCache[mesh] = normals;
            return normals;
        }

        [MenuItem(MenuPath)]
        public static void OpenWindow()
        {
            Window w = GetWindow<Window>();
            w.minSize = new Vector2(WindowWidth, WindowMinHeight);
            w.maxSize = new Vector2(WindowWidth, WindowMaxHeight);
            w.Show();
        }


        // Called when the window is enabled (shown or focused)
        private void OnEnable()
        {
            minSize = new Vector2(WindowWidth, WindowMinHeight);
            maxSize = new Vector2(WindowWidth, WindowMaxHeight);

            _activeWindow = this;

            SceneView.duringSceneGui += OnSceneGUI;
            Selection.selectionChanged += OnSelectionChanged;
            EditorApplication.update += OnEditorUpdate;
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
            EditorSceneManager.sceneSaving += OnSceneSaving;
            EditorSceneManager.sceneSaved += OnSceneSaved;
            PrefabStage.prefabSaving += OnPrefabStageSaving;
            PrefabStage.prefabSaved += OnPrefabStageSaved;
            PrefabStage.prefabStageOpened += OnPrefabStageOpened;
            PrefabStage.prefabStageClosing += OnPrefabStageClosing;
            EditorApplication.wantsToQuit += OnEditorWantsToQuit;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.focusChanged += OnEditorFocusChanged;
            UnityEditor.Undo.undoRedoPerformed += OnUndoRedoPerformed;
            SceneVisibilityManager.visibilityChanged += OnSceneVisibilityChanged;
#if POLYPAINT_PROBUILDER
            UnityEditor.ProBuilder.ProBuilderEditor.afterMeshModification += OnProBuilderAfterMeshModification;
            UnityEditor.ProBuilder.EditorMeshUtility.meshOptimized += OnProBuilderMeshOptimized;
#endif
            _lastAutosaveTime = EditorApplication.timeSinceStartup; // Initialise autosave timer to current time

            ClearIconCaches();

            LoadSwatches();
            RefreshTargets();
            RestoreMaskAfterReload();

            // Reset window state to defaults on a fresh Unity session
            if (!SessionState.GetBool(SessionInitialisedKey, false))
            {
                SessionState.SetBool(SessionInitialisedKey, true);

                if (toolEnabled)
                {
                    toolEnabled = false;
                    autosaveEnabled = false;
                }

                // Brush + panel defaults
                brushMode = BrushMode.VertexColour;
                brushTarget = BrushTarget.Vertex;
                normalShadingMode = NormalShadingMode.Smooth;
                _showTargets = true;
                _showView = true;
                _showBrush = true;
                _showActions = true;
                _showSnapshot = false;
                _showSwatches = true;

                ResetViewState();
            }

            ApplyWireframeMode();
            ApplyWindowIcon();
            PreflightBundledTextures();

            // Seed camera position for the first Repaint
            SceneView sceneView = SceneView.lastActiveSceneView;
            if (sceneView != null && sceneView.camera != null)
            {
                _overlaySuppressCamPos = sceneView.camera.transform.position;
                _overlaySuppressCamRot = sceneView.camera.transform.rotation;
            }

            // Fit height to content on open
            RequestAutoResize();
        }


        private void ApplyWindowIcon()
        {
            titleContent = new GUIContent(WindowTitle, IconLoader.LoadBundledTexture("PolyPaint_Icon"));
        }

        private static bool _warnedMissingBundledTexturesThisSession;

        // Drop Window-side icon caches on open/close
        private static void ClearIconCaches()
        {
            foreach (Texture2D texture in _scaledIconCache.Values)
                if (texture != null) DestroyImmediate(texture);
            _scaledIconCache.Clear();
            _iconButtonContentCache.Clear();
            _warnedMissingBundledTexturesThisSession = false;
            IconLoader.ClearCaches();
        }

        private static Texture2D _gridTex; // Checkerboard tile used behind semi-transparent swatch fills
        private static Texture2D GetGridTex()
        {
            if (_gridTex == null)
                _gridTex = IconLoader.LoadBundledTexture("PolyPaint_Grid");
            return _gridTex;
        }

        // Gradient strips used behind the HSV + alpha sliders
        private const int ColourStripSize = 32;
        private const float ColourSliderHandleWidth = 4f;
        private static Texture2D _hueStripTex;
        private Texture2D _saturationStripTex;
        private Texture2D _valueStripTex;
        private Texture2D _alphaStripTex;
        private float _saturationStripHue = -1f;
        private float _saturationStripValue = -1f;
        private float _valueStripHue = -1f;
        private float _valueStripSaturation = -1f;
        private Color _alphaStripRGB = new Color(-1f, -1f, -1f);

        private static Texture2D GetHueStripTex()
        {
            if (_hueStripTex != null) return _hueStripTex;
            _hueStripTex = new Texture2D(ColourStripSize, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[ColourStripSize];
            for (int i = 0; i < ColourStripSize; i++)
                pixels[i] = Color.HSVToRGB((float)i / (ColourStripSize - 1), 1f, 1f);
            _hueStripTex.SetPixels(pixels);
            _hueStripTex.Apply(false, false);
            return _hueStripTex;
        }

        private static Texture2D NewStripTex()
        {
            return new Texture2D(ColourStripSize, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        // Saturation strip endpoints
        private void EnsureSaturationStrip(float hue, float value)
        {
            if (_saturationStripTex == null) _saturationStripTex = NewStripTex();
            if (Mathf.Approximately(_saturationStripHue, hue) && Mathf.Approximately(_saturationStripValue, value)) return;

            float clampedHue = Mathf.Clamp01(hue);
            float clampedValue = Mathf.Clamp01(value);
            Color[] pixels = new Color[ColourStripSize];
            for (int i = 0; i < ColourStripSize; i++)
                pixels[i] = Color.HSVToRGB(clampedHue, (float)i / (ColourStripSize - 1), clampedValue);
            _saturationStripTex.SetPixels(pixels);
            _saturationStripTex.Apply(false, false);
            _saturationStripHue = hue;
            _saturationStripValue = value;
        }

        // Value strip endpoints
        private void EnsureValueStrip(float hue, float saturation)
        {
            if (_valueStripTex == null) _valueStripTex = NewStripTex();
            if (Mathf.Approximately(_valueStripHue, hue) && Mathf.Approximately(_valueStripSaturation, saturation)) return;

            float clampedHue = Mathf.Clamp01(hue);
            float clampedSaturation = Mathf.Clamp01(saturation);
            Color[] pixels = new Color[ColourStripSize];
            for (int i = 0; i < ColourStripSize; i++)
                pixels[i] = Color.HSVToRGB(clampedHue, clampedSaturation, (float)i / (ColourStripSize - 1));
            _valueStripTex.SetPixels(pixels);
            _valueStripTex.Apply(false, false);
            _valueStripHue = hue;
            _valueStripSaturation = saturation;
        }

        // Alpha strip over the current colour
        private void EnsureAlphaStrip(Color colour)
        {
            if (_alphaStripTex == null) _alphaStripTex = NewStripTex();
            if (_alphaStripRGB.r == colour.r && _alphaStripRGB.g == colour.g && _alphaStripRGB.b == colour.b) return;

            Color[] pixels = new Color[ColourStripSize];
            for (int i = 0; i < ColourStripSize; i++)
                pixels[i] = new Color(colour.r, colour.g, colour.b, (float)i / (ColourStripSize - 1));
            _alphaStripTex.SetPixels(pixels);
            _alphaStripTex.Apply(false, false);
            _alphaStripRGB = new Color(colour.r, colour.g, colour.b, 1f);
        }

        // Force-loads every bundled texture and warns once per Editor session if any are missing
        private void PreflightBundledTextures()
        {
            List<string> missing = new List<string>();
            if (GetGlyphCircleTex() == null) missing.Add("PolyPaint_Circle");
            if (GetGlyphTriangleTex() == null) missing.Add("PolyPaint_Triangle");
            if (GetGlyphSquareTex() == null) missing.Add("PolyPaint_Square");
            if (GetGlyphSquareTransparentTex() == null) missing.Add("PolyPaint_SquareTransparent");
            if (GetGlyphCircleHighlightedTex() == null) missing.Add("PolyPaint_Circle_Highlighted");
            if (GetGlyphTriangleHighlightedTex() == null) missing.Add("PolyPaint_Triangle_Highlighted");
            if (GetGlyphSquareHighlightedTex() == null) missing.Add("PolyPaint_Square_Highlighted");
            if (GetCursorTexture(SceneCursor.Brush) == null) missing.Add("PolyPaint_Cursor_Brush");
            if (GetCursorTexture(SceneCursor.BrushNormals) == null) missing.Add("PolyPaint_Cursor_BrushNormals");
            if (GetCursorTexture(SceneCursor.Eyedropper) == null) missing.Add("PolyPaint_Cursor_Eyedropper");
            if (GetCursorTexture(SceneCursor.Select) == null) missing.Add("PolyPaint_Cursor_Select");
            if (GetCursorTexture(SceneCursor.SelectAdd) == null) missing.Add("PolyPaint_Cursor_SelectAdd");
            if (GetCursorTexture(SceneCursor.SelectSubtract) == null) missing.Add("PolyPaint_Cursor_SelectSubtract");
            if (GetGridTex() == null) missing.Add("PolyPaint_Grid");

            if (!_warnedMissingBundledTexturesThisSession && missing.Count > 0)
            {
                _warnedMissingBundledTexturesThisSession = true;
                Debug.LogWarning($"[PolyPaint] Missing bundled texture(s): {string.Join(", ", missing)}. Reimport PolyPaint from the Package Manager to restore them.");
            }
        }


        private void OnFocus()
        {
            // Refresh selection on regain focus
            ForceSelectionRefresh();

            // Retry any bundled textures cached as null so the getters re-load
            _warnedMissingBundledTexturesThisSession = false;
            _glyphCircleHighlightedTex = null;
            _glyphTriangleHighlightedTex = null;
            _glyphSquareHighlightedTex = null;
            PreflightBundledTextures();
        }

        private void OnDisable()
        {
            if (_activeWindow == this) _activeWindow = null;

            // Put debug materials back before tearing down
            if (_debugMaterialActive)
                RestoreOriginalMaterials();

            // Close any in-flight paint stroke group so a mid-stroke window close doesn't leak a named group on the undo stack
            FinaliseUndo();

            // Drop window-scoped undo entries; mesh paint entries persist against the mesh
            UnityEditor.Undo.ClearUndo(this);

            // Drop the hidden mask-undo SO on window close
            if (_maskUndoStore != null)
            {
                UnityEditor.Undo.ClearUndo(_maskUndoStore);
                DestroyImmediate(_maskUndoStore);
                _maskUndoStore = null;
            }

            SceneView.duringSceneGui -= OnSceneGUI;
            Selection.selectionChanged -= OnSelectionChanged;
            EditorApplication.update -= OnEditorUpdate;
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            EditorSceneManager.sceneSaving -= OnSceneSaving;
            EditorSceneManager.sceneSaved -= OnSceneSaved;
            PrefabStage.prefabSaving -= OnPrefabStageSaving;
            PrefabStage.prefabSaved -= OnPrefabStageSaved;
            PrefabStage.prefabStageOpened -= OnPrefabStageOpened;
            PrefabStage.prefabStageClosing -= OnPrefabStageClosing;
            EditorApplication.wantsToQuit -= OnEditorWantsToQuit;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.focusChanged -= OnEditorFocusChanged;
            UnityEditor.Undo.undoRedoPerformed -= OnUndoRedoPerformed;
            SceneVisibilityManager.visibilityChanged -= OnSceneVisibilityChanged;
#if POLYPAINT_PROBUILDER
            UnityEditor.ProBuilder.ProBuilderEditor.afterMeshModification -= OnProBuilderAfterMeshModification;
            UnityEditor.ProBuilder.EditorMeshUtility.meshOptimized -= OnProBuilderMeshOptimized;
#endif

            ClearSceneCursor();
            // asset-owned references, do not destroy
            _cursorBrushTex = null;
            _cursorBrushNormalsTex = null;
            _cursorEyedropperTex = null;
            _cursorSelectTex = null;
            _cursorSelectAddTex = null;
            _cursorSelectSubtractTex = null;

            if (_brushRingTex != null)
            {
                DestroyImmediate(_brushRingTex);
                _brushRingTex = null;
            }

            if (_brushShadowRingTex != null)
            {
                DestroyImmediate(_brushShadowRingTex);
                _brushShadowRingTex = null;
            }

            if (_falloffPreviewTex != null)
            {
                DestroyImmediate(_falloffPreviewTex);
                _falloffPreviewTex = null;
            }

            if (_saturationStripTex != null)
            {
                DestroyImmediate(_saturationStripTex);
                _saturationStripTex = null;
            }

            if (_valueStripTex != null)
            {
                DestroyImmediate(_valueStripTex);
                _valueStripTex = null;
            }

            if (_alphaStripTex != null)
            {
                DestroyImmediate(_alphaStripTex);
                _alphaStripTex = null;
            }

            ResetStaticCaches();

            // Skip the reset during a domain reload
            if (!_isReloadingAssemblies)
            {
                // Wipe every mesh and MeshFilter undo entry from this session
                foreach (Mesh mesh in _sessionUndoMeshes)
                    if (mesh != null) UnityEditor.Undo.ClearUndo(mesh);
                foreach (MeshFilter meshFilter in _sessionUndoMeshFilters)
                    if (meshFilter != null) UnityEditor.Undo.ClearUndo(meshFilter);
                DestroyOrphanSessionMeshes();
                _sessionUndoMeshes.Clear();
                _sessionUndoMeshFilters.Clear();

                // Cancel any in-flight marquee / lasso so a mid-drag close doesn't leave modal flags on
                CancelSelectionModes();
                ResetViewState();
                RestoreUnityTransformTools();
            }
        }

        // Reset cached GUIStyles/Texture2Ds on every play-mode change - Reload Domain off would keep stale ones
        [InitializeOnLoadMethod]
        private static void RegisterStaticCacheReset()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChangedStatic;
            EditorApplication.playModeStateChanged += OnPlayModeStateChangedStatic;
        }

        [InitializeOnLoadMethod]
        private static void RegisterPrefabInstanceUpdateHook()
        {
            PrefabUtility.prefabInstanceUpdated -= RestorePrefabMeshFromInstance;
            PrefabUtility.prefabInstanceUpdated += RestorePrefabMeshFromInstance;
        }

        private static bool _handlingPrefabInstanceUpdate;

        // Write the instance's painted mesh back into its source prefab after Unity nulls it on save
        private static void RestorePrefabMeshFromInstance(GameObject instanceRoot)
        {
            if (instanceRoot == null) return;
            if (_handlingPrefabInstanceUpdate) return;
            _handlingPrefabInstanceUpdate = true;
            try
            {
                string prefabPathToSave = null;

                foreach (MeshFilter instanceMeshFilter in instanceRoot.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (instanceMeshFilter == null) continue;
                    Mesh mesh = instanceMeshFilter.sharedMesh;
                    if (mesh == null) continue;
                    if (!IsInstanceMeshName(mesh.name)) continue;
                    if (EditorUtility.IsPersistent(mesh)) continue;

                    MeshFilter sourceMeshFilter = PrefabUtility.GetCorrespondingObjectFromSource(instanceMeshFilter) as MeshFilter;
                    if (sourceMeshFilter == null) continue;
                    if (sourceMeshFilter.sharedMesh != null) continue;

                    string prefabPath = AssetDatabase.GetAssetPath(sourceMeshFilter);
                    if (string.IsNullOrEmpty(prefabPath)) continue;
                    if (!prefabPath.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase)) continue;

                    AssetDatabase.AddObjectToAsset(mesh, prefabPath);
                    sourceMeshFilter.sharedMesh = mesh;
                    EditorUtility.SetDirty(sourceMeshFilter);
                    prefabPathToSave = prefabPath;
                }

                if (prefabPathToSave != null)
                {
                    GameObject prefabRoot = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPathToSave);
                    if (prefabRoot != null) PrefabUtility.SavePrefabAsset(prefabRoot);
                }
            }
            finally
            {
                _handlingPrefabInstanceUpdate = false;
            }
        }

        private static void OnPlayModeStateChangedStatic(PlayModeStateChange change)
        {
            ResetStaticCaches();
        }

        private static void ResetStaticCaches()
        {
            _cachedSectionHelpBoxStyle = null;
            _cachedSubPanelContentStyle = null;
            _cachedAlignmentPanelStyle = null;
            _cachedFoldoutHeaderStyle = null;
            _cachedIconButtonPaddedStyle = null;
            _cachedIconToggleButtonPaddedStyle = null;
            _cachedToolToggleButtonStyle = null;
            _cachedLeftAlignedMiniButtonStyle = null;
            _cachedPairedButtonLeftStyle = null;
            _cachedPairedButtonMidStyle = null;
            _cachedPairedButtonRightStyle = null;
            _cachedChannelToggleLabelStyle = null;
            _cachedFooterGreyStyle = null;
            _cachedFooterLinkStyle = null;
            _cachedIsProSkin = false;

            ClearIconCaches();

            if (_disabledXTex != null)
            {
                DestroyImmediate(_disabledXTex);
                _disabledXTex = null;
            }
            _disabledXTexSize = -1;
            _disabledXTexThickness = -1f;

            if (_hueStripTex != null)
            {
                DestroyImmediate(_hueStripTex);
                _hueStripTex = null;
            }
        }


        // Trim state before assembly reload
        private void OnBeforeAssemblyReload()
        {
            _isReloadingAssemblies = true;

            // Close any in-flight paint stroke so a mid-reload group doesn't leak on the undo stack
            FinaliseUndo();

            // Restore original materials before reload wipes _originalMaterials
            if (_debugMaterialActive)
                RestoreOriginalMaterials();

            // Mirror active mask entries onto a serialised field for reload
            SaveMaskForReload();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
            {
                // Close the open undo group before Unity clears the edit-mode undo stack
                FinaliseUndo();
                _hasHover = false;
                _isPainting = false;
                _altMouseDownActive = false;
                CancelAllEyedroppers();
                CancelSelectionModes();
            }
            Repaint();
            SceneView.RepaintAll();
        }

        private void SuppressUnityTransformTools()
        {
            if (_toolsSuppressed) return;
            Tools.hidden = true;
            Tools.current = Tool.None;
            _toolsSuppressed = true;
        }

        private void RestoreUnityTransformTools()
        {
            if (!_toolsSuppressed) return;
            Tools.hidden = false;
            Tools.current = Tool.Move;
            _toolsSuppressed = false;
        }

        private void ResetViewState()
        {
            FinaliseUndo();

            _hasHover = false;
            _isPainting = false;
            _altMouseDownActive = false;
            _cameraMovedTime = -1;
            _guiPosCacheDirty = true;

            CancelAllEyedroppers();
            CancelSelectionModes();

            if (showVertexCloud)
                showVertexCloud = false;

            vertexColourDotDistance = DrawDistanceDefault;
            influenceDotSize = DotSizeDefault;

            if (showWireframe)
            {
                showWireframe = false;
                ApplyWireframeMode();
            }

            if (SceneVisibilityManager.instance.IsCurrentStageIsolated())
                SceneVisibilityManager.instance.ExitIsolation();

            if (_debugMaterialActive)
                RestoreOriginalMaterials();

            InvalidateDotCache();
            SceneView.RepaintAll();
        }


        // Refresh target meshes and invalidate caches when selection changes
        private void OnSelectionChanged()
        {
            if (_debugMaterialActive)
                RestoreOriginalMaterials();

            var prevMeshFilters = new List<MeshFilter>(_selectedTargets.Count);
            foreach (var target in _selectedTargets) prevMeshFilters.Add(target.meshFilter);

            _targetsDirty = true;
            RefreshTargets();
            InvalidateDotCache();
            InvalidateVisibilityCache();

            // Cancel eyedropper if selection got cleared mid-use
            if (!HasTargets() && AnyEyedropperActive())
                CancelAllEyedroppers();

            _scrollPos = Vector2.zero; // reset scroll

            Repaint();
            SceneView.RepaintAll();
        }


        private double _lastPollTime;
        private void OnEditorUpdate()
        {
            // Hand transform tools back to Unity during play mode
            if (toolEnabled && !IsBlockedByPlayMode)
            {
                if (!_toolsSuppressed)
                    SuppressUnityTransformTools();
                else if (Tools.current != Tool.None)
                    Tools.current = Tool.None;
            }
            else if (_toolsSuppressed)
                RestoreUnityTransformTools();

#if POLYPAINT_PROBUILDER
            PollPbMeshesForRebuilds();
#endif

            double now = EditorApplication.timeSinceStartup;

            // Poll at 10fps for scene state Unity doesn't notify us about
            if (now - _lastPollTime >= PollInterval)
            {
                _lastPollTime = now;

                // Keep scene view painted for brush disc whenever tool is on (also for realtime dots)
                if (toolEnabled || (realtimeVisualisation && HasTargets()))
                    SceneView.RepaintAll();

                // Invalidate dot cache on target transform changes
                if (HasTargets() && AnyTargetTransformChanged())
                {
                    InvalidateDotCache();
                    SceneView.RepaintAll();
                }
            }

            // Re-sync if selection drifted since last processed
            if (SelectionHasChanged())
                ForceSelectionRefresh();

            // After camera stops moving in non-realtime mode, fire a scene repaint to restore overlays
            if (!realtimeVisualisation && _cameraMovedTime >= 0)
            {
                double sinceMoved = now - _cameraMovedTime;

                if (sinceMoved >= CameraStoppedGraceSeconds && sinceMoved < CameraStoppedRepaintDeadline)
                    SceneView.RepaintAll();
            }

            if (autosaveEnabled && pointCloudAsset != null)
            {
                // Pause timer in play mode or with no selection
                if (IsBlockedByPlayMode || (!HasTargets() && snapshotSaveSource != SnapshotSaveSource.SelectionSet))
                    _lastAutosaveTime = now;

                bool hasSaveSource = snapshotSaveSource == SnapshotSaveSource.SelectionSet ? (snapshotSelectionSetAsset != null && snapshotSelectionSetAsset.Count > 0) : HasTargets();

                if (!IsBlockedByPlayMode && hasSaveSource && now - _lastAutosaveTime >= autosaveInterval * 60.0)
                {
                    _lastAutosaveTime = now;
                    SaveToSnapshot();
                }

                // Tick the sub-panel MM:SS countdown once per second
                if (now - _lastAutosaveRepaintTime >= AutosaveCountdownRepaintInterval)
                {
                    _lastAutosaveRepaintTime = now;
                    Repaint();
                }
            }

            // Repaint every frame while a UI flash is in progress
            if (_snapshotFlashTime > 0 && now - _snapshotFlashTime < SnapshotFlashDuration)
                Repaint();
            else if (_snapshotFlashTime > 0)
                _snapshotFlashTime = -1;

            // Repaint every frame while the easter egg flipbook is playing
            if (_easterEggStart > 0 && now - _easterEggStart < EasterEggDuration)
                Repaint();
            else if (_easterEggStart > 0)
                _easterEggStart = -1;
        }




        // GUI
        private Vector2 _scrollPos;
        private void OnGUI()
        {
            // Request mouse-move events for hover tracking
            wantsMouseMove = true;

            // Clear the SceneView cursor-in-view flag when the mouse is over this window
            EventType windowEventType = Event.current.type;
            if (_cursorInSceneView && (windowEventType == EventType.MouseMove || windowEventType == EventType.MouseDrag || windowEventType == EventType.MouseDown || windowEventType == EventType.MouseUp || windowEventType == EventType.MouseEnterWindow || windowEventType == EventType.ScrollWheel))
            {
                _cursorInSceneView = false;
                SceneView.RepaintAll();
            }

            RefreshTargets();

            // Escape or any click inside the editor window cancels an active eyedropper
            if (AnyEyedropperActive())
            {
                if ((Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) ||
                    Event.current.type == EventType.MouseDown)
                {
                    CancelAllEyedroppers();
                    Repaint();
                    SceneView.RepaintAll();
                    Event.current.Use();
                }
            }

            // Escape or any click inside the editor window cancels an active selection mode (mirrors the eyedropper)
            if (AnySelectionModeActive())
            {
                if ((Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) ||
                    Event.current.type == EventType.MouseDown)
                {
                    CancelSelectionModes();
                    Repaint();
                    SceneView.RepaintAll();
                    Event.current.Use();
                }
            }

            // Scrollbars, vertical hidden during a pending auto-resize
            GUIStyle verticalScrollbarStyle = _pendingResizeCountdown > 0 ? GUIStyle.none : GUI.skin.verticalScrollbar;
            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUIStyle.none, verticalScrollbarStyle);
            EditorGUILayout.Space(WindowContentPadding);
            EditorGUILayout.BeginVertical();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(WindowContentPadding);
            EditorGUILayout.BeginVertical();
            float prevLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 120f; // main label width for all serialised fields

            // MAIN UI LAYOUT SEQUENCE
            GUILayout.Space(4f);
            DrawToolToggle();
            GUILayout.Space(-4f);
            DrawToolToggleStrip();
            GUILayout.Space(4f);

            // Edit-only APIs (MarkSceneDirty, AssetDatabase, Undo) throw or do nothing during play
            using (new EditorGUI.DisabledScope(IsBlockedByPlayMode))
            {
                DrawTargetsSection();
                GUILayout.Space(4f);

                DrawShowSection();
                GUILayout.Space(4f);

                bool active = toolEnabled && HasTargets() && !AnyEyedropperActive() && !AnySelectionModeActive();

                DrawBrushSection(active);
                GUILayout.Space(4f);

                DrawActionsSection(active);
                GUILayout.Space(4f);

                DrawSnapshotSection();
                GUILayout.Space(12f);
            }

            _cachedFooterGreyStyle ??= new GUIStyle(EditorStyles.centeredGreyMiniLabel);
            if (_cachedFooterLinkStyle == null)
            {
                _cachedFooterLinkStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel);
                _cachedFooterLinkStyle.normal.textColor = new Color(0.25f, 0.5f, 1f);
            }

            GUIStyle greyMini = _cachedFooterGreyStyle;
            GUIStyle linkMini = _cachedFooterLinkStyle;
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.Label("by", greyMini, GUILayout.ExpandWidth(false));
            GUILayout.Space(-4f);
            GUILayout.Label(new GUIContent("SULLY", UrlLinks), linkMini, GUILayout.ExpandWidth(false));
            Rect authorRect = GUILayoutUtility.GetLastRect();
            EditorGUIUtility.AddCursorRect(authorRect, MouseCursor.Link);

            if (Event.current.type == EventType.MouseDown && authorRect.Contains(Event.current.mousePosition))
            {
                Application.OpenURL(UrlLinks);
                Event.current.Use();
            }

            GUILayout.Label("·", greyMini, GUILayout.ExpandWidth(false));
            GUILayout.Label(new GUIContent("Docs & Feedback", UrlDocs), linkMini, GUILayout.ExpandWidth(false));
            Rect docsRect = GUILayoutUtility.GetLastRect();
            EditorGUIUtility.AddCursorRect(docsRect, MouseCursor.Link);

            if (Event.current.type == EventType.MouseDown && docsRect.Contains(Event.current.mousePosition))
            {
                Application.OpenURL(UrlDocs);
                Event.current.Use();
            }

            GUILayout.Label("·", greyMini, GUILayout.ExpandWidth(false));
            GUILayout.Label(new GUIContent(VersionString, UrlReleases), linkMini, GUILayout.ExpandWidth(false));
            Rect versionRect = GUILayoutUtility.GetLastRect();
            EditorGUIUtility.AddCursorRect(versionRect, MouseCursor.Link);

            if (Event.current.type == EventType.MouseDown && versionRect.Contains(Event.current.mousePosition))
            {
                Application.OpenURL(UrlReleases);
                Event.current.Use();
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(8f);

            EditorGUILayout.EndVertical();
            GUILayout.Space(WindowContentPadding);
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(WindowContentPadding);
            EditorGUILayout.EndVertical();

            Rect endAnchor = EditorGUILayout.GetControlRect(false, 0f);
            EditorGUIUtility.labelWidth = prevLabelWidth;

            // Drawn last so it overlays sections below the swatches
            DrawSwatchTooltipOverlay();
            DrawPaintSwatchTooltipOverlay();
            DrawEasterEggOverlay();

            EditorGUILayout.EndScrollView();

            // Outer rect of the scroll viewport, needed to work out the window chrome
            Rect scrollViewportRect = GUILayoutUtility.GetLastRect();

            DrawWindowBorder();

            // Fit window height to content after a foldout toggle
            if (_pendingResizeCountdown > 0 && !docked && Event.current.type == EventType.Repaint)
            {
                _pendingResizeCountdown--;
                if (_pendingResizeCountdown > 0)
                    Repaint();
                else
                {
                    float chromeHeight = Mathf.Max(0f, position.height - scrollViewportRect.height);
                    float h = Mathf.Clamp(endAnchor.yMax + chromeHeight + 4f, WindowMinHeight, WindowMaxHeight);
                    // Skip position setter when height is unchanged
                    if (Mathf.Abs(h - position.height) > 0.5f)
                        position = new Rect(position.x, position.y, WindowWidth, h);
                }
            }
        }


        // TOOL TOGGLE SECTION

        // Edit-only APIs throw in play mode, so all paint/UI hooks gate on this
        private static bool IsBlockedByPlayMode => EditorApplication.isPlayingOrWillChangePlaymode;

        private Color GetToolStateBaseColor()
        {
            if (IsBlockedByPlayMode) return ToolDisabledColour;
            if (!toolEnabled) return ToolDisabledColour;
            if (!HasTargets()) return ToolWarningColour;
            return ToolEnabledColour;
        }

        private Color GetToolStateButtonColor()
        {
            Color baseColor = GetToolStateBaseColor();
            // Light mode: full saturation. Dark mode: apply intensity multiplier.
            if (_cachedIsProSkin)
                baseColor *= StateColorIntensity;
            return baseColor;
        }

        private void DrawToolToggleStrip()
        {
            Color stripColor = GetToolStateBaseColor();
            // Light mode: apply intensity. Dark mode: full saturation.
            if (!_cachedIsProSkin)
                stripColor *= StateColorIntensity;
            stripColor.a = 1f;
            Rect stripRect = EditorGUILayout.GetControlRect(false, ToggleStripThickness);
            EditorGUI.DrawRect(stripRect, stripColor);
        }

        private void DrawToolToggle()
        {
            if (IsBlockedByPlayMode)
            {
                Color prevBgPlay = GUI.backgroundColor;
                GUI.backgroundColor = GetToolStateButtonColor();
                GUIContent disabledContent = new GUIContent(
                    "⛔  Disabled while Unity is in Play Mode",
                    "PolyPaint edits scene data via edit-only APIs. Exit Play Mode to resume painting.");
                using (new EditorGUI.DisabledScope(true))
                    GUILayout.Button(disabledContent, GetToolToggleButtonStyle());
                GUI.backgroundColor = prevBgPlay;
                return;
            }

            bool hasTargets = HasTargets();
            Color bgColor = GetToolStateButtonColor();
            string label;
            string tooltip;

            if (!toolEnabled)
            {
                label = "✕  Tool Inactive";
                tooltip = BuildShortcutTooltip("Toggle Tool", "Click to enable tool and override Unity's viewport controls.", ShortcutToggleTool);
            }
            else if (!hasTargets)
            {
                label = "⚠  No Targets Selected";
                tooltip = BuildShortcutTooltip("Toggle Tool", "Select one or more GameObjects with MeshFilters to enable painting.", ShortcutToggleTool);
            }
            else
            {
                label = "✓  Ready to Paint";
                tooltip = BuildShortcutTooltip("Toggle Tool", "Click to disable tool and restore Unity's viewport controls.", ShortcutToggleTool);
            }

            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = bgColor;
            if (GUILayout.Button(new GUIContent(label, tooltip), GetToolToggleButtonStyle()))
                ToggleToolEnabled();
            GUI.backgroundColor = prevBg;
        }


        // TARGETS SECTION
        private void DrawTargetsSection()
        {
            int count = _selectedTargets.Count;
            int totalVerts = 0;

            if (count > 0)
            {
                foreach (var target in _selectedTargets)
                {
                    if (target.meshFilter != null && target.meshFilter.sharedMesh != null)
                        totalVerts += target.meshFilter.sharedMesh.vertexCount;
                }
            }

            int maskVertCount = TotalSelectionMaskCount();
            string vertsStr = maskVertCount > 0 ? maskVertCount + "/" + totalVerts + " verts" : totalVerts + " verts";
            string countStr = count + " mesh" + (count == 1 ? "" : "es") + ", " + vertsStr;

            using (new EditorGUILayout.VerticalScope(GetSectionHelpBoxStyle()))
            {
                _showTargets = DrawFoldoutHeader("FilterByType", "Targets (" + countStr + ")", _showTargets, tooltip: "Controls for authoring and refining the selection of meshes that PolyPaint can interact with.");

                if (!_showTargets) return;

                // Outer invisible alignment panel
                EditorGUILayout.BeginVertical(GetAlignmentPanelStyle());

                // Targets row: Ignore Children / Transparent / Marquee / Lasso / Select from Set / Save Selection, centered in the row
                {
                    GUIContent marqueeContent = MakeBundledIconButton("PolyPaint_Icon_MarqueeSelect", "", "Marquee Select");
                    float selButtonHeight = GUI.skin.button.CalcHeight(new GUIContent(" M "), 1000f) * 2f;
                    float selButtonWidth = selButtonHeight;
                    Rect selRow = EditorGUILayout.GetControlRect(false, selButtonHeight);
                    float deselectSize = EditorGUIUtility.singleLineHeight;
                    float labelRowHeight = Mathf.Max(EditorStyles.miniLabel.lineHeight, deselectSize);
                    Rect selLabelRow = EditorGUILayout.GetControlRect(false, labelRowHeight);
                    const float selGap = 2f;
                    float ignoreGroupWidth = selButtonWidth * 2f + selGap;
                    float maskGroupWidth = selButtonWidth * 2f + selGap;
                    float saveLoadGroupWidth = selButtonWidth * 2f + selGap;
                    float totalGroupsWidth = ignoreGroupWidth + maskGroupWidth + saveLoadGroupWidth + (DividerPadding * 2f + 1f) * 2f;
                    float groupsStartX = selRow.x + Mathf.Max(0f, (selRow.width - totalGroupsWidth) * 0.5f);
                    float divider1X = groupsStartX + ignoreGroupWidth + DividerPadding;
                    float selButtonsX = divider1X + 1f + DividerPadding;
                    float divider2X = selButtonsX + maskGroupWidth + DividerPadding;
                    float postDivider2X = divider2X + 1f + DividerPadding;

                    // Group header labels below each group of buttons, with the Deselect icon sitting to the right of the Vertex Mask label
                    GUIStyle groupLabelStyle = GetMainLabelCentredStyle();
                    EditorGUI.LabelField(new Rect(groupsStartX, selLabelRow.y, ignoreGroupWidth, selLabelRow.height), new GUIContent("Ignore", "Filter specific objects for painting from your selection."), groupLabelStyle);
                    EditorGUI.LabelField(new Rect(postDivider2X, selLabelRow.y, saveLoadGroupWidth, selLabelRow.height), new GUIContent("Selection", "Load or save a selection of objects and/or vertex masks for re-use."), groupLabelStyle);

                    GUIContent maskLabelContent = new GUIContent("Vertex Mask", "Manually drag out a specific selection of verts to paint on from the current object selection, causing all other verts to be ignored.");
                    float maskLabelWidth = groupLabelStyle.CalcSize(maskLabelContent).x;
                    float maskComboWidth = maskLabelWidth + deselectSize;
                    float maskComboStartX = selButtonsX + (maskGroupWidth - maskComboWidth) * 0.5f;
                    Rect maskLabelRect = new Rect(maskComboStartX, selLabelRow.y, maskLabelWidth, selLabelRow.height);
                    EditorGUI.LabelField(maskLabelRect, maskLabelContent, groupLabelStyle);

                    // Vertical dividers between the Ignore toggles, the selection mask buttons, and the Selection Set buttons
                    Color dividerColour = _cachedIsProSkin ? SubPanelBorderDark : SubPanelBorderLight;
                    EditorGUI.DrawRect(new Rect(divider1X, selRow.y, 1f, selRow.height), dividerColour);
                    EditorGUI.DrawRect(new Rect(divider2X, selRow.y, 1f, selRow.height), dividerColour);

                    using (new EditorGUI.DisabledScope(!toolEnabled || !HasTargets()))
                    {
                        bool newMarquee = GUI.Toggle(new Rect(selButtonsX, selRow.y, selButtonWidth, selRow.height), marqueeMode, marqueeContent, GUI.skin.button);
                        if (newMarquee != marqueeMode)
                            SetSelectionModeActive(ref marqueeMode, newMarquee);

                        bool newLasso = GUI.Toggle(new Rect(selButtonsX + selButtonWidth + selGap, selRow.y, selButtonWidth, selRow.height), lassoMode, MakeBundledIconButton("PolyPaint_Icon_LassoSelect", "", "Lasso Select"), GUI.skin.button);
                        if (newLasso != lassoMode)
                            SetSelectionModeActive(ref lassoMode, newLasso);

                        using (new EditorGUI.DisabledScope(maskVertCount == 0))
                        {
                            Rect deselectRect = new Rect(maskComboStartX + maskLabelWidth, selLabelRow.y + (selLabelRow.height - deselectSize) * 0.5f, deselectSize, deselectSize);
                            if (GUI.Button(deselectRect, MakeBundledIconOnlyButton("PolyPaint_Icon_Deselect", "Deselect"), GetIconButtonPaddedStyle()))
                                ClearSelectionMask();
                        }
                    }

                    // Ignore Children / Ignore Transparent square toggle buttons
                    using (new EditorGUI.DisabledScope(!toolEnabled))
                    {
                        GUIContent ignoreChildrenContent = MakeBundledIconButton("PolyPaint_Icon_IncludeChildren", "", "Ignore Children:\nOnly include mesh filters on the directly selected objects, ignoring any that exist as children of said objects.");
                        GUIContent ignoreTransparentContent = MakeBundledIconButton("PolyPaint_Icon_IncludeTransparent", "", "Ignore Transparent:\nExclude any meshes from the selection that use transparent materials.");

                        EditorGUI.BeginChangeCheck();
                        bool newIgnoreChildren = GUI.Toggle(new Rect(groupsStartX, selRow.y, selButtonWidth, selRow.height), ignoreChildren, ignoreChildrenContent, GUI.skin.button);
                        bool newIgnoreTransparent = GUI.Toggle(new Rect(groupsStartX + selButtonWidth + selGap, selRow.y, selButtonWidth, selRow.height), ignoreTransparent, ignoreTransparentContent, GUI.skin.button);
                        if (EditorGUI.EndChangeCheck())
                        {
                            RecordWindowUndo(newIgnoreChildren != ignoreChildren ? UndoNameIgnoreChildren : UndoNameIgnoreTransparent);
                            ignoreChildren = newIgnoreChildren;
                            ignoreTransparent = newIgnoreTransparent;
                            _targetsDirty = true;
                            RefreshTargets();
                            InvalidateDotCache();
                            Repaint();
                            SceneView.RepaintAll();
                        }
                    }

                    // Select from Set + Save Selection square buttons, continuing the left group
                    GUIContent selectObjectsContent = MakeBundledIconButton("PolyPaint_Icon_SelectSelectionSet", "", "Load Selection Set:\nLoad a selection of Scene objects and apply any vertex masks from a saved asset (if the current Scene contains objects that match the names / vertex positions in the stored data).");
                    GUIContent saveSelectionContent = MakeBundledIconButton("PolyPaint_Icon_SaveSelectionSet", "", "Save Selection Set:\nSave the current selection of objects and any active vertex mask to a new asset.");
                    Rect selectObjectsBtnRect = new Rect(postDivider2X, selRow.y, selButtonWidth, selRow.height);
                    Rect saveSelectionBtnRect = new Rect(postDivider2X + selButtonWidth + selGap, selRow.y, selButtonWidth, selRow.height);

                    using (new EditorGUI.DisabledScope(!toolEnabled))
                    {
                        if (GUI.Button(selectObjectsBtnRect, selectObjectsContent))
                            EditorGUIUtility.ShowObjectPicker<SelectionSetSO>(null, false, string.Empty, SelectionSetPickerControlID);
                    }

                    // Handle the Selection Set object picker result
                    if (Event.current.type == EventType.ExecuteCommand
                        && Event.current.commandName == "ObjectSelectorClosed"
                        && EditorGUIUtility.GetObjectPickerControlID() == SelectionSetPickerControlID)
                    {
                        var picked = EditorGUIUtility.GetObjectPickerObject() as SelectionSetSO;
                        if (picked != null && picked.Count > 0)
                            LoadSelectionFromSelectionSet(picked);
                        Event.current.Use();
                    }

                    using (new EditorGUI.DisabledScope(!toolEnabled || !HasTargets()))
                    {
                        if (GUI.Button(saveSelectionBtnRect, saveSelectionContent))
                            CreateSelectionSetAsset();
                    }
                }

                EditorGUILayout.EndVertical();

                GUILayout.Space(2f);
            }
        }


        // SHOW section
        private void DrawShowSection()
        {
            using (new EditorGUILayout.VerticalScope(GetSectionHelpBoxStyle()))
            {
                _showView = DrawFoldoutHeader("ViewToolOrbit", "Show", _showView, tooltip: "Controls for adjusting PolyPaint's various HUD elements.");

                if (!_showView) return;

                using (new EditorGUI.DisabledScope(!toolEnabled || !HasTargets() || AnyEyedropperActive() || AnySelectionModeActive()))
                {
                    // Outer invisible alignment panel
                    EditorGUILayout.BeginVertical(GetAlignmentPanelStyle());

                    // Show buttons + Vertex Cloud sub-panel row
                    float showButtonHeight = GUI.skin.button.CalcHeight(new GUIContent(" M "), 1000f) * 2f;
                    float showButtonWidth = showButtonHeight;
                    const float showGap = 2f;
                    const float showToCloudGap = 10f;

                    float totalShowWidth = showButtonWidth * 3f + showGap * 2f;
                    float totalShowHeight = showButtonHeight * 2f + showGap;

                    // Vertex Cloud block sizing
                    float cloudButtonHeight = showButtonHeight;
                    float cloudButtonWidth = cloudButtonHeight;
                    float innerHeight = EditorGUIUtility.singleLineHeight;
                    float rowSpacing = 2f;
                    float columnGap = 2f;
                    float labelWidth = 28f, fieldWidth = 30f;
                    float resetButtonWidth = innerHeight;
                    const float onlySelectionWidth = 78f;

                    float fieldsColWidth = labelWidth + fieldWidth;
                    float fieldsRowWidth = fieldsColWidth + columnGap + resetButtonWidth;
                    float rightColumnWidth = Mathf.Max(fieldsRowWidth, onlySelectionWidth);
                    float rightColumnHeight = innerHeight * 3f + rowSpacing * 2f;
                    const float blockContentVerticalPad = 2f;
                    const float blockContentHorizontalPad = 8f;
                    float blockHeight = Mathf.Max(cloudButtonHeight, rightColumnHeight) + blockContentVerticalPad * 2f;
                    float buttonMargin = blockContentHorizontalPad;
                    RectOffset subPanelPadding = GetSubPanelContentStyle().padding;
                    float buttonToFieldsGap = subPanelPadding.left + buttonMargin;
                    float subPanelContentWidth = buttonMargin + cloudButtonWidth + buttonToFieldsGap + rightColumnWidth + buttonMargin;
                    float subPanelWidth = subPanelContentWidth + subPanelPadding.left + subPanelPadding.right;
                    float subPanelHeight = blockHeight + subPanelPadding.top + subPanelPadding.bottom;

                    // Row hosts both blocks
                    float rowHeight = Mathf.Max(totalShowHeight, subPanelHeight);
                    Rect row = EditorGUILayout.GetControlRect(false, rowHeight);
                    float rowContentWidth = totalShowWidth + showToCloudGap + subPanelWidth;
                    float rowStartX = row.x + Mathf.Max(0f, (row.width - rowContentWidth) * 0.5f);

                    // 6-button block - vertically centred in the row
                    float showBlockX = rowStartX;
                    float showBlockY = row.y + Mathf.Max(0f, (rowHeight - totalShowHeight) * 0.5f);
                    float showCol1X = showBlockX;
                    float showCol2X = showBlockX + showButtonWidth + showGap;
                    float showCol3X = showBlockX + (showButtonWidth + showGap) * 2f;
                    float showRow1Y = showBlockY;
                    float showRow2Y = showBlockY + showButtonHeight + showGap;

                    EditorGUI.BeginChangeCheck();
                    bool newShowWireframe = GUI.Toggle(new Rect(showCol1X, showRow1Y, showButtonWidth, showButtonHeight), showWireframe,
                        MakeBundledIconButton("PolyPaint_Icon_Wireframe", "", BuildShortcutTooltip("Wireframe", "Switch to the Shaded Wireframe Draw Mode in the Scene viewport.", ShortcutToggleWireframe)),
                        GUI.skin.button);
                    if (EditorGUI.EndChangeCheck())
                    {
                        RecordWindowUndo(UndoNameToggleWireframe);
                        showWireframe = newShowWireframe;
                        ApplyWireframeMode();
                        SceneView.RepaintAll();
                    }

                    EditorGUI.BeginChangeCheck();
                    bool newShowBrushInfo = GUI.Toggle(new Rect(showCol2X, showRow1Y, showButtonWidth, showButtonHeight), showBrushInfo,
                        MakeBundledIconButton("PolyPaint_Icon_BrushInfo", "", BuildShortcutTooltip("Brush Info", "Show a floating panel underneath the brush cursor with information about the current paint mode and options.", ShortcutToggleBrushInfo)),
                        GUI.skin.button);
                    if (EditorGUI.EndChangeCheck())
                    {
                        RecordWindowUndo(UndoNameToggleBrushInfo);
                        showBrushInfo = newShowBrushInfo;
                        SceneView.RepaintAll();
                    }

                    EditorGUI.BeginChangeCheck();
                    bool newIsIsolated = GUI.Toggle(new Rect(showCol3X, showRow1Y, showButtonWidth, showButtonHeight), SceneVisibilityManager.instance.IsCurrentStageIsolated(),
                        MakeBundledIconButton("PolyPaint_Icon_Isolated", "", BuildShortcutTooltip("Isolated", "Hide all other objects in the Scene viewport except your selection.", ShortcutToggleIsolated)),
                        GUI.skin.button);
                    if (EditorGUI.EndChangeCheck())
                        SetIsolatedActive(newIsIsolated);

                    EditorGUI.BeginChangeCheck();
                    bool newDebugActive = GUI.Toggle(new Rect(showCol1X, showRow2Y, showButtonWidth, showButtonHeight), _debugMaterialActive,
                        MakeBundledIconButton("PolyPaint_Icon_DebugMaterial", "", BuildShortcutTooltip("Debug Material", "Toggle a temporary material on the current selection to visualise vertex colours or normals based on the current brush mode.", ShortcutToggleDebugMaterial)),
                        GUI.skin.button);
                    if (EditorGUI.EndChangeCheck())
                    {
                        if (newDebugActive)
                            ApplyDebugMaterial();
                        else
                            RestoreOriginalMaterials();
                    }

                    EditorGUI.BeginChangeCheck();
                    bool newFrontVertsOnly = GUI.Toggle(new Rect(showCol2X, showRow2Y, showButtonWidth, showButtonHeight), frontVertsOnly,
                        MakeBundledIconButton("PolyPaint_Icon_FrontVertsOnly", "", "Front Verts Only:\nFilter out verts for visualisation and painting that aren't visible to the camera. Also hides back-facing verts. Has a performance cost for large selections."),
                        GUI.skin.button);
                    if (EditorGUI.EndChangeCheck())
                    {
                        RecordWindowUndo(UndoNameToggleFrontVerts);
                        frontVertsOnly = newFrontVertsOnly;
                        SceneView.RepaintAll();
                    }

                    EditorGUI.BeginChangeCheck();
                    bool newRealtimeVisualisation = GUI.Toggle(new Rect(showCol3X, showRow2Y, showButtonWidth, showButtonHeight), realtimeVisualisation,
                        MakeBundledIconButton("PolyPaint_Icon_Realtime", "", "Realtime:\nWhether to draw HUD overlays every frame or only when the camera is static. Disabling this can improve performance."),
                        GUI.skin.button);
                    if (EditorGUI.EndChangeCheck())
                    {
                        RecordWindowUndo(UndoNameToggleRealtime);
                        realtimeVisualisation = newRealtimeVisualisation;
                        SceneView.RepaintAll();
                    }

                    // Vertex Cloud sub-panel
                    float subPanelX = rowStartX + totalShowWidth + showToCloudGap;
                    float subPanelY = row.y + Mathf.Max(0f, (rowHeight - subPanelHeight) * 0.5f);
                    Rect subPanelRect = new Rect(subPanelX, subPanelY, subPanelWidth, subPanelHeight);
                    Rect block = new Rect(subPanelX + subPanelPadding.left, subPanelY + subPanelPadding.top, subPanelContentWidth, blockHeight);

                    float leftColX = block.x + buttonMargin;
                    float rightColX = leftColX + cloudButtonWidth + buttonToFieldsGap;
                    float cloudRowY = block.y + Mathf.Max(0f, (blockHeight - cloudButtonHeight) * 0.5f);
                    float sizeRowY = block.y + Mathf.Max(0f, (blockHeight - rightColumnHeight) * 0.5f);
                    float distRowY = sizeRowY + innerHeight + rowSpacing;
                    float maskOnlyY = distRowY + innerHeight + rowSpacing;
                    float resetRowY = sizeRowY + (innerHeight + rowSpacing) * 0.5f;

                    // Vertex Cloud icon button
                    EditorGUI.BeginChangeCheck();
                    Rect cloudToggleRect = new Rect(leftColX, cloudRowY, cloudButtonWidth, cloudButtonHeight);
                    bool newCloudActive = GUI.Toggle(cloudToggleRect, showVertexCloud,
                        MakeBundledIconButton("PolyPaint_Icon_VertexCloud", "", BuildShortcutTooltip("Vertex Cloud", "Display glyphs in the Scene viewport that represent vertex positions and colour / normal info depending on the current Brush mode.", ShortcutToggleVertexCloud)),
                        GUI.skin.button);

                    if (EditorGUI.EndChangeCheck())
                    {
                        RecordWindowUndo(UndoNameToggleVertexCloud);
                        showVertexCloud = newCloudActive;
                        if (showVertexCloud)
                        {
                            InvalidateDotCache();
                            SceneView.RepaintAll();
                        }
                    }

                    // Size (top) + Dist (bottom) stacked, Reset centred vertically beside them
                    using (new EditorGUI.DisabledScope(!showVertexCloud))
                    {
                        Rect sizeLabelRect = new Rect(rightColX, sizeRowY, labelWidth, innerHeight);
                        EditorGUI.BeginChangeCheck();
                        float newSizeFromDrag = ApplyLabelDrag(sizeLabelRect, influenceDotSize, DotSizeMin, DotSizeMax, LabelDragDefaultSensitivity);
                        if (EditorGUI.EndChangeCheck())
                        {
                            RecordWindowUndo(UndoNameDotSettings);
                            influenceDotSize = newSizeFromDrag;
                        }
                        EditorGUI.LabelField(sizeLabelRect, new GUIContent("Size", "The scale of the Vertex Cloud glyphs in the Scene viewport."), EditorStyles.miniLabel);
                        EditorGUI.BeginChangeCheck();
                        float newSizeFromField = (float)System.Math.Round(Mathf.Clamp(EditorGUI.FloatField(new Rect(rightColX + labelWidth, sizeRowY, fieldWidth, innerHeight), (float)System.Math.Round(influenceDotSize, 3)), DotSizeMin, DotSizeMax), 3);
                        if (EditorGUI.EndChangeCheck())
                        {
                            RecordWindowUndo(UndoNameDotSettings);
                            influenceDotSize = newSizeFromField;
                        }

                        Rect distLabelRect = new Rect(rightColX, distRowY, labelWidth, innerHeight);
                        EditorGUI.BeginChangeCheck();
                        float newDistFromDrag = ApplyLabelDrag(distLabelRect, vertexColourDotDistance, DrawDistanceMin, DrawDistanceMax, 0.5f);
                        if (EditorGUI.EndChangeCheck())
                        {
                            RecordWindowUndo(UndoNameDotSettings);
                            vertexColourDotDistance = newDistFromDrag;
                        }
                        EditorGUI.LabelField(distLabelRect, new GUIContent("Dist", "How far from the camera to draw the Vertex Cloud glyphs."), EditorStyles.miniLabel);
                        EditorGUI.BeginChangeCheck();
                        float newDistFromField = (float)System.Math.Round(Mathf.Clamp(EditorGUI.FloatField(new Rect(rightColX + labelWidth, distRowY, fieldWidth, innerHeight), (float)System.Math.Round(vertexColourDotDistance, 2)), DrawDistanceMin, DrawDistanceMax), 2);
                        if (EditorGUI.EndChangeCheck())
                        {
                            RecordWindowUndo(UndoNameDotSettings);
                            vertexColourDotDistance = newDistFromField;
                        }

                        float resetX = rightColX + fieldsColWidth + columnGap;
                        using (new EditorGUI.DisabledScope(influenceDotSize == DotSizeDefault && vertexColourDotDistance == DrawDistanceDefault))
                        {
                            if (GUI.Button(new Rect(resetX, resetRowY, resetButtonWidth, innerHeight), MakeBundledIconOnlyButton("PolyPaint_Icon_Reset", ResetToDefaultTooltip), GetIconButtonPaddedStyle()))
                            {
                                RecordWindowUndo(UndoNameDotSettings);
                                influenceDotSize = DotSizeDefault;
                                vertexColourDotDistance = DrawDistanceDefault;
                            }
                        }
                    }

                    // Mask Only toggle
                    bool hasSelectionMask = HasAnyMask;
                    using (new EditorGUI.DisabledScope(!showVertexCloud || !hasSelectionMask))
                    {
                        EditorGUI.BeginChangeCheck();
                        bool newOnlySelection = EditorGUI.ToggleLeft(new Rect(rightColX, maskOnlyY, onlySelectionWidth, innerHeight),
                            new GUIContent("Mask Only", "Only show Vertex Cloud glyphs for the current masked selection. Requires an active Vertex Mask."),
                            cloudOnlyShowSelection && hasSelectionMask,
                            EditorStyles.miniLabel);
                        if (EditorGUI.EndChangeCheck())
                        {
                            RecordWindowUndo(UndoNameToggleMaskOnly);
                            cloudOnlyShowSelection = newOnlySelection;
                            SceneView.RepaintAll();
                        }
                    }

                    DrawSubPanelBorder(subPanelRect);

                    EditorGUILayout.EndVertical();
                }

                GUILayout.Space(2f);
            }
        }


        // BRUSH SECTION
        private void DrawBrushSection(bool active)
        {
            using (new EditorGUILayout.VerticalScope(GetSectionHelpBoxStyle()))
            {
                string brushTitle = brushMode == BrushMode.Normals ? "Brush (Normals)" : "Brush (Vertex Colour)";

                _showBrush = DrawFoldoutHeader("Grid.PaintTool", brushTitle, _showBrush, tooltip: "Modes and parameters used to adjust how vertex colours or vertex normals are applied in the Scene viewport.");

                if (!_showBrush) return;

                using (new EditorGUI.DisabledScope(!active))
                {
                    // Invisible alignment panel
                    EditorGUILayout.BeginVertical(GetAlignmentPanelStyle());

                    // Square icon-toggle button sizing shared by Mode / Operation / Target / Shared Verts / Shading rows
                    float brushRowButtonHeight = GUI.skin.button.CalcHeight(new GUIContent(" M "), 1000f) * 2f;
                    float brushRowButtonWidth = brushRowButtonHeight;
                    const float brushRowGap = 0f;

                    // Mode + Target picker row
                    bool isVertexMode = brushMode == BrushMode.VertexColour;
                    bool isNormalMode = brushMode == BrushMode.Normals;
                    bool isVertShared = brushTarget == BrushTarget.Vertex;
                    bool isEdgeShared = brushTarget == BrushTarget.Edge;
                    bool isFaceShared = brushTarget == BrushTarget.Face;

                    float modeGroupWidth = brushRowButtonWidth * 2f + brushRowGap;
                    float targetGroupWidth = brushRowButtonWidth * 3f + brushRowGap * 2f;
                    float sizeGroupWidth = KnobDisplaySize + KnobArcSeparation * 2f;
                    float modeTargetDividerSpan = DividerPadding * 2f + 1f;
                    float modeTargetTotalWidth = modeGroupWidth + modeTargetDividerSpan + targetGroupWidth + modeTargetDividerSpan + sizeGroupWidth;
                    float buttonRowHeight = Mathf.Max(brushRowButtonHeight, KnobDisplaySize);

                    Rect modeTargetRow = EditorGUILayout.GetControlRect(true, buttonRowHeight + EditorGUIUtility.singleLineHeight + 2f);
                    float modeTargetButtonsY = modeTargetRow.y;
                    float modeGroupX = modeTargetRow.x + Mathf.Floor((modeTargetRow.width - modeTargetTotalWidth) * 0.5f);
                    float modeTargetDividerX = modeGroupX + modeGroupWidth + DividerPadding;
                    float targetGroupX = modeTargetDividerX + 1f + DividerPadding;
                    float targetSizeDividerX = targetGroupX + targetGroupWidth + DividerPadding;
                    float sizeGroupX = targetSizeDividerX + 1f + DividerPadding;
                    float labelY = modeTargetRow.y + buttonRowHeight + 2f;
                    float labelHeight = EditorGUIUtility.singleLineHeight;
                    float buttonCentreY = modeTargetButtonsY + (buttonRowHeight - brushRowButtonHeight) * 0.5f;
                    float sizeKnobY = modeTargetButtonsY + (buttonRowHeight - KnobDisplaySize) * 0.5f + 2f;

                    // Mode buttons
                    if (GUI.Toggle(new Rect(modeGroupX, buttonCentreY, brushRowButtonWidth, brushRowButtonHeight), isVertexMode, MakeBundledIconButton("PolyPaint_Icon_ModeVertexPaint", "", BuildShortcutTooltip("Vertex Colour", "Paint vertex colours on RGBA channels.", ShortcutModeVertexColour)), GetPairedButtonLeftStyle()) && !isVertexMode)
                        SwitchBrushMode(BrushMode.VertexColour);
                    if (GUI.Toggle(new Rect(modeGroupX + brushRowButtonWidth + brushRowGap, buttonCentreY, brushRowButtonWidth, brushRowButtonHeight), isNormalMode, MakeBundledIconButton("PolyPaint_Icon_ModeNormals", "", BuildShortcutTooltip("Vertex Normals", "Paint smooth or hard vertex normals.", ShortcutModeNormals)), GetPairedButtonRightStyle()) && !isNormalMode)
                        SwitchBrushMode(BrushMode.Normals);

                    // Vertical divider between the Mode and Target groups
                    EditorGUI.DrawRect(new Rect(modeTargetDividerX, modeTargetButtonsY, 1f, buttonRowHeight), _cachedIsProSkin ? SubPanelBorderDark : SubPanelBorderLight);

                    // Target buttons
                    if (GUI.Toggle(new Rect(targetGroupX, buttonCentreY, brushRowButtonWidth, brushRowButtonHeight), isVertShared, MakeBundledIconButton("PolyPaint_Icon_TargetVertex", "", BuildShortcutTooltip("Vertex", "Affect all verts within the brush radius.", ShortcutTargetVertex)), GetPairedButtonLeftStyle()) && !isVertShared)
                        SetBrushTarget(BrushTarget.Vertex);
                    if (GUI.Toggle(new Rect(targetGroupX + brushRowButtonWidth + brushRowGap, buttonCentreY, brushRowButtonWidth, brushRowButtonHeight), isEdgeShared, MakeBundledIconButton("PolyPaint_Icon_TargetEdge", "", BuildShortcutTooltip("Edge", "Affect all verts that make up the edges within the brush radius.", ShortcutTargetEdge)), GetPairedButtonMidStyle()) && !isEdgeShared)
                        SetBrushTarget(BrushTarget.Edge);
                    if (GUI.Toggle(new Rect(targetGroupX + (brushRowButtonWidth + brushRowGap) * 2f, buttonCentreY, brushRowButtonWidth, brushRowButtonHeight), isFaceShared, MakeBundledIconButton("PolyPaint_Icon_TargetFace", "", BuildShortcutTooltip("Face", "Affect all verts that make up faces within the brush radius.", ShortcutTargetFace)), GetPairedButtonRightStyle()) && !isFaceShared)
                        SetBrushTarget(BrushTarget.Face);

                    // Vertical divider between the Target and Size groups
                    EditorGUI.DrawRect(new Rect(targetSizeDividerX, modeTargetButtonsY, 1f, buttonRowHeight), _cachedIsProSkin ? SubPanelBorderDark : SubPanelBorderLight);

                    // Size knob
                    Rect topSizeKnobRect = new Rect(sizeGroupX + (sizeGroupWidth - KnobDisplaySize) * 0.5f, sizeKnobY, KnobDisplaySize, KnobDisplaySize);
                    string sizeTooltip = BuildShortcutTooltip("Size", "Adjust the radius of the brush used to affect verts in the Scene viewport.", ShortcutBrushSizeDecrease, ShortcutBrushSizeIncrease);
                    brushSize = DrawKnob(topSizeKnobRect, brushSize, BrushSizeMin, BrushSizeMax, BrushSizeDefault, KnobSizeScrollStep, sizeTooltip, 2, 2);

                    // Centred labels beneath each group
                    GUI.Label(new Rect(modeGroupX, labelY, modeGroupWidth, labelHeight), new GUIContent("Mode", "Choose what vertex data to modify."), GetMainLabelCentredStyle());
                    GUI.Label(new Rect(targetGroupX, labelY, targetGroupWidth, labelHeight), new GUIContent("Target", "Choose what component of the polygon the brush will affect."), GetMainLabelCentredStyle());
                    GUIStyle sizeLabelStyle = GetMainLabelCentredStyle();
                    GUIContent sizeLabelContent = new GUIContent("Size", sizeTooltip);
                    float sizeLabelWidth = Mathf.Max(topSizeKnobRect.width, Mathf.Ceil(sizeLabelStyle.CalcSize(sizeLabelContent).x));
                    float sizeLabelX = topSizeKnobRect.center.x - sizeLabelWidth * 0.5f;
                    Rect topSizeLabelRect = new Rect(sizeLabelX, labelY, sizeLabelWidth, labelHeight);
                    brushSize = ApplyLabelDrag(topSizeLabelRect, brushSize, BrushSizeMin, BrushSizeMax, 0.5f);
                    GUI.Label(topSizeLabelRect, sizeLabelContent, sizeLabelStyle);

                    // Visual separator between the top-level mode picker and the mode-specific options below
                    GUILayout.Space(HorizontalDividerPadding);
                    Rect dividerRow = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true));
                    EditorGUI.DrawRect(dividerRow, _cachedIsProSkin ? SubPanelBorderDark : SubPanelBorderLight);
                    GUILayout.Space(HorizontalDividerPadding);

                    if (brushMode == BrushMode.Normals)
                    {
                        // Shading picker, centred label above two big icon toggles for Smooth and Hard, with flavour text to the right of the buttons
                        float buttonsWidth = brushRowButtonWidth * 2f + brushRowGap;
                        const float flavourGap = 12f;
                        float flavourWidth = brushRowButtonHeight * 4.5f;
                        float flavourIconWidth = EditorStyles.miniLabel.lineHeight;
                        const float flavourIconGap = 4f;
                        float groupWidth = buttonsWidth + flavourGap + flavourIconWidth + flavourIconGap + flavourWidth;

                        // Shading picker layout wrapper
                        EditorGUILayout.BeginHorizontal();
                        GUILayout.FlexibleSpace();
                        EditorGUILayout.BeginVertical(GUILayout.Width(groupWidth));

                        Rect shadingLabelRow = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
                        GUI.Label(new Rect(shadingLabelRow.x, shadingLabelRow.y, buttonsWidth, shadingLabelRow.height), new GUIContent("Shading", BuildShortcutTooltip("Shading", "Choose the normal shading type to apply with the brush.", ShortcutSwapPaintAltMode)), GetMainLabelCentredStyle());

                        Rect shadingButtonRow = EditorGUILayout.GetControlRect(false, brushRowButtonHeight);

                        bool isSmoothMode = normalShadingMode == NormalShadingMode.Smooth;
                        bool isHardMode = normalShadingMode == NormalShadingMode.Hard;

                        if (GUI.Toggle(new Rect(shadingButtonRow.x, shadingButtonRow.y, brushRowButtonWidth, brushRowButtonHeight), isSmoothMode, MakeBundledIconButton("PolyPaint_Icon_ShadingSmooth", "", "Smooth:\nCreate soft lighting and apply vertex colours evenly across the mesh."), GetPairedButtonLeftStyle()) && !isSmoothMode)
                            SwapNormalShading();
                        if (GUI.Toggle(new Rect(shadingButtonRow.x + brushRowButtonWidth + brushRowGap, shadingButtonRow.y, brushRowButtonWidth, brushRowButtonHeight), isHardMode, MakeBundledIconButton("PolyPaint_Icon_ShadingHard", "", "Hard:\nCreate faceted lighting and split apart verts that multiple triangles share for per-triangle vertex colouring. Utilise the 'Edge' Target to apply hard creases while maintaining smooth adjacent faces."), GetPairedButtonRightStyle()) && !isHardMode)
                            SwapNormalShading();

                        GUIContent flavourContent = new GUIContent("Use hard normals to split faces and create stacked verts to paint per-triangle vertex colour on.");
                        GUIStyle flavourStyle = GetFlavourLabelStyle();
                        float flavourIconX = shadingButtonRow.x + buttonsWidth + flavourGap;
                        float flavourX = flavourIconX + flavourIconWidth + flavourIconGap;
                        float flavourTotalHeight = shadingLabelRow.height + brushRowButtonHeight;
                        float flavourTextHeight = flavourStyle.CalcHeight(flavourContent, flavourWidth);
                        float flavourY = shadingLabelRow.y + (flavourTotalHeight - flavourTextHeight) * 0.5f + 2f;
                        GUI.Label(new Rect(flavourIconX, flavourY, flavourIconWidth, flavourTextHeight), new GUIContent("ⓘ"), GetMainLabelStyle());
                        GUI.Label(new Rect(flavourX, flavourY, flavourWidth, flavourTextHeight), flavourContent, flavourStyle);

                        // Extend the shading picker's vertical block if the flavour text wraps past the button row
                        float labelPlusButtonHeight = shadingLabelRow.height + brushRowButtonHeight;
                        if (flavourTextHeight > labelPlusButtonHeight)
                            GUILayout.Space(flavourTextHeight - labelPlusButtonHeight);

                        EditorGUILayout.EndVertical();
                        GUILayout.FlexibleSpace();
                        EditorGUILayout.EndHorizontal();

                        // Legend of the three scene-view glyphs shown in Normals mode - full-width sub-panel below the shading picker
                        GUILayout.Space(SwatchesVerticalPadding);
                        EditorGUILayout.BeginVertical(GetSubPanelContentStyle(), GUILayout.ExpandWidth(true));

                        Rect legendHeaderRow = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
                        GUI.Label(new Rect(legendHeaderRow.x, legendHeaderRow.y, legendHeaderRow.width, legendHeaderRow.height), new GUIContent("Vertex Cloud Legend", "What the different glyphs represent when the Vertex Cloud is enabled."), GetMainLabelCentredStyle());

                        const float legendGlyphSize = 18f;
                        const float legendColumnWidth = 90f;
                        const float legendLabelWidth = 100f;
                        float legendLabelHeight = EditorGUIUtility.singleLineHeight;
                        Rect legendRow = EditorGUILayout.GetControlRect(false, legendGlyphSize + 2f + legendLabelHeight);
                        float legendStartX = legendRow.x + (legendRow.width - legendColumnWidth * 3f) * 0.5f;
                        GUIStyle legendLabelStyle = GetFlavourLabelCentredStyle();
                        GUIContent smoothLegend = new GUIContent("Smooth (Merged)", "Vertex is smooth shaded and there is just one vertex present at this position.");
                        GUIContent splitLegend = new GUIContent("Smooth (Split)", "Vertex is smooth shaded but there are still multiple stacked verts at this position for each connected triangle (usually due to there being a UV seam).");
                        GUIContent hardLegend = new GUIContent("Hard (Split)", "Vertex is hard shaded and there are multiple stacked verts at this position for every connected triangle.");
                        DrawNormalLegendEntry(new Rect(legendStartX, legendRow.y, legendColumnWidth, legendRow.height), GetGlyphCircleTex(), NormalSmoothColour, legendGlyphSize, legendLabelWidth, legendLabelHeight, smoothLegend, legendLabelStyle);
                        DrawNormalLegendEntry(new Rect(legendStartX + legendColumnWidth, legendRow.y, legendColumnWidth, legendRow.height), GetGlyphCircleTex(), NormalSplitColour, legendGlyphSize, legendLabelWidth, legendLabelHeight, splitLegend, legendLabelStyle);
                        DrawNormalLegendEntry(new Rect(legendStartX + legendColumnWidth * 2f, legendRow.y, legendColumnWidth, legendRow.height), GetGlyphTriangleTex(), NormalHardColour, legendGlyphSize, legendLabelWidth, legendLabelHeight, hardLegend, legendLabelStyle);

                        EditorGUILayout.EndVertical();
                        DrawSubPanelBorder(GUILayoutUtility.GetLastRect());
                    }
                    else
                    {
                        // Two-column vertex mode layout
                        const float columnPadding = 26f;
                        float fgBgPreviewSize = EditorGUIUtility.singleLineHeight * 4f * FgBgScale;
                        // RGBA row width
                        float rgbaButtonSize = RgbaButtonSize;
                        float rgbaButtonGap = RgbaButtonGap;
                        float rgbaRowTotalWidth = rgbaButtonSize * 4f + rgbaButtonGap * 3f;
                        float rightColumnMaxContent = (brushRowButtonWidth * 2f + brushRowGap) + columnPadding + brushRowButtonHeight;
                        GUILayoutOption columnWidthOption = GUILayout.Width(rightColumnMaxContent);
                        GUILayoutOption fgBgColumnOption = GUILayout.Width(fgBgPreviewSize);

                        // Shared vertex-mode row metrics
                        float singleLine = EditorGUIUtility.singleLineHeight;
                        float blockGap = EditorGUIUtility.standardVerticalSpacing + 1f;
                        float channelsBlockHeight = singleLine + 2f + brushRowButtonHeight;
                        float sharedBlockHeight = singleLine + 2f + brushRowButtonHeight;
                        float falloffCurveSize = brushRowButtonHeight;
                        float knobBlockHeight = singleLine + 2f + brushRowButtonHeight;
                        float falloffBlockHeight = singleLine + 2f + falloffCurveSize;
                        float firstRowBlockHeight = Mathf.Max(channelsBlockHeight, knobBlockHeight);
                        float secondRowBlockHeight = Mathf.Max(sharedBlockHeight, falloffBlockHeight);
                        float twoColHeight = firstRowBlockHeight + blockGap + secondRowBlockHeight;

                        EditorGUILayout.BeginHorizontal();
                        GUILayout.FlexibleSpace();

                        EditorGUILayout.BeginVertical(fgBgColumnOption);
                        float previewSize = fgBgPreviewSize;
                        Rect leftLabelRect = GUILayoutUtility.GetRect(previewSize, singleLine, GUILayout.ExpandWidth(true));
                        GUI.Label(leftLabelRect, new GUIContent("Colour", "Adjust the brush's foreground and background colours."), GetMainLabelCentredStyle());
                        float channelsRowCentreY = singleLine + 2f + brushRowButtonHeight * 0.5f;
                        float sharedRowCentreY = firstRowBlockHeight + blockGap + singleLine + 2f + brushRowButtonHeight * 0.5f;
                        float rowsMidY = (channelsRowCentreY + sharedRowCentreY) * 0.5f;
                        GUILayout.Space(Mathf.Max(2f, rowsMidY - previewSize * 0.5f - singleLine));
                        Rect previewRow = GUILayoutUtility.GetRect(previewSize, previewSize, GUILayout.ExpandWidth(true), GUILayout.Height(previewSize));
                        Rect previewRect = new Rect(previewRow.x + (previewRow.width - previewSize) * 0.5f, previewRow.y, previewSize, previewSize);

                        float swatchSize = previewSize * 0.62f;
                        float iconBtnSize = EditorGUIUtility.singleLineHeight;
                        Rect fgRect = new Rect(previewRect.x, previewRect.y, swatchSize, swatchSize);
                        Rect bgRect = new Rect(previewRect.xMax - swatchSize, previewRect.yMax - swatchSize, swatchSize, swatchSize);
                        // Swap and eyedropper button placement
                        Rect eyeBox = new Rect(fgRect.xMax, previewRect.y, previewRect.xMax - fgRect.xMax, bgRect.y - previewRect.y);
                        Rect swapBox = new Rect(previewRect.x, fgRect.yMax, bgRect.x - previewRect.x, previewRect.yMax - fgRect.yMax);
                        Rect swapRect = new Rect(Mathf.Round(swapBox.center.x - iconBtnSize * 0.5f), Mathf.Round(swapBox.center.y - iconBtnSize * 0.5f), iconBtnSize, iconBtnSize);

                        {
                            Rect eyeRect = new Rect(Mathf.Round(eyeBox.center.x - iconBtnSize * 0.5f), Mathf.Round(eyeBox.center.y - iconBtnSize * 0.5f), iconBtnSize, iconBtnSize);

                            if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
                            {
                                if (eyeRect.Contains(Event.current.mousePosition))
                                {
                                    SetEyedropperActive(ref eyedropperMode, !eyedropperMode);
                                    Event.current.Use();
                                }
                                else if (swapRect.Contains(Event.current.mousePosition))
                                {
                                    SwapPaintColours();
                                    Event.current.Use();
                                }
                            }

                            // Hide mouse from BG while it's over FG so hover/clicks don't bleed through the overlap
                            Vector2 realMousePos = Event.current.mousePosition;
                            bool hideMouseFromBg = fgRect.Contains(realMousePos);
                            if (hideMouseFromBg)
                                Event.current.mousePosition = new Vector2(-10000f, -10000f);

                            EditorGUI.BeginChangeCheck();
                            Color pickedBg = EditorGUI.ColorField(bgRect, GUIContent.none, secondaryPaintColour, false, true, false);
                            if (EditorGUI.EndChangeCheck() && !hideMouseFromBg)
                            {
                                RecordWindowUndo(UndoNamePaintColour);
                                secondaryPaintColour = pickedBg;
                            }

                            if (hideMouseFromBg)
                                Event.current.mousePosition = realMousePos;

                            EditorGUI.BeginChangeCheck();
                            Color pickedFg = EditorGUI.ColorField(fgRect, GUIContent.none, paintColour, false, true, false);
                            if (EditorGUI.EndChangeCheck())
                            {
                                RecordWindowUndo(UndoNamePaintColour);
                                paintColour = pickedFg;
                            }

                            // Swatches show the raw paint colour, unmasked. The Channels toggles govern which channels will actually be written
                            DrawStyledColourSwatch(bgRect, secondaryPaintColour);
                            DrawStyledColourSwatch(fgRect, paintColour);

                            EditorGUIUtility.AddCursorRect(fgRect, MouseCursor.Link);
                            EditorGUIUtility.AddCursorRect(bgRect, MouseCursor.Link);

                            GUI.Toggle(eyeRect, eyedropperMode, MakeBundledIconOnlyButton("PolyPaint_Icon_Eyedropper", BuildShortcutTooltip("Eyedropper", "Sample a vertex colour from the Scene viewport.", ShortcutBrushEyedropper)), GetIconButtonPaddedStyle());
                            GUI.Label(swapRect, MakeBundledIconOnlyButton("PolyPaint_Icon_Flip", BuildShortcutTooltip("Swap", "Swap foreground and background colours.", ShortcutSwapPaintAltMode)), GetIconButtonPaddedStyle());

                            // Track hover for the FG/BG RGBA tooltip
                            if (Event.current.type == EventType.Repaint || Event.current.type == EventType.MouseMove)
                            {
                                Vector2 mouse = Event.current.mousePosition;
                                int newSlot = -1;
                                Rect newRect = default;
                                Color newColour = default;
                                if (GUI.enabled && fgRect.Contains(mouse))
                                {
                                    newSlot = 0;
                                    newRect = fgRect;
                                    newColour = paintColour;
                                }
                                else if (GUI.enabled && bgRect.Contains(mouse))
                                {
                                    newSlot = 1;
                                    newRect = bgRect;
                                    newColour = secondaryPaintColour;
                                }

                                if (newSlot != _hoveredPaintSwatchSlot)
                                {
                                    _hoveredPaintSwatchSlot = newSlot;
                                    Repaint();
                                }
                                if (newSlot >= 0)
                                {
                                    _hoveredPaintSwatchRect = newRect;
                                    _hoveredPaintSwatchColour = newColour;
                                }
                            }
                        }
                        EditorGUILayout.EndVertical();

                        GUILayout.Space(columnPadding);

                        EditorGUILayout.BeginVertical(columnWidthOption);

                        {
                            Rect twoColRow = GUILayoutUtility.GetRect(0f, twoColHeight, GUILayout.ExpandWidth(true));

                            // Strength/Falloff row layout
                            float twoColGap = columnPadding;
                            float leftColWidth = brushRowButtonWidth * 2f + brushRowGap;
                            float rightColMax = brushRowButtonHeight;
                            float rightColWidth = Mathf.Clamp(twoColRow.width - leftColWidth - twoColGap, falloffCurveSize, rightColMax);
                            float groupWidth = leftColWidth + twoColGap + rightColWidth;
                            float groupStartX = twoColRow.x + Mathf.Max(0f, (twoColRow.width - groupWidth) * 0.5f);
                            float leftX = groupStartX;
                            float rightX = groupStartX + leftColWidth + twoColGap;

                            // Channels toggles (RGBA)
                            GUIContent channelsLabelContent = new GUIContent("Channels", "Which colour channels the brush and actions affect.");
                            GUIStyle channelsLabelStyle = GetMainLabelCentredStyle();
                            float channelsLabelWidth = channelsLabelStyle.CalcSize(channelsLabelContent).x + 4f;
                            Rect channelsLabelRect = new Rect(leftX + (leftColWidth - channelsLabelWidth) * 0.5f, twoColRow.y, channelsLabelWidth, singleLine);
                            float channelsButtonsY = twoColRow.y + singleLine + 2f;
                            GUI.Label(channelsLabelRect, channelsLabelContent, channelsLabelStyle);

                            // Warning symbol to the left when no channels are enabled
                            if (!paintR && !paintG && !paintB && !paintA)
                            {
                                float channelsWarnWidth = EditorStyles.miniLabel.lineHeight;
                                Rect channelsWarnRect = new Rect(channelsLabelRect.x - channelsWarnWidth + 2f, channelsLabelRect.y, channelsWarnWidth, singleLine);
                                GUI.Label(channelsWarnRect, new GUIContent("⚠", "No channels enabled, brush strokes and vertex paint Actions will have no effect."), GetMainLabelStyle());
                            }

                            bool newR = paintR, newG = paintG, newB = paintB, newA = paintA;
                            float rgbaStep = rgbaButtonSize + rgbaButtonGap;
                            float rgbaRowX = Mathf.Round(leftX + (leftColWidth - rgbaRowTotalWidth) * 0.5f);
                            float rgbaRowY = Mathf.Round(channelsButtonsY + (brushRowButtonHeight - rgbaButtonSize) * 0.5f);
                            newR = DrawChannelToggle(new Rect(rgbaRowX + rgbaStep * 0f, rgbaRowY, rgbaButtonSize, rgbaButtonSize), newR, "R", Color.red, "Toggle if the Red vertex colour channel should be affected.");
                            newG = DrawChannelToggle(new Rect(rgbaRowX + rgbaStep * 1f, rgbaRowY, rgbaButtonSize, rgbaButtonSize), newG, "G", Color.green, "Toggle if the Green vertex colour channel should be affected.");
                            newB = DrawChannelToggle(new Rect(rgbaRowX + rgbaStep * 2f, rgbaRowY, rgbaButtonSize, rgbaButtonSize), newB, "B", Color.blue, "Toggle if the Blue vertex colour channel should be affected.");
                            newA = DrawChannelToggle(new Rect(rgbaRowX + rgbaStep * 3f, rgbaRowY, rgbaButtonSize, rgbaButtonSize), newA, "A", new Color(0.5f, 0.5f, 0.5f), "Toggle if the Alpha vertex colour channel should be affected.");

                            if (newR != paintR || newG != paintG || newB != paintB || newA != paintA)
                            {
                                RecordWindowUndo(UndoNameChannelMask);
                                if (newR != paintR) PushEasterEggChannel(0);
                                if (newG != paintG) PushEasterEggChannel(1);
                                if (newB != paintB) PushEasterEggChannel(2);
                                if (newA != paintA) PushEasterEggChannel(3);
                                paintR = newR;
                                paintG = newG;
                                paintB = newB;
                                paintA = newA;
                            }

                            // Shared Verts buttons
                            bool isMerge = mergeSharedVerts;
                            bool isSplit = !mergeSharedVerts;
                            float sharedY = twoColRow.y + firstRowBlockHeight + blockGap;
                            Rect sharedLabelRect = new Rect(leftX, sharedY, leftColWidth, singleLine);
                            float sharedButtonsY = sharedY + singleLine + 2f;
                            GUI.Label(sharedLabelRect, new GUIContent("Shared Verts", "How to handle painting on stacked verts that share the same world position (due to having hard normals or being on a UV seam)."), GetMainLabelCentredStyle());

                            if (GUI.Toggle(new Rect(leftX, sharedButtonsY, brushRowButtonWidth, brushRowButtonHeight), isMerge, MakeBundledIconButton("PolyPaint_Icon_SharedVertsMerge", "", BuildShortcutTooltip("Merge", "Paint and visualise stacked verts as if they were one, with paint applying to all equally.")), GetPairedButtonLeftStyle()) && !isMerge)
                                SetMergeSharedVerts(true);
                            if (GUI.Toggle(new Rect(leftX + brushRowButtonWidth + brushRowGap, sharedButtonsY, brushRowButtonWidth, brushRowButtonHeight), isSplit, MakeBundledIconButton("PolyPaint_Icon_SharedVertsSplit", "", BuildShortcutTooltip("Split", "Break apart stacked verts so they can be painted on individually.")), GetPairedButtonRightStyle()) && !isSplit)
                                SetMergeSharedVerts(false);

                            // Strength block
                            GUIStyle rightLabelStyle = GetMainLabelCentredStyle();
                            GUIContent strContent = new GUIContent("Strength", "Strength:\nControl the intensity of the brush stroke.");
                            GUIContent fallContent = new GUIContent("Falloff", "Falloff:\nUse a curve to fade the brush strength from the center to the edge of the brush radius.");
                            float strLabelWidth = rightLabelStyle.CalcSize(strContent).x + 4f;
                            float fallLabelWidth = rightLabelStyle.CalcSize(fallContent).x + 4f;
                            float strY = twoColRow.y;
                            Rect strLabelRect = new Rect(rightX + (rightColWidth - strLabelWidth) * 0.5f, strY, strLabelWidth, singleLine);
                            EditorGUI.BeginChangeCheck();
                            float newStrengthFromLabel = ApplyLabelDrag(strLabelRect, brushStrength, 0f, 1f, LabelDragDefaultSensitivity);
                            if (EditorGUI.EndChangeCheck())
                            {
                                RecordWindowUndo(UndoNameBrushStrength);
                                brushStrength = newStrengthFromLabel;
                            }
                            GUI.Label(strLabelRect, strContent, rightLabelStyle);
                            // Strength knob aligned with Channels row
                            float strKnobY = channelsButtonsY + (brushRowButtonHeight - KnobDisplaySize) * 0.5f + 2f;
                            Rect strKnobRect = new Rect(rightX + (rightColWidth - KnobDisplaySize) * 0.5f, strKnobY, KnobDisplaySize, KnobDisplaySize);
                            EditorGUI.BeginChangeCheck();
                            float newStrengthFromKnob = DrawKnob(strKnobRect, brushStrength, 0f, 1f, BrushStrengthDefault, KnobStrengthScrollStep, strContent.tooltip, 2);
                            if (EditorGUI.EndChangeCheck())
                            {
                                RecordWindowUndo(UndoNameBrushStrength);
                                brushStrength = newStrengthFromKnob;
                            }

                            // Falloff curve
                            float falloffY = strY + firstRowBlockHeight + blockGap;
                            Rect fallLabelRect = new Rect(rightX + (rightColWidth - fallLabelWidth) * 0.5f, falloffY, fallLabelWidth, singleLine);
                            GUI.Label(fallLabelRect, fallContent, rightLabelStyle);
                            Rect fallFieldRect = new Rect(rightX + (rightColWidth - falloffCurveSize) * 0.5f, falloffY + singleLine + 1f, falloffCurveSize, falloffCurveSize + 1f);
                            // Middle-click resets to the default flat curve, mirroring the knob reset gesture
                            if (Event.current.type == EventType.MouseDown && Event.current.button == 2 && fallFieldRect.Contains(Event.current.mousePosition))
                            {
                                RecordWindowUndo(UndoNameBrushFalloff);
                                brushFalloffCurve = AnimationCurve.Linear(0f, 1f, 1f, 1f);
                                GUI.changed = true;
                                Event.current.Use();
                            }
                            EditorGUI.BeginChangeCheck();
                            AnimationCurve newFalloffCurve = EditorGUI.CurveField(fallFieldRect, brushFalloffCurve, Color.grey, new Rect(0f, 0f, 1f, 1f));
                            if (EditorGUI.EndChangeCheck())
                            {
                                RecordWindowUndo(UndoNameBrushFalloff);
                                brushFalloffCurve = newFalloffCurve;
                            }
                            if (Event.current.type == EventType.Repaint)
                            {
                                Rect fallPreviewRect = new Rect(fallFieldRect.x + 1f, fallFieldRect.y + 1f, fallFieldRect.width - 2f, fallFieldRect.height - 2f);
                                GUI.DrawTexture(fallPreviewRect, GetFalloffPreviewTexture(), ScaleMode.StretchToFill, true);
                            }
                            // Falloff tooltip over the curve field
                            GUI.Label(fallFieldRect, new GUIContent("", fallContent.tooltip));
                        }
                        EditorGUILayout.EndVertical();

                        GUILayout.FlexibleSpace();
                        EditorGUILayout.EndHorizontal();

                        // Advanced Colour Settings sub-panel
                        GUILayout.Space(SwatchesVerticalPadding);

                        EditorGUILayout.BeginVertical(GetSubPanelContentStyle(), GUILayout.MinWidth(0), GUILayout.ExpandWidth(true));

                        Rect advancedColourHeaderRect = GUILayoutUtility.GetRect(0f, EditorGUIUtility.singleLineHeight, GUILayout.MinWidth(0), GUILayout.ExpandWidth(true));

                        // Header row stays live regardless of the outer tool-active disabled scope
                        bool previousGuiEnabled = GUI.enabled;
                        GUI.enabled = true;

                        bool advancedFoldoutHovered = advancedColourHeaderRect.Contains(Event.current.mousePosition);
                        if (Event.current.type == EventType.MouseMove && advancedFoldoutHovered != _advancedColourFoldoutHovered)
                        {
                            _advancedColourFoldoutHovered = advancedFoldoutHovered;
                            Repaint();
                        }
                        if (Event.current.type == EventType.Repaint && advancedFoldoutHovered)
                            EditorGUI.DrawRect(advancedColourHeaderRect, new Color(1f, 1f, 1f, 0.05f));

                        EditorGUI.BeginChangeCheck();
                        _showAdvancedColour = EditorGUI.Foldout(advancedColourHeaderRect, _showAdvancedColour, new GUIContent("Advanced Colour Settings", "Quick access to HSV and Alpha sliders for the primary colour swatch."), true, EditorStyles.foldout);
                        if (EditorGUI.EndChangeCheck())
                            RequestAutoResize();

                        GUI.enabled = previousGuiEnabled;

                        if (_showAdvancedColour)
                        {
                            GUILayout.Space(3f);

                            Color.RGBToHSV(paintColour, out float currentHue, out float currentSaturation, out float currentValue);
                            bool externalColourChange = paintColour != _hsvLastWrittenColour;
                            if (externalColourChange)
                            {
                                if (currentSaturation > 0f && currentValue > 0f) _hsvCachedHue = currentHue;
                                if (currentValue > 0f) _hsvCachedSaturation = currentSaturation;
                                _hsvLastWrittenColour = paintColour;
                            }
                            float displayHue = _hsvCachedHue;
                            float displaySaturation = _hsvCachedSaturation;
                            float displayValue = currentValue;
                            float displayAlpha = paintColour.a;

                            EnsureSaturationStrip(_hsvCachedHue, displayValue);
                            EnsureValueStrip(_hsvCachedHue, _hsvCachedSaturation);
                            EnsureAlphaStrip(paintColour);

                            const float rowLabelWidth = 14f;
                            const float rowFieldWidth = 42f;
                            const float rowGap = 4f;
                            const float rowSpacing = 2f;
                            float rowHeight = EditorGUIUtility.singleLineHeight;

                            // Hue row
                            Rect hueRow = GUILayoutUtility.GetRect(0f, rowHeight, GUILayout.ExpandWidth(true));
                            Rect hueLabel = new Rect(hueRow.x, hueRow.y, rowLabelWidth, hueRow.height);
                            Rect hueField = new Rect(hueRow.xMax - rowFieldWidth, hueRow.y, rowFieldWidth, hueRow.height);
                            Rect hueSlider = new Rect(hueLabel.xMax + rowGap, hueRow.y, hueField.x - rowGap - (hueLabel.xMax + rowGap), hueRow.height);
                            string hueTooltip = "Hue";
                            GUI.Label(hueLabel, new GUIContent("H", hueTooltip), GetMainLabelCentredStyle());
                            EditorGUI.BeginChangeCheck();
                            float sliderHue = DrawColourSlider(hueSlider, displayHue * 360f, 0f, 360f, GetHueStripTex(), false, hueTooltip);
                            int newHue = Mathf.Clamp(EditorGUI.IntField(hueField, Mathf.RoundToInt(sliderHue)), 0, 360);
                            if (EditorGUI.EndChangeCheck())
                            {
                                RecordWindowUndo(UndoNamePaintColour);
                                _hsvCachedHue = newHue / 360f;
                                float savedAlpha = paintColour.a;
                                paintColour = Color.HSVToRGB(_hsvCachedHue, displaySaturation, displayValue);
                                paintColour.a = savedAlpha;
                                _hsvLastWrittenColour = paintColour;
                            }

                            GUILayout.Space(rowSpacing);

                            // Saturation row
                            Rect saturationRow = GUILayoutUtility.GetRect(0f, rowHeight, GUILayout.ExpandWidth(true));
                            Rect saturationLabel = new Rect(saturationRow.x, saturationRow.y, rowLabelWidth, saturationRow.height);
                            Rect saturationField = new Rect(saturationRow.xMax - rowFieldWidth, saturationRow.y, rowFieldWidth, saturationRow.height);
                            Rect saturationSlider = new Rect(saturationLabel.xMax + rowGap, saturationRow.y, saturationField.x - rowGap - (saturationLabel.xMax + rowGap), saturationRow.height);
                            string saturationTooltip = "Saturation";
                            GUI.Label(saturationLabel, new GUIContent("S", saturationTooltip), GetMainLabelCentredStyle());
                            EditorGUI.BeginChangeCheck();
                            float sliderSaturation = DrawColourSlider(saturationSlider, displaySaturation * 255f, 0f, 255f, _saturationStripTex, false, saturationTooltip);
                            int newSaturation = Mathf.Clamp(EditorGUI.IntField(saturationField, Mathf.RoundToInt(sliderSaturation)), 0, 255);
                            if (EditorGUI.EndChangeCheck())
                            {
                                RecordWindowUndo(UndoNamePaintColour);
                                _hsvCachedSaturation = newSaturation / 255f;
                                float savedAlpha = paintColour.a;
                                paintColour = Color.HSVToRGB(_hsvCachedHue, _hsvCachedSaturation, displayValue);
                                paintColour.a = savedAlpha;
                                _hsvLastWrittenColour = paintColour;
                            }

                            GUILayout.Space(rowSpacing);

                            // Value row
                            Rect valueRow = GUILayoutUtility.GetRect(0f, rowHeight, GUILayout.ExpandWidth(true));
                            Rect valueLabel = new Rect(valueRow.x, valueRow.y, rowLabelWidth, valueRow.height);
                            Rect valueField = new Rect(valueRow.xMax - rowFieldWidth, valueRow.y, rowFieldWidth, valueRow.height);
                            Rect valueSlider = new Rect(valueLabel.xMax + rowGap, valueRow.y, valueField.x - rowGap - (valueLabel.xMax + rowGap), valueRow.height);
                            string valueTooltip = "Value";
                            GUI.Label(valueLabel, new GUIContent("V", valueTooltip), GetMainLabelCentredStyle());
                            EditorGUI.BeginChangeCheck();
                            float sliderValue = DrawColourSlider(valueSlider, displayValue * 255f, 0f, 255f, _valueStripTex, false, valueTooltip);
                            int newValue = Mathf.Clamp(EditorGUI.IntField(valueField, Mathf.RoundToInt(sliderValue)), 0, 255);
                            if (EditorGUI.EndChangeCheck())
                            {
                                RecordWindowUndo(UndoNamePaintColour);
                                float savedAlpha = paintColour.a;
                                paintColour = Color.HSVToRGB(_hsvCachedHue, _hsvCachedSaturation, newValue / 255f);
                                paintColour.a = savedAlpha;
                                _hsvLastWrittenColour = paintColour;
                            }

                            GUILayout.Space(rowSpacing);

                            // Alpha row
                            Rect alphaRow = GUILayoutUtility.GetRect(0f, rowHeight, GUILayout.ExpandWidth(true));
                            Rect alphaLabel = new Rect(alphaRow.x, alphaRow.y, rowLabelWidth, alphaRow.height);
                            Rect alphaField = new Rect(alphaRow.xMax - rowFieldWidth, alphaRow.y, rowFieldWidth, alphaRow.height);
                            Rect alphaSlider = new Rect(alphaLabel.xMax + rowGap, alphaRow.y, alphaField.x - rowGap - (alphaLabel.xMax + rowGap), alphaRow.height);
                            string alphaTooltip = "Alpha";
                            GUI.Label(alphaLabel, new GUIContent("A", alphaTooltip), GetMainLabelCentredStyle());
                            EditorGUI.BeginChangeCheck();
                            float sliderAlpha = DrawColourSlider(alphaSlider, displayAlpha * 255f, 0f, 255f, _alphaStripTex, true, alphaTooltip);
                            int newAlpha = Mathf.Clamp(EditorGUI.IntField(alphaField, Mathf.RoundToInt(sliderAlpha)), 0, 255);
                            if (EditorGUI.EndChangeCheck())
                            {
                                RecordWindowUndo(UndoNamePaintColour);
                                Color updated = paintColour;
                                updated.a = newAlpha / 255f;
                                paintColour = updated;
                                _hsvLastWrittenColour = paintColour;
                            }

                            GUILayout.Space(2f);
                        }

                        EditorGUILayout.EndVertical();
                        DrawSubPanelBorder(GUILayoutUtility.GetLastRect());

                        // Swatches - full-width row below both columns
                        GUILayout.Space(4f);

                        EditorGUILayout.BeginVertical(GetSubPanelContentStyle(), GUILayout.MinWidth(0), GUILayout.ExpandWidth(true));

                        float buttonSpacing = 2f;
                        Rect swatchHeaderRect = GUILayoutUtility.GetRect(0f, EditorGUIUtility.singleLineHeight, GUILayout.MinWidth(0), GUILayout.ExpandWidth(true));
                        float iconButtonWidth = swatchHeaderRect.height;
                        float totalButtonWidth = iconButtonWidth * 2f + buttonSpacing;
                        Rect foldoutAreaRect = new Rect(swatchHeaderRect.x, swatchHeaderRect.y, swatchHeaderRect.width - totalButtonWidth - 2f, swatchHeaderRect.height);
                        Rect resetButtonRect = new Rect(swatchHeaderRect.xMax - iconButtonWidth, swatchHeaderRect.y, iconButtonWidth, swatchHeaderRect.height);
                        Rect loadButtonRect = new Rect(resetButtonRect.x - iconButtonWidth - buttonSpacing, swatchHeaderRect.y, iconButtonWidth, swatchHeaderRect.height);

                        // Header row stays live regardless of the outer tool-active disabled scope, so its hover and click read the same as the other section headers
                        bool prevGuiEnabled = GUI.enabled;
                        GUI.enabled = true;

                        bool swatchFoldoutHovered = foldoutAreaRect.Contains(Event.current.mousePosition);
                        if (Event.current.type == EventType.MouseMove && swatchFoldoutHovered != _swatchesFoldoutHovered)
                        {
                            _swatchesFoldoutHovered = swatchFoldoutHovered;
                            Repaint();
                        }
                        if (Event.current.type == EventType.Repaint && swatchFoldoutHovered)
                            EditorGUI.DrawRect(foldoutAreaRect, new Color(1f, 1f, 1f, 0.05f));

                        EditorGUI.BeginChangeCheck();
                        _showSwatches = EditorGUI.Foldout(foldoutAreaRect, _showSwatches, new GUIContent("Swatches", "List of saved brush colours. Click to apply as the current brush colour, right-click a swatch to remove."), true, EditorStyles.foldout);
                        if (EditorGUI.EndChangeCheck())
                            RequestAutoResize();

                        // Load/reset follow the outer tool-active scope so they can't fire while the tool is disabled
                        GUI.enabled = prevGuiEnabled;

                        if (GUI.Button(loadButtonRect, MakeBundledIconOnlyButton("PolyPaint_Icon_ImportSwatches", "Import Swatches: Create new swatches from the colours in an image file."), GetIconButtonPaddedStyle()))
                            LoadSwatchesFromImage();
                        if (GUI.Button(resetButtonRect, MakeBundledIconOnlyButton("PolyPaint_Icon_Reset", ResetToDefaultTooltip), GetIconButtonPaddedStyle()))
                        {
                            if (EditorUtility.DisplayDialog("Reset Swatches", "Reset all swatches to the default palette? Your current swatches will be lost.", "Reset", "Cancel"))
                                ResetSwatchesToDefaults();
                        }

                        GUILayout.Space(1f);

                        if (_showSwatches)
                        {
                            GUILayout.Space(3f);
                            DrawSwatches(swatchHeaderRect.width);
                            GUILayout.Space(2f);
                        }

                        EditorGUILayout.EndVertical();
                        DrawSubPanelBorder(GUILayoutUtility.GetLastRect());
                    }

                    EditorGUILayout.EndVertical();
                }
            }
        }


        // ACTIONS SECTION
        private void DrawActionsSection(bool active)
        {
            using (new EditorGUILayout.VerticalScope(GetSectionHelpBoxStyle()))
            {
                string actionsLabel = brushMode == BrushMode.Normals ? "Actions (Normals)" : "Actions (Vertex Colour)";
                _showActions = DrawFoldoutHeader("CustomTool", actionsLabel, _showActions, tooltip: "Macro operations that apply to all meshes in the current selection. Different Actions are available based on the active Brush Mode.");

                if (!_showActions) return;

                using (new EditorGUI.DisabledScope(!active))
                {
                    // Section-wide alignment panel so sub-panels don't stack extra margins between themselves
                    EditorGUILayout.BeginVertical(GetAlignmentPanelStyle());

                    // Top actions row
                    bool isNormalsMode = brushMode == BrushMode.Normals;
                    float actionsButtonSize = GUI.skin.button.CalcHeight(new GUIContent(" M "), 1000f) * 2f;
                    const float actionsButtonGap = 2f;
                    int leftGroupCount = isNormalsMode ? 3 : 4;
                    float leftGroupWidth = actionsButtonSize * leftGroupCount + actionsButtonGap * (leftGroupCount - 1);
                    float meshGroupWidth = actionsButtonSize * 3f + actionsButtonGap * 2f;
                    float actionsDividerSpan = DividerPadding * 2f + 1f;
                    float totalActionsWidth = leftGroupWidth + actionsDividerSpan + meshGroupWidth;

                    Rect actionsRow = EditorGUILayout.GetControlRect(false, actionsButtonSize);
                    Rect actionsLabelRow = EditorGUILayout.GetControlRect(false, EditorStyles.miniLabel.lineHeight);
                    float actionsStartX = actionsRow.x + Mathf.Max(0f, (actionsRow.width - totalActionsWidth) * 0.5f);
                    float leftGroupX = actionsStartX;
                    float actionsDividerX = leftGroupX + leftGroupWidth + DividerPadding;
                    float meshGroupX = actionsDividerX + 1f + DividerPadding;

                    GUIStyle actionsGroupLabelStyle = GetMainLabelCentredStyle();
                    Color actionsDividerColour = _cachedIsProSkin ? SubPanelBorderDark : SubPanelBorderLight;

                    if (isNormalsMode)
                    {
                        if (GUI.Button(new Rect(leftGroupX, actionsRow.y, actionsButtonSize, actionsButtonSize), MakeBundledIconButton("PolyPaint_Icon_ActionFillSmooth", "", "Fill Smooth:\nReplace all verts with smooth vertex normals."), GUI.skin.button))
                            FillNormals(NormalShadingMode.Smooth);
                        if (GUI.Button(new Rect(leftGroupX + actionsButtonSize + actionsButtonGap, actionsRow.y, actionsButtonSize, actionsButtonSize), MakeBundledIconButton("PolyPaint_Icon_ActionFillHard", "", "Fill Hard:\nReplace all verts with hard vertex normals."), GUI.skin.button))
                            FillNormals(NormalShadingMode.Hard);
                        if (GUI.Button(new Rect(leftGroupX + (actionsButtonSize + actionsButtonGap) * 2f, actionsRow.y, actionsButtonSize, actionsButtonSize), MakeBundledIconButton("PolyPaint_Icon_ActionSwapNormals", "", "Swap:\nInvert all vertex normals. Hard normals become smooth and smooth normals become hard."), GUI.skin.button))
                            SwapNormals();

                        EditorGUI.LabelField(new Rect(leftGroupX, actionsLabelRow.y, leftGroupWidth, actionsLabelRow.height), new GUIContent("Set Shading", "Make global changes to all vertex normals."), actionsGroupLabelStyle);
                    }
                    else
                    {
                        Rect fillRect = new Rect(leftGroupX, actionsRow.y, actionsButtonSize, actionsButtonSize);
                        if (GUI.Button(fillRect, MakeBundledIconButton("PolyPaint_Icon_ActionFill", "", "Fill:\nReplace all verts with the current brush colour."), GUI.skin.button))
                        {
                            PushUndo(UndoGroupNameFill);
                            FillChannels();
                            FinaliseUndo();
                        }
                        // Small badge in the top-right corner showing the raw paint colour. The RGBA toggles govern which channels actually get written
                        DrawFillColourBadge(fillRect, paintColour);
                        if (GUI.Button(new Rect(leftGroupX + actionsButtonSize + actionsButtonGap, actionsRow.y, actionsButtonSize, actionsButtonSize), MakeBundledIconButton("PolyPaint_Icon_ActionRound", "", "Round:\nSet each selected vertex colour channel value to either 0 or 1."), GUI.skin.button))
                        {
                            PushUndo(UndoGroupNameFill);
                            RoundChannels();
                            FinaliseUndo();
                        }
                        if (GUI.Button(new Rect(leftGroupX + (actionsButtonSize + actionsButtonGap) * 2f, actionsRow.y, actionsButtonSize, actionsButtonSize), MakeBundledIconButton("PolyPaint_Icon_ActionInvert", "", "Invert:\nFlip each selected vertex colour channel value, so 0 becomes 1 or 0.3 becomes 0.7."), GUI.skin.button))
                        {
                            PushUndo(UndoGroupNameFill);
                            InvertChannels();
                            FinaliseUndo();
                        }
                        if (GUI.Button(new Rect(leftGroupX + (actionsButtonSize + actionsButtonGap) * 3f, actionsRow.y, actionsButtonSize, actionsButtonSize), MakeBundledIconButton("PolyPaint_Icon_ActionRandomise", "", "Randomise:\nFill each selected vertex colour channel with a random value between 0 and 1."), GUI.skin.button))
                        {
                            PushUndo(UndoGroupNameFill);
                            RandomiseChannels();
                            FinaliseUndo();
                        }

                        // Group label: 'Applying to RGBA channels' or 'Applying to no channels' if all are off
                        string actionsGroupTooltip = "Which colour channels the actions above affect.";
                        int activeChannelCount = (paintR ? 1 : 0) + (paintG ? 1 : 0) + (paintB ? 1 : 0) + (paintA ? 1 : 0);
                        string channelLetters = (paintR ? "R" : "") + (paintG ? "G" : "") + (paintB ? "B" : "") + (paintA ? "A" : "");
                        string actionsGroupLabelText = activeChannelCount == 0
                            ? "Applying to no channels"
                            : "Applying to <b>" + channelLetters + "</b>" + (activeChannelCount == 1 ? " channel" : " channels");
                        GUIContent actionsGroupLabelContent = new GUIContent(actionsGroupLabelText, actionsGroupTooltip);
                        GUIStyle actionsGroupLabelRichStyle = new GUIStyle(actionsGroupLabelStyle) { richText = true };
                        float actionsGroupLabelWidth = actionsGroupLabelRichStyle.CalcSize(actionsGroupLabelContent).x + 4f;
                        Rect actionsGroupLabelRect = new Rect(leftGroupX + (leftGroupWidth - actionsGroupLabelWidth) * 0.5f, actionsLabelRow.y, actionsGroupLabelWidth, actionsLabelRow.height);
                        EditorGUI.LabelField(actionsGroupLabelRect, actionsGroupLabelContent, actionsGroupLabelRichStyle);

                        // Warning symbol to the left when no channels are enabled
                        if (activeChannelCount == 0)
                        {
                            Rect actionsWarnRect = new Rect(actionsGroupLabelRect.x - actionsLabelRow.height + 2f, actionsGroupLabelRect.y, actionsLabelRow.height, actionsLabelRow.height);
                            GUI.Label(actionsWarnRect, new GUIContent("⚠", "No channels enabled, brush strokes and vertex paint Actions will have no effect."), GetMainLabelStyle());
                        }
                    }

                    EditorGUI.DrawRect(new Rect(actionsDividerX, actionsRow.y, 1f, actionsRow.height), actionsDividerColour);

                    if (GUI.Button(new Rect(meshGroupX, actionsRow.y, actionsButtonSize, actionsButtonSize), MakeBundledIconButton("PolyPaint_Icon_ActionReImportMeshes", "", "Re-Import Meshes:\n" + ReimportMeshInfo), GUI.skin.button))
                    {
                        if (EditorUtility.DisplayDialog("Re-Import Meshes", ReimportMeshesWarning, "Re-Import", "Cancel"))
                            ReimportSourceMeshes();
                    }
                    // Bake Vertex Data
                    Rect bakeRect = new Rect(meshGroupX + actionsButtonSize + actionsButtonGap, actionsRow.y, actionsButtonSize, actionsButtonSize);
#if POLYPAINT_FBX_EXPORTER
                    if (GUI.Button(bakeRect, MakeBundledIconButton("PolyPaint_Icon_ActionBakeMeshes", "", "Bake Vertex Data:\n" + BakeVertexDataInfo), GUI.skin.button))
                    {
                        if (EditorUtility.DisplayDialog("Bake Vertex Data", BakeVertexDataWarning, "Bake", "Cancel"))
                            BakeVertexDataToSource();
                    }
#else
                    using (new EditorGUI.DisabledScope(true))
                        GUI.Button(bakeRect, MakeBundledIconButton("PolyPaint_Icon_ActionBakeMeshes", "", "Bake Vertex Data:\n" + BakeVertexDataMissingInfo), GUI.skin.button);
#endif

                    if (GUI.Button(new Rect(meshGroupX + (actionsButtonSize + actionsButtonGap) * 2f, actionsRow.y, actionsButtonSize, actionsButtonSize), MakeBundledIconButton("PolyPaint_Icon_ActionResetMeshes", "", "Reset Meshes:\n" + ResetMeshInfo), GUI.skin.button))
                    {
                        if (EditorUtility.DisplayDialog("Reset Meshes", ResetMeshesWarning, "Reset", "Cancel"))
                            ResetMeshes();
                    }

                    EditorGUI.LabelField(new Rect(meshGroupX, actionsLabelRow.y, meshGroupWidth, actionsLabelRow.height), new GUIContent("Mesh", "Make changes to the currently selected meshes."), actionsGroupLabelStyle);

                    // Vertex-colour-only panels below (swap, transfer)
                    if (brushMode != BrushMode.Normals)
                    {
                        GUILayout.Space(SubPanelSpacing);

                        // Colour swap panel
                        EditorGUILayout.BeginVertical(GetSubPanelContentStyle());


                        // Colour swap panel rows
                        float bigActionSize = GUI.skin.button.CalcHeight(new GUIContent(" M "), 1000f) * 2f;
                        float swapRowsHeight = 14f + EditorGUIUtility.standardVerticalSpacing + EditorGUIUtility.singleLineHeight;
                        float swapPad = Mathf.Max(0f, (bigActionSize - swapRowsHeight) * 0.5f);
                        if (swapPad > 0f) GUILayout.Space(swapPad);
                        Rect labelRow = EditorGUILayout.GetControlRect(false, 14f);
                        Rect swapCtrlRow = EditorGUILayout.GetControlRect();
                        float swapRowX = swapCtrlRow.x, swapRowY = swapCtrlRow.y, swapRowHeight = swapCtrlRow.height;
                        if (swapPad > 0f) GUILayout.Space(swapPad);
                        GUILayout.Space(2f);

                        // Column widths for the swap row
                        const float ctrlGap = 2f;
                        const float bigActionGap = ctrlGap;
                        float iconBtnWidth = swapRowHeight;
                        float ctrlAreaWidth = swapCtrlRow.xMax - swapRowX - bigActionSize - bigActionGap;
                        float fieldWidth = Mathf.Max(40f, Mathf.Floor((ctrlAreaWidth - iconBtnWidth * 3f - ctrlGap * 5f) / 3f));
                        float thresholdFieldWidth = fieldWidth;
                        float swatchWidth = fieldWidth;
                        float xThreshold = swapRowX;
                        float xReset = xThreshold + thresholdFieldWidth + ctrlGap;
                        float xTargetSwatch = xReset + iconBtnWidth + ctrlGap;
                        float xTargetEye = xTargetSwatch + swatchWidth + ctrlGap;
                        float xNewSwatch = xTargetEye + iconBtnWidth + ctrlGap;
                        float xNewEye = xNewSwatch + swatchWidth + ctrlGap;

                        // Row 1: labels
                        GUIStyle centredMiniLabel = GetMainLabelCentredStyle();
                        EditorGUI.LabelField(new Rect(xTargetSwatch, labelRow.y, swatchWidth, labelRow.height), new GUIContent("Target", "The target colour to change."), centredMiniLabel);
                        EditorGUI.LabelField(new Rect(xNewSwatch, labelRow.y, swatchWidth, labelRow.height), new GUIContent("New", "The new colour to apply."), centredMiniLabel);
                        Rect thresholdLabelRect = new Rect(xThreshold, labelRow.y, thresholdFieldWidth, labelRow.height);
                        EditorGUI.BeginChangeCheck();
                        float newToleranceFromDrag = ApplyLabelDrag(thresholdLabelRect, colourMatchTolerance, 0f, 1f, LabelDragDefaultSensitivity);
                        if (EditorGUI.EndChangeCheck())
                        {
                            RecordWindowUndo(UndoNameColourOpTolerance);
                            colourMatchTolerance = newToleranceFromDrag;
                        }
                        EditorGUI.LabelField(thresholdLabelRect, new GUIContent("Threshold", "Fuzziness of the Target colour. Increase to include more colours that are close to the Target colour - 0 = exact match only."), centredMiniLabel);

                        // Target colour picker + eyedropper
                        EditorGUI.BeginChangeCheck();
                        Color newTargetColour = EditorGUI.ColorField(new Rect(xTargetSwatch, swapRowY, swatchWidth, swapRowHeight), GUIContent.none, targetColour, false, true, false);
                        if (EditorGUI.EndChangeCheck())
                        {
                            RecordWindowUndo(UndoNameColourOpTarget);
                            targetColour = newTargetColour;
                        }
                        DrawDisabledOverlay(new Rect(xTargetSwatch, swapRowY, swatchWidth, swapRowHeight));
                        bool newTargetEye = GUI.Toggle(new Rect(xTargetEye, swapRowY, iconBtnWidth, swapRowHeight), targetColourEyedropperMode, MakeBundledIconOnlyButton("PolyPaint_Icon_Eyedropper", "Sample the Target colour from a vertex in the Scene viewport."), GetIconButtonPaddedStyle());

                        if (newTargetEye != targetColourEyedropperMode)
                            SetEyedropperActive(ref targetColourEyedropperMode, newTargetEye);

                        // Swap colour picker + eyedropper
                        EditorGUI.BeginChangeCheck();
                        Color newSwapColour = EditorGUI.ColorField(new Rect(xNewSwatch, swapRowY, swatchWidth, swapRowHeight), GUIContent.none, swapColour, false, true, false);
                        if (EditorGUI.EndChangeCheck())
                        {
                            RecordWindowUndo(UndoNameColourOpSwap);
                            swapColour = newSwapColour;
                        }
                        DrawDisabledOverlay(new Rect(xNewSwatch, swapRowY, swatchWidth, swapRowHeight));
                        bool newSwapEye = GUI.Toggle(new Rect(xNewEye, swapRowY, iconBtnWidth, swapRowHeight), swapColourEyedropperMode, MakeBundledIconOnlyButton("PolyPaint_Icon_Eyedropper", "Sample the New colour from a vertex in the Scene viewport."), GetIconButtonPaddedStyle());

                        if (newSwapEye != swapColourEyedropperMode)
                            SetEyedropperActive(ref swapColourEyedropperMode, newSwapEye);

                        // Tolerance + reset
                        EditorGUI.BeginChangeCheck();
                        float newToleranceFromField = (float)System.Math.Round(Mathf.Clamp(EditorGUI.FloatField(new Rect(xThreshold, swapRowY, thresholdFieldWidth, swapRowHeight), (float)System.Math.Round(colourMatchTolerance, 3)), 0f, 1f), 3);
                        if (EditorGUI.EndChangeCheck())
                        {
                            RecordWindowUndo(UndoNameColourOpTolerance);
                            colourMatchTolerance = newToleranceFromField;
                        }
                        using (new EditorGUI.DisabledScope(colourMatchTolerance == ColourMatchToleranceDefault))
                        {
                            if (GUI.Button(new Rect(xReset, swapRowY, iconBtnWidth, swapRowHeight), MakeBundledIconOnlyButton("PolyPaint_Icon_Reset", ResetToDefaultTooltip), GetIconButtonPaddedStyle()))
                            {
                                RecordWindowUndo(UndoNameColourOpTolerance);
                                colourMatchTolerance = ColourMatchToleranceDefault;
                            }
                        }

                        // Big Swap action button
                        Rect swapButtonRect = new Rect(swapCtrlRow.xMax - bigActionSize, labelRow.y - swapPad, bigActionSize, bigActionSize);
                        if (GUI.Button(swapButtonRect, MakeBundledIconButton("PolyPaint_Icon_ActionSwap", "", "Swap:\nSet all vertex colours that match the Target colour to the New colour."), GUI.skin.button))
                        {
                            PushUndo(UndoGroupNameSwap);
                            Swap();
                            FinaliseUndo();
                        }

                        EditorGUILayout.EndVertical();
                        DrawSubPanelBorder(GUILayoutUtility.GetLastRect());
                    }

                    EditorGUILayout.EndVertical();
                }
            }
        }


        // SNAPSHOT SECTION
        private void DrawSnapshotSection()
        {
            // Auto-switch to Selection Set source if nothing is selected but one is loaded
            if (!HasTargets() && snapshotSelectionSetAsset != null && snapshotSelectionSetAsset.Count > 0 && snapshotSaveSource == SnapshotSaveSource.CurrentSelection)
                snapshotSaveSource = SnapshotSaveSource.SelectionSet;

            // Draw flash
            if (Event.current.type == EventType.Repaint && _snapshotFlashTime > 0 && _snapshotPanelRect.height > 0)
            {
                float flashProgress = Mathf.Clamp01((float)(EditorApplication.timeSinceStartup - _snapshotFlashTime) / 0.6f);
                Color flash = _snapshotFlashColour;
                flash.a = Mathf.Lerp(0.45f, 0f, flashProgress);
                EditorGUI.DrawRect(_snapshotPanelRect, flash);
            }

            using (new EditorGUILayout.VerticalScope(GetSectionHelpBoxStyle()))
            {
                _showSnapshot = DrawFoldoutHeader("RawImage Icon", "Snapshot", _showSnapshot, tooltip: "Save and load vertex data from a selection of meshes to and from assets on disk.");

                if (!_showSnapshot) return;

                using (new EditorGUI.DisabledScope(!toolEnabled || AnyEyedropperActive()))
                {
                    // Invisible alignment panel
                    EditorGUILayout.BeginVertical(GetAlignmentPanelStyle());

                    // Snapshot section rows
                    bool isCurrent = snapshotSaveSource == SnapshotSaveSource.CurrentSelection;
                    bool isObjSet = snapshotSaveSource == SnapshotSaveSource.SelectionSet;

                    // Vertex counts shown alongside the Snapshot and Source labels
                    int snapVerts = pointCloudAsset != null ? pointCloudAsset.Count : 0;
                    int sourceVerts = 0;
                    foreach (var meshFilter in GetSaveSourceMeshFilters())
                        if (meshFilter != null && meshFilter.sharedMesh != null)
                            sourceVerts += meshFilter.sharedMesh.vertexCount;
                    string snapVertsStr = snapVerts + " verts";
                    string sourceVertsStr = sourceVerts + " verts";
                    bool hasSource = snapshotSaveSource == SnapshotSaveSource.CurrentSelection ? HasTargets() : (snapshotSelectionSetAsset != null && snapshotSelectionSetAsset.Count > 0);

                    // Grouped element in the right column
                    const float SnapshotGroupItemGap = 4f;
                    float actionBtnSize = GUI.skin.button.CalcHeight(new GUIContent(" M "), 1000f) * 2f;
                    RectOffset autoPanelPad = GetSubPanelContentStyle().padding;
                    float autoPanelHeight = autoPanelPad.top + EditorGUIUtility.singleLineHeight + autoPanelPad.bottom;
                    float groupHeight = actionBtnSize * 2f + SnapshotGroupItemGap * 2f + autoPanelHeight;
                    float actionBtnWidth;
                    float actionX;
                    float dividerX;
                    float dividerTopY;
                    float dividerBottomY;
                    float fieldColumnHeight;
                    float groupTopY;

                    {
                        const float rowBtnGap = 2f;
                        float rowHeight = EditorGUIUtility.singleLineHeight;
    
                        GUIContent newBtnContent = MakeBundledIconOnlyButton("PolyPaint_Icon_NewSnapshot", "Create a new Snapshot asset.");
                        float rowBtnWidth = rowHeight;
                        float labelRowHeight = EditorStyles.miniLabel.lineHeight;
                        GUIStyle groupLabelStyle = GetMainLabelStyle();

                        // Snapshot label row
                        Rect snapLabelRow = EditorGUILayout.GetControlRect(false, labelRowHeight);
                        GUILayout.Space(2f);

                        // Row 1 - Snapshot field, New button, divider, then action button stack (2:1 wide)
                        Rect row1 = EditorGUILayout.GetControlRect(false, rowHeight);
                        float actionBtnHeight = actionBtnSize;
                        // 50/50 split - each column gets half of what's left after the divider (1px) and its padding on both sides
                        actionBtnWidth = Mathf.Floor((row1.width - 2f * DividerPadding - 1f) * 0.5f);
                        actionX = row1.xMax - actionBtnWidth;
                        // Shift 1px left so the visible spacing between the divider (1px wide) and each column is equal on both sides
                        dividerX = actionX - DividerPadding - 1f;
                        float combinedRightEdge = dividerX - DividerPadding;
                        float newBtnX = combinedRightEdge - rowBtnWidth;
                        float snapshotFieldRightEdge = newBtnX - rowBtnGap;
                        Rect snapshotFieldRect = new Rect(row1.x, row1.y, snapshotFieldRightEdge - row1.x, rowHeight);
                        Rect newBtnRect = new Rect(newBtnX, row1.y, rowBtnWidth, rowHeight);

                        string snapLabelText = pointCloudAsset != null ? "Snapshot (" + snapVertsStr + ")" : "Snapshot";
                        const float snapLabelIconSize = 12f;
                        const float snapLabelIconGap = 3f;
                        Texture2D snapLabelIcon = IconLoader.LoadBundledIconTinted("PolyPaint_Icon_Snapshot");
                        if (Event.current.type == EventType.Repaint && snapLabelIcon != null)
                        {
                            Color prevIconColour = GUI.color;
                            if (!GUI.enabled) GUI.color = new Color(prevIconColour.r, prevIconColour.g, prevIconColour.b, prevIconColour.a * 0.5f);
                            GUI.DrawTexture(new Rect(snapLabelRow.x, snapLabelRow.y + (snapLabelRow.height - snapLabelIconSize) * 0.5f, snapLabelIconSize, snapLabelIconSize), snapLabelIcon, ScaleMode.ScaleToFit);
                            GUI.color = prevIconColour;
                        }
                        float snapLabelTextX = snapLabelRow.x + snapLabelIconSize + snapLabelIconGap;
                        EditorGUI.LabelField(new Rect(snapLabelTextX, snapLabelRow.y, combinedRightEdge - snapLabelTextX, snapLabelRow.height), new GUIContent(snapLabelText, "The Snapshot asset to read and write to."), groupLabelStyle);

                        EditorGUI.BeginChangeCheck();
                        SnapshotSO newSnapshotAsset = (SnapshotSO)EditorGUI.ObjectField(snapshotFieldRect, GUIContent.none, pointCloudAsset, typeof(SnapshotSO), false);
                        if (EditorGUI.EndChangeCheck())
                        {
                            RecordWindowUndo(UndoNameSnapshotAsset);
                            pointCloudAsset = newSnapshotAsset;
                            if (pointCloudAsset == null)
                            {
                                autosaveEnabled = false;
                                _lastAutosaveTime = EditorApplication.timeSinceStartup;
                            }
                        }

                        if (GUI.Button(newBtnRect, newBtnContent, GetIconButtonPaddedStyle()))
                            CreateSnapshotAsset();

                        GUILayout.Space(8f);

                        // Source label row
                        Rect sourceLabelRow = EditorGUILayout.GetControlRect(false, labelRowHeight);
                        string sourceLabelText = hasSource ? "Source (" + sourceVertsStr + ")" : "Source";
                        Texture2D sourceLabelIcon = IconLoader.LoadBundledIconTinted("PolyPaint_Icon_Source");
                        if (Event.current.type == EventType.Repaint && sourceLabelIcon != null)
                        {
                            Color prevIconColour = GUI.color;
                            if (!GUI.enabled) GUI.color = new Color(prevIconColour.r, prevIconColour.g, prevIconColour.b, prevIconColour.a * 0.5f);
                            GUI.DrawTexture(new Rect(sourceLabelRow.x, sourceLabelRow.y + (sourceLabelRow.height - snapLabelIconSize) * 0.5f, snapLabelIconSize, snapLabelIconSize), sourceLabelIcon, ScaleMode.ScaleToFit);
                            GUI.color = prevIconColour;
                        }
                        float sourceLabelTextX = sourceLabelRow.x + snapLabelIconSize + snapLabelIconGap;
                        EditorGUI.LabelField(new Rect(sourceLabelTextX, sourceLabelRow.y, combinedRightEdge - sourceLabelTextX, sourceLabelRow.height), new GUIContent(sourceLabelText, "Choose what meshes will be used as the source for Snapshot actions."), groupLabelStyle);
                        GUILayout.Space(2f);

                        // Source modal (Selection / Selection Set)
                        const float sourceModalOverlap = 1f;
                        Rect sourceModalRow = EditorGUILayout.GetControlRect(false, rowHeight * 2f - sourceModalOverlap);
                        Rect selectionToggleRect = new Rect(sourceModalRow.x, sourceModalRow.y, combinedRightEdge - sourceModalRow.x, rowHeight);
                        Rect selectionSetToggleRect = new Rect(sourceModalRow.x, sourceModalRow.y + rowHeight - sourceModalOverlap, combinedRightEdge - sourceModalRow.x, rowHeight);
                        // Toggle text sits at the left edge, icon is drawn separately at the right edge of the button
                        const float sourceToggleIconSize = 14f;
                        const float sourceToggleIconRightPad = 4f;
                        if (GUI.Toggle(selectionToggleRect, isCurrent, new GUIContent("Scene Selection", "Scene Selection:\nSnapshots will use the currently selected meshes in the Scene."), GetLeftAlignedMiniButtonStyle()) && !isCurrent)
                        {
                            RecordWindowUndo(UndoNameSnapshotSource);
                            snapshotSaveSource = SnapshotSaveSource.CurrentSelection;
                        }
                        if (Event.current.type == EventType.Repaint)
                        {
                            Texture2D selectionIcon = IconLoader.LoadBundledIconTinted("PolyPaint_Icon_Selection");
                            if (selectionIcon != null)
                            {
                                Color prevIconColour = GUI.color;
                                if (!GUI.enabled) GUI.color = new Color(prevIconColour.r, prevIconColour.g, prevIconColour.b, prevIconColour.a * 0.5f);
                                GUI.DrawTexture(new Rect(selectionToggleRect.xMax - sourceToggleIconSize - sourceToggleIconRightPad, selectionToggleRect.y + (selectionToggleRect.height - sourceToggleIconSize) * 0.5f, sourceToggleIconSize, sourceToggleIconSize), selectionIcon, ScaleMode.ScaleToFit);
                                GUI.color = prevIconColour;
                            }
                        }
                        if (GUI.Toggle(selectionSetToggleRect, isObjSet, new GUIContent("Selection Set", "Selection Set:\nSnapshots will use all valid meshes in the loaded Selection Set."), GetLeftAlignedMiniButtonStyle()) && !isObjSet)
                        {
                            RecordWindowUndo(UndoNameSnapshotSource);
                            snapshotSaveSource = SnapshotSaveSource.SelectionSet;
                        }
                        if (Event.current.type == EventType.Repaint)
                        {
                            Texture2D selectionSetIcon = IconLoader.LoadBundledIconTinted("PolyPaint_Icon_SelectSelectionSet");
                            if (selectionSetIcon != null)
                            {
                                Color prevIconColour = GUI.color;
                                if (!GUI.enabled) GUI.color = new Color(prevIconColour.r, prevIconColour.g, prevIconColour.b, prevIconColour.a * 0.5f);
                                GUI.DrawTexture(new Rect(selectionSetToggleRect.xMax - sourceToggleIconSize - sourceToggleIconRightPad, selectionSetToggleRect.y + (selectionSetToggleRect.height - sourceToggleIconSize) * 0.5f, sourceToggleIconSize, sourceToggleIconSize), selectionSetIcon, ScaleMode.ScaleToFit);
                                GUI.color = prevIconColour;
                            }
                        }

                        // Row 3 - Selection Set ObjectField, full width beneath the Selection Set toggle
                        Rect row3 = EditorGUILayout.GetControlRect(false, rowHeight);
                        Rect selectionSetFieldRect = new Rect(row3.x, row3.y, combinedRightEdge - row3.x, rowHeight);

                        using (new EditorGUI.DisabledScope(!isObjSet))
                        {
                            EditorGUI.BeginChangeCheck();
                            var newSelectionSet = (SelectionSetSO)EditorGUI.ObjectField(selectionSetFieldRect, GUIContent.none, snapshotSelectionSetAsset, typeof(SelectionSetSO), false);
                            if (EditorGUI.EndChangeCheck())
                            {
                                RecordWindowUndo(UndoNameSnapshotSelectionSet);
                                snapshotSelectionSetAsset = newSelectionSet;
                            }
                        }

                        // Vertical divider between the fields column and the action buttons column, drawn later so it can extend past the Autosave sub-panel
                        dividerTopY = snapLabelRow.y;
                        dividerBottomY = row3.yMax;

                        // Field-column height derived from row sizes + inter-row spacing (position math from GetControlRect is only correct on Repaint, so we compute from heights so extraLayoutSpace matches between Layout and Repaint)
                        fieldColumnHeight = labelRowHeight * 2f + rowHeight * 4f - sourceModalOverlap + 8f + 4f + EditorGUIUtility.standardVerticalSpacing * 4f;

                        // Two stacked 2:1 action buttons - Fill from Snapshot on top, Save to Snapshot below, sharing SnapshotGroupItemGap with the Autosave sub-panel underneath and centred vertically against the field column
                        groupTopY = dividerTopY + Mathf.Max(0f, (fieldColumnHeight - groupHeight) * 0.5f);
                        Rect fillBtnRect = new Rect(actionX, groupTopY, actionBtnWidth, actionBtnHeight);
                        Rect saveBtnRect = new Rect(actionX, groupTopY + actionBtnHeight + SnapshotGroupItemGap, actionBtnWidth, actionBtnHeight);

                        Texture2D snapActionIcon = IconLoader.LoadBundledIconTinted("PolyPaint_Icon_Snapshot");
                        Texture2D sourceActionIcon = IconLoader.LoadBundledIconTinted("PolyPaint_Icon_Source");

                        // Shared label slot width
                        GUIStyle actionLabelStyle = EditorStyles.miniLabel;
                        float sharedActionLabelWidth = Mathf.Max(
                            Mathf.Max(actionLabelStyle.CalcSize(new GUIContent("Save to")).x, actionLabelStyle.CalcSize(new GUIContent("Fill using")).x),
                            actionLabelStyle.CalcSize(new GUIContent("Snapshot")).x);

                        using (new EditorGUI.DisabledScope(pointCloudAsset == null || !hasSource))
                        {
                            if (GUI.Button(saveBtnRect, new GUIContent(string.Empty, "Store the vertex data from the current Source onto the loaded Snapshot asset."), GUI.skin.button))
                                SaveToSnapshot();
                            DrawSnapshotActionIcons(saveBtnRect, sourceActionIcon, snapActionIcon, "Save to", "Snapshot", sharedActionLabelWidth);

                            if (GUI.Button(fillBtnRect, new GUIContent(string.Empty, "Apply vertex data from the loaded Snapshot asset onto the current Source."), GUI.skin.button))
                            {
                                PushUndo(UndoGroupNameSnapshotLoad);
                                LoadFromSnapshot();
                                FinaliseUndo();
                            }
                            DrawSnapshotActionIcons(fillBtnRect, snapActionIcon, sourceActionIcon, "Fill using", "Snapshot", sharedActionLabelWidth);
                        }
                    }

                    // Autosave sub-panel
                    {
                        GUIStyle timerStyle = EditorStyles.miniLabel;
                        RectOffset panelPad = autoPanelPad;
                        float panelRowHeight = EditorGUIUtility.singleLineHeight;

                        const float AutosaveEdgeInset = 4f;
                        const float AutosaveInnerGap = 4f;

                            Texture2D autosaveIcon = IconLoader.LoadBundledIconTinted("PolyPaint_Icon_Autosave");
                        const float autosaveIconSize = 16f;
                        GUIContent autosaveTooltipContent = new GUIContent("", "Autosave:\nToggle on to automatically save vertex data from the Source selection to the loaded Snapshot asset at a set interval.");
                        float fieldWidth = 30f;

                        float autoPanelWidth = actionBtnWidth;
                        float autoPanelY = groupTopY + actionBtnSize * 2f + SnapshotGroupItemGap * 2f;
                        Rect autoPanelRect = new Rect(actionX, autoPanelY, autoPanelWidth, autoPanelHeight);

                        float extraLayoutSpace = Mathf.Max(0f, groupHeight - fieldColumnHeight);
                        if (extraLayoutSpace > 0f) GUILayout.Space(extraLayoutSpace);
                        dividerBottomY = dividerTopY + Mathf.Max(fieldColumnHeight, groupHeight);

                        using (new EditorGUI.DisabledScope(pointCloudAsset == null || !hasSource))
                        {
                            float innerX = autoPanelRect.x + panelPad.left + AutosaveEdgeInset;
                            float innerY = autoPanelRect.y + panelPad.top;
                            float rowY = innerY;

                            // Pre-layout child rects for hit detection
                            Rect iconRect = new Rect(innerX, rowY + (panelRowHeight - autosaveIconSize) * 0.5f, autosaveIconSize, autosaveIconSize);
                            float autoFieldX = iconRect.xMax + AutosaveInnerGap;
                            Rect fieldRect = new Rect(autoFieldX, rowY, fieldWidth, panelRowHeight);
                            float minsLabelWidth = timerStyle.CalcSize(new GUIContent("min(s)")).x;
                            Rect minsLabelRect = new Rect(autoFieldX + fieldWidth + AutosaveInnerGap - 2f, rowY, minsLabelWidth, panelRowHeight);

                            // Hit rects for field and label
                            Rect fieldHitRect = new Rect(fieldRect.x, autoPanelRect.y, fieldRect.width, autoPanelRect.height);
                            Rect minsLabelHitRect = new Rect(minsLabelRect.x, autoPanelRect.y, minsLabelRect.width, autoPanelRect.height);

                            // Regions that own their own click handling and must not trigger the panel toggle visual or action
                            bool mouseOverChildControl = fieldHitRect.Contains(Event.current.mousePosition) || minsLabelHitRect.Contains(Event.current.mousePosition);
                            bool panelHovered = GUI.enabled && autoPanelRect.Contains(Event.current.mousePosition) && !mouseOverChildControl;

                            // Repaint on hover state change since MouseMove doesn't auto-repaint
                            if (Event.current.type == EventType.MouseMove && panelHovered != _autosavePanelHovered)
                            {
                                _autosavePanelHovered = panelHovered;
                                Repaint();
                            }

                            // Panel-sized button visual, replaces the sub-panel outline and picks up hover/on states so the whole outline reads as one toggle
                            GUIStyle panelBtnStyle = GetIconToggleButtonPaddedStyle();
                            if (Event.current.type == EventType.Repaint)
                                panelBtnStyle.Draw(autoPanelRect, GUIContent.none, panelHovered, false, autosaveEnabled, false);

                            // Autosave icon
                            if (Event.current.type == EventType.Repaint && autosaveIcon != null)
                            {
                                Color prevIconColour = GUI.color;
                                if (!GUI.enabled) GUI.color = new Color(prevIconColour.r, prevIconColour.g, prevIconColour.b, prevIconColour.a * 0.5f);
                                GUI.DrawTexture(iconRect, autosaveIcon, ScaleMode.ScaleToFit);
                                GUI.color = prevIconColour;
                            }

                            // min(s) label drag-to-scrub for the interval
                            EditorGUI.BeginChangeCheck();
                            float scrubbed = ApplyLabelDrag(minsLabelHitRect, autosaveInterval, AutosaveIntervalMin, AutosaveIntervalMax, 0.1f);
                            if (EditorGUI.EndChangeCheck())
                            {
                                RecordWindowUndo(UndoNameAutosaveInterval);
                                autosaveInterval = Mathf.Clamp(Mathf.Round(scrubbed), AutosaveIntervalMin, AutosaveIntervalMax);
                                _lastAutosaveTime = EditorApplication.timeSinceStartup;
                            }
                            EditorGUI.LabelField(minsLabelRect, new GUIContent("min(s)"), timerStyle);

                            EditorGUI.BeginChangeCheck();
                            int newMins = Mathf.Clamp(EditorGUI.IntField(fieldRect, Mathf.RoundToInt(autosaveInterval)), (int)AutosaveIntervalMin, (int)AutosaveIntervalMax);
                            if (EditorGUI.EndChangeCheck())
                            {
                                RecordWindowUndo(UndoNameAutosaveInterval);
                                autosaveInterval = newMins;
                                _lastAutosaveTime = EditorApplication.timeSinceStartup;
                            }

                            // MM:SS countdown until next autosave fires
                            {
                                double remaining = autosaveEnabled
                                    ? Mathf.Max((float)((autosaveInterval * 60.0) - (EditorApplication.timeSinceStartup - _lastAutosaveTime)), 0f)
                                    : autosaveInterval * 60.0;
                                int totalSecs = Mathf.CeilToInt((float)remaining);
                                string countdown = (totalSecs / 60).ToString("D2") + ":" + (totalSecs % 60).ToString("D2");
                                GUIContent countdownContent = new GUIContent(countdown);
                                float countdownWidth = timerStyle.CalcSize(countdownContent).x;
                                float countdownRightEdge = autoPanelRect.xMax - panelPad.right - AutosaveEdgeInset + 2f;
                                float countdownLeftEdge = countdownRightEdge - countdownWidth;
                                if (countdownLeftEdge >= minsLabelRect.xMax + 6f)
                                {
                                    Color prevCountdownColour = GUI.color;
                                    if (!autosaveEnabled) GUI.color = new Color(prevCountdownColour.r, prevCountdownColour.g, prevCountdownColour.b, prevCountdownColour.a * 0.5f);
                                    EditorGUI.LabelField(new Rect(countdownLeftEdge, rowY, countdownWidth, panelRowHeight), countdownContent, timerStyle);
                                    GUI.color = prevCountdownColour;
                                }
                            }

                            // Toggle autosave on any left-click that landed on the panel but wasn't taken by the IntField, min(s) drag or countdown label
                            if (GUI.enabled && Event.current.type == EventType.MouseDown && Event.current.button == 0 && autoPanelRect.Contains(Event.current.mousePosition) && !mouseOverChildControl)
                            {
                                RecordWindowUndo(UndoNameAutosave);
                                autosaveEnabled = !autosaveEnabled;
                                _lastAutosaveTime = EditorApplication.timeSinceStartup;
                                if (autosaveEnabled) SaveToSnapshot();
                                Event.current.Use();
                                Repaint();
                            }

                            // Empty-content label carries the tooltip for the whole panel so hovering anywhere on the outline shows it
                            GUI.Label(autoPanelRect, autosaveTooltipContent);
                        } // end hasSource DisabledScope
                    }

                    // Vertical divider
                    EditorGUI.DrawRect(new Rect(dividerX, dividerTopY, 1f, dividerBottomY - dividerTopY), _cachedIsProSkin ? SubPanelBorderDark : SubPanelBorderLight);

                    EditorGUILayout.EndVertical();
                }
            }

            if (Event.current.type == EventType.Repaint)
                _snapshotPanelRect = GUILayoutUtility.GetLastRect();
        }


        // Snapshot action button with side icons and stacked label
        private static void DrawSnapshotActionIcons(Rect btnRect, Texture2D fromIcon, Texture2D toIcon, string topLine, string bottomLine, float sharedLabelWidth)
        {
            if (Event.current.type != EventType.Repaint) return;

            float iconSize = 22f;
            const float iconEdgePadding = 8f;
            float sideIconY = btnRect.y + (btnRect.height - iconSize) * 0.5f;
            float centreX = btnRect.x + btnRect.width * 0.5f;

            GUIStyle labelStyle = EditorStyles.miniLabel;
            float lineHeight = labelStyle.lineHeight;
            float pairHeight = lineHeight * 2f;
            float topLineY = btnRect.y + (btnRect.height - pairHeight) * 0.5f;

            Color prevGuiColour = GUI.color;
            if (!GUI.enabled)
                GUI.color = new Color(prevGuiColour.r, prevGuiColour.g, prevGuiColour.b, prevGuiColour.a * 0.5f);

            if (fromIcon != null)
                GUI.DrawTexture(new Rect(btnRect.x + iconEdgePadding, sideIconY, iconSize, iconSize), fromIcon, ScaleMode.ScaleToFit);
            if (toIcon != null)
                GUI.DrawTexture(new Rect(btnRect.xMax - iconEdgePadding - iconSize, sideIconY, iconSize, iconSize), toIcon, ScaleMode.ScaleToFit);

            float topWidth = labelStyle.CalcSize(new GUIContent(topLine)).x;
            float bottomWidth = labelStyle.CalcSize(new GUIContent(bottomLine)).x;
            EditorGUI.LabelField(new Rect(centreX - topWidth * 0.5f, topLineY, topWidth, lineHeight), topLine, labelStyle);
            EditorGUI.LabelField(new Rect(centreX - bottomWidth * 0.5f, topLineY + lineHeight, bottomWidth, lineHeight), bottomLine, labelStyle);

            // Dimmed right arrows flanking the label. arrowLabelOverlap = how far each arrow reaches into the label rect (positive = closer, negative = further)
            const float arrowLabelOverlap = 4f;
            Texture2D arrowRight = IconLoader.LoadBundledIconTinted("PolyPaint_Icon_ArrowRight");
            Color preArrowColour = GUI.color;
            GUI.color = new Color(preArrowColour.r, preArrowColour.g, preArrowColour.b, preArrowColour.a * 0.5f);
            if (arrowRight != null)
            {
                GUI.DrawTexture(new Rect(centreX - sharedLabelWidth * 0.5f + arrowLabelOverlap - iconSize, sideIconY, iconSize, iconSize), arrowRight, ScaleMode.ScaleToFit);
                GUI.DrawTexture(new Rect(centreX + sharedLabelWidth * 0.5f - arrowLabelOverlap, sideIconY, iconSize, iconSize), arrowRight, ScaleMode.ScaleToFit);
            }
            GUI.color = preArrowColour;

            GUI.color = prevGuiColour;
        }


        // UTILITY UI METHODS

        // Invalidate skin-dependent style caches when EditorGUIUtility.isProSkin flips
        private static void RefreshProSkinCache()
        {
            bool isProSkin = EditorGUIUtility.isProSkin;
            if (isProSkin == _cachedIsProSkin) return;
            _cachedIsProSkin = isProSkin;
            _cachedFoldoutHeaderStyle = null;
            _cachedToolToggleButtonStyle = null;
            _cachedMainLabelStyle = null;
            _cachedMainLabelCentredStyle = null;
            _cachedFlavourLabelStyle = null;
            _cachedFlavourLabelCentredStyle = null;
            ClearIconCaches();
        }

        // Section helpBox style
        internal static GUIStyle GetSectionHelpBoxStyle()
        {
            if (_cachedSectionHelpBoxStyle != null) return _cachedSectionHelpBoxStyle;
            _cachedSectionHelpBoxStyle = new GUIStyle(EditorStyles.helpBox);
            _cachedSectionHelpBoxStyle.padding = new RectOffset(4, 4, 4, 4);
            _cachedSectionHelpBoxStyle.margin = new RectOffset(4, 4, 4, 2);
            return _cachedSectionHelpBoxStyle;
        }

        // Sub-panel layout style - border drawn separately by DrawSubPanelBorder
        internal static GUIStyle GetSubPanelContentStyle()
        {
            if (_cachedSubPanelContentStyle != null) return _cachedSubPanelContentStyle;
            _cachedSubPanelContentStyle = new GUIStyle(GUIStyle.none);
            _cachedSubPanelContentStyle.padding = new RectOffset(4, 4, 4, 4);
            _cachedSubPanelContentStyle.margin = new RectOffset(4, 4, 4, 4);
            return _cachedSubPanelContentStyle;
        }

        // Alignment-row style
        internal static GUIStyle GetAlignmentPanelStyle()
        {
            if (_cachedAlignmentPanelStyle != null) return _cachedAlignmentPanelStyle;
            _cachedAlignmentPanelStyle = new GUIStyle(GUIStyle.none);
            _cachedAlignmentPanelStyle.padding = new RectOffset(4, 4, 6, 4);
            _cachedAlignmentPanelStyle.margin = new RectOffset(4, 4, 0, 4);
            return _cachedAlignmentPanelStyle;
        }

        // Icon button style
        private static GUIStyle GetIconButtonPaddedStyle()
        {
            if (_cachedIconButtonPaddedStyle != null) return _cachedIconButtonPaddedStyle;
            _cachedIconButtonPaddedStyle = new GUIStyle(EditorStyles.iconButton);
            _cachedIconButtonPaddedStyle.padding = new RectOffset(2, 2, 2, 2);
            _cachedIconButtonPaddedStyle.fixedWidth = 0f;
            _cachedIconButtonPaddedStyle.fixedHeight = 0f;
            return _cachedIconButtonPaddedStyle;
        }

        // Icon toggle button style
        private static GUIStyle GetIconToggleButtonPaddedStyle()
        {
            if (_cachedIconToggleButtonPaddedStyle != null) return _cachedIconToggleButtonPaddedStyle;
            _cachedIconToggleButtonPaddedStyle = new GUIStyle(GUI.skin.button);
            _cachedIconToggleButtonPaddedStyle.padding = new RectOffset(2, 2, 2, 2);
            _cachedIconToggleButtonPaddedStyle.fixedWidth = 0f;
            _cachedIconToggleButtonPaddedStyle.fixedHeight = 0f;
            return _cachedIconToggleButtonPaddedStyle;
        }

        // Left-aligned miniButton with zero margin - icon and text hug the button's left edge, adjacent buttons sit flush like a segmented modal
        private static GUIStyle GetLeftAlignedMiniButtonStyle()
        {
            if (_cachedLeftAlignedMiniButtonStyle != null) return _cachedLeftAlignedMiniButtonStyle;
            _cachedLeftAlignedMiniButtonStyle = new GUIStyle(EditorStyles.miniButton);
            _cachedLeftAlignedMiniButtonStyle.alignment = TextAnchor.MiddleLeft;
            _cachedLeftAlignedMiniButtonStyle.margin = new RectOffset(0, 0, 0, 0);
            return _cachedLeftAlignedMiniButtonStyle;
        }

        // Paired-modal button styles for horizontal groups
        private static GUIStyle GetPairedButtonLeftStyle()
        {
            if (_cachedPairedButtonLeftStyle != null) return _cachedPairedButtonLeftStyle;
            _cachedPairedButtonLeftStyle = BuildPairedButtonStyle(EditorStyles.miniButtonLeft);
            return _cachedPairedButtonLeftStyle;
        }
        private static GUIStyle GetPairedButtonMidStyle()
        {
            if (_cachedPairedButtonMidStyle != null) return _cachedPairedButtonMidStyle;
            _cachedPairedButtonMidStyle = BuildPairedButtonStyle(EditorStyles.miniButtonMid);
            return _cachedPairedButtonMidStyle;
        }
        private static GUIStyle GetPairedButtonRightStyle()
        {
            if (_cachedPairedButtonRightStyle != null) return _cachedPairedButtonRightStyle;
            _cachedPairedButtonRightStyle = BuildPairedButtonStyle(EditorStyles.miniButtonRight);
            return _cachedPairedButtonRightStyle;
        }
        private static GUIStyle BuildPairedButtonStyle(GUIStyle segmentedSource)
        {
            GUIStyle style = new GUIStyle(segmentedSource);
            style.fixedHeight = 0f;
            style.margin = new RectOffset(0, 0, 0, 0);
            style.padding = GUI.skin.button.padding;
            style.imagePosition = GUI.skin.button.imagePosition;
            style.contentOffset = GUI.skin.button.contentOffset;
            style.alignment = GUI.skin.button.alignment;
            style.stretchWidth = GUI.skin.button.stretchWidth;
            style.stretchHeight = GUI.skin.button.stretchHeight;
            return style;
        }

        private static GUIStyle GetToolToggleButtonStyle()
        {
            if (_cachedToolToggleButtonStyle != null) return _cachedToolToggleButtonStyle;
            Color textColour = _cachedIsProSkin ? new Color(0.9f, 0.9f, 0.9f) : new Color(0.05f, 0.05f, 0.05f);
            _cachedToolToggleButtonStyle = new GUIStyle(EditorStyles.helpBox)
            {
                font = EditorStyles.boldLabel.font,
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                fixedHeight = 38f,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(8, 8, 8, 8),
                border = new RectOffset(0, 0, 0, 0),
                overflow = new RectOffset(0, 0, 0, 0)
            };
            _cachedToolToggleButtonStyle.normal.background = Texture2D.whiteTexture;
            _cachedToolToggleButtonStyle.normal.scaledBackgrounds = new Texture2D[0];
            _cachedToolToggleButtonStyle.normal.textColor = textColour;
            _cachedToolToggleButtonStyle.hover.background = Texture2D.whiteTexture;
            _cachedToolToggleButtonStyle.hover.scaledBackgrounds = new Texture2D[0];
            _cachedToolToggleButtonStyle.hover.textColor = textColour;
            _cachedToolToggleButtonStyle.active.background = Texture2D.whiteTexture;
            _cachedToolToggleButtonStyle.active.scaledBackgrounds = new Texture2D[0];
            _cachedToolToggleButtonStyle.active.textColor = textColour;
            _cachedToolToggleButtonStyle.focused.background = Texture2D.whiteTexture;
            _cachedToolToggleButtonStyle.focused.scaledBackgrounds = new Texture2D[0];
            _cachedToolToggleButtonStyle.focused.textColor = textColour;
            _cachedToolToggleButtonStyle.onNormal.background = Texture2D.whiteTexture;
            _cachedToolToggleButtonStyle.onNormal.scaledBackgrounds = new Texture2D[0];
            _cachedToolToggleButtonStyle.onNormal.textColor = textColour;
            _cachedToolToggleButtonStyle.onHover.background = Texture2D.whiteTexture;
            _cachedToolToggleButtonStyle.onHover.scaledBackgrounds = new Texture2D[0];
            _cachedToolToggleButtonStyle.onHover.textColor = textColour;
            _cachedToolToggleButtonStyle.onActive.background = Texture2D.whiteTexture;
            _cachedToolToggleButtonStyle.onActive.scaledBackgrounds = new Texture2D[0];
            _cachedToolToggleButtonStyle.onActive.textColor = textColour;
            _cachedToolToggleButtonStyle.onFocused.background = Texture2D.whiteTexture;
            _cachedToolToggleButtonStyle.onFocused.scaledBackgrounds = new Texture2D[0];
            _cachedToolToggleButtonStyle.onFocused.textColor = textColour;
            return _cachedToolToggleButtonStyle;
        }

        // Dim overlay for custom-drawn elements inside DisabledScope, tinted toward the skin background so it fades like Unity's default disabled look in both light and dark themes
        private static void DrawDisabledOverlay(Rect r)
        {
            if (GUI.enabled || Event.current.type != EventType.Repaint) return;
            Color overlay = EditorGUIUtility.isProSkin ? new Color(0f, 0f, 0f, 0.35f) : new Color(1f, 1f, 1f, 0.5f);
            EditorGUI.DrawRect(r, overlay);
        }

        private static void DrawStyledColourSwatch(Rect rect, Color colour)
        {
            if (Event.current.type != EventType.Repaint) return;

            Rect r = SnapRectToPixel(rect);
            // White inner border so the swatch stays outlined against any paint colour
            EditorGUI.DrawRect(SnapRectToPixel(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f)), Color.white);

            float colourHeight = r.height - 6f - PaintSwatchAlphaStripHeight;
            Rect colourRect = SnapRectToPixel(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, colourHeight));
            // Full hue always underneath, translucent checker overlaid so alpha reads at a glance without hiding the colour
            Color opaqueRGB = new Color(colour.r, colour.g, colour.b, 1f);
            EditorGUI.DrawRect(colourRect, opaqueRGB);
            if (colour.a < 1f)
            {
                Texture2D grid = GetGridTex();
                if (grid != null)
                {
                    Rect uv = new Rect(0f, 0f, colourRect.width / PaintSwatchCheckerTileSize, colourRect.height / PaintSwatchCheckerTileSize);
                    Color prevGuiColour = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, (1f - colour.a) * 0.5f);
                    GUI.DrawTextureWithTexCoords(colourRect, grid, uv);
                    GUI.color = prevGuiColour;
                }
            }

            // 1px black + 1px white divider above the alpha strip so it stays visible against any paint colour
            float dividerY = r.y + 2f + colourHeight;
            EditorGUI.DrawRect(SnapRectToPixel(new Rect(r.x, dividerY, r.width, 1f)), Color.black);
            EditorGUI.DrawRect(SnapRectToPixel(new Rect(r.x, dividerY + 1f, r.width, 1f)), Color.white);

            float stripY = dividerY + 2f;
            float stripW = r.width - 4f;
            float alphaW = stripW * colour.a;
            EditorGUI.DrawRect(SnapRectToPixel(new Rect(r.x + 2f, stripY, stripW, PaintSwatchAlphaStripHeight)), Color.black);
            if (alphaW > 0f)
                EditorGUI.DrawRect(SnapRectToPixel(new Rect(r.x + 2f, stripY, alphaW, PaintSwatchAlphaStripHeight)), Color.white);

            // Black outer border drawn last so it sits on top of the divider and everything else
            EditorGUI.DrawRect(SnapRectToPixel(new Rect(r.x, r.y, r.width, 1f)), Color.black);
            EditorGUI.DrawRect(SnapRectToPixel(new Rect(r.x, r.yMax - 1f, r.width, 1f)), Color.black);
            EditorGUI.DrawRect(SnapRectToPixel(new Rect(r.x, r.y, 1f, r.height)), Color.black);
            EditorGUI.DrawRect(SnapRectToPixel(new Rect(r.xMax - 1f, r.y, 1f, r.height)), Color.black);

            DrawDisabledOverlay(rect);
        }

        // Mini colour+alpha badge overlaid on a button corner, matches the primary swatch's colour/checker pattern
        private static void DrawFillColourBadge(Rect buttonRect, Color colour)
        {
            if (Event.current.type != EventType.Repaint) return;

            const float badgeSize = 8f;
            const float badgeInset = 4f;
            Rect badge = SnapRectToPixel(new Rect(buttonRect.xMax - badgeSize - badgeInset, buttonRect.y + badgeInset, badgeSize, badgeSize));

            EditorGUI.DrawRect(badge, SubPanelBorderColour);

            Rect inner = SnapRectToPixel(new Rect(badge.x + 1f, badge.y + 1f, badge.width - 2f, badge.height - 2f));
            Color opaqueRGB = new Color(colour.r, colour.g, colour.b, 1f);
            EditorGUI.DrawRect(inner, opaqueRGB);

            if (colour.a < 1f)
            {
                Texture2D grid = GetGridTex();
                if (grid != null)
                {
                    Rect uv = new Rect(0f, 0f, inner.width / PaintSwatchCheckerTileSize, inner.height / PaintSwatchCheckerTileSize);
                    Color prevGuiColour = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, (1f - colour.a) * 0.5f);
                    GUI.DrawTextureWithTexCoords(inner, grid, uv);
                    GUI.color = prevGuiColour;
                }
            }

            DrawDisabledOverlay(badge);
        }

        // Snap each edge of `r` to the nearest physical pixel - keeps 1px outlines crisp at non-100% editor scaling
        private static Rect SnapRectToPixel(Rect r)
        {
            float scale = EditorGUIUtility.pixelsPerPoint;
            float x1 = Mathf.Round(r.x * scale) / scale;
            float y1 = Mathf.Round(r.y * scale) / scale;
            float x2 = Mathf.Round((r.x + r.width) * scale) / scale;
            float y2 = Mathf.Round((r.y + r.height) * scale) / scale;
            return new Rect(x1, y1, x2 - x1, y2 - y1);
        }

        // Called after EndVertical with GUILayoutUtility.GetLastRect()
        internal static void DrawSubPanelBorder(Rect r, Color? overrideColour = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color border = overrideColour ?? (EditorGUIUtility.isProSkin ? SubPanelBorderDark : SubPanelBorderLight);
            border.a = 1f;
            // Snap the rect to physical pixels so the four edges sit on the same grid at any editor scale
            Rect snapped = SnapRectToPixel(r);
            float x = snapped.x;
            float y = snapped.y;
            float w = snapped.width;
            float h = snapped.height;
            // Horizontals span full width; verticals are inset to sit between the horizontals so nothing can tail past a corner
            EditorGUI.DrawRect(new Rect(x, y, w, 1f), border); // top
            EditorGUI.DrawRect(new Rect(x, y + h - 1f, w, 1f), border); // bottom
            EditorGUI.DrawRect(new Rect(x, y + 1f, 1f, h - 2f), border); // left
            EditorGUI.DrawRect(new Rect(x + w - 1f, y + 1f, 1f, h - 2f), border); // right
        }

        private void DrawWindowBorder()
        {
            if (Event.current.type != EventType.Repaint) return;
            Color borderColor = GetToolStateButtonColor();
            borderColor.a = 1f;
            Rect windowRect = new Rect(0, 0, position.width, position.height);
            float thickness = WindowBorderThickness;
            EditorGUI.DrawRect(new Rect(windowRect.x, windowRect.y, windowRect.width, thickness), borderColor); // top
            EditorGUI.DrawRect(new Rect(windowRect.x, windowRect.yMax - thickness, windowRect.width, thickness), borderColor); // bottom
            EditorGUI.DrawRect(new Rect(windowRect.x, windowRect.y, thickness, windowRect.height), borderColor); // left
            EditorGUI.DrawRect(new Rect(windowRect.xMax - thickness, windowRect.y, thickness, windowRect.height), borderColor); // right
        }

        // Draws a clickable section header using EditorStyles.foldoutHeader
        internal bool DrawFoldoutHeader(string iconName, string title, bool expanded, Color? titleColour = null, string tooltip = null)
        {
            GUIContent icon = EditorGUIUtility.IconContent(iconName);
            Texture2D iconTex = icon != null ? icon.image as Texture2D : null;

            // Bold the pre-parenthesis portion, leave any " (subtitle)" tail regular
            int splitIndex = title.IndexOf(" (");
            string richTitle = splitIndex >= 0
                ? " <b>" + title.Substring(0, splitIndex) + "</b>" + title.Substring(splitIndex)
                : " <b>" + title + "</b>";
            GUIContent content = new GUIContent(richTitle, iconTex, tooltip ?? string.Empty);

            float h = Mathf.Max(EditorStyles.foldoutHeader.fixedHeight, EditorGUIUtility.singleLineHeight + 2f);
            Rect r = EditorGUILayout.GetControlRect(false, h);

            if (_cachedFoldoutHeaderStyle == null)
            {
                _cachedFoldoutHeaderStyle = new GUIStyle(EditorStyles.foldoutHeader);
                _cachedFoldoutHeaderStyle.focused.background = _cachedFoldoutHeaderStyle.normal.background;
                _cachedFoldoutHeaderStyle.onFocused.background = _cachedFoldoutHeaderStyle.onNormal.background;
                _cachedFoldoutHeaderStyle.focused.textColor = _cachedFoldoutHeaderStyle.normal.textColor;
                _cachedFoldoutHeaderStyle.onFocused.textColor = _cachedFoldoutHeaderStyle.onNormal.textColor;
                _cachedFoldoutHeaderStyle.fontStyle = FontStyle.Normal;
                _cachedFoldoutHeaderStyle.richText = true;
            }

            // titleColour callers need their own copy to avoid changing the shared cache
            GUIStyle style = titleColour.HasValue ? new GUIStyle(_cachedFoldoutHeaderStyle) : _cachedFoldoutHeaderStyle;

            if (titleColour.HasValue)
            {
                Color titleCol = titleColour.Value;
                style.normal.textColor = titleCol;
                style.onNormal.textColor = titleCol;
                style.hover.textColor = titleCol;
                style.onHover.textColor = titleCol;
                style.focused.textColor = titleCol;
                style.onFocused.textColor = titleCol;
                style.active.textColor = titleCol;
                style.onActive.textColor = titleCol;
            }

            // Use EditorStyles.foldoutHeader with no backgroundColor manipulation
            EditorGUI.BeginChangeCheck();
            bool newExpanded = EditorGUI.BeginFoldoutHeaderGroup(r, expanded, content, style);
            EditorGUI.EndFoldoutHeaderGroup();

            if (EditorGUI.EndChangeCheck())
                RequestAutoResize();

            return newExpanded;
        }

        // Ask the OnGUI resize block to re-fit the window height to content on the next couple of Repaints
        private void RequestAutoResize()
        {
            _pendingResizeCountdown = 2;
            Repaint();
        }

        private float ApplyLabelDrag(Rect rect, float value, float min, float max, float sensitivity = LabelDragDefaultSensitivity)
        {
            if (!GUI.enabled) return value;
            int id = GUIUtility.GetControlID(FocusType.Passive, rect);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition))
            {
                GUIUtility.hotControl = id;
                _dragLabelStartVal = value;
                _dragLabelAcc = 0f;
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == id)
            {
                // Clamp the accumulator to the range so drags past the limit don't build up dead-zone
                _dragLabelAcc = Mathf.Clamp(_dragLabelAcc + e.delta.x * sensitivity, min - _dragLabelStartVal, max - _dragLabelStartVal);
                value = Mathf.Clamp(_dragLabelStartVal + _dragLabelAcc, min, max);
                GUI.changed = true;
                e.Use();
            }
            else if (e.type == EventType.MouseUp && GUIUtility.hotControl == id)
            {
                GUIUtility.hotControl = 0;
                e.Use();
            }
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.SlideArrow);
            return value;
        }

        // Knob widget textures - tunable consts live at the top of the file
        private static Texture2D _cachedKnobDisc;
        private static Texture2D _cachedKnobTick;
        private static Vector2[] _cachedKnobUnitArc;
        private static Vector3[] _knobBgArcBuffer;

        private static Vector2[] GetKnobUnitArc()
        {
            if (_cachedKnobUnitArc != null && _cachedKnobUnitArc.Length == KnobArcSegments) return _cachedKnobUnitArc;
            _cachedKnobUnitArc = new Vector2[KnobArcSegments];
            for (int i = 0; i < KnobArcSegments; i++)
            {
                float t = i / (float)(KnobArcSegments - 1);
                float ang = (KnobArcStartDeg + KnobArcSweepDeg * t) * Mathf.Deg2Rad;
                _cachedKnobUnitArc[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            }
            return _cachedKnobUnitArc;
        }

        // Orange disc whose alpha follows the falloff curve from centre to edge
        private Texture2D GetFalloffPreviewTexture()
        {
            int hash = ComputeCurveHash(brushFalloffCurve);
            if (_falloffPreviewTex != null && _falloffPreviewHash == hash) return _falloffPreviewTex;

            const int size = 64;
            if (_falloffPreviewTex == null)
            {
                _falloffPreviewTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
            }

            float half = size * 0.5f;
            float outer = half - KnobEdgeAntialiasPx;
            float aaWidth = KnobEdgeAntialiasPx;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half + 0.5f;
                    float dy = y - half + 0.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01(1f - dist / outer);
                    float falloff = Mathf.Clamp01(brushFalloffCurve.Evaluate(t));
                    float edge = Mathf.Clamp01((outer - dist) / aaWidth);
                    pixels[y * size + x] = new Color(AccentColour.r, AccentColour.g, AccentColour.b, falloff * edge * 0.75f);
                }
            _falloffPreviewTex.SetPixels(pixels);
            _falloffPreviewTex.Apply(false, false);
            _falloffPreviewHash = hash;
            return _falloffPreviewTex;
        }

        private static int ComputeCurveHash(AnimationCurve curve)
        {
            if (curve == null) return 0;
            Keyframe[] keys = curve.keys;
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + keys.Length;
                for (int i = 0; i < keys.Length; i++)
                {
                    Keyframe k = keys[i];
                    hash = hash * 31 + k.time.GetHashCode();
                    hash = hash * 31 + k.value.GetHashCode();
                    hash = hash * 31 + k.inTangent.GetHashCode();
                    hash = hash * 31 + k.outTangent.GetHashCode();
                    hash = hash * 31 + (int)k.weightedMode;
                }
                return hash;
            }
        }

        // Flat white filled disc with soft AA edge - tint at draw time
        private static Texture2D GetKnobDiscTexture()
        {
            if (_cachedKnobDisc != null) return _cachedKnobDisc;

            int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = size * 0.5f;
            float outer = half - KnobEdgeAntialiasPx;
            float aaWidth = 2f;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half + 0.5f;
                    float dy = y - half + 0.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((outer - dist) / aaWidth);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            _cachedKnobDisc = texture;
            return texture;
        }

        // Horizontal capsule for tick indicator - rounded ends, soft top and bottom
        private static Texture2D GetKnobTickTexture()
        {
            if (_cachedKnobTick != null) return _cachedKnobTick;
            int w = 64;
            int h = 12;
            Texture2D texture = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float halfH = h * 0.5f;
            float radius = halfH - 1f;
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f;
                    float py = y - halfH + 0.5f;
                    float cx = Mathf.Clamp(px, radius + 1f, w - 1f - radius);
                    float dx = px - cx;
                    float dist = Mathf.Sqrt(dx * dx + py * py);
                    float a = Mathf.Clamp01((radius - dist) / KnobEdgeAntialiasPx);
                    pixels[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            _cachedKnobTick = texture;
            return texture;
        }

        // Horizontal gradient slider with a vertical handle
        private float DrawColourSlider(Rect rect, float value, float min, float max, Texture2D background, bool alphaChecker, string tooltip)
        {
            if (rect.width < 4f || rect.height < 4f) return value;

            int id = GUIUtility.GetControlID(FocusType.Passive, rect);
            Event e = Event.current;

            if (GUI.enabled)
            {
                if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition))
                {
                    GUIUtility.hotControl = id;
                    GUI.FocusControl(null);
                    float pointerFraction = Mathf.Clamp01((e.mousePosition.x - rect.x) / Mathf.Max(1f, rect.width - 1f));
                    value = Mathf.Lerp(min, max, pointerFraction);
                    GUI.changed = true;
                    e.Use();
                }
                else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == id)
                {
                    float pointerFraction = Mathf.Clamp01((e.mousePosition.x - rect.x) / Mathf.Max(1f, rect.width - 1f));
                    value = Mathf.Lerp(min, max, pointerFraction);
                    GUI.changed = true;
                    e.Use();
                }
                else if (e.type == EventType.MouseUp && GUIUtility.hotControl == id)
                {
                    GUIUtility.hotControl = 0;
                    e.Use();
                }
                EditorGUIUtility.AddCursorRect(rect, MouseCursor.SlideArrow);
            }

            if (e.type == EventType.Repaint)
            {
                Rect snapped = SnapRectToPixel(rect);
                EditorGUI.DrawRect(snapped, Color.black);
                Rect inner = SnapRectToPixel(new Rect(snapped.x + 1f, snapped.y + 1f, snapped.width - 2f, snapped.height - 2f));

                if (alphaChecker)
                {
                    Texture2D grid = GetGridTex();
                    if (grid != null)
                    {
                        Rect uv = new Rect(0f, 0f, inner.width / SwatchCheckerTileSize, inner.height / SwatchCheckerTileSize);
                        GUI.DrawTextureWithTexCoords(inner, grid, uv);
                    }
                }

                if (background != null)
                    GUI.DrawTexture(inner, background, ScaleMode.StretchToFill, alphaChecker);

                // Handle indicator
                float normalised = max > min ? Mathf.Clamp01((value - min) / (max - min)) : 0f;
                float outerHandleWidth = ColourSliderHandleWidth + 2f;
                float minOuterX = inner.x - 1f;
                float maxOuterX = inner.xMax - outerHandleWidth + 1f;
                float outerHandleX = Mathf.Round(Mathf.Lerp(minOuterX, maxOuterX, normalised));
                Rect handleOuter = SnapRectToPixel(new Rect(outerHandleX, snapped.y, outerHandleWidth, snapped.height));
                Rect handleInner = SnapRectToPixel(new Rect(handleOuter.x + 1f, handleOuter.y + 1f, ColourSliderHandleWidth, handleOuter.height - 2f));
                EditorGUI.DrawRect(handleOuter, Color.black);
                EditorGUI.DrawRect(handleInner, Color.white);

                if (!GUI.enabled)
                    DrawDisabledOverlay(rect);
            }

            if (!string.IsNullOrEmpty(tooltip))
                GUI.Label(rect, new GUIContent("", tooltip));

            return Mathf.Clamp(value, min, max);
        }

        private float DrawKnob(Rect rect, float value, float min, float max, float defaultValue, float scrollStep, string tooltip, int precision = 3, int minFillSegments = 1)
        {
            if (rect.width < 4f || rect.height < 4f) return value;

            int id = GUIUtility.GetControlID(FocusType.Passive, rect);
            Event e = Event.current;

            if (GUI.enabled)
            {
                if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition))
                {
                    GUIUtility.hotControl = id;
                    GUI.FocusControl(null);
                    _knobDragStartValue = value;
                    _knobDragStartMouseY = e.mousePosition.y;
                    e.Use();
                }
                else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == id)
                {
                    float pixels = _knobDragStartMouseY - e.mousePosition.y;
                    float sensitivity = (max - min) / KnobDragPixelsPerRange;
                    float newValue = Mathf.Clamp(_knobDragStartValue + pixels * sensitivity, min, max);
                    value = (float)System.Math.Round(newValue, precision);
                    GUI.changed = true;
                    e.Use();
                }
                else if (e.type == EventType.MouseUp && GUIUtility.hotControl == id)
                {
                    GUIUtility.hotControl = 0;
                    e.Use();
                }
                else if (e.type == EventType.ScrollWheel && rect.Contains(e.mousePosition))
                {
                    float dir = e.delta.y > 0 ? -1f : 1f;
                    value = Mathf.Clamp((float)System.Math.Round(value + dir * scrollStep, precision), min, max);
                    GUI.changed = true;
                    e.Use();
                }
                else if (e.type == EventType.MouseDown && e.button == 2 && rect.Contains(e.mousePosition))
                {
                    value = Mathf.Clamp(defaultValue, min, max);
                    GUI.changed = true;
                    e.Use();
                }
                EditorGUIUtility.AddCursorRect(rect, MouseCursor.ResizeVertical);
            }

            if (!string.IsNullOrEmpty(tooltip))
                GUI.Label(rect, new GUIContent("", tooltip));

            if (e.type == EventType.Repaint)
            {
                Vector2 centre = rect.center;
                float radius = Mathf.Min(rect.width, rect.height) * 0.5f - 1f;

                Texture2D disc = GetKnobDiscTexture();
                Rect bodyRect = new Rect(centre.x - radius, centre.y - radius, radius * 2f, radius * 2f);
                Color prevCol = GUI.color;
                Color bodyCol = FieldBgColour;
                if (!GUI.enabled) bodyCol.a *= 0.45f;
                GUI.color = bodyCol;
                GUI.DrawTexture(bodyRect, disc, ScaleMode.StretchToFill, true);
                GUI.color = prevCol;

                float normalised = Mathf.InverseLerp(min, max, value);
                float arcRadius = radius + KnobArcSeparation;
                Color arcCol = AccentColour;
                Color arcBgCol = FieldBgColour;
                if (!GUI.enabled) { arcCol.a *= 0.4f; arcBgCol.a *= 0.4f; }

                Color prevHandles = Handles.color;
                Vector2[] unitArc = GetKnobUnitArc();
                int fillEnd = Mathf.Clamp(Mathf.CeilToInt(KnobArcSegments * normalised), 0, KnobArcSegments);
                if (minFillSegments > 0) fillEnd = Mathf.Max(fillEnd, Mathf.Min(minFillSegments, KnobArcSegments));

                if (_knobBgArcBuffer == null || _knobBgArcBuffer.Length != KnobArcSegments)
                    _knobBgArcBuffer = new Vector3[KnobArcSegments];
                for (int i = 0; i < KnobArcSegments; i++)
                {
                    Vector2 u = unitArc[i];
                    _knobBgArcBuffer[i] = new Vector3(centre.x + u.x * arcRadius, centre.y + u.y * arcRadius, 0f);
                }
                Handles.color = arcBgCol;
                Handles.DrawAAPolyLine(KnobArcThickness, _knobBgArcBuffer);

                if (fillEnd >= 2)
                {
                    Vector3[] arcPoints = new Vector3[fillEnd];
                    for (int i = 0; i < fillEnd; i++) arcPoints[i] = _knobBgArcBuffer[i];
                    Handles.color = arcCol;
                    Handles.DrawAAPolyLine(KnobArcThickness, arcPoints);
                }
                Handles.color = prevHandles;

                float tickAngle = KnobArcStartDeg + KnobArcSweepDeg * normalised;
                Matrix4x4 savedMatrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(tickAngle, centre);
                Color tickCol = KnobTickColour;
                if (!GUI.enabled) tickCol.a *= 0.5f;
                Texture2D tick = GetKnobTickTexture();
                GUI.color = tickCol;
                GUI.DrawTexture(new Rect(centre.x + KnobTickInnerRadius, centre.y - KnobTickThickness * 0.5f, KnobTickLength, KnobTickThickness), tick, ScaleMode.StretchToFill, true);
                GUI.color = prevCol;
                GUI.matrix = savedMatrix;
            }

            return value;
        }

        // Creates a GUIContent for a button with an icon, label and tooltip
        private const int IconButtonIconSize = 16;
        private static readonly Dictionary<string, Texture2D> _scaledIconCache = new Dictionary<string, Texture2D>();

        // Same as MakeIconButton but pulls the icon from PolyPaint's bundled textures instead of Unity's built-in icon set
        private const int BundledIconButtonIconSize = 32;
        private static GUIContent MakeBundledIconButton(string bundledFileNoExt, string label, string tooltip)
        {
            string key = "bundled:" + bundledFileNoExt + '\0' + label + '\0' + tooltip;
            if (_iconButtonContentCache.TryGetValue(key, out GUIContent cached)) return cached;

            Texture2D img = IconLoader.LoadBundledIconTinted(bundledFileNoExt);
            if (img != null)
                img = GetScaledIcon("bundled:" + bundledFileNoExt, img, BundledIconButtonIconSize);
            GUIContent content = new GUIContent(label, img, tooltip);
            _iconButtonContentCache[key] = content;
            return content;
        }

        private static GUIContent MakeIconButton(string iconName, string label, string tooltip)
        {
            string key = iconName + '\0' + label + '\0' + tooltip;
            if (_iconButtonContentCache.TryGetValue(key, out GUIContent cached)) return cached;

            GUIContent icon = EditorGUIUtility.IconContent(iconName);
            Texture2D img = icon != null ? icon.image as Texture2D : null;
            if (img != null)
                img = GetScaledIcon(iconName, img);
            GUIContent content = new GUIContent(label, img, tooltip);
            _iconButtonContentCache[key] = content;
            return content;
        }

        // Icon-only button GUIContent from a bundled PolyPaint texture
        private static GUIContent MakeBundledIconOnlyButton(string bundledFileNoExt, string tooltip)
        {
            string key = "bundledIconOnly:" + bundledFileNoExt + '\0' + tooltip;
            if (_iconButtonContentCache.TryGetValue(key, out GUIContent cached)) return cached;

            Texture2D img = IconLoader.LoadBundledIconTinted(bundledFileNoExt);
            if (img != null)
                img = GetScaledIcon("bundled:" + bundledFileNoExt, img);
            GUIContent content = img != null ? new GUIContent(img, tooltip) : new GUIContent("?", tooltip);
            _iconButtonContentCache[key] = content;
            return content;
        }

        private static Texture2D GetScaledIcon(string iconName, Texture2D source) => GetScaledIcon(iconName, source, IconButtonIconSize);

        // Scale icon to `size` and cache - keeps small buttons crisp
        private static Texture2D GetScaledIcon(string iconName, Texture2D source, int size)
        {
            if (source.width == size && source.height == size) return source;

            string cacheKey = iconName + "@" + size;
            if (_scaledIconCache.TryGetValue(cacheKey, out Texture2D cached)) return cached;

            RenderTexture renderTexture = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture prev = RenderTexture.active;
            Texture2D scaled = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(source, renderTexture);
                RenderTexture.active = renderTexture;
                scaled.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                scaled.Apply();
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(renderTexture);
            }

            _scaledIconCache[cacheKey] = scaled;
            return scaled;
        }


        // Swatches
        private void DrawSwatches(float availableWidth)
        {
            if (!_swatchesLoaded)
                LoadSwatches();

            // Cache the width from Repaint since Layout can report a stale one
            if (Event.current.type == EventType.Repaint && availableWidth > 0f && Mathf.Abs(_swatchesRealWidth - availableWidth) > 0.5f)
                _swatchesRealWidth = availableWidth;
            float effectiveWidth = _swatchesRealWidth > 0f ? _swatchesRealWidth : availableWidth;

            // Fit a target number of swatches per row, scaling swatch size to the window width
            int cols = SwatchTargetColumns;
            float rawSize = (effectiveWidth - (cols - 1) * SwatchGap) / cols;
            float swatchSize;
            if (rawSize < SwatchMinSize)
            {
                swatchSize = SwatchMinSize;
                cols = Mathf.Max(1, Mathf.FloorToInt((effectiveWidth + SwatchGap) / (swatchSize + SwatchGap)));
            }
            else
                swatchSize = Mathf.Min(rawSize, SwatchMaxSize);

            int total = _swatches.Count + 1; // +1 for the add button
            int rows = Mathf.CeilToInt((float)total / cols);

            // Calculate total height needed
            float gridHeight = rows * (swatchSize + SwatchGap) - SwatchGap;
            Rect containerRect = GUILayoutUtility.GetRect(0f, gridHeight, GUILayout.MinWidth(0), GUILayout.ExpandWidth(true));

            int removeAt = -1;
            float gridStartX = containerRect.x;
            float gridStartY = containerRect.y;

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < cols; column++)
                {
                    int index = row * cols + column;
                    if (index >= total) break;

                    Rect rect = new Rect(gridStartX + column * (swatchSize + SwatchGap), gridStartY + row * (swatchSize + SwatchGap), swatchSize, swatchSize);

                    if (index == _swatches.Count)
                    {
                        Rect addButtonRect = SnapRectToPixel(rect);
                        EditorGUI.DrawRect(addButtonRect, new Color(0f, 0f, 0f, 0.4f));

                        GUIContent addContent = new GUIContent("", "Add the current brush colour as a swatch.");
                        if (GUI.Button(rect, addContent, GUIStyle.none))
                        {
                            _swatches.Add(paintColour);
                            SaveSwatches();
                            RequestAutoResize();
                        }

                        if (Event.current.type == EventType.Repaint)
                        {
                            Texture2D plusIcon = EditorGUIUtility.IconContent("Toolbar Plus").image as Texture2D;
                            if (plusIcon != null)
                                GUI.DrawTexture(new Rect(addButtonRect.center.x - 8f, addButtonRect.center.y - 8f, 16f, 16f), plusIcon);
                        }

                        if (addButtonRect.Contains(Event.current.mousePosition))
                            EditorGUIUtility.AddCursorRect(rect, MouseCursor.Link);

                        continue;
                    }

                    Rect swatchRect = SnapRectToPixel(rect);
                    EditorGUI.DrawRect(swatchRect, new Color(0f, 0f, 0f, 0.4f));

                    // Full hue underneath, translucent checker overlaid so alpha reads at a glance without hiding the colour
                    float colourHeight = swatchRect.height - 4f - SwatchAlphaStripHeight;
                    Rect colourRect = SnapRectToPixel(new Rect(swatchRect.x + 1f, swatchRect.y + 1f, swatchRect.width - 2f, colourHeight));
                    Color opaqueColour = _swatches[index];
                    opaqueColour.a = 1f;
                    EditorGUI.DrawRect(colourRect, opaqueColour);
                    if (_swatches[index].a < 1f && Event.current.type == EventType.Repaint)
                    {
                        Texture2D grid = GetGridTex();
                        if (grid != null)
                        {
                            Rect uv = new Rect(0f, 0f, colourRect.width / SwatchCheckerTileSize, colourRect.height / SwatchCheckerTileSize);
                            Color prevGuiColour = GUI.color;
                            GUI.color = new Color(1f, 1f, 1f, (1f - _swatches[index].a) * 0.5f);
                            GUI.DrawTextureWithTexCoords(colourRect, grid, uv);
                            GUI.color = prevGuiColour;
                        }
                    }

                    // 1px black + 1px white divider above the alpha strip so it stays visible against any paint colour
                    float dividerY = swatchRect.y + 1f + colourHeight;
                    EditorGUI.DrawRect(SnapRectToPixel(new Rect(swatchRect.x + 1f, dividerY, swatchRect.width - 2f, 1f)), Color.black);
                    EditorGUI.DrawRect(SnapRectToPixel(new Rect(swatchRect.x + 1f, dividerY + 1f, swatchRect.width - 2f, 1f)), Color.white);

                    float stripY = dividerY + 2f;
                    float stripW = swatchRect.width - 2f;
                    float alphaW = stripW * _swatches[index].a;
                    EditorGUI.DrawRect(SnapRectToPixel(new Rect(swatchRect.x + 1f, stripY, stripW, SwatchAlphaStripHeight)), Color.black);
                    if (alphaW > 0f)
                        EditorGUI.DrawRect(SnapRectToPixel(new Rect(swatchRect.x + 1f, stripY, alphaW, SwatchAlphaStripHeight)), Color.white);

                    DrawDisabledOverlay(rect);

                    if (GUI.enabled && Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
                    {
                        if (Event.current.button == 0)
                        {
                            RecordWindowUndo(UndoNamePaintColour);
                            paintColour = _swatches[index];
                            Repaint();
                        }
                        else if (Event.current.button == 1)
                            removeAt = index;

                        Event.current.Use();
                    }

                    // If the mouse is moving or the UI is repainting, check if it's hovering over this swatch and update hover state
                    if (Event.current.type == EventType.Repaint || Event.current.type == EventType.MouseMove)
                    {
                        if (GUI.enabled && rect.Contains(Event.current.mousePosition))
                        {
                            if (_hoveredSwatchIndex != index)
                            {
                                _hoveredSwatchIndex = index;
                                _hoveredSwatchRect = rect;
                                Repaint();
                            }
                        }
                        else if (_hoveredSwatchIndex == index)
                        {
                            _hoveredSwatchIndex = -1;
                            Repaint();
                        }
                    }
                }
            }

            if (removeAt >= 0)
            {
                _swatches.RemoveAt(removeAt);
                SaveSwatches();
                RequestAutoResize();
            }
        }

        // Drawn after all other sections so it overlays the Actions section below the swatches
        private void DrawSwatchTooltipOverlay()
        {
            if (_hoveredSwatchIndex < 0 || _hoveredSwatchIndex >= _swatches.Count) return;
            if (Event.current.type != EventType.Repaint) return;
            DrawColourValuesTooltip(_hoveredSwatchRect, _swatches[_hoveredSwatchIndex]);
        }

        private void DrawPaintSwatchTooltipOverlay()
        {
            if (_hoveredPaintSwatchSlot < 0) return;
            if (Event.current.type != EventType.Repaint) return;
            DrawColourValuesTooltip(_hoveredPaintSwatchRect, _hoveredPaintSwatchColour);
        }

        // Easter egg: record a channel click and check for the trigger sequence
        private void PushEasterEggChannel(byte code)
        {
            if (_easterEggStart > 0) return;

            double now = EditorApplication.timeSinceStartup;
            if (_easterEggLastClickTime > 0 && now - _easterEggLastClickTime > EasterEggClickTimeout)
                _easterEggBuffer.Clear();
            _easterEggLastClickTime = now;

            _easterEggBuffer.Add(code);
            while (_easterEggBuffer.Count > 0 && !IsEasterEggPrefix())
                _easterEggBuffer.RemoveAt(0);

            if (_easterEggBuffer.Count == _easterEggSequence.Length)
            {
                _easterEggStart = now;
                _easterEggBuffer.Clear();
                Repaint();
            }
        }

        private bool IsEasterEggPrefix()
        {
            if (_easterEggBuffer.Count > _easterEggSequence.Length) return false;
            for (int i = 0; i < _easterEggBuffer.Count; i++)
                if (_easterEggBuffer[i] != _easterEggSequence[i]) return false;
            return true;
        }

        // Centred flipbook overlay played once after the trigger sequence
        private void DrawEasterEggOverlay()
        {
            if (_easterEggStart <= 0) return;
            if (Event.current.type != EventType.Repaint) return;

            if (_easterEggSheet == null)
                _easterEggSheet = IconLoader.LoadBundledTexture("PolyPaint_Icon_Spritesheet");
            if (_easterEggSheet == null) return;

            float elapsed = (float)(EditorApplication.timeSinceStartup - _easterEggStart);
            int frame = Mathf.FloorToInt(elapsed * EasterEggFps) % EasterEggFrameCount;
            int column = frame % EasterEggCols;
            int row = frame / EasterEggCols;

            // Sheet reads top to bottom, GUI UV origin is bottom left
            float uvW = 1f / EasterEggCols;
            float uvH = 1f / EasterEggRows;
            Rect uv = new Rect(column * uvW, 1f - (row + 1) * uvH, uvW, uvH);

            // Fade in over the first 0.2s, fade out over the final 0.4s
            float fadeIn = Mathf.Clamp01(elapsed / 0.2f);
            float fadeOut = Mathf.Clamp01((EasterEggDuration - elapsed) / 0.4f);
            float alpha = Mathf.Min(fadeIn, fadeOut);

            Rect rect = new Rect(
                (position.width - EasterEggSize) * 0.5f,
                (position.height - EasterEggSize) * 0.5f,
                EasterEggSize,
                EasterEggSize);

            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTextureWithTexCoords(rect, _easterEggSheet, uv, true);
            GUI.color = prev;
        }

        // Small RGBA popup drawn below the anchor rect
        private void DrawColourValuesTooltip(Rect anchorRect, Color colour)
        {
            string redString = colour.r.ToString("F2");
            string greenString = colour.g.ToString("F2");
            string blueString = colour.b.ToString("F2");
            string alphaString = colour.a.ToString("F2");

            // Copy of EditorStyles.label so textColor can be set per channel. GUI.contentColor multiplies with the style's own text colour, so it fails against the near-black label text in light skin
            GUIStyle labelStyle = new GUIStyle(EditorStyles.label);
            float numberWidth = 28f;
            float numberHeight = EditorGUIUtility.singleLineHeight;
            float padding = 4f;
            float labelGap = 4f;
            float popupWidth = padding + numberWidth * 4 + labelGap * 3 + padding;
            float popupHeight = numberHeight + padding * 2;

            // Position below the swatch, clamped to window
            float popupX = Mathf.Clamp(anchorRect.x, 4f, EditorGUIUtility.currentViewWidth - popupWidth - 4f);
            float popupY = anchorRect.yMax + 2f;
            Rect popup = new Rect(popupX, popupY, popupWidth, popupHeight);

            EditorGUI.DrawRect(new Rect(popup.x - 1, popup.y - 1, popup.width + 2, popup.height + 2), PopupBorderColour);
            EditorGUI.DrawRect(popup, PopupBgColour);

            float labelStartX = popup.x + padding;
            float labelStartY = popup.y + padding;

            string[] values = { redString, greenString, blueString, alphaString };

            Color[] channelCols = ChannelColours;
            for (int i = 0; i < 4; i++)
            {
                labelStyle.normal.textColor = channelCols[i];
                GUI.Label(new Rect(labelStartX + i * (numberWidth + labelGap), labelStartY, numberWidth, numberHeight), values[i], labelStyle);
            }
        }


        // Load and save swatches to EditorPrefs. If no swatches are saved populate with basic defaults
        private void LoadSwatches()
        {
            _swatches.Clear();
            string raw = EditorPrefs.GetString(SwatchPrefsKey, "");

            if (!string.IsNullOrEmpty(raw))
            {
                foreach (string part in raw.Split(','))
                    if (ColorUtility.TryParseHtmlString("#" + part.Trim(), out Color c))
                        _swatches.Add(c);
            }
            else
                ResetSwatchesToDefaults();
            _swatchesLoaded = true;
        }

        private void SaveSwatches()
        {
            var parts = new List<string>();
            foreach (Color swatch in _swatches) parts.Add(ColorUtility.ToHtmlStringRGBA(swatch));
            EditorPrefs.SetString(SwatchPrefsKey, string.Join(",", parts));
        }

        // Locates the open PolyPaint window so a static [Shortcut] method can call into it
        private static Window FindOpenWindow()
        {
            Window[] windows = Resources.FindObjectsOfTypeAll<Window>();
            return windows.Length > 0 ? windows[0] : null;
        }

        // Gate for whether a shortcut should fire - blocks play mode, tool off, no target, or an active modal state
        private static bool CanRunShortcut(Window w)
        {
            if (w == null) return false;
            if (IsBlockedByPlayMode) return false;
            if (!w.toolEnabled) return false;
            if (!w.HasTargets()) return false;
            if (w.AnyEyedropperActive()) return false;
            if (w.AnySelectionModeActive()) return false;
            return true;
        }

        private static void RunShortcut(System.Action<Window> action)
        {
            Window w = FindOpenWindow();
            if (!CanRunShortcut(w)) return;
            action(w);
            w.Repaint();
            SceneView.RepaintAll();
        }

        // Shortcut handlers, all scoped to SceneView
        [Shortcut(ShortcutToggleTool, typeof(SceneView), KeyCode.Backspace, ShortcutModifiers.Shift)]
        static void Shortcut_ToggleTool()
        {
            // Bypass CanRunShortcut so this works whether the tool is currently on or off
            Window w = FindOpenWindow();
            if (w == null || IsBlockedByPlayMode) return;
            w.ToggleToolEnabled();
        }

        [Shortcut(ShortcutBrushSizeDecrease, typeof(SceneView), KeyCode.LeftBracket)]
        static void Shortcut_BrushSizeDecrease() => RunShortcut(w => w.brushSize = Mathf.Clamp(w.brushSize - BrushSizeStep, BrushSizeMin, BrushSizeMax));

        [Shortcut(ShortcutBrushSizeIncrease, typeof(SceneView), KeyCode.RightBracket)]
        static void Shortcut_BrushSizeIncrease() => RunShortcut(w => w.brushSize = Mathf.Clamp(w.brushSize + BrushSizeStep, BrushSizeMin, BrushSizeMax));

        [Shortcut(ShortcutModeVertexColour, typeof(SceneView), KeyCode.F1)]
        static void Shortcut_ModeVertexColour() => RunShortcut(w => w.SwitchBrushMode(BrushMode.VertexColour));

        [Shortcut(ShortcutModeNormals, typeof(SceneView), KeyCode.F2)]
        static void Shortcut_ModeNormals() => RunShortcut(w => w.SwitchBrushMode(BrushMode.Normals));

        [Shortcut(ShortcutTargetVertex, typeof(SceneView), KeyCode.V, ShortcutModifiers.Action)]
        static void Shortcut_TargetVertex() => RunShortcut(w => w.SetBrushTarget(BrushTarget.Vertex));

        [Shortcut(ShortcutTargetEdge, typeof(SceneView), KeyCode.E, ShortcutModifiers.Action)]
        static void Shortcut_TargetEdge() => RunShortcut(w => w.SetBrushTarget(BrushTarget.Edge));

        [Shortcut(ShortcutTargetFace, typeof(SceneView), KeyCode.F, ShortcutModifiers.Action)]
        static void Shortcut_TargetFace() => RunShortcut(w => w.SetBrushTarget(BrushTarget.Face));

        [Shortcut(ShortcutToggleIsolated, typeof(SceneView), KeyCode.I, ShortcutModifiers.Shift)]
        static void Shortcut_ToggleIsolated() => RunShortcut(w => w.ToggleIsolated());

        [Shortcut(ShortcutToggleWireframe, typeof(SceneView), KeyCode.W, ShortcutModifiers.Shift)]
        static void Shortcut_ToggleWireframe() => RunShortcut(w => w.ToggleWireframe());

        [Shortcut(ShortcutToggleVertexCloud, typeof(SceneView), KeyCode.C, ShortcutModifiers.Shift)]
        static void Shortcut_ToggleVertexCloud() => RunShortcut(w => w.ToggleVertexCloud());

        // X swaps the paint's alt mode - FG/BG in Vertex Colour, Smooth/Hard in Normals
        [Shortcut(ShortcutSwapPaintAltMode, typeof(SceneView), KeyCode.X)]
        static void Shortcut_SwapPaintAltMode() => RunShortcut(w =>
        {
            if (w.brushMode == BrushMode.Normals) w.SwapNormalShading();
            else w.SwapPaintColours();
        });

        [Shortcut(ShortcutToggleDebugMaterial, typeof(SceneView), KeyCode.M, ShortcutModifiers.Shift)]
        static void Shortcut_ToggleDebugMaterial() => RunShortcut(w => w.ToggleDebugMaterial());

        [Shortcut(ShortcutToggleBrushInfo, typeof(SceneView), KeyCode.B, ShortcutModifiers.Shift)]
        static void Shortcut_ToggleBrushInfo() => RunShortcut(w => w.ToggleBrushInfo());

        [Shortcut(ShortcutBrushEyedropper, typeof(SceneView), KeyCode.E, ShortcutModifiers.Shift)]
        static void Shortcut_BrushEyedropper()
        {
            // Bypass CanRunShortcut so E can also toggle the eyedropper off while it's active
            Window w = FindOpenWindow();
            if (w == null || IsBlockedByPlayMode || !w.toolEnabled || !w.HasTargets()) return;
            if (w.AnySelectionModeActive()) return;
            if (w.brushMode != BrushMode.VertexColour) return;
            w.SetEyedropperActive(ref w.eyedropperMode, !w.eyedropperMode);
            w.Repaint();
            SceneView.RepaintAll();
        }

        private void SwapPaintColours()
        {
            RecordWindowUndo(UndoNameSwapPaintColours);
            (paintColour, secondaryPaintColour) = (secondaryPaintColour, paintColour);
            Repaint();
            SceneView.RepaintAll();
        }

        private void SwapNormalShading()
        {
            RecordWindowUndo(UndoNameShading);
            normalShadingMode = normalShadingMode == NormalShadingMode.Smooth ? NormalShadingMode.Hard : NormalShadingMode.Smooth;
            Repaint();
            SceneView.RepaintAll();
        }

        // Shared toggles - keep the shortcut path and the checkbox path in sync
        private void ToggleWireframe()
        {
            RecordWindowUndo(UndoNameToggleWireframe);
            showWireframe = !showWireframe;
            ApplyWireframeMode();
        }

        private void ToggleVertexCloud()
        {
            RecordWindowUndo(UndoNameToggleVertexCloud);
            showVertexCloud = !showVertexCloud;
            if (showVertexCloud)
                InvalidateDotCache();
        }

        // Shared isolate toggle - keeps the shortcut path and the checkbox path in sync
        private void ToggleIsolated() => SetIsolatedActive(!SceneVisibilityManager.instance.IsCurrentStageIsolated());

        // Refresh window UI when isolation is toggled from outside PolyPaint (native Shift+H, isolation overlay)
        private void OnSceneVisibilityChanged() => Repaint();

        private void ToggleDebugMaterial()
        {
            if (_debugMaterialActive)
                RestoreOriginalMaterials();
            else
                ApplyDebugMaterial();
        }

        private void ToggleBrushInfo()
        {
            RecordWindowUndo(UndoNameToggleBrushInfo);
            showBrushInfo = !showBrushInfo;
            SceneView.RepaintAll();
        }

        // Shared shared-verts switch - keeps the shortcut path and the UI path in sync
        private void SetMergeSharedVerts(bool merge)
        {
            if (mergeSharedVerts == merge) return;
            RecordWindowUndo(UndoNameSharedVerts);
            mergeSharedVerts = merge;
            InvalidateDotCache();
        }

        // Shared paint-mode switch - keeps the shortcut path and the toggle-button path in sync
        private void SwitchBrushMode(BrushMode target)
        {
            if (brushMode == target) return;
            RecordWindowUndo(UndoNameBrushMode);
            brushMode = target;
            InvalidateDotCache();
            RefreshDebugMaterialForMode();
            RequestAutoResize();
            RefreshSceneCursorImmediate();
        }

        // Shared brush-target switch - keeps the shortcut path and the button path in sync
        private void SetBrushTarget(BrushTarget target)
        {
            if (brushTarget == target) return;
            RecordWindowUndo(UndoNameBrushTarget);
            brushTarget = target;
        }

        // Returns the live binding for a shortcut as a compact display string like "W" or "Ctrl+W"
        internal static string FormatShortcutBinding(string shortcutId)
        {
            try
            {
                ShortcutBinding binding = ShortcutManager.instance.GetShortcutBinding(shortcutId);
                KeyCombination combo = binding.keyCombinationSequence.FirstOrDefault();
                return combo.keyCode == KeyCode.None ? "" : combo.ToString();
            }
            catch
            {
                return "";
            }
        }

        // Tooltip with title (and optional binding) on the first line, description underneath
        internal static string BuildShortcutTooltip(string title, string desc, params string[] shortcutIds)
        {
            string bindings = string.Join(", ", shortcutIds.Select(FormatShortcutBinding).Where(b => !string.IsNullOrEmpty(b)));
            return string.IsNullOrEmpty(bindings) ? $"{title}:\n{desc}" : $"{title} ({bindings}):\n{desc}";
        }

        // Main control label style - Unity miniLabel, normal weight, left-aligned
        private static GUIStyle _cachedMainLabelStyle;
        private static GUIStyle GetMainLabelStyle()
        {
            if (_cachedMainLabelStyle != null) return _cachedMainLabelStyle;
            _cachedMainLabelStyle = new GUIStyle(EditorStyles.miniLabel);
            _cachedMainLabelStyle.alignment = TextAnchor.MiddleLeft;
            _cachedMainLabelStyle.fontStyle = FontStyle.Normal;
            return _cachedMainLabelStyle;
        }

        // Centred variant of the main label style, used for group labels beneath button rows
        private static GUIStyle _cachedMainLabelCentredStyle;
        private static GUIStyle GetMainLabelCentredStyle()
        {
            if (_cachedMainLabelCentredStyle != null) return _cachedMainLabelCentredStyle;
            _cachedMainLabelCentredStyle = new GUIStyle(GetMainLabelStyle());
            _cachedMainLabelCentredStyle.alignment = TextAnchor.MiddleCenter;
            return _cachedMainLabelCentredStyle;
        }

        // Italic, word-wrapped variant of the main label style, used for short flavour hints beneath fields
        private static GUIStyle _cachedFlavourLabelStyle;
        private static GUIStyle GetFlavourLabelStyle()
        {
            if (_cachedFlavourLabelStyle != null) return _cachedFlavourLabelStyle;
            _cachedFlavourLabelStyle = new GUIStyle(GetMainLabelStyle());
            _cachedFlavourLabelStyle.wordWrap = true;
            _cachedFlavourLabelStyle.fontStyle = FontStyle.Italic;
            return _cachedFlavourLabelStyle;
        }

        // Centred variant of the flavour label style, used for legend captions
        private static GUIStyle _cachedFlavourLabelCentredStyle;
        private static GUIStyle GetFlavourLabelCentredStyle()
        {
            if (_cachedFlavourLabelCentredStyle != null) return _cachedFlavourLabelCentredStyle;
            _cachedFlavourLabelCentredStyle = new GUIStyle(GetFlavourLabelStyle());
            _cachedFlavourLabelCentredStyle.alignment = TextAnchor.MiddleCenter;
            return _cachedFlavourLabelCentredStyle;
        }

        private void ResetSwatchesToDefaults()
        {
            _swatches.Clear();
            _swatches.Add(new Color(1f, 0f, 0f, 1f)); // red
            _swatches.Add(new Color(0f, 1f, 0f, 1f)); // green
            _swatches.Add(new Color(0f, 0f, 1f, 1f)); // blue
            _swatches.Add(new Color(1f, 1f, 1f, 1f)); // white
            _swatches.Add(new Color(0f, 0f, 0f, 1f)); // black
            _swatches.Add(new Color(1f, 1f, 1f, 0f)); // white at 0% alpha
            _swatches.Add(new Color(0f, 0f, 0f, 0f)); // black at 0% alpha
            SaveSwatches();
            RequestAutoResize();
        }

        private void LoadSwatchesFromImage()
        {
            const int MaxFileSizeBytes = 1024 * 1024; // 1MB
            const int MaxColours = 32;

            // Open file browser
            string filePath = EditorUtility.OpenFilePanel("Import Swatches", "", "png,jpg,jpeg");
            if (string.IsNullOrEmpty(filePath)) return;

            // Check file size
            var fileInfo = new System.IO.FileInfo(filePath);
            if (fileInfo.Length > MaxFileSizeBytes)
            {
                EditorUtility.DisplayDialog("File Too Large", $"Image file must be under 1MB.", "OK");
                return;
            }

            // Load image
            byte[] fileData = System.IO.File.ReadAllBytes(filePath);
            Texture2D tempTexture = new Texture2D(2, 2);
            if (!tempTexture.LoadImage(fileData))
            {
                EditorUtility.DisplayDialog("Invalid Image", "Could not load image file. Make sure it's a valid PNG or JPG.", "OK");
                Object.DestroyImmediate(tempTexture);
                return;
            }

            // Check resolution
            if (tempTexture.width > 64 || tempTexture.height > 64)
            {
                EditorUtility.DisplayDialog("Image Too Large", $"Image resolution must be 64x64 or smaller.", "OK");
                Object.DestroyImmediate(tempTexture);
                return;
            }

            // Extract colours (first 32 unique, drop matches rounded to 2 decimal places)
            Color[] pixels = tempTexture.GetPixels();
            var extractedColours = new List<Color>();
            var colourHashSet = new System.Collections.Generic.HashSet<string>();

            foreach (Color pixel in pixels)
            {
                if (extractedColours.Count >= MaxColours) break;

                // Round to 2 decimal places for comparison
                float roundedR = (float)System.Math.Round(pixel.r, 2);
                float roundedG = (float)System.Math.Round(pixel.g, 2);
                float roundedB = (float)System.Math.Round(pixel.b, 2);
                float roundedA = (float)System.Math.Round(pixel.a, 2);
                string colourHash = $"{roundedR:F2}{roundedG:F2}{roundedB:F2}{roundedA:F2}";

                if (colourHashSet.Add(colourHash))
                    extractedColours.Add(pixel);
            }

            Object.DestroyImmediate(tempTexture);

            // Show dialog with options
            int dialogResult = EditorUtility.DisplayDialogComplex(
                "Load Swatches",
                $"Found {extractedColours.Count} unique colours in image.\n\nAppend to existing swatches or replace them?",
                "Append",
                "Cancel",
                "Replace"
            );

            if (dialogResult == 1) // Cancel
                return;

            if (dialogResult == 2) // Replace
                _swatches.Clear();

            _swatches.AddRange(extractedColours);
            SaveSwatches();
            RequestAutoResize();
        }




        // SCENE VIEWPORT INTERACTION
        private void OnSceneGUI(SceneView sceneView)
        {
            RefreshProSkinCache();
            RefreshTargets();

            Event e = Event.current;

            if (IsBlockedByPlayMode || !toolEnabled || !HasTargets())
            {
                _hasHover = false;
                _isPainting = false;
                ClearSceneCursor();
                return;
            }

            // Claim the SceneView default control so Unity's built-in picker never selects while our tool owns input
            if (e.type == EventType.Layout)
                HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

            // Cancel eyedropper with Escape key
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && AnyEyedropperActive())
            {
                CancelAllEyedroppers();
                Repaint();
                SceneView.RepaintAll();
                e.Use();
                return;
            }

            // Cancel selection mode with Escape - also cancels any in-progress drag without committing
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && AnySelectionModeActive())
            {
                CancelSelectionModes();
                Repaint();
                SceneView.RepaintAll();
                e.Use();
                return;
            }

            // Track camera movement on every Repaint by diffing the camera transform
            if (e.type == EventType.Repaint && sceneView.camera != null)
            {
                Vector3 cameraPos = sceneView.camera.transform.position;
                Quaternion cameraRot = sceneView.camera.transform.rotation;

                bool anyMovement = Vector3.Distance(cameraPos, _overlaySuppressCamPos) > CameraMovementAnyPosition || Quaternion.Angle(cameraRot, _overlaySuppressCamRot) > CameraMovementAnyRotation;
                bool significantMovement = Vector3.Distance(cameraPos, _overlaySuppressCamPos) > CameraMovementSignificantPosition || Quaternion.Angle(cameraRot, _overlaySuppressCamRot) > CameraMovementSignificantRotation;

                _overlaySuppressCamPos = cameraPos;
                _overlaySuppressCamRot = cameraRot;

                if (anyMovement)
                    _guiPosCacheDirty = true;
                if (significantMovement)
                    _cameraMovedTime = EditorApplication.timeSinceStartup;
            }

            // Track cursor in / out of the viewport via enter+leave events - EditorWindow.mouseOverWindow alone can be stale on the first Repaint after re-entering, leaving the HUD hidden until the cursor leaves and returns
            if (e.type == EventType.MouseLeaveWindow) _cursorInSceneView = false;
            else if (e.type == EventType.MouseEnterWindow) _cursorInSceneView = true;
            else if (e.isMouse) _cursorInSceneView = true;
            else if (EditorWindow.mouseOverWindow == sceneView) _cursorInSceneView = true;

            // Treat hovering our own overlay toolbar the same as being outside the SceneView - suppresses paint input, brush disc, brush info, and the OS cursor override
            bool mouseInSceneView = _cursorInSceneView && UnityEditorInternal.InternalEditorUtility.isApplicationActive && !OverlayHover.PointerInside;
            if (!mouseInSceneView)
                _hasHover = false;

            // Nudge a repaint on enter+leave so the HUD updates without waiting for a mouse move
            if (e.type == EventType.MouseEnterWindow || e.type == EventType.MouseLeaveWindow)
                sceneView.Repaint();

            bool anyEyedropperActive = AnyEyedropperActive();
            bool cameraSuppressed = IsCameraMoving();

            // OS-cursor override, only while inside the SceneView
            if (mouseInSceneView)
                ApplySceneCursor(sceneView, GetDesiredCursor());
            else
                ClearSceneCursor();

            // Repaint on every mouse move to keep the brush disc glued to the cursor
            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag)
                sceneView.Repaint();

            bool anySelectionActive = AnySelectionModeActive();

            // Main viewport UI drawing
            if (e.type == EventType.Repaint)
            {
                // Dots first so the brush disc and info overlay draw on top of them
                if (!cameraSuppressed)
                    DrawBrushOverlay(e.mousePosition);

                // Brush disc / eyedropper cursor
                if (mouseInSceneView)
                {
                    if (!anyEyedropperActive && !anySelectionActive)
                        DrawBrushDisc(e.mousePosition);
                    // eyedropper cursor is applied to the OS pointer via ApplyEyedropperCursor below - no overlay to draw
                }

                // Brush info overlay drawn last so it sits on top of all dot/overlay geometry
                if (mouseInSceneView && !anyEyedropperActive && !anySelectionActive && showBrushInfo)
                    DrawBrushInfoOverlay(e.mousePosition);

                // Marquee rect / lasso polyline preview during a drag
                if (anySelectionActive)
                    DrawSelectionDragOverlay();

                // Eyedropper hint banner pinned to bottom-centre of the SceneView
                if (anyEyedropperActive)
                    DrawSceneViewBottomHint(sceneView, "Eyedropper: select a colour in the Scene viewport to sample its colour. Esc or RMB to cancel.");
                else if (anySelectionActive)
                    DrawSceneViewBottomHint(sceneView, (marqueeMode ? "Marquee" : "Lasso") + " select: drag to build a paint mask. Shift adds, Ctrl subtracts. Esc / RMB to finish.");
            }

            // Alt held = camera orbit - track LMB down to swallow the release
            if (e.alt)
            {
                if (e.type == EventType.MouseDown && e.button == 0)
                    _altMouseDownActive = true;
                // Also clear on LMB release while alt is still held
                if (e.type == EventType.MouseUp && e.button == 0)
                    _altMouseDownActive = false;

                return;
            }

            // LMB was pressed while alt was held - skip our paint logic until mouse up
            if (_altMouseDownActive)
            {
                if (e.type == EventType.MouseUp && e.button == 0)
                {
                    _altMouseDownActive = false;
                    _isPainting = false;
                }

                return;
            }

            // Camera moving in non-realtime: suppress hover + paint, swallow MouseDown so Unity doesn't select objects
            if (cameraSuppressed)
            {
                _hasHover = false;
                if (e.type == EventType.MouseDown && e.button == 0)
                    e.Use();

                return;
            }

            // Mouse outside viewport (e.g. hovering a floating panel): skip hover and input but keep vertex cloud visible
            if (!mouseInSceneView) return;

            // Update hover on mouse events and Repaint
            _lastMousePos = e.mousePosition;
            if (e.isMouse || e.type == EventType.Repaint)
                UpdateHover(e.mousePosition);

            // Eyedropper input
            if (anyEyedropperActive)
            {
                if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
                {
                    // Flip mode off + call StopEyedropper before recording so undo only touches the sampled colour, not the transient tool mode
                    bool hasSample = GetNearestScreenColour(e.mousePosition, out Color sampledColour);

                    if (targetColourEyedropperMode)
                    {
                        targetColourEyedropperMode = false;
                        StopEyedropper();
                        if (hasSample)
                        {
                            RecordWindowUndo(UndoNameColourOpTarget);
                            targetColour = sampledColour;
                        }
                    }
                    else if (swapColourEyedropperMode)
                    {
                        swapColourEyedropperMode = false;
                        StopEyedropper();
                        if (hasSample)
                        {
                            RecordWindowUndo(UndoNameColourOpSwap);
                            swapColour = sampledColour;
                        }
                    }
                    else
                    {
                        eyedropperMode = false;
                        StopEyedropper();
                        if (hasSample)
                        {
                            RecordWindowUndo(UndoNamePaintColour);
                            paintColour = sampledColour;
                        }
                    }

                    _justEyedropped = true;
                    _isPainting = false;
                    RefreshSceneCursorImmediate();
                    Repaint();
                    SceneView.RepaintAll();
                    e.Use();
                    return;
                }

                if ((e.type == EventType.MouseDrag || e.type == EventType.MouseUp) && e.button == 0)
                {
                    e.Use();
                    return;
                }

                // Right-click cancels the eyedropper
                if ((e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.ContextClick) && e.button == 1)
                {
                    CancelAllEyedroppers();
                    Repaint();
                    SceneView.RepaintAll();
                    e.Use();
                    return;
                }
                return;
            }

            // Selection mode input (marquee / lasso) - fully replaces paint input while active
            if (AnySelectionModeActive())
            {
                HandleSelectionDrag(e, sceneView);
                return;
            }

            // Paint input
            if (!_hasHover)
            {
                if (e.type == EventType.MouseUp && e.button == 0)
                {
                    _isPainting = false;
                    _justEyedropped = false;
                    FinaliseUndo();
                }
                return;
            }

            // A real viewport click focuses SceneView first - if it isn't focused, this is bleed-through from a closing popup
            bool sceneViewFocused = focusedWindow == sceneView;

            if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
            {
                if (!sceneViewFocused)
                {
                    // Commit any leftover mid-stroke step - its MouseUp may have been eaten by the popup
                    FinaliseUndo();
                    _isPainting = false;
                    e.Use();
                    return;
                }
                // Always push on MouseDown - _isPainting can stay true if MouseUp was missed
                PushUndo(UndoGroupNamePaintStroke);
                _isPainting = true;
                _lastDabMousePos = e.mousePosition;
                Paint();
                e.Use();

                return;
            }

            if (e.type == EventType.MouseDrag && e.button == 0 && !e.alt)
            {
                if (_justEyedropped)
                {
                    e.Use();
                    return;
                }
                // MouseDown was missed (LMB pressed outside viewport, dragged in)
                if (!_isPainting)
                {
                    // Same focus gate as MouseDown - drag events also bleed through from closing popups
                    if (!sceneViewFocused)
                    {
                        FinaliseUndo();
                        e.Use();
                        return;
                    }
                    PushUndo(UndoGroupNamePaintStroke);
                    _isPainting = true;
                    _lastDabMousePos = e.mousePosition;
                }

                // Spaced dabs along the drag path - one dab per fraction of brush radius, interpolated so fast drags stay smooth
                float spacing = Mathf.Max(1f, BrushScreenSize() * BrushDabSpacingFactor);
                Vector2 dragVec = _lastMousePos - _lastDabMousePos;
                float dragDist = dragVec.magnitude;
                if (dragDist < spacing) { e.Use(); return; }

                int numDabs = Mathf.FloorToInt(dragDist / spacing);
                Vector2 stepVec = dragVec / dragDist * spacing;
                Vector2 savedMousePos = _lastMousePos;
                for (int dab = 1; dab <= numDabs; dab++)
                {
                    _lastMousePos = _lastDabMousePos + stepVec * dab;
                    Paint();
                }
                _lastDabMousePos = _lastMousePos;
                _lastMousePos = savedMousePos;
                e.Use();

                return;
            }

            if (e.type == EventType.MouseUp && e.button == 0)
            {
                if (_isPainting && brushMode == BrushMode.Normals)
                    RecalculateTangentsOnSelection();
                _isPainting = false;
                _justEyedropped = false;
                FinaliseUndo();
                e.Use();
            }
        }

        // Refresh tangents after a normal stroke to keep normal-mapped shaders in sync
        private void RecalculateTangentsOnSelection()
        {
            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                MeshFilter meshFilter = _selectedTargets[targetIndex].meshFilter;
                if (meshFilter == null) continue;
                Mesh mesh = meshFilter.sharedMesh;
                if (mesh == null || !IsInstanceMeshName(mesh.name)) continue;
                mesh.RecalculateTangents();
                EditorUtility.SetDirty(mesh);
            }
        }


        // VIEWPORT UI

        private enum SceneCursor { None, Brush, BrushNormals, Eyedropper, Select, SelectAdd, SelectSubtract }

        private Texture2D _cursorBrushTex;
        private Texture2D _cursorBrushNormalsTex;
        private Texture2D _cursorEyedropperTex;
        private Texture2D _cursorSelectTex;
        private Texture2D _cursorSelectAddTex;
        private Texture2D _cursorSelectSubtractTex;
        private SceneCursor _activeCursor = SceneCursor.None;
        private SceneCursor _pendingCursor = SceneCursor.None;

        // Bundled cursor assets
        private Texture2D GetCursorTexture(SceneCursor which)
        {
            switch (which)
            {
                case SceneCursor.Brush:
                    if (_cursorBrushTex == null) _cursorBrushTex = IconLoader.LoadBundledTexture("PolyPaint_Cursor_Brush");
                    return _cursorBrushTex;
                case SceneCursor.BrushNormals:
                    if (_cursorBrushNormalsTex == null) _cursorBrushNormalsTex = IconLoader.LoadBundledTexture("PolyPaint_Cursor_BrushNormals");
                    return _cursorBrushNormalsTex;
                case SceneCursor.Eyedropper:
                    if (_cursorEyedropperTex == null) _cursorEyedropperTex = IconLoader.LoadBundledTexture("PolyPaint_Cursor_Eyedropper");
                    return _cursorEyedropperTex;
                case SceneCursor.Select:
                    if (_cursorSelectTex == null) _cursorSelectTex = IconLoader.LoadBundledTexture("PolyPaint_Cursor_Select");
                    return _cursorSelectTex;
                case SceneCursor.SelectAdd:
                    if (_cursorSelectAddTex == null) _cursorSelectAddTex = IconLoader.LoadBundledTexture("PolyPaint_Cursor_SelectAdd");
                    return _cursorSelectAddTex;
                case SceneCursor.SelectSubtract:
                    if (_cursorSelectSubtractTex == null) _cursorSelectSubtractTex = IconLoader.LoadBundledTexture("PolyPaint_Cursor_SelectSubtract");
                    return _cursorSelectSubtractTex;
                default:
                    return null;
            }
        }

        // Picks the right cursor for the current tool state - selection modes win over eyedropper / brush modes
        private SceneCursor GetDesiredCursor()
        {
            if (marqueeMode || lassoMode)
            {
                Event e = Event.current;
                if (e != null && e.shift) return SceneCursor.SelectAdd;
                if (e != null && (e.control || e.command)) return SceneCursor.SelectSubtract;
                return SceneCursor.Select;
            }
            if (AnyEyedropperActive()) return SceneCursor.Eyedropper;
            if (brushMode == BrushMode.Normals) return SceneCursor.BrushNormals;
            return SceneCursor.Brush;
        }

        // Override the OS cursor across the SceneView for the given mode
        private void ApplySceneCursor(SceneView sceneView, SceneCursor which)
        {
            Texture2D cursorTexture = GetCursorTexture(which);
            if (cursorTexture == null) return;

            EditorGUIUtility.AddCursorRect(new Rect(0f, 0f, sceneView.position.width, sceneView.position.height), MouseCursor.CustomCursor);

            if (_activeCursor != which)
                _pendingCursor = which;

            // Defer the global Cursor.SetCursor until a mouse-move or modifier-key event so it doesn't flicker over the overlay button that triggered the swap
            EventType et = Event.current.type;
            if (_pendingCursor != SceneCursor.None && (et == EventType.MouseMove || et == EventType.MouseDrag || et == EventType.KeyDown || et == EventType.KeyUp))
            {
                Texture2D pendingTexture = GetCursorTexture(_pendingCursor);
                if (pendingTexture != null)
                {
                    // Select cursors anchor at their centre crosshair, brush/eyedropper anchor to bottom-left
                    bool isSelectCursor = _pendingCursor == SceneCursor.Select || _pendingCursor == SceneCursor.SelectAdd || _pendingCursor == SceneCursor.SelectSubtract;
                    Vector2 hotspot = isSelectCursor ? new Vector2(pendingTexture.width * 0.5f, pendingTexture.height * 0.5f) : new Vector2(0f, pendingTexture.height - 1f);
                    Cursor.SetCursor(pendingTexture, hotspot, CursorMode.Auto);
                    _activeCursor = _pendingCursor;
                }
                _pendingCursor = SceneCursor.None;
            }
        }

        // Restores the default cursor - call when tool is disabled or targets are lost
        private void ClearSceneCursor()
        {
            _pendingCursor = SceneCursor.None;
            if (_activeCursor == SceneCursor.None) return;
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            _activeCursor = SceneCursor.None;
        }

        // Force the OS cursor to match the desired scene cursor now, bypassing the mouse-event gate in ApplySceneCursor. Call from mode-change sites so the pointer updates without waiting for a mouse nudge
        private void RefreshSceneCursorImmediate()
        {
            SceneView sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null) return;

            bool mouseInSceneView = UnityEditorInternal.InternalEditorUtility.isApplicationActive && EditorWindow.mouseOverWindow == sceneView;
            if (IsBlockedByPlayMode || !toolEnabled || !HasTargets() || !mouseInSceneView || OverlayHover.PointerInside)
            {
                ClearSceneCursor();
                sceneView.Repaint();
                return;
            }

            SceneCursor which = GetDesiredCursor();
            Texture2D cursorTexture = GetCursorTexture(which);
            if (cursorTexture == null) return;

            bool isSelectCursor = which == SceneCursor.Select || which == SceneCursor.SelectAdd || which == SceneCursor.SelectSubtract;
            Vector2 hotspot = isSelectCursor ? new Vector2(cursorTexture.width * 0.5f, cursorTexture.height * 0.5f) : new Vector2(0f, cursorTexture.height - 1f);
            Cursor.SetCursor(cursorTexture, hotspot, CursorMode.Auto);
            _activeCursor = which;
            _pendingCursor = SceneCursor.None;
            sceneView.Repaint();
        }


        // Brush colour
        private Color BrushOverlayColour()
        {
            if (brushMode == BrushMode.Normals) return normalShadingMode == NormalShadingMode.Hard ? NormalHardColour : NormalSmoothColour;
            Color overlayColour = paintColour;
            overlayColour.a = 1f;
            return overlayColour;
        }

        // Draw circle brush cursor
        private void DrawBrushDisc(Vector2 mousePos)
        {
            float screenSize = BrushScreenSize();
            Color brushColour = BrushOverlayColour();

            Handles.BeginGUI();

            // Shadow ring
            BakeShadowRingTex(screenSize);
            int shadowTexSz = _brushShadowRingTex.width;
            Color prevGUIShadow = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(mousePos.x - shadowTexSz * 0.5f, mousePos.y - shadowTexSz * 0.5f, shadowTexSz, shadowTexSz), _brushShadowRingTex);
            GUI.color = prevGUIShadow;

            // Colour ring
            BakeRingTex(screenSize, brushColour);
            int texSz = _brushRingTex.width;
            Color prevGUI = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(mousePos.x - texSz * 0.5f, mousePos.y - texSz * 0.5f, texSz, texSz), _brushRingTex);
            GUI.color = prevGUI;

            Handles.EndGUI();
        }

        private void BakeRingTex(float screenSize, Color brushColour)
        {
            if (_brushRingTex != null && _brushRingTexColour == brushColour && Mathf.Approximately(_brushRingTexSize, screenSize)) return;

            _brushRingTex = BakeRingTexCore(_brushRingTex, screenSize, BrushThickness * 0.5f, brushColour, 1f);
            _brushRingTexColour = brushColour;
            _brushRingTexSize = screenSize;
        }

        private void BakeShadowRingTex(float screenSize)
        {
            if (_brushShadowRingTex != null && Mathf.Approximately(_brushShadowRingTexSize, screenSize)) return;

            _brushShadowRingTex = BakeRingTexCore(_brushShadowRingTex, screenSize, BrushThickness * 0.5f + BrushShadowSpread, ShadowColour, ShadowColour.a);
            _brushShadowRingTexSize = screenSize;
        }

        private static Texture2D BakeRingTexCore(Texture2D existing, float screenSize, float halfExtent, Color colour, float alphaScale)
        {
            int margin = Mathf.CeilToInt(halfExtent) + 2;
            int texSize = Mathf.Max(8, Mathf.RoundToInt(screenSize * 2f) + margin * 2);
            if (existing == null || existing.width != texSize)
            {
                if (existing != null)
                    DestroyImmediate(existing);
                existing = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            }

            float centre = (texSize - 1) * 0.5f;
            float innerR = screenSize - halfExtent;
            float outerR = screenSize + halfExtent;
            const float feather = 0.75f;

            byte r = (byte)(colour.r * 255f);
            byte g = (byte)(colour.g * 255f);
            byte b = (byte)(colour.b * 255f);
            Color32[] pixels = new Color32[texSize * texSize];
            for (int y = 0; y < texSize; y++)
            {
                for (int x = 0; x < texSize; x++)
                {
                    float dist = Mathf.Sqrt((x - centre) * (x - centre) + (y - centre) * (y - centre));
                    float alpha = Mathf.Min(
                        Mathf.InverseLerp(innerR - feather, innerR + feather, dist),
                        Mathf.InverseLerp(outerR + feather, outerR - feather, dist));
                    pixels[y * texSize + x] = new Color32(r, g, b, (byte)(alpha * alphaScale * 255f));
                }
            }
            existing.SetPixels32(pixels);
            existing.Apply();
            return existing;
        }


        // Bottom-centre transient banner for SceneView tool hints (eyedropper, future modal tools, etc.)
        private static GUIStyle _sceneHintStyle;
        private void DrawSceneViewBottomHint(SceneView sceneView, string message)
        {
            if (sceneView == null || sceneView.camera == null || string.IsNullOrEmpty(message)) return;

            if (_sceneHintStyle == null)
            {
                _sceneHintStyle = new GUIStyle(EditorStyles.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11,
                    richText = false,
                    wordWrap = true,
                };
                _sceneHintStyle.normal.textColor = Color.white;
            }

            GUIContent content = new GUIContent(message);

            const float padX = 10f;
            const float padY = 5f;
            const float sideMargin = 16f;

            // Handles.BeginGUI uses camera pixel rect scaled by editor DPI - matches the sceneview drawable area (excludes toolbar)
            float ppp = EditorGUIUtility.pixelsPerPoint;
            float viewW = sceneView.camera.pixelWidth / ppp;
            float viewH = sceneView.camera.pixelHeight / ppp;

            float maxW = Mathf.Max(80f, viewW - sideMargin * 2f);
            Vector2 unwrapped = _sceneHintStyle.CalcSize(content);
            float textW = Mathf.Min(unwrapped.x, maxW - padX * 2f);
            float textH = _sceneHintStyle.CalcHeight(content, textW);

            float w = textW + padX * 2f;
            float h = textH + padY * 2f;

            float x = (viewW - w) * 0.5f;
            float y = viewH - h - SceneHintBottomMargin;

            Handles.BeginGUI();
            EditorGUI.DrawRect(new Rect(x, y, w, h), new Color(0f, 0f, 0f, 0.65f));
            GUI.Label(new Rect(x + padX, y + padY, textW, textH), content, _sceneHintStyle);
            Handles.EndGUI();
        }

        // Brush info overlay - horizontal row above the brush ring: strength bar + four RGBA chips
        private void DrawBrushInfoOverlay(Vector2 mousePos)
        {
            float screenSize = BrushScreenSize();

            if (brushMode == BrushMode.Normals)
            {
                DrawNormalsBrushInfoOverlay(mousePos, screenSize);
                return;
            }

            const float iconSize = 22f; // chip square - drives overall panel scale
            const float chipW = iconSize; // RGBA chips are square (width == panel content height)
            const float strengthBarW = 4f; // vertical strength bar at the left of the assembly
            const float borderW = 1f; // 1px border around the assembly and between adjacent squares

            float posSize = screenSize;

            // Width = borders + strength bar + 4 chips
            float assemblyW = 6f * borderW + strengthBarW + 4f * chipW;
            float assemblyH = 2f * borderW + iconSize;

            float assemblyLeft = mousePos.x - assemblyW * 0.5f;
            float assemblyTop = mousePos.y + posSize + BrushInfoPanelRingGap;

            Handles.BeginGUI();

            // Theme-aware palette matching the RGBA fill bars in the brush colour section
            Color overlayOutline = PopupBorderColour; // chip + assembly outline (matches slider field border)
            Color overlayChipBg = FieldBgColour; // chip background = slider track

            // Single backing rect doubles as outer outline + 1px separators - per-rect SnapRectToPixel keeps edges crisp
            EditorGUI.DrawRect(SnapRectToPixel(new Rect(assemblyLeft, assemblyTop, assemblyW, assemblyH)), overlayOutline);

            float elementY = assemblyTop + borderW;
            float cursorX = assemblyLeft + borderW;

            // Strength fill bar - vertical bottom-up, left of the RGBA chips
            EditorGUI.DrawRect(SnapRectToPixel(new Rect(cursorX, elementY, strengthBarW, iconSize)), overlayChipBg);
            float strengthFillH = Mathf.Clamp01(brushStrength) * iconSize;
            if (strengthFillH > 0f)
                EditorGUI.DrawRect(SnapRectToPixel(new Rect(cursorX, elementY + (iconSize - strengthFillH), strengthBarW, strengthFillH)), TextPrimary);
            cursorX += strengthBarW + borderW;

            // RGBA chips - bottom-up vertical fill in the channel's hue, diagonal X when disabled
            bool[] active = { paintR, paintG, paintB, paintA };
            float[] values = { paintColour.r, paintColour.g, paintColour.b, paintColour.a };
            Color[] hues = { Color.red, Color.green, Color.blue, new Color(0.5f, 0.5f, 0.5f) };

            for (int i = 0; i < 4; i++)
            {
                Rect chipRect = SnapRectToPixel(new Rect(cursorX, elementY, chipW, iconSize));
                EditorGUI.DrawRect(chipRect, overlayChipBg);
                Color hue = hues[i];

                if (active[i])
                {
                    float v = Mathf.Clamp01(values[i]);
                    float fillH = Mathf.Round(chipRect.height * v);
                    float unfilledH = chipRect.height - fillH;

                    // Channel-hue inner outline on the unfilled portion only - the bottom paints only when fill is 0
                    if (unfilledH > 0f)
                    {
                        EditorGUI.DrawRect(SnapRectToPixel(new Rect(chipRect.x, chipRect.y, chipRect.width, 1f)), hue);
                        EditorGUI.DrawRect(SnapRectToPixel(new Rect(chipRect.x, chipRect.y, 1f, unfilledH)), hue);
                        EditorGUI.DrawRect(SnapRectToPixel(new Rect(chipRect.xMax - 1f, chipRect.y, 1f, unfilledH)), hue);
                    }
                    if (fillH <= 0f)
                        EditorGUI.DrawRect(SnapRectToPixel(new Rect(chipRect.x, chipRect.yMax - 1f, chipRect.width, 1f)), hue);

                    if (fillH > 0f)
                        EditorGUI.DrawRect(SnapRectToPixel(new Rect(chipRect.x, chipRect.y + unfilledH, chipRect.width, fillH)), hue);
                }
                else
                {
                    // Disabled: full-hue outline on all 4 sides + full-hue X
                    EditorGUI.DrawRect(SnapRectToPixel(new Rect(chipRect.x, chipRect.y, chipRect.width, 1f)), hue);
                    EditorGUI.DrawRect(SnapRectToPixel(new Rect(chipRect.x, chipRect.yMax - 1f, chipRect.width, 1f)), hue);
                    EditorGUI.DrawRect(SnapRectToPixel(new Rect(chipRect.x, chipRect.y, 1f, chipRect.height)), hue);
                    EditorGUI.DrawRect(SnapRectToPixel(new Rect(chipRect.xMax - 1f, chipRect.y, 1f, chipRect.height)), hue);
                    DrawDisabledChannelX(chipRect, hue);
                }
                cursorX += chipW + borderW;
            }

            Handles.EndGUI();
        }

        private Texture2D _normalsBrushInfoSmoothIconTex;
        private Texture2D _normalsBrushInfoHardIconTex;
        private GUIStyle _normalsBrushInfoStyle;

        // Normal-mode brush info overlay - sphere/cube icon + Smooth/Hard label
        private void DrawNormalsBrushInfoOverlay(Vector2 mousePos, float screenSize)
        {
            bool isHard = normalShadingMode == NormalShadingMode.Hard;
            string label = isHard ? "Hard" : "Smooth";
            Color accent = isHard ? NormalHardColour : NormalSmoothColour;

            const float contentH = 22f; // panel content height - matches DrawBrushInfoOverlay
            const float iconDrawSize = 16f; // sphere/cube icon draws smaller than the panel content height
            const float sidePadX = 8f; // left of icon / right of text
            const float iconTextGap = 6f; // between icon and label
            const float borderW = 1f;

            // Lazy-cache icons and a style with pure-accent textColor (GUI.contentColor would mute pure cyan/magenta)
            if (_normalsBrushInfoSmoothIconTex == null)
                _normalsBrushInfoSmoothIconTex = IconLoader.LoadBundledIconTinted("PolyPaint_Icon_ShadingSmooth");
            if (_normalsBrushInfoHardIconTex == null)
                _normalsBrushInfoHardIconTex = IconLoader.LoadBundledIconTinted("PolyPaint_Icon_ShadingHard");
            Texture2D normalsBrushInfoIconTex = isHard ? _normalsBrushInfoHardIconTex : _normalsBrushInfoSmoothIconTex;
            if (_normalsBrushInfoStyle == null)
            {
                _normalsBrushInfoStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
                _normalsBrushInfoStyle.padding = new RectOffset(0, 0, 0, 0);
                _normalsBrushInfoStyle.margin = new RectOffset(0, 0, 0, 0);
            }
            _normalsBrushInfoStyle.normal.textColor = accent;

            Vector2 textSize = _normalsBrushInfoStyle.CalcSize(new GUIContent(label));
            // Fixed label column width based on the widest label so panel width stays constant across Smooth/Hard swaps
            float maxTextW = Mathf.Max(
                _normalsBrushInfoStyle.CalcSize(new GUIContent("Smooth")).x,
                _normalsBrushInfoStyle.CalcSize(new GUIContent("Hard")).x);

            float panelW = borderW * 2f + sidePadX + iconDrawSize + iconTextGap + maxTextW + sidePadX;
            float panelH = borderW * 2f + Mathf.Max(contentH, textSize.y);

            float panelLeft = mousePos.x - panelW * 0.5f;
            float panelTop = mousePos.y + screenSize + BrushInfoPanelRingGap;

            Handles.BeginGUI();

            // Outer border
            EditorGUI.DrawRect(SnapRectToPixel(new Rect(panelLeft, panelTop, panelW, panelH)), accent);

            // Panel background
            Rect panelRect = SnapRectToPixel(new Rect(panelLeft + borderW, panelTop + borderW, panelW - borderW * 2f, panelH - borderW * 2f));
            EditorGUI.DrawRect(panelRect, PopupBgColour);

            // Icon
            float iconLeft = panelLeft + borderW + sidePadX;
            float iconTop = panelTop + borderW + (panelH - borderW * 2f - iconDrawSize) * 0.5f;
            Rect iconRect = SnapRectToPixel(new Rect(iconLeft, iconTop, iconDrawSize, iconDrawSize));
            if (normalsBrushInfoIconTex != null)
            {
                FilterMode prevFM = normalsBrushInfoIconTex.filterMode;
                normalsBrushInfoIconTex.filterMode = FilterMode.Bilinear;
                GUI.DrawTexture(iconRect, normalsBrushInfoIconTex);
                normalsBrushInfoIconTex.filterMode = prevFM;
            }

            // Label text
            float textColLeft = iconLeft + iconDrawSize + iconTextGap;
            float textLeft = textColLeft + (maxTextW - textSize.x) * 0.5f;
            float textTop = panelTop + borderW + (panelH - borderW * 2f - textSize.y) * 0.5f;
            Rect labelRect = new Rect(textLeft, textTop, textSize.x, textSize.y);
            GUI.Label(labelRect, label, _normalsBrushInfoStyle);

            Handles.EndGUI();
        }

        // Colour-coded RGBA channel toggle
        private bool DrawChannelToggle(Rect rect, bool value, string label, Color hue, string tooltip)
        {
            Event e = Event.current;
            Rect snapped = SnapRectToPixel(rect);
            // Interactive rect is the inner content, one pixel inside the chrome outline. Prevents adjacent chips from sharing pixels when the row uses a negative gap to overlap outlines
            Rect inner = SnapRectToPixel(new Rect(snapped.x + 1f, snapped.y + 1f, snapped.width - 2f, snapped.height - 2f));
            bool result = value;

            if (GUI.enabled && e.type == EventType.MouseDown && e.button == 0 && inner.Contains(e.mousePosition))
            {
                result = !value;
                GUI.changed = true;
                e.Use();
            }

            if (GUI.enabled)
                EditorGUIUtility.AddCursorRect(inner, MouseCursor.Link);

            // Dim the hue when the outer DisabledScope is active so the chip reads as non-interactable
            Color drawHue = GUI.enabled ? hue : Color.Lerp(FieldBgColour, hue, 0.4f);

            if (e.type == EventType.Repaint)
            {
                // Uniform 1px chrome outline, matching Unity button/field borders - drawn first, state fill inset by 1px
                EditorGUI.DrawRect(snapped, PopupBorderColour);
                if (value)
                    EditorGUI.DrawRect(inner, drawHue);
                else
                {
                    EditorGUI.DrawRect(inner, FieldBgColour);
                    // Inner hue outline on all 4 sides, matching the brush info overlay's disabled-chip look
                    EditorGUI.DrawRect(SnapRectToPixel(new Rect(inner.x, inner.y, inner.width, 1f)), drawHue);
                    EditorGUI.DrawRect(SnapRectToPixel(new Rect(inner.x, inner.yMax - 1f, inner.width, 1f)), drawHue);
                    EditorGUI.DrawRect(SnapRectToPixel(new Rect(inner.x, inner.y, 1f, inner.height)), drawHue);
                    EditorGUI.DrawRect(SnapRectToPixel(new Rect(inner.xMax - 1f, inner.y, 1f, inner.height)), drawHue);
                    DrawDisabledChannelX(inner, drawHue);
                }
            }

            // Letter overlay
            Color prevContentColour = GUI.contentColor;
            Color letterColour = PickChannelLetterColour(hue);
            if (!value) letterColour.a = 0f;
            GUI.contentColor = letterColour;
            GUI.Label(inner, new GUIContent(label, GUI.enabled ? tooltip : string.Empty), GetChannelToggleLabelStyle());
            GUI.contentColor = prevContentColour;

            return result;
        }

        private static GUIStyle GetChannelToggleLabelStyle()
        {
            if (_cachedChannelToggleLabelStyle != null) return _cachedChannelToggleLabelStyle;
            _cachedChannelToggleLabelStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
            };
            _cachedChannelToggleLabelStyle.normal.textColor = Color.white;
            return _cachedChannelToggleLabelStyle;
        }

        // Pick a readable letter colour for a channel chip - black on light hues, white on dark ones. Rec.601 luminance approximation
        private static Color PickChannelLetterColour(Color hue)
        {
            float luminance = hue.r * LuminanceR + hue.g * LuminanceG + hue.b * LuminanceB;
            return luminance >= 0.5f ? Color.black : Color.white;
        }

        // Diagonal X for disabled channel chip - baked greyscale tinted via GUI.color
        private static void DrawDisabledChannelX(Rect rect, Color colour)
        {
            Texture2D xTex = GetDisabledXTexture(rect.width, 2f);
            Color savedGUI = GUI.color;
            GUI.color = colour;
            GUI.DrawTexture(rect, xTex);
            GUI.color = savedGUI;
        }

        private static Texture2D _disabledXTex;
        private static int _disabledXTexSize = -1;
        private static float _disabledXTexThickness = -1f;

        // Bake a white X texture - alpha = perpendicular distance to the diagonals
        private static Texture2D GetDisabledXTexture(float size, float thickness)
        {
            int sizeInt = Mathf.Max(4, Mathf.RoundToInt(size));
            if (_disabledXTex != null && _disabledXTexSize == sizeInt && Mathf.Approximately(_disabledXTexThickness, thickness)) return _disabledXTex;

            if (_disabledXTex != null)
                DestroyImmediate(_disabledXTex);
            _disabledXTex = new Texture2D(sizeInt, sizeInt, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };

            float halfThickness = thickness * 0.5f;
            float sqrt2 = Mathf.Sqrt(2f);
            Color32[] pixels = new Color32[sizeInt * sizeInt];
            for (int y = 0; y < sizeInt; y++)
            {
                for (int x = 0; x < sizeInt; x++)
                {
                    float fx = x + 0.5f;
                    float fy = y + 0.5f;
                    float d1 = Mathf.Abs(fx - fy) / sqrt2; // distance from TL→BR diagonal
                    float d2 = Mathf.Abs(fx + fy - sizeInt) / sqrt2; // distance from BL→TR diagonal
                    float dist = Mathf.Min(d1, d2);
                    float alpha = Mathf.Clamp01(halfThickness + 0.5f - dist);
                    pixels[y * sizeInt + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            _disabledXTex.SetPixels32(pixels);
            _disabledXTex.Apply();
            _disabledXTexSize = sizeInt;
            _disabledXTexThickness = thickness;
            return _disabledXTex;
        }


        // Pre-determines which verts belong to which affected edges/faces in screen space
        private Dictionary<MeshFilter, HashSet<int>> ComputeScreenAffectedVerts(Vector2 mousePos, float screenSizeSqr)
        {
            // Return all pooled sets and clear the result dict for reuse
            foreach (var kvp in _screenAffectedResult)
            {
                kvp.Value.Clear();
                _screenAffectedPool.Add(kvp.Value);
            }
            _screenAffectedResult.Clear();

            Camera camera = SceneView.currentDrawingSceneView?.camera ?? SceneView.lastActiveSceneView?.camera;

            foreach (var target in _selectedTargets)
            {
                if (target.meshFilter == null) continue;
                Mesh mesh = target.meshFilter.sharedMesh;
                if (mesh == null) continue;
                Transform meshTransform = target.meshFilter.transform;
                Vector3[] verts = GetCachedVerts(mesh);
                int[] tris = GetCachedTris(mesh);

                // Pull a reusable HashSet from the pool, or allocate one if the pool is empty
                HashSet<int> affected = _screenAffectedPool.Count > 0 ? _screenAffectedPool[^1] : new HashSet<int>();

                if (_screenAffectedPool.Count > 0)
                    _screenAffectedPool.RemoveAt(_screenAffectedPool.Count - 1);

                bool[] visible = GetCachedVisibleVerts(target.meshFilter, camera);

                // Edge mode
                if (brushTarget == BrushTarget.Edge)
                {
                    _screenAffectedProcessed.Clear();
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                        for (int edgeIndex = 0; edgeIndex < 3; edgeIndex++)
                        {
                            int a = edgeIndex == 0 ? i0 : (edgeIndex == 1 ? i1 : i2);
                            int b = edgeIndex == 0 ? i1 : (edgeIndex == 1 ? i2 : i0);
                            var key = (Mathf.Min(a, b), Mathf.Max(a, b));

                            if (!_screenAffectedProcessed.Add(key)) continue;
                            if (visible != null && (!IsVertexVisible(visible, a) || !IsVertexVisible(visible, b)))
                                continue; // require both verts visible

                            Vector3 ga3 = HandleUtility.WorldToGUIPointWithDepth(meshTransform.TransformPoint(verts[a]));
                            Vector3 gb3 = HandleUtility.WorldToGUIPointWithDepth(meshTransform.TransformPoint(verts[b]));

                            if (ga3.z < 0f || gb3.z < 0f) continue; // skip if either vert is behind camera

                            if (ScreenSegmentDistSqr((Vector2)ga3, (Vector2)gb3, mousePos) <= screenSizeSqr)
                            {
                                affected.Add(a);
                                affected.Add(b);
                            }
                        }
                    }
                }
                // Face mode
                else
                {
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        int a = tris[i], b = tris[i + 1], c = tris[i + 2];

                        // require at least 2 of 3 verts visible
                        if (visible != null)
                        {
                            int visibleVertCount = (IsVertexVisible(visible, a) ? 1 : 0) + (IsVertexVisible(visible, b) ? 1 : 0) + (IsVertexVisible(visible, c) ? 1 : 0);
                            if (visibleVertCount < 2) continue;
                        }

                        Vector3 ga3 = HandleUtility.WorldToGUIPointWithDepth(meshTransform.TransformPoint(verts[a]));
                        Vector3 gb3 = HandleUtility.WorldToGUIPointWithDepth(meshTransform.TransformPoint(verts[b]));
                        Vector3 gc3 = HandleUtility.WorldToGUIPointWithDepth(meshTransform.TransformPoint(verts[c]));

                        if (ga3.z < 0f || gb3.z < 0f || gc3.z < 0f) continue; // skip if any vert behind camera

                        Vector2 ga = (Vector2)ga3, gb = (Vector2)gb3, gc = (Vector2)gc3;

                        bool hit = PointInScreenTriangle(mousePos, ga, gb, gc) || ScreenSegmentDistSqr(ga, gb, mousePos) <= screenSizeSqr || ScreenSegmentDistSqr(gb, gc, mousePos) <= screenSizeSqr || ScreenSegmentDistSqr(gc, ga, mousePos) <= screenSizeSqr;

                        if (hit)
                        {
                            affected.Add(a);
                            affected.Add(b);
                            affected.Add(c);
                        }
                    }
                }

                if (affected.Count > 0)
                    _screenAffectedResult[target.meshFilter] = affected;
                else
                    _screenAffectedPool.Add(affected); // return empty set to pool
            }

            return _screenAffectedResult;
        }


        // Draw brush overlay dots
        private void DrawBrushOverlay(Vector2 mousePos)
        {
            if (!HasTargets()) return;

            // Highlighted dot updates in UpdateHover - skip the rest outside Repaint
            if (Event.current.type != EventType.Repaint) return;

            bool anyEyedropperActive = eyedropperMode || targetColourEyedropperMode || swapColourEyedropperMode;
            bool anySelectionActive = AnySelectionModeActive();
            // Used to gate the per-vert "don't defer to hover" branch below - the cloud pass itself follows the toggle
            bool anyMaskActive = HasAnyMask;

            if (anyEyedropperActive || anySelectionActive || showVertexCloud)
            {
                RefreshDotCache();
                InvalidateMaskCaches();

                Camera camera = SceneView.currentDrawingSceneView != null ? SceneView.currentDrawingSceneView.camera : SceneView.lastActiveSceneView?.camera;

                if (camera != null)
                {
                    float searchDist = anyEyedropperActive ? float.MaxValue : vertexColourDotDistance;
                    float screenSizeSqr = BrushScreenSize() * BrushScreenSize();
                    float drawDistSqr = vertexColourDotDistance * vertexColourDotDistance;
                    Vector3 camPos = camera.transform.position;

                    // First call rebuilds all targets - use _visCache directly to skip an intermediate dict
                    if (frontVertsOnly && _selectedTargets.Count > 0)
                        GetCachedVisibleVerts(_selectedTargets[0].meshFilter, camera);

                    Dictionary<MeshFilter, bool[]> frontFacingByMesh = frontVertsOnly ? _visCache : null;

                    // Cursor-driven fan only in eyedropper - normals keep shared-vert positions collapsed
                    if (anyEyedropperActive && brushMode != BrushMode.Normals)
                        UpdateFannedGroup(mousePos);
                    else
                        _fannedGroup = null;

                    // nearestIdx used only by the eyedropper highlight/tooltip
                    int nearestIdx = anyEyedropperActive ? GetNearestDotIndex(mousePos, camera, searchDist, frontFacingByMesh) : -1;

                    // Pre-determine affected verts for edge/face modes so cloud dots use the correct selection
                    Dictionary<MeshFilter, HashSet<int>> affectedByMesh = null;
                    if (!anyEyedropperActive && _hasHover && brushTarget != BrushTarget.Vertex)
                        affectedByMesh = ComputeScreenAffectedVerts(mousePos, screenSizeSqr);

                    // Fan groups under brush so per-sibling paint is visible in Split mode
                    _brushFannedGroups.Clear();
                    if (!anyEyedropperActive && !anySelectionActive && _hasHover && !mergeSharedVerts && brushMode != BrushMode.Normals && _dotGroupForIndex != null)
                    {
                        if (brushTarget == BrushTarget.Vertex)
                        {
                            EnsureGuiPosCache();
                            // Reach beyond brush size by fan radius so tiny brushes keep sub-dots fanned
                            float fanReach = BrushScreenSize() + CurrentFanOutPx();
                            float fanReachSqr = fanReach * fanReach;
                            for (int i = 0; i < _dotCache.Count; i++)
                            {
                                List<int> group = i < _dotGroupForIndex.Length ? _dotGroupForIndex[i] : null;
                                if (group == null || group.Count <= 1 || _brushFannedGroups.Contains(group)) continue;
                                if (frontFacingByMesh != null && frontFacingByMesh.TryGetValue(_dotCache[i].meshFilter, out bool[] ffv) && !IsVertexVisible(ffv, _dotCache[i].vertexIndex)) continue;
                                // When a mask is active, groups with no masked sibling aren't paintable and must not fan on hover
                                if (anyMaskActive && !AnyGroupSiblingMasked(_dotCache[i].meshFilter, group)) continue;
                                Vector3 gpos = _guiPosCache[i];
                                if (gpos.z < 0f) continue;
                                if (((Vector2)gpos - mousePos).sqrMagnitude <= fanReachSqr)
                                    _brushFannedGroups.Add(group);
                            }
                        }
                        else if (affectedByMesh != null)
                        {
                            foreach (var kvp in affectedByMesh)
                                foreach (int vertexIndex in kvp.Value)
                                    if (_dotIndexMap.TryGetValue((kvp.Key, vertexIndex), out int di) && di < _dotGroupForIndex.Length)
                                    {
                                        List<int> group = _dotGroupForIndex[di];
                                        if (group == null || group.Count <= 1) continue;
                                        if (anyMaskActive && !AnyGroupSiblingMasked(kvp.Key, group)) continue;
                                        _brushFannedGroups.Add(group);
                                    }
                        }
                    }

                    const int maxDots = 5000; // hard cap in case of super dense meshes to not kill the editor
                    int dotsDrawn = 0;

                    // Track highlighted dot for RGBA tooltip in eyedropper mode
                    Vector2 eyedropTooltipPos = Vector2.zero;
                    Color eyedropTooltipColour = Color.black;
                    bool hasEyedropTooltip = false;

                    // Candidate dots = within draw distance + highlighted + (edge/face) affected verts
                    BuildDotCandidates(camPos, vertexColourDotDistance, nearestIdx);

                    if (!anyEyedropperActive && brushTarget != BrushTarget.Vertex && affectedByMesh != null)
                    {
                        foreach (var kvp in affectedByMesh)
                            foreach (int vertexIndex in kvp.Value)
                                if (_dotIndexMap.TryGetValue((kvp.Key, vertexIndex), out int di) && _dotCandidateSet.Add(di))
                                    _dotCandidates.Add(di);
                        _dotCandidates.Sort();
                    }

                    // Main loop - iterate spatial candidates only (dots outside draw distance are never visited)
                    EnsureGuiPosCache();
                    _cloudDrawnGroups.Clear();

                    for (int ci = 0; ci < _dotCandidates.Count; ci++)
                    {
                        int i = _dotCandidates[ci];
                        VertexDot dot = _dotCache[i];
                        bool isHighlighted = i == nearestIdx && anyEyedropperActive;

                        // Per-dot checks before screen projection

                        // Backface culling
                        bool isBackface = false;
                        if (frontFacingByMesh != null && frontFacingByMesh.TryGetValue(dot.meshFilter, out bool[] ffCheck))
                            isBackface = !IsVertexVisible(ffCheck, dot.vertexIndex);
                        if (!isHighlighted && isBackface) continue;

                        // "Only Selection" toggle - when a mask exists, non-masked verts are hidden entirely
                        if (cloudOnlyShowSelection && anyMaskActive && !anyEyedropperActive && !anySelectionActive
                            && !IsVertMasked(dot.meshFilter, dot.vertexIndex))
                            continue;

                        // Camera distance
                        float distSqr = (camPos - dot.worldPosition).sqrMagnitude;
                        bool beyondDrawDist = distSqr > drawDistSqr;

                        // Only early-exit on distance for verts that can't be inSize (vertex mode or eyedropper)
                        bool mightBeInSize = !anyEyedropperActive && !anySelectionActive && _hasHover;
                        if (!isHighlighted && beyondDrawDist && (!mightBeInSize || brushTarget == BrushTarget.Vertex)) continue;

                        // Read cached screen position
                        Vector3 gui = _guiPosCache[i];
                        if (gui.z < 0f) continue;

                        // inSize check
                        bool inSize = false;
                        if (mightBeInSize)
                        {
                            if (brushTarget == BrushTarget.Vertex)
                                inSize = ((Vector2)gui - mousePos).sqrMagnitude <= screenSizeSqr;
                            else if (affectedByMesh != null && affectedByMesh.TryGetValue(dot.meshFilter, out HashSet<int> affected))
                                inSize = affected.Contains(dot.vertexIndex);
                        }

                        if (isBackface)
                            inSize = false;

                        // When a mask exists, render non-masked verts in the cloud pass so they don't vanish via the hover pass
                        if (inSize && anyMaskActive && !IsVertMasked(dot.meshFilter, dot.vertexIndex))
                            inSize = false;

                        // First surviving sibling per group draws - later siblings skip
                        List<int> group = (_dotGroupForIndex != null && i < _dotGroupForIndex.Length) ? _dotGroupForIndex[i] : null;
                        if (group != null && group.Count > 1 && !_cloudDrawnGroups.Add(group)) continue;

                        // In-size dots defer to per-mode hover loop, except brush-fanned groups which must fan here
                        bool isBrushFanned = group != null && _brushFannedGroups.Contains(group);
                        if (inSize && !isBrushFanned) continue;

                        // Final draw-distance gate
                        if (!isHighlighted && beyondDrawDist) continue;

                        // Dot cap - stop rendering once the budget is spent
                        if (dotsDrawn >= maxDots && !isHighlighted) continue;

                        float size = HandleUtility.GetHandleSize(dot.worldPosition) * influenceDotSize;
                        if (isHighlighted)
                            size *= HighlightDotScale;

                        if (group == null || group.Count == 1)
                        {
                            bool masked = IsVertMasked(dot.meshFilter, dot.vertexIndex);
                            if (brushMode == BrushMode.Normals)
                            {
                                // Singleton position is always smooth, render as multi-sibling smooth
                                DrawCircleGlyph(dot.worldPosition, camera, size, NormalSmoothColour);
                                if (masked)
                                    DrawSelectionHighlightCircle(dot.worldPosition, camera, size);
                            }
                            else
                            {
                                // Singleton vert at this position - single dot in vert's RGB
                                bool hasTransparency = dot.colour.a < 1f;
                                DrawColourSquareGlyph(dot.worldPosition, camera, size, new Color(dot.colour.r, dot.colour.g, dot.colour.b, 1f), hasTransparency);
                                if (masked)
                                    DrawSelectionHighlightSquare(dot.worldPosition, camera, size);
                            }
                            dotsDrawn++;

                            if (isHighlighted && anyEyedropperActive)
                            {
                                eyedropTooltipPos = (Vector2)gui;
                                eyedropTooltipColour = dot.colour;
                                hasEyedropTooltip = true;
                            }
                        }
                        else if (group != _fannedGroup && !isBrushFanned)
                        {
                            bool groupMasked = AnyGroupSiblingMasked(dot.meshFilter, group);
                            if (brushMode == BrushMode.Normals)
                            {
                                // Multi-sibling normal-state glyph - shape from cluster count, smooth tinted yellow at split positions
                                PickNormalStateGlyph(group, out bool useHardShape, out Color normalStateColour);
                                if (useHardShape)
                                    DrawTriangleGlyph(dot.worldPosition, camera, size, normalStateColour);
                                else
                                    DrawCircleGlyph(dot.worldPosition, camera, size, normalStateColour);
                                if (groupMasked)
                                {
                                    if (useHardShape)
                                        DrawSelectionHighlightTriangle(dot.worldPosition, camera, size);
                                    else
                                        DrawSelectionHighlightCircle(dot.worldPosition, camera, size);
                                }
                                dotsDrawn++;
                            }
                            else
                            {
                                ComputeDominantSiblingColour(group, out Color32 dominant, out int distinct, out bool anyTransparent);
                                Color32 dominantOpaque = new Color32(dominant.r, dominant.g, dominant.b, 255);
                                DrawColourSquareGlyph(dot.worldPosition, camera, size, dominantOpaque, anyTransparent);
                                if (distinct > 1)
                                    DrawGlyphCountLabel(dot.worldPosition, size, distinct, dominantOpaque);
                                if (groupMasked)
                                    DrawSelectionHighlightSquare(dot.worldPosition, camera, size);
                                dotsDrawn++;
                            }

                            if (anyEyedropperActive && nearestIdx >= 0 && group.Contains(nearestIdx))
                            {
                                eyedropTooltipPos = (Vector2)gui;
                                eyedropTooltipColour = _dotCache[nearestIdx].colour;
                                hasEyedropTooltip = true;
                            }
                        }
                        else
                        {
                            // Fanned group: one sub-dot per member at its fan-out position
                            Vector3 camRight = camera != null ? camera.transform.right : Vector3.right;
                            for (int memberIndex = 0; memberIndex < group.Count; memberIndex++)
                            {
                                int memberDotIndex = group[memberIndex];
                                VertexDot member = _dotCache[memberDotIndex];
                                Vector2 fanScreen = FanOutScreenPos(group, memberIndex, (Vector2)gui);
                                Vector3 fanWorld = HandleUtility.GUIPointToWorldRay(fanScreen).GetPoint(gui.z);

                                bool memberHighlighted = memberDotIndex == nearestIdx && anyEyedropperActive;
                                float msize = HandleUtility.GetHandleSize(fanWorld) * influenceDotSize;
                                if (memberHighlighted)
                                    msize *= HighlightDotScale;

                                // Black spoke from group centre to the sub-dot's inner corner, overshot slightly to hide AA feathering
                                Vector3 fanEdgeGui = HandleUtility.WorldToGUIPointWithDepth(fanWorld + camRight * msize);
                                float subPixelRadius = ((Vector2)fanEdgeGui - fanScreen).magnitude;
                                Vector2 dirCS = fanScreen - (Vector2)gui;
                                Vector2 cornerOffset = new Vector2(-Mathf.Sign(dirCS.x) * subPixelRadius, -Mathf.Sign(dirCS.y) * subPixelRadius);
                                Vector2 innerCorner = fanScreen + cornerOffset - cornerOffset.normalized * 3f;
                                Vector3 cornerWorld = HandleUtility.GUIPointToWorldRay(innerCorner).GetPoint(gui.z);
                                Handles.color = Color.black;
                                Handles.DrawAAPolyLine(4f, dot.worldPosition, cornerWorld);

                                // Skip glyph on fanned sub-dots the hover overlay will re-draw so its transparent glyph replaces cleanly
                                bool memberWillHover = !anyEyedropperActive && (brushTarget == BrushTarget.Vertex
                                    ? (fanScreen - mousePos).sqrMagnitude <= screenSizeSqr
                                    : (affectedByMesh != null && affectedByMesh.TryGetValue(member.meshFilter, out HashSet<int> memAff) && memAff.Contains(member.vertexIndex)));
                                if (!memberWillHover)
                                {
                                    bool memberTransparency = member.colour.a < 1f;
                                    DrawColourSquareGlyph(fanWorld, camera, msize, new Color(member.colour.r, member.colour.g, member.colour.b, 1f), memberTransparency);
                                    if (IsVertMasked(member.meshFilter, member.vertexIndex))
                                        DrawSelectionHighlightSquare(fanWorld, camera, msize);
                                    dotsDrawn++;
                                }

                                if (memberHighlighted && anyEyedropperActive)
                                {
                                    eyedropTooltipPos = fanScreen;
                                    eyedropTooltipColour = member.colour;
                                    hasEyedropTooltip = true;
                                }
                            }
                        }
                    }

                    // Tooltip above highlighted vert in eyedropper mode
                    if (anyEyedropperActive && hasEyedropTooltip)
                    {
                        GUIStyle labelStyle = EditorStyles.label;
                        float numW = 28f;
                        float numH = EditorGUIUtility.singleLineHeight;
                        float pad = 4f, gap = 4f;
                        float popW = pad + numW * 4f + gap * 3f + pad;
                        float popH = numH + pad * 2f;
                        // Fanned: anchor below the group center past the sub-dot ring
                        Vector2 anchor = _fannedGroup != null ? _fannedGroupCenter : eyedropTooltipPos;
                        float yOffset = _fannedGroup != null ? CurrentFanOutPx() + 16f : 28f;
                        float px = Mathf.Clamp(anchor.x - popW * 0.5f, 4f, Screen.width - popW - 4f);
                        float py = Mathf.Clamp(anchor.y + yOffset, 4f, Screen.height - popH - 4f);
                        Rect popup = new Rect(px, py, popW, popH);

                        Handles.BeginGUI();

                        EditorGUI.DrawRect(new Rect(popup.x - 1, popup.y - 1, popup.width + 2, popup.height + 2), PopupBorderColour);
                        EditorGUI.DrawRect(popup, PopupBgColour);
                        Color tooltipCol = eyedropTooltipColour;
                        string[] vals = { tooltipCol.r.ToString("F2"), tooltipCol.g.ToString("F2"), tooltipCol.b.ToString("F2"), tooltipCol.a.ToString("F2") };
                        Color[] chCols = ChannelColours;
                        Color prevContent = GUI.contentColor;
                        for (int ci = 0; ci < 4; ci++)
                        {
                            GUI.contentColor = chCols[ci];
                            GUI.Label(new Rect(popup.x + pad + ci * (numW + gap), popup.y + pad, numW, numH), vals[ci], labelStyle);
                        }
                        GUI.contentColor = prevContent;

                        Handles.EndGUI();
                    }
                }

                if (anyEyedropperActive || anySelectionActive) return;
            }

            if (!_hasHover) return;

            _overlayDrawnGroups.Clear();
            float screenSize = BrushScreenSize();
            float screenSizeSq = screenSize * screenSize;

            Color overlayColour = BrushOverlayColour();
            Color overlayColourFaded = new Color(overlayColour.r, overlayColour.g, overlayColour.b, overlayColour.a * 0.35f); // reduced opacity for edge/face overlays
            Color shadow = ShadowColour;
            Camera overlayCam = SceneView.currentDrawingSceneView?.camera ?? SceneView.lastActiveSceneView?.camera;

            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                Mesh mesh = _selectedTargets[targetIndex].meshFilter.sharedMesh;
                Transform meshTransform = _selectedTargets[targetIndex].meshFilter.transform;

                if (mesh == null) continue;

                Vector3[] verts = GetCachedVerts(mesh);
                int[] tris = GetCachedTris(mesh);

                // Vertex mode - draw dots on verts within brush size
                if (brushTarget == BrushTarget.Vertex)
                {
                    bool[] ffOverlay = GetCachedVisibleVerts(_selectedTargets[targetIndex].meshFilter, overlayCam);
                    MeshFilter overlayMeshFilter = _selectedTargets[targetIndex].meshFilter;

                    // Ensure screen positions are cached - may not be if showVertexCloud is off
                    EnsureGuiPosCache();

                    for (int i = 0; i < verts.Length; i++)
                    {
                        if (!_dotIndexMap.TryGetValue((overlayMeshFilter, i), out int dotIdx)) continue;

                        List<int> group = (_dotGroupForIndex != null && dotIdx < _dotGroupForIndex.Length) ? _dotGroupForIndex[dotIdx] : null;
                        bool isFanned = group != null && _brushFannedGroups.Contains(group);

                        // Fanned siblings bypass frontVertsOnly (matches Paint())
                        if (!isFanned && ffOverlay != null && !IsVertexVisible(ffOverlay, i)) continue;

                        Vector3 gui = _guiPosCache[dotIdx];
                        if (gui.z < 0f) continue;

                        Vector2 testPos = (Vector2)gui;
                        if (isFanned)
                            testPos = FanOutScreenPos(group, group.IndexOf(dotIdx), (Vector2)gui);

                        if ((testPos - mousePos).sqrMagnitude > screenSizeSq) continue;

                        Vector3 wp = meshTransform.TransformPoint(verts[i]);
                        DrawBrushHoverDot(overlayMeshFilter, i, wp);
                    }
                }

                // Edge mode - draw lines on edges within brush size, and dots on their verts if 'show vertex colours' is off
                else if (brushTarget == BrushTarget.Edge)
                {
                    _overlayDrawnEdges.Clear();
                    _overlayAffectedVerts.Clear();
                    var drawn = _overlayDrawnEdges;
                    var affectedVerts = _overlayAffectedVerts;
                    bool[] visEdge = GetCachedVisibleVerts(_selectedTargets[targetIndex].meshFilter, overlayCam);

                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                        for (int edgeIndex = 0; edgeIndex < 3; edgeIndex++)
                        {
                            int a = edgeIndex == 0 ? i0 : (edgeIndex == 1 ? i1 : i2);
                            int b = edgeIndex == 0 ? i1 : (edgeIndex == 1 ? i2 : i0);
                            var key = (Mathf.Min(a, b), Mathf.Max(a, b));
                            if (!drawn.Add(key)) continue;

                            if (visEdge != null && (!IsVertexVisible(visEdge, a) || !IsVertexVisible(visEdge, b)))
                                continue; // require both verts visible

                            Vector3 wa = meshTransform.TransformPoint(verts[a]);
                            Vector3 wb = meshTransform.TransformPoint(verts[b]);
                            Vector3 ga3 = HandleUtility.WorldToGUIPointWithDepth(wa);
                            Vector3 gb3 = HandleUtility.WorldToGUIPointWithDepth(wb);

                            if (ga3.z < 0f || gb3.z < 0f) continue; // skip if either vert is behind camera

                            if (ScreenSegmentDistSqr((Vector2)ga3, (Vector2)gb3, mousePos) > screenSizeSq) continue;

                            Handles.color = shadow;
                            Handles.DrawAAPolyLine(5f, wa, wb);
                            Handles.color = overlayColourFaded;
                            Handles.DrawAAPolyLine(3f, wa, wb);
                            affectedVerts.Add(a);
                            affectedVerts.Add(b);
                        }
                    }

                    // Always draw dots for affected verts AFTER the edge lines so dots appear on top
                    foreach (int vertexIndex in affectedVerts)
                    {
                        if (visEdge != null && !IsVertexVisible(visEdge, vertexIndex)) continue;

                        Vector3 wp = meshTransform.TransformPoint(verts[vertexIndex]);
                        DrawBrushHoverDot(_selectedTargets[targetIndex].meshFilter, vertexIndex, wp);
                    }
                }

                // Face mode - filled triangles + vert dots when cloud is off
                else
                {
                    _overlayAffectedVerts.Clear();
                    var affectedVerts = _overlayAffectedVerts;
                    bool[] visFace = GetCachedVisibleVerts(_selectedTargets[targetIndex].meshFilter, overlayCam);

                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                        if (visFace != null)
                        {
                            int visibleVertCount = (IsVertexVisible(visFace, a) ? 1 : 0) + (IsVertexVisible(visFace, b) ? 1 : 0) + (IsVertexVisible(visFace, c) ? 1 : 0);

                            // require at least 2 of 3 verts visible
                            if (visibleVertCount < 2) continue;
                        }

                        Vector3 wa = meshTransform.TransformPoint(verts[a]);
                        Vector3 wb = meshTransform.TransformPoint(verts[b]);
                        Vector3 wc = meshTransform.TransformPoint(verts[c]);
                        Vector3 ga3 = HandleUtility.WorldToGUIPointWithDepth(wa);
                        Vector3 gb3 = HandleUtility.WorldToGUIPointWithDepth(wb);
                        Vector3 gc3 = HandleUtility.WorldToGUIPointWithDepth(wc);

                        if (ga3.z < 0f || gb3.z < 0f || gc3.z < 0f) continue; // skip if any vert behind camera

                        Vector2 ga = (Vector2)ga3, gb = (Vector2)gb3, gc = (Vector2)gc3;
                        bool hit = PointInScreenTriangle(mousePos, ga, gb, gc) || ScreenSegmentDistSqr(ga, gb, mousePos) <= screenSizeSq || ScreenSegmentDistSqr(gb, gc, mousePos) <= screenSizeSq || ScreenSegmentDistSqr(gc, ga, mousePos) <= screenSizeSq;

                        if (!hit) continue;

                        Color fill = overlayColourFaded;
                        Handles.color = fill;
                        Handles.DrawAAConvexPolygon(wa, wb, wc);

                        if (visFace == null || IsVertexVisible(visFace, a))
                            affectedVerts.Add(a);
                        if (visFace == null || IsVertexVisible(visFace, b))
                            affectedVerts.Add(b);
                        if (visFace == null || IsVertexVisible(visFace, c))
                            affectedVerts.Add(c);
                    }

                    // Always draw dots for affected verts AFTER the face fills so dots appear on top
                    foreach (int vertexIndex in affectedVerts)
                    {
                        Vector3 wp = meshTransform.TransformPoint(verts[vertexIndex]);
                        DrawBrushHoverDot(_selectedTargets[targetIndex].meshFilter, vertexIndex, wp);
                    }
                }
            }
        }

        // Brush-highlight dot for an affected vert - routes via fan-out pos when brush-fanned, otherwise collapses per group
        private void DrawBrushHoverDot(MeshFilter meshFilter, int vertexIndex, Vector3 worldPos)
        {
            // When a selection mask exists, non-masked verts must not react to hover - they aren't paintable
            bool maskActive = HasAnyMask;
            if (maskActive && !IsVertMasked(meshFilter, vertexIndex)) return;

            int dotIdx = -1;
            List<int> group = null;
            if (_dotIndexMap.TryGetValue((meshFilter, vertexIndex), out int foundIdx))
            {
                dotIdx = foundIdx;
                if (_dotGroupForIndex != null && dotIdx < _dotGroupForIndex.Length)
                    group = _dotGroupForIndex[dotIdx];
            }

            // Predict the post-paint colour using the same falloff Paint() applies, so hover fills preview the actual result
            Color32 existingColour = (dotIdx >= 0 && dotIdx < _dotCache.Count) ? _dotCache[dotIdx].colour : new Color32(255, 255, 255, 255);
            float falloffScale = ComputeHoverFalloffScale(worldPos, dotIdx, group);
            Color32 predictedColour = BlendColour(existingColour, brushStrength * falloffScale);
            bool hoverTransparent = predictedColour.a < 255;
            Color previewFill = new Color(predictedColour.r / 255f, predictedColour.g / 255f, predictedColour.b / 255f, 1f);

            if (group != null && group.Count > 1)
            {
                if (_brushFannedGroups.Contains(group))
                {
                    int keeper = group[0];
                    EnsureGuiPosCache();
                    Vector3 gui = _guiPosCache[keeper];
                    if (gui.z < 0f) return;
                    int memberIdx = group.IndexOf(dotIdx);
                    Vector2 fanScreen = FanOutScreenPos(group, memberIdx, (Vector2)gui);
                    worldPos = HandleUtility.GUIPointToWorldRay(fanScreen).GetPoint(gui.z);
                }
                else if (!_overlayDrawnGroups.Add(group))
                {
                    // First-drawn member per group wins - the rest stack at the same pixel
                    return;
                }
            }

            float handleSize = HandleUtility.GetHandleSize(worldPos);
            float size = handleSize * influenceDotSize;
            // Boost hover size when the cloud is visible (either via the toggle or implicitly because a mask forces it on)
            if (showVertexCloud || maskActive)
                size *= HighlightDotScale;

            bool vertMasked = maskActive;

            if (brushMode == BrushMode.Normals)
            {
                // Mirror cloud rendering at hover scale to preview target shading
                Camera camera = SceneView.currentDrawingSceneView?.camera ?? SceneView.lastActiveSceneView?.camera;
                bool isHard = normalShadingMode == NormalShadingMode.Hard;
                if (isHard)
                    DrawTriangleGlyph(worldPos, camera, size, NormalHardColour);
                else
                    DrawCircleGlyph(worldPos, camera, size, NormalSmoothColour);
                if (vertMasked)
                {
                    if (isHard)
                        DrawSelectionHighlightTriangle(worldPos, camera, size);
                    else
                        DrawSelectionHighlightCircle(worldPos, camera, size);
                }
                return;
            }

            Camera hoverCam = SceneView.currentDrawingSceneView?.camera ?? SceneView.lastActiveSceneView?.camera;
            DrawColourSquareGlyph(worldPos, hoverCam, size, previewFill, hoverTransparent);
            if (vertMasked)
                DrawSelectionHighlightSquare(worldPos, hoverCam, size);
        }

        // Falloff scale in [0,1] for the hover vert, mirrors Paint() so previews match commits
        private float ComputeHoverFalloffScale(Vector3 worldPos, int dotIdx, List<int> group)
        {
            if (brushTarget == BrushTarget.Vertex)
            {
                if (dotIdx < 0) return 0f;
                EnsureGuiPosCache();
                Vector3 gui = _guiPosCache[dotIdx];
                Vector2 falloffPos = (Vector2)gui;
                if (group != null && _brushFannedGroups.Contains(group))
                    falloffPos = FanOutScreenPos(group, group.IndexOf(dotIdx), (Vector2)gui);
                float screenSize = BrushScreenSize();
                if (screenSize <= 0f) return 0f;
                float screenD = Mathf.Sqrt((falloffPos - _lastMousePos).sqrMagnitude);
                return Mathf.Clamp01(brushFalloffCurve.Evaluate(1f - Mathf.Clamp01(screenD / screenSize)));
            }
            else
            {
                float size = BrushWorldSize();
                float sizeSqr = size * size;
                if (sizeSqr <= 0f) return 0f;
                float normalizedDist = Mathf.Sqrt(Mathf.Clamp01((worldPos - _hoverHit.hitPointWorld).sqrMagnitude / sizeSqr));
                return Mathf.Clamp01(brushFalloffCurve.Evaluate(1f - normalizedDist));
            }
        }


        // Squared distance from 2D point p to the nearest point on 2D segment (a, b)
        private static float ScreenSegmentDistSqr(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 ab = b - a;
            float sqMag = ab.sqrMagnitude;

            if (sqMag < 0.0001f) return (p - a).sqrMagnitude;

            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / sqMag);

            return (a + ab * t - p).sqrMagnitude;
        }

        // True if point p is inside 2D triangle (a, b, c) using cross product signs
        private static bool PointInScreenTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float s0 = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
            float s1 = (c.x - b.x) * (p.y - b.y) - (c.y - b.y) * (p.x - b.x);
            float s2 = (a.x - c.x) * (p.y - c.y) - (a.y - c.y) * (p.x - c.x);
            return (s0 >= 0f && s1 >= 0f && s2 >= 0f) || (s0 <= 0f && s1 <= 0f && s2 <= 0f);
        }




        // EYEDROPPER

        // Nearest-vertex colour at the cursor - false if none found
        private bool GetNearestScreenColour(Vector2 mousePos, out Color colour)
        {
            colour = NeutralVertexColour;

            Camera camera = SceneView.currentDrawingSceneView?.camera ?? SceneView.lastActiveSceneView?.camera;
            if (camera == null) return false;

            // Rebuild dot cache and pick nearest dot fresh per call
            RefreshDotCache();

            if (_dotCache.Count == 0) return false;

            if (frontVertsOnly && _selectedTargets.Count > 0)
                GetCachedVisibleVerts(_selectedTargets[0].meshFilter, camera);

            int nearestDotIndex = GetNearestDotIndex(mousePos, camera, float.MaxValue, frontVertsOnly ? _visCache : null);
            if (nearestDotIndex < 0 || nearestDotIndex >= _dotCache.Count) return false;

            colour = _dotCache[nearestDotIndex].colour;
            return true;
        }

        // Returns nearest dot index within maxDist, or -1 if none
        private int GetNearestDotIndex(Vector2 mousePos, Camera camera, float maxDist, Dictionary<MeshFilter, bool[]> frontFacingByMesh = null)
        {
            int best = -1;
            float bestSqr = float.MaxValue;

            // Spatial grid for finite maxDist - full linear scan when maxDist is infinite (eyedropper)
            bool useGrid = maxDist < float.MaxValue && _dotGrid.Count > 0;
            if (useGrid)
                BuildDotCandidates(camera.transform.position, maxDist);

            EnsureGuiPosCache();

            int count = useGrid ? _dotCandidates.Count : _dotCache.Count;

            for (int ci = 0; ci < count; ci++)
            {
                int i = useGrid ? _dotCandidates[ci] : ci;
                VertexDot dot = _dotCache[i];

                // Fanned members use their fan-out screen pos
                Vector2 screenPos;
                List<int> group = (_dotGroupForIndex != null && i < _dotGroupForIndex.Length) ? _dotGroupForIndex[i] : null;
                bool isFannedMember = group != null && group == _fannedGroup;

                // Backface cull, but fanned members stay pickable
                if (!isFannedMember && frontFacingByMesh != null && frontFacingByMesh.TryGetValue(dot.meshFilter, out bool[] ff) && !IsVertexVisible(ff, dot.vertexIndex)) continue;

                Vector3 gui = _guiPosCache[i];
                if (gui.z < 0f) continue;

                screenPos = (Vector2)gui;
                if (isFannedMember)
                {
                    int memberIdx = group.IndexOf(i);
                    if (memberIdx >= 0)
                        screenPos = FanOutScreenPos(group, memberIdx, _fannedGroupCenter);
                }

                float sqr = (screenPos - mousePos).sqrMagnitude;

                // Coincident-screen dots are equivalent for painting - take first-found closest
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }
            return best;
        }

        // True if any two members of group differ in colour (small per-channel tolerance)
        private bool GroupHasMultipleColours(List<int> group)
        {
            if (group == null || group.Count < 2) return false;
            Color first = _dotCache[group[0]].colour;
            const float eps = 1f / 255f;
            for (int memberIndex = 1; memberIndex < group.Count; memberIndex++)
            {
                Color c = _dotCache[group[memberIndex]].colour;
                if (Mathf.Abs(c.r - first.r) > eps || Mathf.Abs(c.g - first.g) > eps ||
                    Mathf.Abs(c.b - first.b) > eps || Mathf.Abs(c.a - first.a) > eps)
                    return true;
            }
            return false;
        }

        // Hysteresis: tight enter radius, wider maintain radius once fanned
        private void UpdateFannedGroup(Vector2 mousePos)
        {
            List<int> prev = _fannedGroup;
            _fannedGroup = null;
            if (_dotGroupForIndex == null) return;
            EnsureGuiPosCache();
            float triggerSqr = FanTriggerPx * FanTriggerPx;
            float maintainRad = CurrentFanOutPx() + 12f;
            float maintainSqr = maintainRad * maintainRad;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _dotCache.Count; i++)
            {
                List<int> group = i < _dotGroupForIndex.Length ? _dotGroupForIndex[i] : null;
                if (group == null || group[0] != i) continue;
                // Nothing to inspect if every sibling already shares one colour
                if (!GroupHasMultipleColours(group)) continue;
                Vector3 gui = _guiPosCache[i];
                if (gui.z < 0f) continue;
                float sqr = ((Vector2)gui - mousePos).sqrMagnitude;
                float limitSqr = (group == prev) ? maintainSqr : triggerSqr;
                if (sqr < limitSqr && sqr < bestSqr)
                {
                    bestSqr = sqr;
                    _fannedGroup = group;
                    _fannedGroupCenter = (Vector2)gui;
                }
            }
        }

        private float[] _fanNaturalScratch;
        private float[] _fanWeightScratch;
        private int[] _fanSortedScratch;
        private int[] _fanPermScratch;
        private float[] _fanFinalScratch;
        private float _permBestMagSqr, _permBestSumSin, _permBestSumCos;
        private readonly Dictionary<List<int>, int[]> _lastFanPermByGroup = new();

        // Assign siblings to uniform 1/N slots, rotated to best align with face screen directions
        private bool ComputeFanFinalAngles(List<int> group, float[] outFinal)
        {
            int n = group.Count;
            float uniformGap = 2f * Mathf.PI / n;

            if (_fanNaturalScratch == null || _fanNaturalScratch.Length < n) _fanNaturalScratch = new float[n];
            if (_fanWeightScratch == null || _fanWeightScratch.Length < n) _fanWeightScratch = new float[n];
            if (_fanSortedScratch == null || _fanSortedScratch.Length < n) _fanSortedScratch = new int[n];
            if (_fanPermScratch == null || _fanPermScratch.Length < n) _fanPermScratch = new int[n];
            float[] natural = _fanNaturalScratch;
            float[] weight = _fanWeightScratch;
            int[] sorted = _fanSortedScratch;
            int[] perm = _fanPermScratch;

            // Screen-space natural angles per sibling
            bool anyNatural = false;
            for (int slotIndex = 0; slotIndex < n; slotIndex++)
            {
                int memberDotIndex = group[slotIndex];
                VertexDot member = _dotCache[memberDotIndex];
                Vector3 worldDir = GetFanWorldDir(member.meshFilter, member.vertexIndex);
                bool got = false;
                if (worldDir.sqrMagnitude > 1e-6f)
                {
                    Vector3 s0 = HandleUtility.WorldToGUIPointWithDepth(member.worldPosition);
                    Vector3 s1 = HandleUtility.WorldToGUIPointWithDepth(member.worldPosition + worldDir);
                    Vector2 dir = new Vector2(s1.x - s0.x, s1.y - s0.y);
                    if (dir.sqrMagnitude > 0.01f)
                    {
                        natural[slotIndex] = Mathf.Atan2(dir.y, dir.x);
                        anyNatural = true;
                        got = true;
                    }
                }
                if (!got)
                    natural[slotIndex] = (slotIndex + 0.5f) * uniformGap - Mathf.PI * 0.5f;
            }

            if (!anyNatural)
            {
                for (int slotIndex = 0; slotIndex < n; slotIndex++)
                {
                    outFinal[slotIndex] = (slotIndex + 0.5f) * uniformGap - Mathf.PI * 0.5f;
                    sorted[slotIndex] = slotIndex;
                }
                return false;
            }

            // Weight per sibling: face area scaled by front-facing factor
            Camera camera = SceneView.currentDrawingSceneView != null ? SceneView.currentDrawingSceneView.camera : (SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : null);
            Vector3 camPos = camera != null ? camera.transform.position : Vector3.zero;
            float totalWeight = 0f;
            for (int slotIndex = 0; slotIndex < n; slotIndex++)
            {
                VertexDot dot = _dotCache[group[slotIndex]];
                float frontFactor = 1f;
                if (camera != null)
                {
                    Vector3 viewDir = (dot.worldPosition - camPos).normalized;
                    frontFactor = Mathf.Max(0f, -Vector3.Dot(dot.worldNormal, viewDir));
                }
                weight[slotIndex] = GetFanFaceArea(dot.meshFilter, dot.vertexIndex) * frontFactor;
                totalWeight += weight[slotIndex];
            }
            if (totalWeight < 1e-6f)
                for (int slotIndex = 0; slotIndex < n; slotIndex++) weight[slotIndex] = 1f;

            // Search cyclic orderings for lowest weighted error
            for (int slotIndex = 0; slotIndex < n; slotIndex++) perm[slotIndex] = slotIndex;
            _permBestMagSqr = -1f;
            _permBestSumSin = 0f;
            _permBestSumCos = 0f;

            if (n <= 6)
                HeapsPermute(perm, 1, n - 1, natural, weight, n, uniformGap, sorted);
            else
            {
                // Fallback for large groups - just sort by natural angle
                for (int slotIndex = 0; slotIndex < n; slotIndex++) sorted[slotIndex] = slotIndex;
                for (int a = 1; a < n; a++)
                {
                    int key = sorted[a];
                    float keyVal = natural[key];
                    int b = a - 1;
                    while (b >= 0 && natural[sorted[b]] > keyVal) { sorted[b + 1] = sorted[b]; b--; }
                    sorted[b + 1] = key;
                }
                for (int slotIndex = 0; slotIndex < n; slotIndex++)
                {
                    float r = natural[sorted[slotIndex]] - slotIndex * uniformGap;
                    _permBestSumSin += Mathf.Sin(r) * weight[sorted[slotIndex]];
                    _permBestSumCos += Mathf.Cos(r) * weight[sorted[slotIndex]];
                }
                _permBestMagSqr = _permBestSumSin * _permBestSumSin + _permBestSumCos * _permBestSumCos;
            }

            // Prefer last frame's choice when within 10% of optimal - stops near-ties from flickering
            if (_lastFanPermByGroup.TryGetValue(group, out int[] cachedPerm) && cachedPerm.Length == n)
            {
                float cSumSin = 0f, cSumCos = 0f;
                for (int slotIndex = 0; slotIndex < n; slotIndex++)
                {
                    int sibling = cachedPerm[slotIndex];
                    float r = natural[sibling] - slotIndex * uniformGap;
                    cSumSin += weight[sibling] * Mathf.Sin(r);
                    cSumCos += weight[sibling] * Mathf.Cos(r);
                }
                float cMagSqr = cSumSin * cSumSin + cSumCos * cSumCos;
                if (cMagSqr >= _permBestMagSqr * FanPermAcceptRatio)
                {
                    for (int slotIndex = 0; slotIndex < n; slotIndex++) sorted[slotIndex] = cachedPerm[slotIndex];
                    _permBestSumSin = cSumSin;
                    _permBestSumCos = cSumCos;
                }
            }
            if (!_lastFanPermByGroup.TryGetValue(group, out int[] storePerm) || storePerm.Length != n)
            {
                storePerm = new int[n];
                _lastFanPermByGroup[group] = storePerm;
            }
            for (int slotIndex = 0; slotIndex < n; slotIndex++) storePerm[slotIndex] = sorted[slotIndex];

            float anchor = Mathf.Atan2(_permBestSumSin, _permBestSumCos);
            for (int slotIndex = 0; slotIndex < n; slotIndex++)
                outFinal[sorted[slotIndex]] = anchor + slotIndex * uniformGap;
            return true;
        }

        // Sum-vector magnitude of weighted residuals - higher means lower fit error
        private void EvaluatePerm(int[] perm, float[] natural, float[] weight, int n, float uniformGap, int[] bestPerm)
        {
            float sumSin = 0f, sumCos = 0f;
            for (int slotIndex = 0; slotIndex < n; slotIndex++)
            {
                int sibling = perm[slotIndex];
                float r = natural[sibling] - slotIndex * uniformGap;
                sumSin += weight[sibling] * Mathf.Sin(r);
                sumCos += weight[sibling] * Mathf.Cos(r);
            }
            float magSqr = sumSin * sumSin + sumCos * sumCos;
            if (magSqr > _permBestMagSqr)
            {
                _permBestMagSqr = magSqr;
                _permBestSumSin = sumSin;
                _permBestSumCos = sumCos;
                for (int slotIndex = 0; slotIndex < n; slotIndex++) bestPerm[slotIndex] = perm[slotIndex];
            }
        }

        // Heap's algorithm over perm[offset..offset+size-1]
        private void HeapsPermute(int[] perm, int offset, int size, float[] natural, float[] weight, int n, float uniformGap, int[] bestPerm)
        {
            if (size <= 1)
            {
                EvaluatePerm(perm, natural, weight, n, uniformGap, bestPerm);
                return;
            }
            for (int i = 0; i < size; i++)
            {
                HeapsPermute(perm, offset, size - 1, natural, weight, n, uniformGap, bestPerm);
                int swapIndex = (size % 2 == 0) ? offset + i : offset;
                (perm[swapIndex], perm[offset + size - 1]) = (perm[offset + size - 1], perm[swapIndex]);
            }
        }

        // Fan-out radius in pixels, scaled so sub-dots stay clickable at any dot size
        private float CurrentFanOutPx()
        {
            float dotDiameterPx = influenceDotSize * DotScreenDiameterFactor * HighlightDotScale;
            float chordFactor = 2f * Mathf.Sin(FanMinSeparationDeg * 0.5f * Mathf.Deg2Rad);
            float minRadius = (dotDiameterPx + FanGapPx) / chordFactor;
            return Mathf.Max(FanOutPx, minRadius);
        }

        // Screen-space position of a member sub-dot at its fan-out angle
        private Vector2 FanOutScreenPos(List<int> group, int memberIdxInGroup, Vector2 center)
        {
            int n = group.Count;
            if (_fanFinalScratch == null || _fanFinalScratch.Length < n)
                _fanFinalScratch = new float[n];
            ComputeFanFinalAngles(group, _fanFinalScratch);
            float a = _fanFinalScratch[memberIdxInGroup];
            return center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * CurrentFanOutPx();
        }

        // Vertex-cloud glyphs - `size` is a world-space radius
        private Texture2D _glyphCircleTex;
        private Texture2D _glyphTriangleTex;
        private Texture2D _glyphSquareTex;
        private Texture2D _glyphSquareTransparentTex;
        private Texture2D _glyphCircleHighlightedTex;
        private Texture2D _glyphTriangleHighlightedTex;
        private Texture2D _glyphSquareHighlightedTex;
        private Texture2D GetGlyphCircleTex()
        {
            if (_glyphCircleTex == null)
                _glyphCircleTex = IconLoader.LoadBundledTexture("PolyPaint_Circle");
            return _glyphCircleTex;
        }
        private Texture2D GetGlyphTriangleTex()
        {
            if (_glyphTriangleTex == null)
                _glyphTriangleTex = IconLoader.LoadBundledTexture("PolyPaint_Triangle");
            return _glyphTriangleTex;
        }
        private Texture2D GetGlyphSquareTex()
        {
            if (_glyphSquareTex == null)
                _glyphSquareTex = IconLoader.LoadBundledTexture("PolyPaint_Square");
            return _glyphSquareTex;
        }
        private Texture2D GetGlyphSquareTransparentTex()
        {
            if (_glyphSquareTransparentTex == null)
                _glyphSquareTransparentTex = IconLoader.LoadBundledTexture("PolyPaint_SquareTransparent");
            return _glyphSquareTransparentTex;
        }
        private Texture2D GetGlyphCircleHighlightedTex()
        {
            if (_glyphCircleHighlightedTex == null)
                _glyphCircleHighlightedTex = IconLoader.LoadBundledTexture("PolyPaint_Circle_Highlighted");
            return _glyphCircleHighlightedTex;
        }
        private Texture2D GetGlyphTriangleHighlightedTex()
        {
            if (_glyphTriangleHighlightedTex == null)
                _glyphTriangleHighlightedTex = IconLoader.LoadBundledTexture("PolyPaint_Triangle_Highlighted");
            return _glyphTriangleHighlightedTex;
        }
        private Texture2D GetGlyphSquareHighlightedTex()
        {
            if (_glyphSquareHighlightedTex == null)
                _glyphSquareHighlightedTex = IconLoader.LoadBundledTexture("PolyPaint_Square_Highlighted");
            return _glyphSquareHighlightedTex;
        }
        private void DrawCircleGlyph(Vector3 center, Camera camera, float size, Color colour)
            => DrawTexturedGlyph(GetGlyphCircleTex(), center, camera, size, colour);

        private void DrawTriangleGlyph(Vector3 center, Camera camera, float size, Color colour)
            => DrawTexturedGlyph(GetGlyphTriangleTex(), center, camera, size, colour);

        private void DrawSquareGlyph(Vector3 center, Camera camera, float size, Color colour)
            => DrawTexturedGlyph(GetGlyphSquareTex(), center, camera, size, colour);

        private void DrawSquareTransparentGlyph(Vector3 center, Camera camera, float size, Color colour)
            => DrawTexturedGlyph(GetGlyphSquareTransparentTex(), center, camera, size, colour);

        private void DrawColourSquareGlyph(Vector3 center, Camera camera, float size, Color colour, bool hasTransparency)
        {
            if (hasTransparency)
                DrawSquareTransparentGlyph(center, camera, size, colour);
            else
                DrawSquareGlyph(center, camera, size, colour);
        }

        // Selection highlight overlays tinted with AccentColour
        private void DrawSelectionHighlightSquare(Vector3 center, Camera camera, float size)
            => DrawTexturedGlyph(GetGlyphSquareHighlightedTex(), center, camera, size, AccentColour);
        private void DrawSelectionHighlightCircle(Vector3 center, Camera camera, float size)
            => DrawTexturedGlyph(GetGlyphCircleHighlightedTex(), center, camera, size, AccentColour);
        private void DrawSelectionHighlightTriangle(Vector3 center, Camera camera, float size)
            => DrawTexturedGlyph(GetGlyphTriangleHighlightedTex(), center, camera, size, AccentColour);

        // One legend entry - centred glyph over a centred label, tinted with the state colour, tooltip carried by both
        private void DrawNormalLegendEntry(Rect column, Texture2D glyphTex, Color glyphColour, float glyphSize, float labelWidth, float labelHeight, GUIContent label, GUIStyle labelStyle)
        {
            if (glyphTex == null) return;
            Rect glyphRect = new Rect(column.x + (column.width - glyphSize) * 0.5f, column.y, glyphSize, glyphSize);
            Color previousGuiColour = GUI.color;
            GUI.color = glyphColour;
            GUI.DrawTexture(glyphRect, glyphTex);
            GUI.color = previousGuiColour;
            // Invisible hover region so the glyph itself surfaces the same tooltip as the label
            GUI.Label(glyphRect, new GUIContent(string.Empty, label.tooltip), GUIStyle.none);
            // labelWidth independent from column.width so the label can extend past the column bounds
            Rect labelRect = new Rect(column.x + (column.width - labelWidth) * 0.5f, glyphRect.yMax + 2f, labelWidth, labelHeight);
            GUI.Label(labelRect, label, labelStyle);
        }

        // Glyph shape + colour for a shared-vert group's current normal state - clusters > 1 draws hard, a smooth glyph across split siblings tints yellow
        private readonly List<Vector3> _normalClusterScratch = new();
        private void PickNormalStateGlyph(List<int> group, out bool useHardShape, out Color colour)
        {
            float thresholdCos = Mathf.Cos(HardEdgeAngleThresholdDeg * Mathf.Deg2Rad);
            _normalClusterScratch.Clear();
            if (group != null)
            {
                for (int siblingIndex = 0; siblingIndex < group.Count; siblingIndex++)
                {
                    Vector3 siblingNormal = _dotCache[group[siblingIndex]].worldNormal;
                    if (siblingNormal.sqrMagnitude < 1e-12f) continue;
                    bool merged = false;
                    for (int clusterIndex = 0; clusterIndex < _normalClusterScratch.Count; clusterIndex++)
                        if (Vector3.Dot(_normalClusterScratch[clusterIndex], siblingNormal) >= thresholdCos) { merged = true; break; }
                    if (!merged) _normalClusterScratch.Add(siblingNormal);
                }
            }
            useHardShape = _normalClusterScratch.Count > 1;
            // Yellow when a smooth glyph sits on split siblings (e.g. UV seams)
            bool splitSmooth = !useHardShape && group != null && group.Count > 1;
            Color baseColour = useHardShape ? NormalHardColour : NormalSmoothColour;
            colour = splitSmooth ? NormalSplitColour : baseColour;
        }

        // Per-frame mask lookup caches
        private MeshFilter _maskLookupMeshFilter;
        private HashSet<int> _maskLookupSet;
        private readonly HashSet<List<int>> _maskedGroupsThisFrame = new HashSet<List<int>>();
        private bool _maskedGroupsBuilt;

        private void InvalidateMaskCaches()
        {
            _maskLookupMeshFilter = null;
            _maskLookupSet = null;
            _maskedGroupsBuilt = false;
            _maskedGroupsThisFrame.Clear();
        }

        // Cache the mask HashSet for `meshFilter` so the per-vert IsVertMasked hot loop skips repeated dictionary lookups
        private void EnsureMaskLookupForMesh(MeshFilter meshFilter)
        {
            if (meshFilter == _maskLookupMeshFilter) return;
            _maskLookupMeshFilter = meshFilter;
            _maskLookupSet = null;
            if (meshFilter != null && HasAnyMask)
                _selectionMaskByMeshFilter.TryGetValue(meshFilter, out _maskLookupSet);
        }

        // Precompute the set of shared-vert groups that have at least one masked sibling, so AnyGroupSiblingMasked is O(1) per call
        private void EnsureMaskedGroupsThisFrame()
        {
            if (_maskedGroupsBuilt) return;
            _maskedGroupsBuilt = true;
            _maskedGroupsThisFrame.Clear();

            if (!HasAnyMask || _dotGroupForIndex == null) return;

            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                MeshFilter meshFilter = _selectedTargets[targetIndex].meshFilter;
                if (meshFilter == null) continue;
                if (!_selectionMaskByMeshFilter.TryGetValue(meshFilter, out var mask) || mask.Count == 0) continue;

                foreach (int vertexIndex in mask)
                {
                    if (!_dotIndexMap.TryGetValue((meshFilter, vertexIndex), out int dotIdx)) continue;
                    if (dotIdx < 0 || dotIdx >= _dotGroupForIndex.Length) continue;
                    List<int> group = _dotGroupForIndex[dotIdx];
                    if (group != null && group.Count > 1)
                        _maskedGroupsThisFrame.Add(group);
                }
            }
        }

        private bool AnyGroupSiblingMasked(MeshFilter meshFilter, List<int> group)
        {
            if (group == null || !HasAnyMask) return false;
            EnsureMaskedGroupsThisFrame();
            return _maskedGroupsThisFrame.Contains(group);
        }

        private bool IsVertMasked(MeshFilter meshFilter, int vertexIndex)
        {
            if (meshFilter == null || !HasAnyMask) return false;
            EnsureMaskLookupForMesh(meshFilter);
            return _maskLookupSet != null && _maskLookupSet.Contains(vertexIndex);
        }

        private void DrawTexturedGlyph(Texture2D texture, Vector3 center, Camera camera, float size, Color colour)
        {
            if (texture == null) return;
            Vector3 centerGuiPoint = HandleUtility.WorldToGUIPointWithDepth(center);
            if (centerGuiPoint.z < 0f) return;
            Vector3 right = camera != null ? camera.transform.right : Vector3.right;
            Vector3 edgeGuiPoint = HandleUtility.WorldToGUIPointWithDepth(center + right * size);
            float pixelRadius = ((Vector2)edgeGuiPoint - (Vector2)centerGuiPoint).magnitude;
            if (pixelRadius < 0.5f) return;
            float diameter = pixelRadius * 2f;
            Rect rect = new Rect(centerGuiPoint.x - pixelRadius, centerGuiPoint.y - pixelRadius, diameter, diameter);

            Handles.BeginGUI();
            Color previousGuiColour = GUI.color;
            GUI.color = colour;
            GUI.DrawTexture(rect, texture);
            GUI.color = previousGuiColour;
            Handles.EndGUI();
        }

        private readonly Dictionary<Color32, int> _siblingColourCounts = new();

        private void ComputeDominantSiblingColour(List<int> group, out Color32 dominant, out int distinct, out bool anyTransparent)
        {
            _siblingColourCounts.Clear();
            Color32 dominantColour = default;
            int dominantColourCount = 0;
            anyTransparent = false;
            for (int i = 0; i < group.Count; i++)
            {
                Color32 siblingColour = _dotCache[group[i]].colour;
                if (siblingColour.a < 255) anyTransparent = true;
                _siblingColourCounts.TryGetValue(siblingColour, out int colourCount);
                colourCount++;
                _siblingColourCounts[siblingColour] = colourCount;
                if (colourCount > dominantColourCount)
                {
                    dominantColourCount = colourCount;
                    dominantColour = siblingColour;
                }
            }
            dominant = dominantColour;
            distinct = _siblingColourCounts.Count;
        }

        private GUIStyle _glyphCountLabelStyle;
        private void DrawGlyphCountLabel(Vector3 center, float worldRadius, int count, Color32 backingColour)
        {
            Vector3 centerGuiPoint = HandleUtility.WorldToGUIPointWithDepth(center);
            if (centerGuiPoint.z < 0f) return;
            Camera camera = SceneView.currentDrawingSceneView != null ? SceneView.currentDrawingSceneView.camera : SceneView.lastActiveSceneView?.camera;
            Vector3 right = camera != null ? camera.transform.right : Vector3.right;
            Vector3 edgeGuiPoint = HandleUtility.WorldToGUIPointWithDepth(center + right * worldRadius);
            float pixelRadius = ((Vector2)edgeGuiPoint - (Vector2)centerGuiPoint).magnitude;
            int fontSize = Mathf.RoundToInt(pixelRadius * 1.1f);
            if (fontSize < 7) return;

            float luminance = (backingColour.r * LuminanceR + backingColour.g * LuminanceG + backingColour.b * LuminanceB) / 255f;
            Color textColour = luminance < 0.55f ? Color.white : Color.black;

            if (_glyphCountLabelStyle == null)
                _glyphCountLabelStyle = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _glyphCountLabelStyle.fontSize = fontSize;
            _glyphCountLabelStyle.normal.textColor = textColour;

            float diameter = pixelRadius * 2f;
            Rect rect = new Rect(centerGuiPoint.x - pixelRadius, centerGuiPoint.y - pixelRadius, diameter, diameter);

            Handles.BeginGUI();
            GUI.Label(rect, count.ToString(), _glyphCountLabelStyle);
            Handles.EndGUI();
        }

        // Rebuild dot cache, spatial grid, and reverse-lookup map
        private void RefreshDotCache()
        {
            if (!__dotCacheDirty) return;

            _dotCache.Clear();
            // Group keys use local-space PosKey to match GetWeldSiblings / MeshEditState.siblingsByPos
            _dotPositionGroups.Clear();

            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                MeshFilter meshFilter = _selectedTargets[targetIndex].meshFilter;
                if (meshFilter == null) continue;
                Mesh mesh = meshFilter.sharedMesh;
                Transform meshTransform = meshFilter.transform;
                if (mesh == null) continue;
                Vector3[] verts = GetCachedVerts(mesh);
                Vector3[] normals = GetCachedNormals(mesh);
                Color32[] colours = EnsureColours(mesh);

                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 wn = normals != null && normals.Length == verts.Length ? meshTransform.TransformDirection(normals[i]).normalized : Vector3.up;
                    int dotIdx = _dotCache.Count;
                    _dotCache.Add(new VertexDot { meshFilter = meshFilter, vertexIndex = i, worldPosition = meshTransform.TransformPoint(verts[i]), worldNormal = wn, colour = colours[i] });

                    var positionKey = PosKey(verts[i]);
                    var groupKey = (meshFilter, positionKey.Item1, positionKey.Item2, positionKey.Item3);
                    if (!_dotPositionGroups.TryGetValue(groupKey, out List<int> dotIndices))
                        _dotPositionGroups.Add(groupKey, dotIndices = new List<int>());
                    dotIndices.Add(dotIdx);
                }
            }

            // Build spatial grid, reverse-lookup map, and target lookup alongside the flat list
            _dotGrid.Clear();
            _dotIndexMap.Clear();
            _targetByMeshFilter.Clear();
            for (int i = 0; i < _selectedTargets.Count; i++)
                if (_selectedTargets[i].meshFilter != null)
                    _targetByMeshFilter[_selectedTargets[i].meshFilter] = _selectedTargets[i];

            for (int i = 0; i < _dotCache.Count; i++)
            {
                var key = DotGridKey(_dotCache[i].worldPosition);
                if (!_dotGrid.TryGetValue(key, out List<int> bucket))
                    _dotGrid.Add(key, bucket = new List<int>());
                bucket.Add(i);
                _dotIndexMap[(_dotCache[i].meshFilter, _dotCache[i].vertexIndex)] = i;
            }

            // Reverse-lookup from dot index to position group
            if (_dotGroupForIndex == null || _dotGroupForIndex.Length < _dotCache.Count)
                _dotGroupForIndex = new List<int>[Mathf.Max(_dotCache.Count, 64)];
            for (int i = 0; i < _dotCache.Count; i++)
                _dotGroupForIndex[i] = null;
            foreach (List<int> group in _dotPositionGroups.Values)
            {
                if (group.Count < 2) continue;
                for (int memberIndex = 0; memberIndex < group.Count; memberIndex++)
                    _dotGroupForIndex[group[memberIndex]] = group;
            }

            // Invalidate the GUI position cache - screen projections need recomputing
            _guiPosCacheDirty = true;
            __dotCacheDirty = false;

            // Snapshot target matrices for AnyTargetTransformChanged to compare against next frame
            if (_cachedTargetMatrices.Length != _selectedTargets.Count)
                _cachedTargetMatrices = new Matrix4x4[_selectedTargets.Count];
            for (int i = 0; i < _selectedTargets.Count; i++)
                _cachedTargetMatrices[i] = _selectedTargets[i].meshFilter != null ? _selectedTargets[i].meshFilter.transform.localToWorldMatrix : Matrix4x4.identity;
        }

        private void InvalidateDotCache()
        {
            __dotCacheDirty = true;
            _visCacheDirty = true;
            _lastFanPermByGroup.Clear();
        }

        // Returns true if any selected target's transform has changed since the dot cache was last built
        private bool AnyTargetTransformChanged()
        {
            if (_cachedTargetMatrices.Length != _selectedTargets.Count) return true;

            for (int i = 0; i < _selectedTargets.Count; i++)
            {
                if (_selectedTargets[i].meshFilter == null) return true;

                if (_selectedTargets[i].meshFilter.transform.localToWorldMatrix != _cachedTargetMatrices[i]) return true;
            }

            return false;
        }

        private void InvalidateVisibilityCache()
        {
            _visCacheDirty = true;
        }

        // Ensures _guiPosCache holds up-to-date WorldToGUIPointWithDepth results for every dot
        private void EnsureGuiPosCache()
        {
            if (!_guiPosCacheDirty) return;

            _guiPosCacheDirty = false;

            if (_guiPosCache == null || _guiPosCache.Length < _dotCache.Count)
                System.Array.Resize(ref _guiPosCache, Mathf.Max(_dotCache.Count, 64));

            for (int i = 0; i < _dotCache.Count; i++)
                _guiPosCache[i] = HandleUtility.WorldToGUIPointWithDepth(_dotCache[i].worldPosition);
        }

        // Returns the grid cell key for a world-space position
        private static (int, int, int) DotGridKey(Vector3 pos) => (
            Mathf.FloorToInt(pos.x / DotGridCellSize),
            Mathf.FloorToInt(pos.y / DotGridCellSize),
            Mathf.FloorToInt(pos.z / DotGridCellSize));

        // Fill _dotCandidates with dots within worldRadius of center - sorted to preserve insertion order
        private void BuildDotCandidates(Vector3 center, float worldRadius, int alwaysInclude = -1)
        {
            _dotCandidates.Clear();
            _dotCandidateSet.Clear();

            int span = Mathf.CeilToInt(worldRadius / DotGridCellSize);
            int cx = Mathf.FloorToInt(center.x / DotGridCellSize);
            int cy = Mathf.FloorToInt(center.y / DotGridCellSize);
            int cz = Mathf.FloorToInt(center.z / DotGridCellSize);
            float radiusSqr = worldRadius * worldRadius;

            for (int dx = -span; dx <= span; dx++)
                for (int dy = -span; dy <= span; dy++)
                    for (int dz = -span; dz <= span; dz++)
                    {
                        // AABB-sphere test: nearest point on cell to center vs. radius
                        float nx = Mathf.Max((cx + dx) * DotGridCellSize, Mathf.Min(center.x, (cx + dx + 1) * DotGridCellSize));
                        float ny = Mathf.Max((cy + dy) * DotGridCellSize, Mathf.Min(center.y, (cy + dy + 1) * DotGridCellSize));
                        float nz = Mathf.Max((cz + dz) * DotGridCellSize, Mathf.Min(center.z, (cz + dz + 1) * DotGridCellSize));
                        float distSqr = (nx - center.x) * (nx - center.x) + (ny - center.y) * (ny - center.y) + (nz - center.z) * (nz - center.z);

                        if (distSqr > radiusSqr) continue;

                        if (!_dotGrid.TryGetValue((cx + dx, cy + dy, cz + dz), out List<int> bucket)) continue;

                        for (int i = 0; i < bucket.Count; i++)
                            if (_dotCandidateSet.Add(bucket[i]))
                                _dotCandidates.Add(bucket[i]);
                    }

            if (alwaysInclude >= 0 && _dotCandidateSet.Add(alwaysInclude))
                _dotCandidates.Add(alwaysInclude);

            // Sort by _dotCache index to preserve the insertion-order iteration the rest of the code expects
            _dotCandidates.Sort();
        }

        // True if vertexIndex is in-bounds and flagged visible in the mask
        private static bool IsVertexVisible(bool[] visMask, int vertexIndex)
        {
            return (uint)vertexIndex < (uint)visMask.Length && visMask[vertexIndex];
        }

        // Face-normal-only pass for a single mesh - used before the shared depth grid is built
        private bool[] BuildFrontFacingFallback(MeshFilter meshFilter, Camera camera)
        {
            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null) return null;

            Transform meshTransform = meshFilter.transform;
            Vector3[] verts = GetCachedVerts(mesh);
            int[] tris = GetCachedTris(mesh);
            int vertexCount = verts.Length;

            bool[] result = EnsureVisArray(meshFilter, vertexCount);
            System.Array.Clear(result, 0, vertexCount);

            Vector3 camPos = camera.transform.position;
            // Odd-count negative scale flips winding (and the cross-product normal) - flip the comparison
            Vector3 s = meshTransform.lossyScale;
            bool invertedWinding = s.x * s.y * s.z < 0f;

            int triangleIndexCount = tris.Length - tris.Length % 3;
            for (int i = 0; i < triangleIndexCount; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                if ((uint)a >= (uint)vertexCount || (uint)b >= (uint)vertexCount || (uint)c >= (uint)vertexCount) continue;
                Vector3 wa = meshTransform.TransformPoint(verts[a]);
                Vector3 wb = meshTransform.TransformPoint(verts[b]);
                Vector3 wc = meshTransform.TransformPoint(verts[c]);
                float d = Vector3.Dot(Vector3.Cross(wb - wa, wc - wa), camPos - (wa + wb + wc) / 3f);
                if (invertedWinding ? d < 0f : d > 0f)
                {
                    result[a] = true;
                    result[b] = true;
                    result[c] = true;
                }
            }

            return result;
        }




        // VISIBILITY CACHES

        // Full rebuild - single triangle walk per target, cached world+viewport verts, shared depth grid
        private void RebuildVisibilityCache(Camera camera)
        {
            for (int i = 0; i < _occGrid.Length; i++) _occGrid[i] = float.MaxValue;

            Vector3 camPos = camera.transform.position;

            // Phase 1: per-target - cache world+viewport verts, mark front-facing, rasterise depth grid
            foreach (var target in _selectedTargets)
            {
                MeshFilter meshFilter = target.meshFilter;
                if (meshFilter == null) continue;
                Mesh mesh = meshFilter.sharedMesh;
                if (mesh == null) continue;

                Transform meshTransform = meshFilter.transform;
                Vector3[] verts = GetCachedVerts(mesh);
                int[] tris = GetCachedTris(mesh);
                int vertexCount = verts.Length;

                Vector3[] worldVerts = EnsureScratch(_visWorldScratch, meshFilter, vertexCount);
                Vector3[] viewportVerts = EnsureScratch(_visViewportScratch, meshFilter, vertexCount);
                bool[] frontFacing = EnsureVisArray(meshFilter, vertexCount);
                System.Array.Clear(frontFacing, 0, vertexCount);

                // One TransformPoint + one WorldToViewportPoint per vert, shared across all incident triangles
                for (int v = 0; v < vertexCount; v++)
                {
                    Vector3 wp = meshTransform.TransformPoint(verts[v]);
                    worldVerts[v] = wp;
                    viewportVerts[v] = camera.WorldToViewportPoint(wp);
                }

                // Odd-count negative scale flips winding (and the cross-product normal) - flip the comparison
                Vector3 s = meshTransform.lossyScale;
                bool invertedWinding = s.x * s.y * s.z < 0f;

                int triangleIndexCount = tris.Length - tris.Length % 3;
                for (int i = 0; i < triangleIndexCount; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    if ((uint)a >= (uint)vertexCount || (uint)b >= (uint)vertexCount || (uint)c >= (uint)vertexCount) continue;

                    // Face-normal test
                    Vector3 wa = worldVerts[a], wb = worldVerts[b], wc = worldVerts[c];
                    float d = Vector3.Dot(Vector3.Cross(wb - wa, wc - wa), camPos - (wa + wb + wc) / 3f);
                    if (invertedWinding ? d < 0f : d > 0f)
                    {
                        frontFacing[a] = true;
                        frontFacing[b] = true;
                        frontFacing[c] = true;
                    }

                    // Depth grid rasterisation
                    Vector3 va = viewportVerts[a], vb = viewportVerts[b], vc = viewportVerts[c];
                    if (va.z <= 0f || vb.z <= 0f || vc.z <= 0f) continue;

                    // Grid-space coordinates (viewport 0..1 → grid 0..OccGridW/H)
                    float ax = va.x * OccGridW, ay = va.y * OccGridH, da = va.z;
                    float bx = vb.x * OccGridW, by = vb.y * OccGridH, db = vb.z;
                    float cx = vc.x * OccGridW, cy = vc.y * OccGridH, dc = vc.z;

                    int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ax, Mathf.Min(bx, cx))));
                    int x1 = Mathf.Min(OccGridW - 1, Mathf.CeilToInt(Mathf.Max(ax, Mathf.Max(bx, cx))));
                    int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ay, Mathf.Min(by, cy))));
                    int y1 = Mathf.Min(OccGridH - 1, Mathf.CeilToInt(Mathf.Max(ay, Mathf.Max(by, cy))));

                    float denom = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy);
                    if (Mathf.Abs(denom) < 0.0001f) continue;

                    for (int gx = x0; gx <= x1; gx++)
                        for (int gy = y0; gy <= y1; gy++)
                        {
                            float px = gx + 0.5f, py = gy + 0.5f;
                            float u = ((by - cy) * (px - cx) + (cx - bx) * (py - cy)) / denom;
                            float vw = ((cy - ay) * (px - cx) + (ax - cx) * (py - cy)) / denom;
                            float w = 1f - u - vw;
                            if (u < 0f || vw < 0f || w < 0f) continue;
                            float depth = u * da + vw * db + w * dc;
                            int gridIndex = gy * OccGridW + gx;
                            if (depth < _occGrid[gridIndex])
                                _occGrid[gridIndex] = depth;
                        }
                }
            }

            // Phase 2: filter front-facing verts against the completed depth grid
            const float depthBias = 0.05f;
            foreach (var target in _selectedTargets)
            {
                MeshFilter meshFilter = target.meshFilter;
                if (meshFilter == null) continue;
                if (!_visCache.TryGetValue(meshFilter, out bool[] visible)) continue;
                if (!_visViewportScratch.TryGetValue(meshFilter, out Vector3[] viewportVerts)) continue;

                int vertexCount = visible.Length;
                for (int v = 0; v < vertexCount; v++)
                {
                    if (!visible[v]) continue;
                    Vector3 vp = viewportVerts[v];
                    if (vp.z <= 0f) { visible[v] = false; continue; }

                    int gx = Mathf.Clamp(Mathf.FloorToInt(vp.x * OccGridW), 0, OccGridW - 1);
                    int gy = Mathf.Clamp(Mathf.FloorToInt(vp.y * OccGridH), 0, OccGridH - 1);
                    float minDepth = _occGrid[gy * OccGridW + gx];
                    if (vp.z > minDepth * (1f + depthBias))
                        visible[v] = false;
                }
            }
        }

        // Reuse a bool[] sized to vertexCount, or allocate one
        private bool[] EnsureVisArray(MeshFilter meshFilter, int size)
        {
            if (!_visCache.TryGetValue(meshFilter, out bool[] arr) || arr.Length != size)
            {
                arr = new bool[size];
                _visCache[meshFilter] = arr;
            }
            return arr;
        }

        // Reuse a Vector3[] scratch array sized at least to vertexCount, or allocate one
        private static Vector3[] EnsureScratch(Dictionary<MeshFilter, Vector3[]> pool, MeshFilter meshFilter, int size)
        {
            if (!pool.TryGetValue(meshFilter, out Vector3[] arr) || arr.Length < size)
            {
                arr = new Vector3[size];
                pool[meshFilter] = arr;
            }
            return arr;
        }

        // Visible verts = front-facing + not occluded by the shared depth grid
        private bool[] GetCachedVisibleVerts(MeshFilter meshFilter, Camera camera)
        {
            if (!frontVertsOnly || camera == null || meshFilter == null) return null;

            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null) return null;

            bool camMoved = _visCacheDirty ||
                Vector3.Distance(_visCamPos, camera.transform.position) > 0.5f ||
                Quaternion.Angle(_visCamRot, camera.transform.rotation) > 2f;

            if (camMoved && Event.current != null && Event.current.type == EventType.Repaint)
            {
                _visCamPos = camera.transform.position;
                _visCamRot = camera.transform.rotation;
                _visCacheDirty = false;
                RebuildVisibilityCache(camera);
            }

            if (_visCache.TryGetValue(meshFilter, out bool[] cached) && cached.Length == mesh.vertexCount)
                return cached;

            // Fallback before first Repaint - face-normal only, no occlusion
            return BuildFrontFacingFallback(meshFilter, camera);
        }


        // Enables the vertex cloud when entering eyedropper mode, saving prior state for restore
        private void StartEyedropper()
        {
            if (!eyedropperMode && !targetColourEyedropperMode && !swapColourEyedropperMode)
            {
                _cloudBeforeEyedropper = showVertexCloud;
                if (!showVertexCloud)
                {
                    showVertexCloud = true;
                    InvalidateDotCache();
                }
            }
        }

        // Restores vertex cloud to its pre-eyedropper state when exiting
        private void StopEyedropper()
        {
            if (!_cloudBeforeEyedropper)
                showVertexCloud = false;
        }

        // Returns true if any eyedropper mode is currently active
        private bool AnyEyedropperActive() => eyedropperMode || targetColourEyedropperMode || swapColourEyedropperMode;

        // Activates or deactivates one eyedropper mode, ensuring only one can be active at a time. Not recorded on the undo stack - eyedropper is a transient tool mode, only the sampled colour result belongs in undo history
        private void SetEyedropperActive(ref bool field, bool active)
        {
            if (active)
            {
                StartEyedropper();
                eyedropperMode = targetColourEyedropperMode = swapColourEyedropperMode = false;
                _isPainting = false;
                field = true;
                InvalidateDotCache();
            }
            else
            {
                field = false;
                StopEyedropper();
            }
            RefreshSceneCursorImmediate();
            SceneView.RepaintAll();
        }


        // True while suppressing dots/paint during camera motion (non-realtime mode)
        private bool IsCameraMoving() => !realtimeVisualisation && _cameraMovedTime >= 0 && (EditorApplication.timeSinceStartup - _cameraMovedTime) < CameraStoppedGraceSeconds;


        private void CancelAllEyedroppers()
        {
            eyedropperMode = targetColourEyedropperMode = swapColourEyedropperMode = false;
            StopEyedropper();
            _isPainting = false;
            RefreshSceneCursorImmediate();
        }


        // SELECTION MASK helpers

        private bool AnySelectionModeActive() => marqueeMode || lassoMode;

        // Mirrors StartEyedropper - force cloud on and remember the prior state so StopSelectionMode can restore it
        private void StartSelectionMode()
        {
            if (!marqueeMode && !lassoMode)
            {
                _cloudBeforeSelectionMode = showVertexCloud;
                if (!showVertexCloud)
                {
                    showVertexCloud = true;
                    InvalidateDotCache();
                }
            }
        }

        // Restore the cloud toggle to whatever it was before StartSelectionMode
        private void StopSelectionMode()
        {
            if (!_cloudBeforeSelectionMode)
                showVertexCloud = false;
        }

        // Toggle a selection mode - cancels the other selection mode + any active eyedropper. Not recorded on the undo stack - marquee / lasso are transient tool modes, only the committed mask belongs in undo history
        private void SetSelectionModeActive(ref bool field, bool active)
        {
            if (active)
            {
                CancelAllEyedroppers();
                StartSelectionMode();
                marqueeMode = lassoMode = false;
                _isPainting = false;
                _isDraggingSelection = false;
                _lassoPoints.Clear();
                field = true;
                InvalidateDotCache();
            }
            else
            {
                // Roll back an in-progress drag so disabling the mode mid-drag doesn't leave the preview committed
                if (_isDraggingSelection && _dragStartMask != null)
                    RestoreDragStartMask();
                _dragStartMask = null; _dragStartMaskPositions = null;
                field = false;
                _isDraggingSelection = false;
                _lassoPoints.Clear();
                StopSelectionMode();
            }
            RefreshSceneCursorImmediate();
            Repaint();
            SceneView.RepaintAll();
        }

        // Cancel any in-flight selection drag when the editor loses OS focus (dialog, alt-tab) so the preview doesn't stick around
        private void OnEditorFocusChanged(bool focused)
        {
            if (focused || !_isDraggingSelection) return;
            CancelSelectionModes();
            Repaint();
            SceneView.RepaintAll();
        }

        private void CancelSelectionModes()
        {
            bool wasDragging = _isDraggingSelection;
            // Roll back any in-progress preview so Esc / mid-drag cancel leaves the pre-drag mask intact
            if (_isDraggingSelection && _dragStartMask != null)
                RestoreDragStartMask();
            _dragStartMask = null; _dragStartMaskPositions = null;
            bool wasActive = marqueeMode || lassoMode;
            marqueeMode = lassoMode = false;
            _isDraggingSelection = false;
            _lassoPoints.Clear();
            if (wasActive)
            {
                // Only restore the pre-selection cloud state when cancelling without a drag, a mid-drag cancel keeps the cloud on
                if (!wasDragging)
                    StopSelectionMode();
                RefreshSceneCursorImmediate();
            }
        }


        private bool HasAnyMask => _selectionMaskByMeshFilter.Count > 0;

        private int TotalSelectionMaskCount()
        {
            if (!HasAnyMask) return 0;

            int total = 0;
            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                var meshFilter = _selectedTargets[targetIndex].meshFilter;
                if (meshFilter == null) continue;
                if (_selectionMaskByMeshFilter.TryGetValue(meshFilter, out var mask))
                    total += mask.Count;
            }
            return total;
        }

        private HashSet<int> GetSelectionMask(MeshFilter meshFilter)
        {
            if (meshFilter == null) return null;
            _selectionMaskByMeshFilter.TryGetValue(meshFilter, out var mask);
            return mask;
        }

        // Main writer, takes vert indices and stores both the indices and the derived position snapshot
        private void SetMaskFromIndices(MeshFilter meshFilter, HashSet<int> indices)
        {
            if (meshFilter == null) return;
            if (indices == null || indices.Count == 0 || meshFilter.sharedMesh == null)
            {
                _selectionMaskByMeshFilter.Remove(meshFilter);
                _maskPositionsByMeshFilter.Remove(meshFilter);
                InvalidateMaskCaches();
                SyncMaskToSerial();
                return;
            }

            Vector3[] verts = meshFilter.sharedMesh.vertices;
            var positions = new HashSet<(int, int, int)>();
            foreach (int vertexIndex in indices)
                if (vertexIndex >= 0 && vertexIndex < verts.Length)
                    positions.Add(PosKey(verts[vertexIndex]));

            _selectionMaskByMeshFilter[meshFilter] = indices;
            _maskPositionsByMeshFilter[meshFilter] = positions;
            InvalidateMaskCaches();
            SyncMaskToSerial();
        }

        // Main writer, takes positions and derives current vert indices against the mesh state
        private void SetMaskFromPositions(MeshFilter meshFilter, HashSet<(int, int, int)> positions)
        {
            if (meshFilter == null) return;
            if (positions == null || positions.Count == 0 || meshFilter.sharedMesh == null)
            {
                _selectionMaskByMeshFilter.Remove(meshFilter);
                _maskPositionsByMeshFilter.Remove(meshFilter);
                InvalidateMaskCaches();
                SyncMaskToSerial();
                return;
            }

            Vector3[] verts = meshFilter.sharedMesh.vertices;
            var rebuilt = new HashSet<int>();
            for (int vertexIndex = 0; vertexIndex < verts.Length; vertexIndex++)
                if (positions.Contains(PosKey(verts[vertexIndex])))
                    rebuilt.Add(vertexIndex);

            if (rebuilt.Count > 0)
            {
                _selectionMaskByMeshFilter[meshFilter] = rebuilt;
                _maskPositionsByMeshFilter[meshFilter] = positions;
            }
            else
            {
                _selectionMaskByMeshFilter.Remove(meshFilter);
                _maskPositionsByMeshFilter.Remove(meshFilter);
            }
            InvalidateMaskCaches();
            SyncMaskToSerial();
        }

        // Clear the mask for a single mesh (both dicts)
        private void ClearMaskForMesh(MeshFilter meshFilter)
        {
            if (meshFilter == null) return;
            _selectionMaskByMeshFilter.Remove(meshFilter);
            _maskPositionsByMeshFilter.Remove(meshFilter);
            InvalidateMaskCaches();
            SyncMaskToSerial();
        }

        // Clear all masks (both dicts)
        private void ClearAllMasks()
        {
            if (!HasAnyMask && _maskPositionsByMeshFilter.Count == 0) return;
            _selectionMaskByMeshFilter.Clear();
            _maskPositionsByMeshFilter.Clear();
            InvalidateMaskCaches();
            SyncMaskToSerial();
        }

        // Lazily create the hidden SO that backs mask undo - kept off-disk with HideAndDontSave since it exists only for undo purposes
        private void EnsureMaskUndoStore()
        {
            if (_maskUndoStore != null) return;
            _maskUndoStore = ScriptableObject.CreateInstance<MaskUndoStore>();
            _maskUndoStore.hideFlags = HideFlags.HideAndDontSave;
        }

        // Copy the runtime mask dicts into the given serialised list
        private void WriteMaskEntries(List<MaskSerialEntry> entries)
        {
            entries.Clear();
            foreach (var kvp in _selectionMaskByMeshFilter)
            {
                var entry = new MaskSerialEntry { meshFilter = kvp.Key };
                foreach (int vertexIndex in kvp.Value) entry.indices.Add(vertexIndex);
                if (_maskPositionsByMeshFilter.TryGetValue(kvp.Key, out var positions))
                    foreach (var (x, y, z) in positions) entry.positions.Add(new Vector3Int(x, y, z));
                entries.Add(entry);
            }
            // Meshes with positions but no active index set (rare - restore path clears indices when nothing maps) are also preserved
            foreach (var kvp in _maskPositionsByMeshFilter)
            {
                if (_selectionMaskByMeshFilter.ContainsKey(kvp.Key)) continue;
                var entry = new MaskSerialEntry { meshFilter = kvp.Key };
                foreach (var (x, y, z) in kvp.Value) entry.positions.Add(new Vector3Int(x, y, z));
                entries.Add(entry);
            }
        }

        // Rebuild the runtime mask dicts from a serialised list
        private void ReadMaskEntries(List<MaskSerialEntry> entries)
        {
            _selectionMaskByMeshFilter.Clear();
            _maskPositionsByMeshFilter.Clear();
            if (entries != null)
            {
                foreach (var entry in entries)
                {
                    if (entry.meshFilter == null) continue;
                    if (entry.indices != null && entry.indices.Count > 0)
                        _selectionMaskByMeshFilter[entry.meshFilter] = new HashSet<int>(entry.indices);
                    if (entry.positions != null && entry.positions.Count > 0)
                    {
                        var set = new HashSet<(int, int, int)>();
                        foreach (var p in entry.positions) set.Add((p.x, p.y, p.z));
                        _maskPositionsByMeshFilter[entry.meshFilter] = set;
                    }
                }
            }
            InvalidateMaskCaches();
        }

        // Mirror the runtime mask dicts into the serialised backing list so Unity's undo system can snapshot them
        private void SyncMaskToSerial()
        {
            EnsureMaskUndoStore();
            WriteMaskEntries(_maskUndoStore.entries);
        }

        // Rebuild the runtime mask dicts from the serialised backing after Unity restores the undo store's state
        private void SyncMaskFromSerial()
        {
            ReadMaskEntries(_maskUndoStore != null ? _maskUndoStore.entries : null);
        }

        // Snapshot the current mask onto a serialised field so it survives assembly reload
        private void SaveMaskForReload()
        {
            if (_maskEntriesForReload == null) _maskEntriesForReload = new List<MaskSerialEntry>();
            WriteMaskEntries(_maskEntriesForReload);
        }

        // Drain any mask entries captured before the last assembly reload back into the runtime dicts
        private void RestoreMaskAfterReload()
        {
            if (_maskEntriesForReload == null || _maskEntriesForReload.Count == 0) return;
            ReadMaskEntries(_maskEntriesForReload);
            _maskEntriesForReload.Clear();
        }

        // Snapshot the current mask onto Unity's undo stack as its own history entry
        private void RecordMaskUndo(string name)
        {
            EnsureMaskUndoStore();
            SyncMaskToSerial();
            UnityEditor.Undo.RegisterCompleteObjectUndo(_maskUndoStore, name);
        }

        // Compare the live selection mask to a captured snapshot - lets callers skip recording an undo entry for a no-op commit
        private bool SelectionMaskEquals(Dictionary<MeshFilter, HashSet<int>> other)
        {
            if (other == null) return _selectionMaskByMeshFilter.Count == 0;
            if (_selectionMaskByMeshFilter.Count != other.Count) return false;
            foreach (var kvp in _selectionMaskByMeshFilter)
            {
                if (!other.TryGetValue(kvp.Key, out var otherMask)) return false;
                if (!kvp.Value.SetEquals(otherMask)) return false;
            }
            return true;
        }

        // Main mask gate for actions, so only the vertex cloud sees the unfiltered vert set
        private bool TryGetActionableVerts(MeshFilter meshFilter, out HashSet<int> actionable)
        {
            actionable = GetSelectionMask(meshFilter);
            return actionable != null && actionable.Count > 0;
        }

        // Reads the position snapshot for a mesh, safe to hand to RestoreMaskFromPositions after a topology change
        private HashSet<(int, int, int)> SnapshotMaskPositions(MeshFilter meshFilter)
        {
            if (meshFilter == null) return null;
            return _maskPositionsByMeshFilter.TryGetValue(meshFilter, out var positions) ? positions : null;
        }

        // Rebuild vert indices from a position snapshot after a topology-changing op
        private void RestoreMaskFromPositions(MeshFilter meshFilter, HashSet<(int, int, int)> positions)
            => SetMaskFromPositions(meshFilter, positions);

        private void ClearSelectionMask()
        {
            if (!HasAnyMask && _maskPositionsByMeshFilter.Count == 0) return;
            RecordMaskUndo("PolyPaint Clear Vertex Mask");
            ClearAllMasks();
            Repaint();
            SceneView.RepaintAll();
        }

        // Snapshot of the mask at drag start, restored each frame so the in-progress shape can re-apply live
        private Dictionary<MeshFilter, HashSet<int>> _dragStartMask;
        private Dictionary<MeshFilter, HashSet<(int, int, int)>> _dragStartMaskPositions;

        private void SaveDragStartMask()
        {
            _dragStartMask = new Dictionary<MeshFilter, HashSet<int>>();
            foreach (var kvp in _selectionMaskByMeshFilter)
                _dragStartMask[kvp.Key] = new HashSet<int>(kvp.Value);
            _dragStartMaskPositions = new Dictionary<MeshFilter, HashSet<(int, int, int)>>();
            foreach (var kvp in _maskPositionsByMeshFilter)
                _dragStartMaskPositions[kvp.Key] = new HashSet<(int, int, int)>(kvp.Value);
        }

        private void RestoreDragStartMask()
        {
            if (_dragStartMask == null) return;
            _selectionMaskByMeshFilter.Clear();
            _maskPositionsByMeshFilter.Clear();
            foreach (var kvp in _dragStartMask)
                _selectionMaskByMeshFilter[kvp.Key] = new HashSet<int>(kvp.Value);
            if (_dragStartMaskPositions != null)
                foreach (var kvp in _dragStartMaskPositions)
                    _maskPositionsByMeshFilter[kvp.Key] = new HashSet<(int, int, int)>(kvp.Value);
            SyncMaskToSerial();
            InvalidateMaskCaches();
        }

        // Re-run the current drag shape against the pre-drag mask so highlights reflect what a MouseUp would commit
        private void UpdateSelectionPreview(bool shift, bool subtract)
        {
            RestoreDragStartMask();
            if (marqueeMode)
                ApplyMarqueeToMask(_selectionDragStart, _selectionDragCurrent, shift, subtract);
            else if (lassoMode && _lassoPoints.Count >= 3)
                ApplyLassoToMask(_lassoPoints, shift, subtract);
        }

        // SceneView mouse-input handler for marquee/lasso: MouseDown snapshots, drag previews, MouseUp commits, RMB cancels
        private void HandleSelectionDrag(Event e, SceneView sceneView)
        {
            // Right-click cancels an active drag or exits selection mode - roll back any in-progress preview
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.ContextClick) && e.button == 1)
            {
                if (_isDraggingSelection)
                    RestoreDragStartMask();
                _dragStartMask = null; _dragStartMaskPositions = null;
                CancelSelectionModes();
                Repaint();
                SceneView.RepaintAll();
                e.Use();
                return;
            }

            if (e.button != 0 || e.alt) return;

            if (e.type == EventType.MouseDown)
            {
                _isDraggingSelection = true;
                _selectionDragStart = e.mousePosition;
                _selectionDragCurrent = e.mousePosition;
                _lassoPoints.Clear();
                if (lassoMode)
                    _lassoPoints.Add(e.mousePosition);
                SaveDragStartMask();
                e.Use();
                sceneView.Repaint();
                return;
            }

            if (e.type == EventType.MouseDrag && _isDraggingSelection)
            {
                _selectionDragCurrent = e.mousePosition;
                if (lassoMode)
                {
                    if (_lassoPoints.Count == 0 || (_lassoPoints[_lassoPoints.Count - 1] - e.mousePosition).sqrMagnitude >= LassoPointMinPx * LassoPointMinPx)
                        _lassoPoints.Add(e.mousePosition);
                }
                UpdateSelectionPreview(e.shift, e.control || e.command);
                e.Use();
                sceneView.Repaint();
                return;
            }

            if (e.type == EventType.MouseUp && _isDraggingSelection)
            {
                _isDraggingSelection = false;
                _selectionDragCurrent = e.mousePosition;

                bool shift = e.shift;
                bool subtract = e.control || e.command;

                if (lassoMode && (_lassoPoints.Count == 0 || _lassoPoints[_lassoPoints.Count - 1] != e.mousePosition))
                    _lassoPoints.Add(e.mousePosition);

                // Roll the runtime mask back to its pre-drag state so the undo snapshot captures the true "before" instead of the drag preview
                RestoreDragStartMask();
                var preCommitMask = _dragStartMask;
                string maskUndoName = subtract ? "PolyPaint Subtract Vertex Mask" : (shift ? "PolyPaint Add Vertex Mask" : (marqueeMode ? "PolyPaint Marquee Vertex Mask" : "PolyPaint Lasso Vertex Mask"));
                PushUndo(maskUndoName);
                RecordMaskUndo(maskUndoName);

                // Commit the final shape
                if (marqueeMode)
                    ApplyMarqueeToMask(_selectionDragStart, _selectionDragCurrent, shift, subtract);
                else if (lassoMode && _lassoPoints.Count >= 3)
                    ApplyLassoToMask(_lassoPoints, shift, subtract);
                _dragStartMask = null; _dragStartMaskPositions = null;

                if (!SelectionMaskEquals(preCommitMask))
                    NoteMeshEdit();
                FinaliseUndo();

                _lassoPoints.Clear();
                marqueeMode = false;
                lassoMode = false;
                // Keep the vertex cloud on if the commit produced a mask, otherwise restore the pre-selection state
                if (HasAnyMask)
                    showVertexCloud = true;
                else
                    StopSelectionMode();
                RefreshSceneCursorImmediate();
                e.Use();
                Repaint();
                SceneView.RepaintAll();
                return;
            }
        }

        private void ApplyMarqueeToMask(Vector2 a, Vector2 b, bool shiftAdd, bool subtract)
        {
            Rect rect = new Rect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
            if (rect.width < 1f && rect.height < 1f) return;
            ApplySelectionShape(shiftAdd, subtract, (meshFilter, vertexIndex, gui) => rect.Contains(gui));
        }

        private void ApplyLassoToMask(List<Vector2> polygon, bool shiftAdd, bool subtract)
        {
            float minX = polygon[0].x, maxX = polygon[0].x, minY = polygon[0].y, maxY = polygon[0].y;
            for (int i = 1; i < polygon.Count; i++)
            {
                var p = polygon[i];
                if (p.x < minX) minX = p.x; else if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y; else if (p.y > maxY) maxY = p.y;
            }

            ApplySelectionShape(shiftAdd, subtract, (meshFilter, vertexIndex, gui) =>
            {
                if (gui.x < minX || gui.x > maxX || gui.y < minY || gui.y > maxY) return false;
                return PointInPolygon(polygon, gui);
            });
        }

        private void ApplySelectionShape(bool shiftAdd, bool subtract, System.Func<MeshFilter, int, Vector2, bool> contains)
        {
            EnsureGuiPosCache();
            Camera camera = SceneView.currentDrawingSceneView?.camera ?? SceneView.lastActiveSceneView?.camera;

            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                MeshFilter meshFilter = _selectedTargets[targetIndex].meshFilter;
                if (meshFilter == null || meshFilter.sharedMesh == null) continue;

                bool[] visible = GetCachedVisibleVerts(meshFilter, camera);

                HashSet<int> hits = new HashSet<int>();
                int vertCount = meshFilter.sharedMesh.vertexCount;
                for (int vertexIndex = 0; vertexIndex < vertCount; vertexIndex++)
                {
                    if (visible != null && !IsVertexVisible(visible, vertexIndex)) continue;
                    if (!_dotIndexMap.TryGetValue((meshFilter, vertexIndex), out int dotIdx) || dotIdx < 0 || dotIdx >= _guiPosCache.Length) continue;

                    Vector3 gui = _guiPosCache[dotIdx];
                    if (gui.z < 0f) continue;

                    if (contains(meshFilter, vertexIndex, (Vector2)gui))
                        hits.Add(vertexIndex);
                }

                // Selection treats a shared-vert group as one unit, fanning out to every neighbour regardless of mode
                var editMesh = meshFilter.sharedMesh;
                List<int>[] siblings = GetWeldSiblings(editMesh);
                if (siblings != null && hits.Count > 0)
                {
                    var scratch = new List<int>(hits);
                    for (int scratchIndex = 0; scratchIndex < scratch.Count; scratchIndex++)
                    {
                        List<int> group = scratch[scratchIndex] < siblings.Length ? siblings[scratch[scratchIndex]] : null;
                        if (group == null) continue;
                        for (int memberIndex = 0; memberIndex < group.Count; memberIndex++)
                            hits.Add(group[memberIndex]);
                    }
                }

                bool hasExisting = _selectionMaskByMeshFilter.TryGetValue(meshFilter, out var existing);
                HashSet<int> resulting;
                if (subtract)
                {
                    // Ctrl with no existing mask must not create one - subtracting from nothing stays nothing
                    if (!hasExisting) resulting = new HashSet<int>();
                    else
                    {
                        existing.ExceptWith(hits);
                        resulting = existing;
                    }
                }
                else if (shiftAdd)
                {
                    if (!hasExisting) resulting = hits;
                    else
                    {
                        existing.UnionWith(hits);
                        resulting = existing;
                    }
                }
                else
                    resulting = hits;
                SetMaskFromIndices(meshFilter, resulting);
            }
        }

        // Marquee rect / lasso polyline preview drawn while the mouse button is held
        private void DrawSelectionDragOverlay()
        {
            if (!_isDraggingSelection) return;

            Color fill = new Color(AccentColour.r, AccentColour.g, AccentColour.b, SelectionFillAlpha);
            Color outline = new Color(AccentColour.r, AccentColour.g, AccentColour.b, SelectionOutlineAlpha);

            Handles.BeginGUI();

            if (marqueeMode)
            {
                Rect r = new Rect(
                    Mathf.Min(_selectionDragStart.x, _selectionDragCurrent.x),
                    Mathf.Min(_selectionDragStart.y, _selectionDragCurrent.y),
                    Mathf.Abs(_selectionDragStart.x - _selectionDragCurrent.x),
                    Mathf.Abs(_selectionDragStart.y - _selectionDragCurrent.y));
                EditorGUI.DrawRect(r, fill);

                float thickness = SelectionOutlineThickness;
                EditorGUI.DrawRect(new Rect(r.xMin, r.yMin, r.width, thickness), outline);
                EditorGUI.DrawRect(new Rect(r.xMin, r.yMax - thickness, r.width, thickness), outline);
                EditorGUI.DrawRect(new Rect(r.xMin, r.yMin, thickness, r.height), outline);
                EditorGUI.DrawRect(new Rect(r.xMax - thickness, r.yMin, thickness, r.height), outline);
            }
            else if (lassoMode && _lassoPoints.Count >= 2)
            {
                if (_lassoPoints.Count >= 3)
                    DrawFilledScreenPolygon(_lassoPoints, fill);
                DrawCrispScreenPolyLine(_lassoPoints, true, outline, SelectionOutlineThickness);
            }

            Handles.EndGUI();
        }

        // Cached material for immediate-mode GL drawing
        private static Material _screenLineMaterial;
        private static Material GetScreenLineMaterial()
        {
            if (_screenLineMaterial != null) return _screenLineMaterial;
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null) return null;
            _screenLineMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _screenLineMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _screenLineMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _screenLineMaterial.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            _screenLineMaterial.SetInt("_ZWrite", 0);
            _screenLineMaterial.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            return _screenLineMaterial;
        }

        private static readonly List<int> _earClipIndices = new List<int>(); // Reusable ear-clipping buffer for lasso drag polygons

        // Fill an arbitrary screen-space polygon via ear-clipping triangulation, skipping degenerate input
        private static void DrawFilledScreenPolygon(List<Vector2> verts, Color colour)
        {
            int n = verts.Count;
            if (n < 3) return;
            Material lineMaterial = GetScreenLineMaterial();
            if (lineMaterial == null) return;

            // Winding sign for defining "convex", inverted from math-coord convention because GUI Y grows downward
            float signedArea = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = verts[i];
                Vector2 b = verts[(i + 1) % n];
                signedArea += (b.x - a.x) * (b.y + a.y);
            }
            bool ccw = signedArea > 0f;

            _earClipIndices.Clear();
            for (int i = 0; i < n; i++)
                _earClipIndices.Add(i);

            lineMaterial.SetPass(0);
            GL.PushMatrix();
            GL.Begin(GL.TRIANGLES);
            GL.Color(colour);

            int guard = 0;
            int maxIter = n * n; // safety bound - correct simple polygons terminate well before this
            while (_earClipIndices.Count > 3 && guard++ < maxIter)
            {
                bool found = false;
                int count = _earClipIndices.Count;
                for (int i = 0; i < count; i++)
                {
                    int iPrev = _earClipIndices[(i - 1 + count) % count];
                    int iCurr = _earClipIndices[i];
                    int iNext = _earClipIndices[(i + 1) % count];
                    Vector2 a = verts[iPrev];
                    Vector2 b = verts[iCurr];
                    Vector2 c = verts[iNext];

                    // Skip reflex vertices - only convex-corner triangles can be ears
                    float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    bool convex = ccw ? cross < 0f : cross > 0f;
                    if (!convex) continue;

                    // Ear if no other polygon vertex sits inside triangle (a, b, c)
                    bool hasInterior = false;
                    for (int polyIndex = 0; polyIndex < count; polyIndex++)
                    {
                        int candidateVertexIndex = _earClipIndices[polyIndex];
                        if (candidateVertexIndex == iPrev || candidateVertexIndex == iCurr || candidateVertexIndex == iNext) continue;
                        if (PointInTriangle(verts[candidateVertexIndex], a, b, c))
                        {
                            hasInterior = true;
                            break;
                        }
                    }
                    if (hasInterior) continue;

                    GL.Vertex3(a.x, a.y, 0f);
                    GL.Vertex3(b.x, b.y, 0f);
                    GL.Vertex3(c.x, c.y, 0f);
                    _earClipIndices.RemoveAt(i);
                    found = true;
                    break;
                }
                if (!found) break; // no ear found (self-intersecting or degenerate input) - stop instead of looping
            }

            // Final tri
            if (_earClipIndices.Count == 3)
            {
                Vector2 a = verts[_earClipIndices[0]];
                Vector2 b = verts[_earClipIndices[1]];
                Vector2 c = verts[_earClipIndices[2]];
                GL.Vertex3(a.x, a.y, 0f);
                GL.Vertex3(b.x, b.y, 0f);
                GL.Vertex3(c.x, c.y, 0f);
            }

            GL.End();
            GL.PopMatrix();
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
            bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
            return !(hasNeg && hasPos);
        }

        // GL.QUADS screen-space polyline, drawing each segment as a filled quad at full colour intensity
        private static void DrawCrispScreenPolyLine(List<Vector2> verts, bool closed, Color colour, float thickness)
        {
            int n = verts.Count;
            if (n < 2) return;
            Material lineMaterial = GetScreenLineMaterial();
            if (lineMaterial == null) return;

            lineMaterial.SetPass(0);
            GL.PushMatrix();
            GL.Begin(GL.QUADS);
            GL.Color(colour);

            float half = thickness * 0.5f;
            int segments = closed ? n : n - 1;
            for (int i = 0; i < segments; i++)
            {
                Vector2 a = verts[i];
                Vector2 b = verts[(i + 1) % n];
                Vector2 dir = b - a;
                float len = dir.magnitude;
                if (len < 0.001f) continue;
                // Perpendicular offset used to fatten the segment into a quad of the requested thickness
                Vector2 nrm = new Vector2(-dir.y, dir.x) / len * half;
                GL.Vertex3(a.x - nrm.x, a.y - nrm.y, 0f);
                GL.Vertex3(a.x + nrm.x, a.y + nrm.y, 0f);
                GL.Vertex3(b.x + nrm.x, b.y + nrm.y, 0f);
                GL.Vertex3(b.x - nrm.x, b.y - nrm.y, 0f);
            }

            GL.End();
            GL.PopMatrix();
        }

        // Ray-crossing point-in-polygon test (works for concave polys)
        private static bool PointInPolygon(List<Vector2> poly, Vector2 p)
        {
            bool inside = false;
            int n = poly.Count;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 pi = poly[i], pj = poly[j];
                // Half-open y interval keeps denominator non-zero and avoids double-counting shared vertex endpoints
                if (((pi.y > p.y) != (pj.y > p.y)) &&
                    (p.x < (pj.x - pi.x) * (p.y - pi.y) / (pj.y - pi.y) + pi.x))
                    inside = !inside;
            }
            return inside;
        }




        // VIEW HELPERS

        // Debug material name for the current brush mode
        private string CurrentDebugMaterialName() => brushMode == BrushMode.Normals ? NormalsDebugMaterialName : DebugMaterialName;

        // Swap debug material in place on brush-mode flip - _originalMaterials keeps the originals for restore
        private void RefreshDebugMaterialForMode()
        {
            if (!_debugMaterialActive) return;
            Material debugMaterial = FindDebugMaterial(CurrentDebugMaterialName());
            if (debugMaterial == null) return;
            foreach (var kvp in _originalMaterials)
            {
                if (kvp.Key == null) continue;
                Material[] debugMaterials = new Material[kvp.Value.Length];
                for (int materialIndex = 0; materialIndex < debugMaterials.Length; materialIndex++) debugMaterials[materialIndex] = debugMaterial;
                kvp.Key.sharedMaterials = debugMaterials;
                EditorUtility.SetDirty(kvp.Key);
            }
            SceneView.RepaintAll();
        }

        private static Material FindDebugMaterial(string name)
        {
            string[] guids = AssetDatabase.FindAssets("t:Material " + name);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material loadedMaterial = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (loadedMaterial != null && loadedMaterial.name == name) return loadedMaterial;
            }
            return null;
        }

        // Apply the mode-appropriate debug material - original materials cached for restore
        private void ApplyDebugMaterial()
        {
            string matName = CurrentDebugMaterialName();
            Material debugMaterial = FindDebugMaterial(matName);
            if (debugMaterial == null)
            {
                Debug.LogWarning("PolyPaint: Could not find '" + matName + "' in the project. Try reinstalling the PolyPaint package if you've deleted or moved it.");
                return;
            }

            _originalMaterials.Clear();

            for (int i = 0; i < _selectedTargets.Count; i++)
            {
                GameObject gameObject = _selectedTargets[i].gameObject;
                if (gameObject == null) continue;
                MeshRenderer meshRenderer = gameObject.GetComponent<MeshRenderer>();
                if (meshRenderer == null) continue;
                Material[] originals = meshRenderer.sharedMaterials;
                _originalMaterials[meshRenderer] = originals;
                Material[] debugMaterials = new Material[originals.Length];
                for (int materialIndex = 0; materialIndex < debugMaterials.Length; materialIndex++) debugMaterials[materialIndex] = debugMaterial;
                meshRenderer.sharedMaterials = debugMaterials;
                EditorUtility.SetDirty(meshRenderer);
            }

            _debugMaterialActive = true;
            SceneView.RepaintAll();
        }

        // Re-apply the original materials to all meshes that were modified when applying the debug material
        private void RestoreOriginalMaterials()
        {
            foreach (var kvp in _originalMaterials)
            {
                if (kvp.Key == null) continue;

                kvp.Key.sharedMaterials = kvp.Value;
                EditorUtility.SetDirty(kvp.Key);
            }

            _originalMaterials.Clear();
            _debugMaterialActive = false;
            SceneView.RepaintAll();
        }


        // Revert view-only scene state before quit so the auto-save doesn't bake it in
        private bool OnEditorWantsToQuit()
        {
            if (_debugMaterialActive)
                RestoreOriginalMaterials();

            if (showWireframe)
            {
                showWireframe = false;
                ApplyWireframeMode();
            }

            return true;
        }


        // Swap debug materials out before a save so the real materials are written to disk
        private void StashOriginalMaterialsForSave()
        {
            if (!_debugMaterialActive) return;
            foreach (var kvp in _originalMaterials)
                if (kvp.Key != null)
                    kvp.Key.sharedMaterials = kvp.Value;
        }

        // Re-apply the debug material after a save without dirtying the asset
        private void ReapplyDebugMaterialsAfterSave()
        {
            if (!_debugMaterialActive) return;
            Material debugMaterial = FindDebugMaterial(CurrentDebugMaterialName());
            if (debugMaterial == null) return;
            foreach (var kvp in _originalMaterials)
            {
                if (kvp.Key == null) continue;
                Material[] debugMaterials = new Material[kvp.Value.Length];
                for (int materialIndex = 0; materialIndex < debugMaterials.Length; materialIndex++) debugMaterials[materialIndex] = debugMaterial;
                kvp.Key.sharedMaterials = debugMaterials;
            }
        }

        private void OnSceneSaving(UnityEngine.SceneManagement.Scene scene, string path) => StashOriginalMaterialsForSave();
        private void OnSceneSaved(UnityEngine.SceneManagement.Scene scene) => ReapplyDebugMaterialsAfterSave();
        private void OnPrefabStageSaving(GameObject prefabRoot) => StashOriginalMaterialsForSave();
        private void OnPrefabStageSaved(GameObject prefabRoot) => ReapplyDebugMaterialsAfterSave();

        private void OnPrefabStageOpened(PrefabStage stage)
        {
            EditorApplication.delayCall += ApplyWireframeMode;
        }

        private void OnPrefabStageClosing(PrefabStage stage)
        {
            EditorApplication.delayCall += ApplyWireframeMode;
        }


        // Force toggles on Unity's wireframe mode in the Scene view
        private void ApplyWireframeMode()
        {
            SceneView sceneView = SceneView.lastActiveSceneView;

            if (sceneView == null) return;

            sceneView.cameraMode = SceneView.GetBuiltinCameraMode((toolEnabled && showWireframe) ? DrawCameraMode.TexturedWire : DrawCameraMode.Textured);
            sceneView.Repaint();
        }


        // SELECTION

        // True if Selection.gameObjects has changed since the last check
        private bool SelectionHasChanged()
        {
            GameObject[] sel = Selection.gameObjects ?? new GameObject[0];
            GameObject[] last = _lastSelectionObjects ?? new GameObject[0];

            if (sel.Length != last.Length) return true;

            for (int i = 0; i < sel.Length; i++)
                if (sel[i] != last[i]) return true;
            return false;
        }

        // True if _selectedTargets' mesh filters match the provided list
        private bool SameTargetMeshFilters(List<MeshFilter> prev)
        {
            if (prev.Count != _selectedTargets.Count) return false;

            for (int i = 0; i < prev.Count; i++)
            {
                bool found = false;
                for (int j = 0; j < _selectedTargets.Count; j++)
                    if (_selectedTargets[j].meshFilter == prev[i])
                    {
                        found = true;
                        break;
                    }

                if (!found) return false;
            }

            return true;
        }

        // Force the tool to re-read the current selection, updating targets and caches
        private void ForceSelectionRefresh()
        {
            var prevMeshFilters = new List<MeshFilter>(_selectedTargets.Count);
            foreach (var target in _selectedTargets) prevMeshFilters.Add(target.meshFilter);

            _targetsDirty = true;
            RefreshTargets();
            InvalidateDotCache();
            InvalidateVisibilityCache();

            Repaint();
            SceneView.RepaintAll();
        }

        private readonly List<MeshFilter> _prevRefreshMeshFilters = new List<MeshFilter>(); // Reused each RefreshTargets call

        private void RefreshTargets()
        {
            if (!_targetsDirty) return;

            _targetsDirty = false;
            GameObject[] sel = Selection.gameObjects;
            _lastSelectionObjects = sel ?? new GameObject[0];

            _prevRefreshMeshFilters.Clear();
            for (int i = 0; i < _selectedTargets.Count; i++)
                _prevRefreshMeshFilters.Add(_selectedTargets[i].meshFilter);

            _selectedTargets.Clear();

            if (sel != null && sel.Length > 0)
            {
                var seen = new HashSet<MeshFilter>();
                for (int i = 0; i < sel.Length; i++)
                {
                    if (sel[i] == null) continue;
                    if (ignoreChildren)
                        AddTarget(sel[i].GetComponent<MeshFilter>(), seen);
                    else
                        foreach (MeshFilter meshFilter in sel[i].GetComponentsInChildren<MeshFilter>(true))
                            AddTarget(meshFilter, seen);
                }
            }

            // Any change to the target set clears the mask, handled here so every refresh path is covered
            if (!SameTargetMeshFilters(_prevRefreshMeshFilters))
            {
                ClearAllMasks();
                if (AnySelectionModeActive())
                    CancelSelectionModes();
            }
        }

        // Add a mesh filter to paint targets if it has a valid mesh and isn't already tracked
        private void AddTarget(MeshFilter meshFilter, HashSet<MeshFilter> seen)
        {
            if (meshFilter == null) return;
            if (EditorUtility.IsPersistent(meshFilter.gameObject)) return;

            Mesh mesh = meshFilter.sharedMesh;

            if (mesh == null || mesh.vertexCount == 0 || !seen.Add(meshFilter)) return;

            // Exclude meshes with translucent materials when ignoreTransparent is on
            if (ignoreTransparent)
            {
                Renderer renderer = meshFilter.GetComponent<Renderer>();
                if (renderer != null)
                {
                    bool anyTranslucent = false;
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material == null) continue;

                        // Figure out if the material is transparent by checking render queue and common shader properties
                        int queue = material.renderQueue;
                        bool isTransparent = queue > 2500;
                        if (!isTransparent && material.HasProperty("_Mode"))
                            isTransparent = (int)material.GetFloat("_Mode") >= 2; // Standard shader: Fade=2, Transparent=3
                        if (!isTransparent && material.HasProperty("_Surface"))
                            isTransparent = (int)material.GetFloat("_Surface") == 1; // URP/HDRP: 0=Opaque, 1=Transparent
                        if (isTransparent)
                        {
                            anyTranslucent = true;
                            break;
                        }
                    }
                    if (anyTranslucent) return;
                }
            }

            // Ensure the instance mesh name carries its source-asset GUID
            EnsureInstanceMeshGuid(mesh, meshFilter);

            PaintTarget target = new PaintTarget { gameObject = meshFilter.gameObject, meshFilter = meshFilter };
#if POLYPAINT_PROBUILDER
            target.proBuilderMesh = meshFilter.GetComponent<ProBuilderMesh>();
#endif
            _selectedTargets.Add(target);
        }

        private bool HasTargets() => _selectedTargets.Count > 0;




        // PAINTING

        private float BrushWorldSize() => brushSize * BrushSizeScale;
        private float BrushScreenSize() => brushSize * 8f;
        // Update the hover state by finding the nearest vertex to the mouse in screen space
        private void UpdateHover(Vector2 mousePos)
        {
            _hasHover = false;

            if (!HasTargets()) return;

            RefreshDotCache();

            Camera camera = SceneView.currentDrawingSceneView != null ? SceneView.currentDrawingSceneView.camera : SceneView.lastActiveSceneView?.camera;

            if (camera == null) return;

            // Find the nearest vert in screen space, skipping backfacing verts if 'front verts only' is on
            int bestIdx = -1;
            float bestSqr = float.MaxValue;

            // Trigger vis cache rebuild, then reference _visCache directly
            if (frontVertsOnly && _selectedTargets.Count > 0)
                GetCachedVisibleVerts(_selectedTargets[0].meshFilter, camera);

            Dictionary<MeshFilter, bool[]> hoverFrontFacing = frontVertsOnly ? _visCache : null;

            // Cache screen positions before the loop - dominant cost at high vert counts
            EnsureGuiPosCache();

            for (int i = 0; i < _dotCache.Count; i++)
            {
                VertexDot dot = _dotCache[i];
                if (hoverFrontFacing != null && hoverFrontFacing.TryGetValue(dot.meshFilter, out bool[] ffh) && !IsVertexVisible(ffh, dot.vertexIndex)) continue;

                Vector3 gui = _guiPosCache[i];
                if (gui.z < 0f) continue;

                float sqr = ((Vector2)gui - mousePos).sqrMagnitude;

                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    bestIdx = i;
                }
            }

            if (bestIdx < 0) return;

            VertexDot best = _dotCache[bestIdx];

            if (!_targetByMeshFilter.TryGetValue(best.meshFilter, out PaintTarget ownerTarget)) return;

            // Default anchor is nearest vert; use ray-mesh hit for edge/face falloff when available
            Vector3 anchor = best.worldPosition;
            Ray mouseRay = HandleUtility.GUIPointToWorldRay(mousePos);
            if (TryRayMeshHit(mouseRay, ownerTarget.meshFilter, out Vector3 surfaceHit))
                anchor = surfaceHit;

            _hoverHit = new HoverHit
            {
                hitPointWorld = anchor,
            };

            _hasHover = true;
        }

        // Möller-Trumbore ray-triangle intersection
        private static bool RayTriangle(Ray ray, Vector3 a, Vector3 b, Vector3 c, out float t)
        {
            t = 0f;
            const float Eps = 1e-7f;
            Vector3 e1 = b - a;
            Vector3 e2 = c - a;
            Vector3 p = Vector3.Cross(ray.direction, e2);
            float det = Vector3.Dot(e1, p);
            if (det > -Eps && det < Eps) return false;
            float invDet = 1f / det;
            Vector3 tv = ray.origin - a;
            float u = Vector3.Dot(tv, p) * invDet;
            if (u < 0f || u > 1f) return false;
            Vector3 q = Vector3.Cross(tv, e1);
            float v = Vector3.Dot(ray.direction, q) * invDet;
            if (v < 0f || u + v > 1f) return false;
            t = Vector3.Dot(e2, q) * invDet;
            return t > Eps;
        }

        // Closest ray-mesh hit by triangle iteration
        private bool TryRayMeshHit(Ray ray, MeshFilter meshFilter, out Vector3 hit)
        {
            hit = default;
            if (meshFilter == null) return false;
            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null) return false;
            Vector3[] verts = GetCachedVerts(mesh);
            int[] tris = GetCachedTris(mesh);
            Transform meshTransform = meshFilter.transform;
            float bestT = float.MaxValue;
            bool hitAny = false;
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = meshTransform.TransformPoint(verts[tris[i]]);
                Vector3 b = meshTransform.TransformPoint(verts[tris[i + 1]]);
                Vector3 c = meshTransform.TransformPoint(verts[tris[i + 2]]);
                if (RayTriangle(ray, a, b, c, out float t) && t < bestT)
                {
                    bestT = t;
                    hitAny = true;
                }
            }
            if (!hitAny) return false;
            hit = ray.GetPoint(bestT);
            return true;
        }

        // Local face normal of the triangle starting at triOffset (un-normalised cross is area-weighted)
        private static Vector3 ComputeFaceNormal(MeshEditState s, int triOffset)
        {
            Vector3 a = s.vertices[s.triangles[triOffset]];
            Vector3 b = s.vertices[s.triangles[triOffset + 1]];
            Vector3 c = s.vertices[s.triangles[triOffset + 2]];
            return Vector3.Cross(b - a, c - a);
        }

        // partition siblings by UV - seam pairs stay split
        private static List<List<int>> PartitionSiblingsByUV(MeshEditState s, List<int> siblings)
        {
            const float uvTol = 1e-5f;
            var partitions = new List<List<int>>();
            for (int i = 0; i < siblings.Count; i++)
            {
                int p = siblings[i];
                bool placed = false;
                for (int g = 0; g < partitions.Count; g++)
                {
                    int rep = partitions[g][0];
                    bool match = true;
                    for (int channelIndex = 0; channelIndex < 8; channelIndex++)
                    {
                        if (s.uvs[channelIndex] == null) continue;
                        if ((s.uvs[channelIndex][p] - s.uvs[channelIndex][rep]).sqrMagnitude > uvTol) { match = false; break; }
                    }
                    if (match) { partitions[g].Add(p); placed = true; break; }
                }
                if (!placed) partitions.Add(new List<int> { p });
            }
            return partitions;
        }

        // Sum of incident triangle face normals - cross magnitude is 2*area, so the sum is area-weighted
        private static Vector3 ComputeSmoothTarget(MeshEditState s, (int, int, int) posKey)
        {
            if (!s.incidentTrisByPos.TryGetValue(posKey, out var incident) || incident.Count == 0) return Vector3.zero;
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < incident.Count; i++)
                sum += ComputeFaceNormal(s, incident[i]);
            return sum;
        }

        // Normal-paint stroke - Hard splits siblings per face normal, Smooth area-weighted-averages and re-welds
        private bool PaintNormals(Mesh editMesh, HashSet<int> toPaint)
        {
            if (toPaint.Count == 0) return false;

            var meshState = ReadMeshState(editMesh);
            if (!meshState.hasNormals)
            {
                // Mesh was imported without normals - nothing meaningful to author
                return false;
            }
            RebuildPositionCaches(meshState);

            // Collect unique positions touched by the brush this stroke
            var touchedPositions = new HashSet<(int, int, int)>();
            foreach (int vertexIndex in toPaint)
            {
                if (vertexIndex >= 0 && vertexIndex < meshState.vertices.Count)
                    touchedPositions.Add(PosKey(meshState.vertices[vertexIndex]));
            }

            bool dirty = false;

            if (normalShadingMode == NormalShadingMode.Hard)
            {
                // Split first so every incident triangle owns a unique sibling
                int vertsBeforeSplit = meshState.vertices.Count;
                foreach (var posKey in touchedPositions)
                    SplitVertAtPosition(meshState, posKey);
                if (meshState.vertices.Count > vertsBeforeSplit) dirty = true;

                // accumulate area-weighted face normals per sibling - deterministic regardless of iteration order
                foreach (var posKey in touchedPositions)
                {
                    if (!meshState.incidentTrisByPos.TryGetValue(posKey, out var incident)) continue;
                    var siblingAccum = new Dictionary<int, Vector3>();
                    for (int triangleIndex = 0; triangleIndex < incident.Count; triangleIndex++)
                    {
                        int triOffset = incident[triangleIndex];
                        int corner = FindCornerAtPos(meshState, triOffset, posKey);
                        if (corner < 0) continue;
                        int vertexIndex = meshState.triangles[triOffset + corner];
                        // accumulate area-weighted face normals per sibling
                        Vector3 fn = ComputeFaceNormal(meshState, triOffset);
                        if (fn.sqrMagnitude < 1e-12f) continue;
                        siblingAccum[vertexIndex] = siblingAccum.TryGetValue(vertexIndex, out Vector3 sum) ? sum + fn : fn;
                    }
                    foreach (var kvp in siblingAccum)
                    {
                        float sqrMag = kvp.Value.sqrMagnitude;
                        if (sqrMag < 1e-12f) continue;
                        // Manual normalise, safe for tiny magnitudes
                        Vector3 nrm = kvp.Value / Mathf.Sqrt(sqrMag);
                        if ((meshState.normals[kvp.Key] - nrm).sqrMagnitude < 1e-10f) continue;
                        meshState.normals[kvp.Key] = nrm;
                        dirty = true;
                    }
                }
            }
            else // Smooth
            {
                // Compute target once per touched position
                var smoothTargets = new Dictionary<(int, int, int), Vector3>(touchedPositions.Count);
                foreach (var pk in touchedPositions)
                {
                    Vector3 sum = ComputeSmoothTarget(meshState, pk);
                    float sqrMag = sum.sqrMagnitude;
                    if (sqrMag < 1e-12f) continue;
                    // Manual normalise, safe for tiny magnitudes
                    smoothTargets[pk] = sum / Mathf.Sqrt(sqrMag);
                }

                // Apply to every sibling at touched positions
                foreach (var pk in touchedPositions)
                {
                    if (!smoothTargets.TryGetValue(pk, out Vector3 target)) continue;
                    if (!meshState.siblingsByPos.TryGetValue(pk, out var siblings)) continue;
                    for (int i = 0; i < siblings.Count; i++)
                    {
                        int vertexIndex = siblings[i];
                        if ((meshState.normals[vertexIndex] - target).sqrMagnitude < 1e-10f) continue;
                        meshState.normals[vertexIndex] = target;
                        dirty = true;
                    }
                }

                // unify sibling colours at smoothed positions
                if (meshState.hasColours)
                {
                    foreach (var pk in touchedPositions)
                    {
                        if (!meshState.siblingsByPos.TryGetValue(pk, out var siblings) || siblings.Count <= 1) continue;
                        Color32 avg = AverageColorsAcrossSiblings(meshState, siblings);
                        for (int i = 0; i < siblings.Count; i++)
                        {
                            if (!ColoursEqual(meshState.colours[siblings[i]], avg))
                            {
                                meshState.colours[siblings[i]] = avg;
                                dirty = true;
                            }
                        }
                    }
                }

                // re-weld: merge siblings within UV partitions whose normals now agree
                float thresholdCos = Mathf.Cos(HardEdgeAngleThresholdDeg * Mathf.Deg2Rad);
                foreach (var pk in touchedPositions)
                {
                    if (!meshState.siblingsByPos.TryGetValue(pk, out var siblings) || siblings.Count <= 1) continue;
                    List<List<int>> partitions = PartitionSiblingsByUV(meshState, siblings);
                    for (int g = 0; g < partitions.Count; g++)
                    {
                        List<int> part = partitions[g];
                        if (part.Count <= 1) continue;
                        Vector3 sum = Vector3.zero;
                        for (int i = 0; i < part.Count; i++) sum += meshState.normals[part[i]];
                        if (sum.sqrMagnitude < 1e-12f) continue;
                        Vector3 avg = sum.normalized;
                        bool aligned = true;
                        for (int i = 0; i < part.Count; i++)
                            if (Vector3.Dot(meshState.normals[part[i]], avg) < thresholdCos) { aligned = false; break; }
                        if (!aligned) continue;
                        MergeSiblingsSubset(meshState, pk, part);
                        dirty = true;
                    }
                }
            }

            if (!dirty) return false;

            CompactOrphans(meshState);
            WriteMeshState(meshState, editMesh);
            EditorUtility.SetDirty(editMesh);
            NoteMeshEdit();

            // topology may have changed
            InvalidateNormalsCaches(editMesh);
            return true;
        }

        // Maya-style edge-Hard - split siblings across painted edges only, each side gets its triangle's face normal
        private bool HardenEdges(Mesh editMesh, List<(int, int)> paintedEdges)
        {
            if (paintedEdges == null || paintedEdges.Count == 0) return false;

            var meshState = ReadMeshState(editMesh);
            if (!meshState.hasNormals) return false;
            RebuildPositionCaches(meshState);

            bool dirty = false;
            var seenEdges = new HashSet<((int, int, int), (int, int, int))>();

            for (int eI = 0; eI < paintedEdges.Count; eI++)
            {
                int aIdx = paintedEdges[eI].Item1;
                int bIdx = paintedEdges[eI].Item2;
                if (aIdx < 0 || aIdx >= meshState.vertices.Count) continue;
                if (bIdx < 0 || bIdx >= meshState.vertices.Count) continue;

                var posA = PosKey(meshState.vertices[aIdx]);
                var posB = PosKey(meshState.vertices[bIdx]);
                if (posA.Equals(posB)) continue;

                // Skip duplicate position-pairs (with a fixed ordering) so an edge listed twice doesn't double-split
                var edgeKey = posA.GetHashCode() < posB.GetHashCode() ? (posA, posB) : (posB, posA);
                if (!seenEdges.Add(edgeKey)) continue;

                if (!meshState.incidentTrisByPos.TryGetValue(posA, out var triAtA)) continue;
                if (!meshState.incidentTrisByPos.TryGetValue(posB, out var triAtB)) continue;

                // Find the two triangles incident to BOTH endpoints
                List<int> outerList = triAtA.Count <= triAtB.Count ? triAtA : triAtB;
                List<int> innerList = outerList == triAtA ? triAtB : triAtA;
                var innerSet = new HashSet<int>(innerList);
                int triA = -1, triB = -1;
                for (int i = 0; i < outerList.Count; i++)
                {
                    int triangleIndex = outerList[i];
                    if (!innerSet.Contains(triangleIndex)) continue;
                    if (triA < 0) triA = triangleIndex;
                    else if (triB < 0) { triB = triangleIndex; break; }
                    else { triB = -2; break; } // 3+ sharers (non-manifold) → bail
                }
                if (triA < 0 || triB < 0) continue;

                // At each endpoint, split if both triangles currently share a sibling
                for (int side = 0; side < 2; side++)
                {
                    var posKey = side == 0 ? posA : posB;
                    int cornerA = FindCornerAtPos(meshState, triA, posKey);
                    int cornerB = FindCornerAtPos(meshState, triB, posKey);
                    if (cornerA < 0 || cornerB < 0) continue;

                    int siblingA = meshState.triangles[triA + cornerA];
                    int siblingB = meshState.triangles[triB + cornerB];
                    if (siblingA != siblingB) continue; // already split at this endpoint

                    int newIdx = meshState.vertices.Count;
                    meshState.vertices.Add(meshState.vertices[siblingA]);
                    if (meshState.hasNormals) meshState.normals.Add(meshState.normals[siblingA]);
                    if (meshState.hasColours) meshState.colours.Add(meshState.colours[siblingA]);
                    if (meshState.hasTangents) meshState.tangents.Add(meshState.tangents[siblingA]);
                    for (int channelIndex = 0; channelIndex < 8; channelIndex++) if (meshState.uvs[channelIndex] != null) meshState.uvs[channelIndex].Add(meshState.uvs[channelIndex][siblingA]);

                    meshState.triangles[triB + cornerB] = newIdx;
                    if (meshState.siblingsByPos.TryGetValue(posKey, out var siblingList))
                        siblingList.Add(newIdx);
                    dirty = true;
                }

                // Assign each side its triangle's face normal so the edge reads as a crease
                Vector3 fnA = ComputeFaceNormal(meshState, triA);
                Vector3 fnB = ComputeFaceNormal(meshState, triB);
                float sqrMagA = fnA.sqrMagnitude;
                if (sqrMagA > 1e-12f)
                {
                    // Manual normalise, safe for tiny magnitudes
                    Vector3 na = fnA / Mathf.Sqrt(sqrMagA);
                    int caA = FindCornerAtPos(meshState, triA, posA), caB = FindCornerAtPos(meshState, triA, posB);
                    if (caA >= 0) { int v = meshState.triangles[triA + caA]; if ((meshState.normals[v] - na).sqrMagnitude > 1e-10f) { meshState.normals[v] = na; dirty = true; } }
                    if (caB >= 0) { int v = meshState.triangles[triA + caB]; if ((meshState.normals[v] - na).sqrMagnitude > 1e-10f) { meshState.normals[v] = na; dirty = true; } }
                }
                float sqrMagB = fnB.sqrMagnitude;
                if (sqrMagB > 1e-12f)
                {
                    // Manual normalise, safe for tiny magnitudes
                    Vector3 nb = fnB / Mathf.Sqrt(sqrMagB);
                    int cbA = FindCornerAtPos(meshState, triB, posA), cbB = FindCornerAtPos(meshState, triB, posB);
                    if (cbA >= 0) { int v = meshState.triangles[triB + cbA]; if ((meshState.normals[v] - nb).sqrMagnitude > 1e-10f) { meshState.normals[v] = nb; dirty = true; } }
                    if (cbB >= 0) { int v = meshState.triangles[triB + cbB]; if ((meshState.normals[v] - nb).sqrMagnitude > 1e-10f) { meshState.normals[v] = nb; dirty = true; } }
                }
            }

            if (!dirty) return false;

            WriteMeshState(meshState, editMesh);
            EditorUtility.SetDirty(editMesh);
            NoteMeshEdit();

            InvalidateNormalsCaches(editMesh);
            return true;
        }

        // Apply vertex colour to verts
        private void Paint()
        {
            float size = BrushWorldSize();
            float sizeSqr = size * size;
            float screenSize = BrushScreenSize();
            float screenSizeSqr = screenSize * screenSize;
            bool changed = false;

            Camera paintCam = SceneView.currentDrawingSceneView?.camera ?? SceneView.lastActiveSceneView?.camera;

            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                Mesh editMesh = EnsureEditableMesh(_selectedTargets[targetIndex].meshFilter);
                if (editMesh == null) continue;

                Vector3[] verts = GetCachedVerts(editMesh);
                int[] tris = GetCachedTris(editMesh);
                Color32[] colours = EnsureColours(editMesh);
                MeshFilter paintMeshFilter = _selectedTargets[targetIndex].meshFilter;
                Transform meshTransform = paintMeshFilter.transform;
                bool dirty = false;

                // Collect vert indices to paint
                _toPaintBuffer.Clear();
                HashSet<int> toPaint = _toPaintBuffer;

                // Paint verts
                if (brushTarget == BrushTarget.Vertex)
                {
                    EnsureGuiPosCache();
                    bool[] ffPaint = GetCachedVisibleVerts(paintMeshFilter, paintCam);
                    for (int i = 0; i < verts.Length; i++)
                    {
                        if (!_dotIndexMap.TryGetValue((paintMeshFilter, i), out int dotIdx)) continue;

                        List<int> group = (_dotGroupForIndex != null && dotIdx < _dotGroupForIndex.Length) ? _dotGroupForIndex[dotIdx] : null;
                        bool isFanned = group != null && _brushFannedGroups.Contains(group);

                        // Fanned siblings bypass frontVertsOnly
                        if (!isFanned && ffPaint != null && !IsVertexVisible(ffPaint, i)) continue;

                        Vector3 gui = _guiPosCache[dotIdx];
                        if (gui.z < 0f) continue;

                        // Fanned siblings test their own fan-out pos so each sub-dot is independently selectable
                        Vector2 testPos = (Vector2)gui;
                        if (isFanned)
                            testPos = FanOutScreenPos(group, group.IndexOf(dotIdx), (Vector2)gui);

                        if ((testPos - _lastMousePos).sqrMagnitude > screenSizeSqr) continue;

                        toPaint.Add(i);
                    }
                }
                // Paint edges
                else if (brushTarget == BrushTarget.Edge)
                {
                    bool[] visEdgePaint = GetCachedVisibleVerts(_selectedTargets[targetIndex].meshFilter, paintCam);
                    _paintProcessedEdges.Clear();
                    var processed = _paintProcessedEdges;
                    bool collectEdges = brushMode == BrushMode.Normals && normalShadingMode == NormalShadingMode.Hard;
                    List<(int, int)> paintedEdges = collectEdges ? new List<(int, int)>() : null;
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                        for (int edgeIndex = 0; edgeIndex < 3; edgeIndex++)
                        {
                            int a = edgeIndex == 0 ? i0 : (edgeIndex == 1 ? i1 : i2);
                            int b = edgeIndex == 0 ? i1 : (edgeIndex == 1 ? i2 : i0);
                            var edge = (Mathf.Min(a, b), Mathf.Max(a, b));

                            if (!processed.Add(edge)) continue;

                            if (visEdgePaint != null && (!IsVertexVisible(visEdgePaint, a) || !IsVertexVisible(visEdgePaint, b)))
                                continue; // require both verts visible

                            Vector3 ga3 = HandleUtility.WorldToGUIPointWithDepth(meshTransform.TransformPoint(verts[a]));
                            Vector3 gb3 = HandleUtility.WorldToGUIPointWithDepth(meshTransform.TransformPoint(verts[b]));

                            if (ga3.z < 0f || gb3.z < 0f) continue; // skip if either vert is behind camera

                            if (ScreenSegmentDistSqr((Vector2)ga3, (Vector2)gb3, _lastMousePos) <= screenSizeSqr)
                            {
                                // Only add each vert if it's individually visible - matches cloud dot display
                                if (visEdgePaint == null || IsVertexVisible(visEdgePaint, a))
                                    toPaint.Add(a);
                                if (visEdgePaint == null || IsVertexVisible(visEdgePaint, b))
                                    toPaint.Add(b);
                                // Track the edge identity itself for normal-Hard edge-target surgical splitting
                                if (paintedEdges != null) paintedEdges.Add((a, b));
                            }
                        }
                    }
                    // Edge-target Hard: surgical per-edge split. Smooth falls through to PaintNormals
                    if (paintedEdges != null && paintedEdges.Count > 0)
                    {
                        var maskPositions = SnapshotMaskPositions(paintMeshFilter);
                        if (HardenEdges(editMesh, paintedEdges))
                        {
                            RestoreMaskFromPositions(paintMeshFilter, maskPositions);
#if POLYPAINT_PROBUILDER
                            RecordProBuilderNormalSnapshot(paintMeshFilter);
#endif
                            changed = true;
                        }
                        continue;
                    }
                }
                // Paint faces
                else
                {
                    bool[] visFacePaint = GetCachedVisibleVerts(_selectedTargets[targetIndex].meshFilter, paintCam);
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        int a = tris[i], b = tris[i + 1], c = tris[i + 2];

                        // Require at least 2 of 3 verts visible to select the face
                        if (visFacePaint != null)
                        {
                            int visibleVertCount = (IsVertexVisible(visFacePaint, a) ? 1 : 0) + (IsVertexVisible(visFacePaint, b) ? 1 : 0) + (IsVertexVisible(visFacePaint, c) ? 1 : 0);
                            if (visibleVertCount < 2) continue;
                        }

                        Vector3 ga3 = HandleUtility.WorldToGUIPointWithDepth(meshTransform.TransformPoint(verts[a]));
                        Vector3 gb3 = HandleUtility.WorldToGUIPointWithDepth(meshTransform.TransformPoint(verts[b]));
                        Vector3 gc3 = HandleUtility.WorldToGUIPointWithDepth(meshTransform.TransformPoint(verts[c]));

                        // skip if any vert behind camera
                        if (ga3.z < 0f || gb3.z < 0f || gc3.z < 0f) continue;

                        Vector2 ga = (Vector2)ga3, gb = (Vector2)gb3, gc = (Vector2)gc3;
                        bool hit = PointInScreenTriangle(_lastMousePos, ga, gb, gc)
                            || ScreenSegmentDistSqr(ga, gb, _lastMousePos) <= screenSizeSqr
                            || ScreenSegmentDistSqr(gb, gc, _lastMousePos) <= screenSizeSqr
                            || ScreenSegmentDistSqr(gc, ga, _lastMousePos) <= screenSizeSqr;

                        if (!hit) continue;

                        // Paint all 3 verts - once a face is selected, all its verts get paint to avoid seams
                        toPaint.Add(a);
                        toPaint.Add(b);
                        toPaint.Add(c);
                    }
                }

                // Actionable-verts gate - brush only affects verts the current mask allows
                if (TryGetActionableVerts(paintMeshFilter, out var paintActionable))
                {
                    toPaint.IntersectWith(paintActionable);
                    if (toPaint.Count == 0) continue;
                }

                // Normal-paint mode skips colour blending - brush authors normals and topology
                if (brushMode == BrushMode.Normals)
                {
                    var maskPositions = SnapshotMaskPositions(paintMeshFilter);
                    if (PaintNormals(editMesh, toPaint))
                    {
                        RestoreMaskFromPositions(paintMeshFilter, maskPositions);
#if POLYPAINT_PROBUILDER
                        RecordProBuilderNormalSnapshot(paintMeshFilter);
#endif
                        changed = true;
                    }
                    continue;
                }

                // Spread paint to siblings sharing a position - only in Merge mode. Split mode paints each sibling independently
                if (mergeSharedVerts)
                {
                    List<int>[] siblings = GetWeldSiblings(editMesh);
                    if (siblings != null)
                    {
                        _toPaintScratch.Clear();
                        _toPaintScratch.AddRange(toPaint);
                        for (int scratchIndex = 0; scratchIndex < _toPaintScratch.Count; scratchIndex++)
                        {
                            List<int> group = siblings[_toPaintScratch[scratchIndex]];
                            if (group == null) continue;
                            for (int memberIndex = 0; memberIndex < group.Count; memberIndex++)
                                toPaint.Add(group[memberIndex]);
                        }
                    }
                }

                foreach (int i in toPaint)
                {
                    Vector3 wp = meshTransform.TransformPoint(verts[i]);

                    float scale;
                    if (brushTarget == BrushTarget.Vertex)
                    {
                        if (!_dotIndexMap.TryGetValue((paintMeshFilter, i), out int falloffDotIdx)) continue;
                        Vector3 gui = _guiPosCache[falloffDotIdx];
                        // Falloff measured from the sub-dot's visible fan-out position so Split-mode aim matches what the user sees
                        Vector2 falloffPos = (Vector2)gui;
                        List<int> falloffGroup = (_dotGroupForIndex != null && falloffDotIdx < _dotGroupForIndex.Length) ? _dotGroupForIndex[falloffDotIdx] : null;
                        if (falloffGroup != null && _brushFannedGroups.Contains(falloffGroup))
                            falloffPos = FanOutScreenPos(falloffGroup, falloffGroup.IndexOf(falloffDotIdx), (Vector2)gui);
                        float screenD = Mathf.Sqrt((falloffPos - _lastMousePos).sqrMagnitude);
                        scale = Mathf.Clamp01(brushFalloffCurve.Evaluate(1f - Mathf.Clamp01(screenD / screenSize)));
                    }
                    else
                    {
                        float normalizedDist = Mathf.Sqrt(Mathf.Clamp01((wp - _hoverHit.hitPointWorld).sqrMagnitude / sizeSqr));
                        scale = Mathf.Clamp01(brushFalloffCurve.Evaluate(1f - normalizedDist));
                    }

                    float effectiveStrength = brushStrength * scale;
                    Color32 next = BlendColour(colours[i], effectiveStrength);
                    if (ColoursEqual(colours[i], next)) continue;

                    colours[i] = next;
                    dirty = true;
                }

                if (!dirty) continue;

                editMesh.colors32 = colours;
#if POLYPAINT_PROBUILDER
                RecordPbPaintSnapshot(paintMeshFilter, colours);
#endif
                EditorUtility.SetDirty(editMesh);
                NoteMeshEdit();
                changed = true;
            }

            if (!changed) return;

            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            InvalidateDotCache();
            SceneView.RepaintAll();
            Repaint();
        }


        // Apply a colour operation to all verts of all selected meshes
        private void FillChannels()
        {
            ApplyToAllVerts(c =>
            {
                Color e = c;
                if (paintR) e.r = paintColour.r;
                if (paintG) e.g = paintColour.g;
                if (paintB) e.b = paintColour.b;
                if (paintA) e.a = paintColour.a;
                return (Color32)e;
            });
        }

        // Invert every position's shading (hard <-> smooth) in two PaintNormals passes
        private void SwapNormals()
        {
            if (!HasTargets()) return;

            PushUndo(UndoGroupNameSwap);

            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                if (_selectedTargets[targetIndex].meshFilter == null) continue;
                EnsureEditableMesh(_selectedTargets[targetIndex].meshFilter);
            }
            RefreshDotCache();

            // Classify each position group's shading and bucket per mesh, skipping groups fully outside the mask
            var makeHard = new Dictionary<MeshFilter, HashSet<int>>();
            var makeSmooth = new Dictionary<MeshFilter, HashSet<int>>();
            foreach (var kvp in _dotPositionGroups)
            {
                var dotIndices = kvp.Value;
                if (dotIndices.Count == 0) continue;
                VertexDot firstDot = _dotCache[dotIndices[0]];
                MeshFilter meshFilter = firstDot.meshFilter;
                if (meshFilter == null) continue;

                if (TryGetActionableVerts(meshFilter, out var actionable))
                {
                    bool anyMasked = false;
                    for (int dotListIndex = 0; dotListIndex < dotIndices.Count; dotListIndex++)
                    {
                        if (actionable.Contains(_dotCache[dotIndices[dotListIndex]].vertexIndex))
                        {
                            anyMasked = true;
                            break;
                        }
                    }
                    if (!anyMasked) continue;
                }

                bool isCurrentlyHard = dotIndices.Count > 1;
                Dictionary<MeshFilter, HashSet<int>> bucket = isCurrentlyHard ? makeSmooth : makeHard;
                if (!bucket.TryGetValue(meshFilter, out HashSet<int> set))
                    bucket.Add(meshFilter, set = new HashSet<int>());
                for (int dotListIndex = 0; dotListIndex < dotIndices.Count; dotListIndex++)
                    set.Add(_dotCache[dotIndices[dotListIndex]].vertexIndex);
            }

            NormalShadingMode prevMode = normalShadingMode;
            try
            {
                // Hard pass first - only appends new siblings, so existing indices stay valid for the smooth pass
                normalShadingMode = NormalShadingMode.Hard;
                foreach (var kvp in makeHard)
                {
                    Mesh editMesh = kvp.Key.sharedMesh;
                    if (editMesh == null) continue;
                    var maskPositions = SnapshotMaskPositions(kvp.Key);
                    PaintNormals(editMesh, kvp.Value);
                    RestoreMaskFromPositions(kvp.Key, maskPositions);
#if POLYPAINT_PROBUILDER
                    RecordProBuilderNormalSnapshot(kvp.Key);
#endif
                }
                // Smooth pass last - may compact orphans and renumber indices, but we're done iterating
                normalShadingMode = NormalShadingMode.Smooth;
                foreach (var kvp in makeSmooth)
                {
                    Mesh editMesh = kvp.Key.sharedMesh;
                    if (editMesh == null) continue;
                    var maskPositions = SnapshotMaskPositions(kvp.Key);
                    PaintNormals(editMesh, kvp.Value);
                    RestoreMaskFromPositions(kvp.Key, maskPositions);
#if POLYPAINT_PROBUILDER
                    RecordProBuilderNormalSnapshot(kvp.Key);
#endif
                }
            }
            finally
            {
                normalShadingMode = prevMode;
            }

            InvalidateDotCache();
            SceneView.RepaintAll();
            FinaliseUndo();
        }

        // Fill every vert with the chosen shading
        private void FillNormals(NormalShadingMode mode)
        {
            if (!HasTargets()) return;

            PushUndo(UndoGroupNameFill);

            // Build editable instances first so the dot cache targets the meshes we'll edit
            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                if (_selectedTargets[targetIndex].meshFilter == null) continue;
                EnsureEditableMesh(_selectedTargets[targetIndex].meshFilter);
            }
            RefreshDotCache();

            NormalShadingMode prevMode = normalShadingMode;
            normalShadingMode = mode;
            try
            {
                for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
                {
                    MeshFilter meshFilter = _selectedTargets[targetIndex].meshFilter;
                    if (meshFilter == null) continue;
                    Mesh editMesh = meshFilter.sharedMesh;
                    if (editMesh == null) continue;

                    bool useMask = TryGetActionableVerts(meshFilter, out var normalsActionable);

                    var toPaint = new HashSet<int>();
                    for (int d = 0; d < _dotCache.Count; d++)
                    {
                        if (_dotCache[d].meshFilter != meshFilter) continue;
                        int vertexIndex = _dotCache[d].vertexIndex;
                        if (useMask && !normalsActionable.Contains(vertexIndex)) continue;
                        toPaint.Add(vertexIndex);
                    }

                    if (toPaint.Count == 0) continue;

                    var maskPositions = SnapshotMaskPositions(meshFilter);
                    PaintNormals(editMesh, toPaint);
                    RestoreMaskFromPositions(meshFilter, maskPositions);
#if POLYPAINT_PROBUILDER
                    RecordProBuilderNormalSnapshot(meshFilter);
#endif
                }
            }
            finally
            {
                normalShadingMode = prevMode;
            }

            InvalidateDotCache();
            SceneView.RepaintAll();
            FinaliseUndo();
        }

        // Round all channel values to either 0 or 1 for all verts of all selected meshes
        private void RoundChannels()
        {
            ApplyToAllVerts(c =>
            {
                Color e = c;
                if (paintR) e.r = e.r >= 0.5f ? 1f : 0f;
                if (paintG) e.g = e.g >= 0.5f ? 1f : 0f;
                if (paintB) e.b = e.b >= 0.5f ? 1f : 0f;
                if (paintA) e.a = e.a >= 0.5f ? 1f : 0f;
                return (Color32)e;
            });
        }

        // Invert channel values (1 - v) for all verts of all selected meshes
        private void InvertChannels()
        {
            ApplyToAllVerts(c =>
            {
                Color e = c;
                if (paintR) e.r = 1f - e.r;
                if (paintG) e.g = 1f - e.g;
                if (paintB) e.b = 1f - e.b;
                if (paintA) e.a = 1f - e.a;
                return (Color32)e;
            });
        }

        // Randomise channel values across all selected meshes
        private void RandomiseChannels()
        {
            Color32 ApplyOne(Color32 c, float rR, float rG, float rB, float rA)
            {
                Color e = c;
                if (paintR) e.r = rR;
                if (paintG) e.g = rG;
                if (paintB) e.b = rB;
                if (paintA) e.a = rA;
                return (Color32)e;
            }

            if (!HasTargets()) return;

            bool changed = false;
            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                MeshFilter meshFilter = _selectedTargets[targetIndex].meshFilter;
                Mesh mesh = EnsureEditableMesh(meshFilter);
                if (mesh == null) continue;

                Color32[] colours = EnsureColours(mesh);
                bool useMask = TryGetActionableVerts(meshFilter, out var actionable);

                for (int i = 0; i < colours.Length; i++)
                {
                    if (useMask && !actionable.Contains(i)) continue;

                    float rR = Random.value, rG = Random.value, rB = Random.value, rA = Random.value;
                    colours[i] = ApplyOne(colours[i], rR, rG, rB, rA);
                }

                mesh.colors32 = colours;
#if POLYPAINT_PROBUILDER
                RecordPbPaintSnapshot(meshFilter, colours);
#endif
                EditorUtility.SetDirty(mesh);
                NoteMeshEdit();
                changed = true;
            }

            if (!changed) return;

            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            InvalidateDotCache();
            SceneView.RepaintAll();
            Repaint();
        }

        // Helper to apply a colour operation to all verts of all selected meshes
        private void ApplyToAllVerts(System.Func<Color32, Color32> apply)
        {
            if (!HasTargets()) return;

            bool changed = false;
            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                MeshFilter meshFilter = _selectedTargets[targetIndex].meshFilter;
                Mesh mesh = EnsureEditableMesh(meshFilter);
                if (mesh == null) continue;

                Color32[] colours = EnsureColours(mesh);

                if (TryGetActionableVerts(meshFilter, out var actionable))
                {
                    foreach (int i in actionable)
                    {
                        if (i >= 0 && i < colours.Length)
                            colours[i] = apply(colours[i]);
                    }
                }
                else
                {
                    for (int i = 0; i < mesh.vertexCount; i++)
                        colours[i] = apply(colours[i]);
                }

                mesh.colors32 = colours;
#if POLYPAINT_PROBUILDER
                RecordPbPaintSnapshot(meshFilter, colours);
#endif
                EditorUtility.SetDirty(mesh);
                NoteMeshEdit();
                changed = true;
            }

            if (!changed) return;

            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            InvalidateDotCache();
            SceneView.RepaintAll();
            Repaint();
        }

        // Swap one colour with another within a threshold
        private bool Swap()
        {
            if (!HasTargets()) return false;

            float tolSqr = colourMatchTolerance * colourMatchTolerance;
            bool changed = false;
            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                Mesh mesh = EnsureEditableMesh(_selectedTargets[targetIndex].meshFilter);

                if (mesh == null) continue;

                Color32[] colours = EnsureColours(mesh);
                bool dirty = false;
                bool useMask = TryGetActionableVerts(_selectedTargets[targetIndex].meshFilter, out var swapActionable);
                for (int i = 0; i < colours.Length; i++)
                {
                    if (useMask && !swapActionable.Contains(i)) continue;

                    Color vertColour = colours[i];
                    float dr = vertColour.r - targetColour.r, dg = vertColour.g - targetColour.g, db = vertColour.b - targetColour.b, da = vertColour.a - targetColour.a;

                    if (dr * dr + dg * dg + db * db + da * da > tolSqr) continue;

                    colours[i] = swapColour;
                    dirty = true;
                }

                if (!dirty) continue;

                mesh.colors32 = colours;
#if POLYPAINT_PROBUILDER
                RecordPbPaintSnapshot(_selectedTargets[targetIndex].meshFilter, colours);
#endif
                EditorUtility.SetDirty(mesh);
                NoteMeshEdit();
                changed = true;
            }

            if (!changed) return false;

            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            InvalidateDotCache();
            SceneView.RepaintAll();
            Repaint();
            return true;
        }

        // Re-Import selected mesh(es) in place, keeping transforms, materials, and vertex colours
        private void ReimportSourceMeshes()
        {
            if (!HasTargets()) return;

            // Reimport is a hard commit, so wipe the full PolyPaint undo history first. Anything narrower can leave a stale RegisterCreatedObjectUndo pointing at the mesh we're about to destroy, which nulls sharedMesh on the next undo/redo
            ClearAllPolyPaintUndo();

            var dirtyScenes = new HashSet<UnityEngine.SceneManagement.Scene>();

            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                MeshFilter meshFilter = _selectedTargets[targetIndex].meshFilter;
                if (meshFilter == null) continue;
                Mesh current = meshFilter.sharedMesh;

                if (current == null) continue;

                if (!IsInstanceMeshName(current.name)) continue;

                // Capture current vertex colours as a world-space point list before we replace anything
                var points = new List<SnapshotSO.Point>();
                Vector3[] oldVerts = current.vertices;
                Color32[] oldColours = EnsureColours(current);
                Transform meshTransform = meshFilter.transform;

                for (int i = 0; i < oldVerts.Length; i++)
                    points.Add(new SnapshotSO.Point { worldPosition = meshTransform.TransformPoint(oldVerts[i]), color = oldColours[i] });

                string sourceName = StripInstanceSuffixes(current.name);

                // Read the source GUID off the instance name to pass through to the lookup
                TryParseInstanceSourceGuid(current.name, out string sourceGuidHint);

                var lookupResult = TryFindSourceMesh(sourceName, sourceGuidHint, meshFilter.gameObject.name, out Mesh sourceMesh, out string resolvedSourceGuid);
                if (lookupResult == MeshLookupResult.Skip) continue;

                // Build a fresh editable instance from source, same as the first paint on an unpainted mesh - stamps the resolved GUID into the new name
                Mesh fresh = BuildReadableCopy(sourceMesh);
                fresh.name = MakeInstanceMeshName(sourceName, resolvedSourceGuid);
                InvalidateNormalsCaches(current);
                InvalidateNormalsCaches(fresh);
                if (!EditorUtility.IsPersistent(current))
                    DestroyImmediate(current);
                else if (IsMeshInSourcePrefab(current, meshFilter))
                    TryRemovePolyPaintPrefabSubAsset(current);
                meshFilter.sharedMesh = fresh;
                EditorUtility.SetDirty(meshFilter);
                EditorUtility.SetDirty(fresh);
                EditorSceneManager.MarkSceneDirty(meshFilter.gameObject.scene);
                dirtyScenes.Add(meshFilter.gameObject.scene);

                // Cell size from the cloud's bounds - float.MaxValue collapses to one bucket for linear scan
                float gridCellSize = ComputeReimportCellSize(points);
                var grid = BuildSpatialGrid(points, gridCellSize);
                float tolSqr = float.PositiveInfinity;
                Vector3[] newVerts = fresh.vertices;
                Color32[] newColours = EnsureColours(fresh);
                bool dirty = false;
                for (int i = 0; i < newVerts.Length; i++)
                {
                    Vector3 wp = meshTransform.TransformPoint(newVerts[i]);
                    if (!FindNearestPointColour(wp, gridCellSize, tolSqr, grid, out Color32 match)) continue;

                    newColours[i] = match;
                    dirty = true;
                }
                if (dirty)
                {
                    fresh.colors32 = newColours;
                    EditorUtility.SetDirty(fresh);
                    NoteMeshEdit();
                }

                // Rebuild the vertex mask against the fresh topology - verts whose local positions no longer match are dropped
                if (_maskPositionsByMeshFilter.TryGetValue(meshFilter, out var maskPositions))
                    SetMaskFromPositions(meshFilter, maskPositions);
            }

            foreach (var scene in dirtyScenes)
                EditorSceneManager.SaveScene(scene);

            _targetsDirty = true;
            RefreshTargets();
            InvalidateDotCache();
            SceneView.RepaintAll();
            Repaint();
        }

        // Revert to source meshes - drop editable duplicates and reassign the originals
        private void ResetMeshes()
        {
            if (!HasTargets()) return;

            // Reset is a hard commit, so wipe the full PolyPaint undo history first. Anything narrower can leave a stale RegisterCreatedObjectUndo pointing at the mesh we're about to destroy, which nulls sharedMesh on the next undo/redo
            ClearAllPolyPaintUndo();

            var dirtyScenes = new HashSet<UnityEngine.SceneManagement.Scene>();

            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                MeshFilter meshFilter = _selectedTargets[targetIndex].meshFilter;
                if (meshFilter == null) continue;
                Mesh current = meshFilter.sharedMesh;

                if (current == null) continue;

                string sourceName = StripInstanceSuffixes(current.name);

                // Read the source GUID off the instance name to pass through to the lookup
                TryParseInstanceSourceGuid(current.name, out string sourceGuidHint);

                var lookupResult = TryFindSourceMesh(sourceName, sourceGuidHint, meshFilter.gameObject.name, out Mesh sourceMesh, out _);
                if (lookupResult == MeshLookupResult.Skip) continue;

                // Force reimport from disk so the assigned mesh reflects the current state of the source file
                string assetPath = AssetDatabase.GetAssetPath(sourceMesh);
                if (!string.IsNullOrEmpty(assetPath))
                {
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                    foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                    {
                        if (obj is Mesh mesh && mesh.name == sourceName)
                        {
                            sourceMesh = mesh;
                            break;
                        }
                    }
                }

                InvalidateNormalsCaches(current);
                if (!EditorUtility.IsPersistent(current))
                    DestroyImmediate(current);
                else if (IsMeshInSourcePrefab(current, meshFilter))
                    TryRemovePolyPaintPrefabSubAsset(current);
                meshFilter.sharedMesh = sourceMesh;
                EditorUtility.SetDirty(meshFilter);
                EditorSceneManager.MarkSceneDirty(meshFilter.gameObject.scene);
                dirtyScenes.Add(meshFilter.gameObject.scene);

                // Rebuild the vertex mask against the restored source topology - verts whose local positions no longer match are dropped
                if (_maskPositionsByMeshFilter.TryGetValue(meshFilter, out var maskPositions))
                    SetMaskFromPositions(meshFilter, maskPositions);
            }

            foreach (var scene in dirtyScenes)
                EditorSceneManager.SaveScene(scene);

            _targetsDirty = true;
            RefreshTargets();
            InvalidateDotCache();
            SceneView.RepaintAll();
            Repaint();
        }

#if POLYPAINT_FBX_EXPORTER
        // Bake the current vertex colours and normals onto each selected mesh's source FBX asset
        private void BakeVertexDataToSource()
        {
            if (!HasTargets()) return;

            // Hard commit, wipe PolyPaint undo like Reimport / Reset
            ClearAllPolyPaintUndo();

            var existingFbxJobs = new List<BakeJob>();
            var newFbxJobs = new List<BakeJob>();
            var skipped = new Dictionary<string, List<string>>();
            var probuilderSkipped = new List<string>();
            void SkipWithReason(string reason, string name)
            {
                if (!skipped.TryGetValue(reason, out var list)) { list = new List<string>(); skipped[reason] = list; }
                list.Add(name);
            }

            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                MeshFilter meshFilter = _selectedTargets[targetIndex].meshFilter;
                if (meshFilter == null) continue;
                Mesh current = meshFilter.sharedMesh;
                if (current == null) continue;

                string gameObjectName = meshFilter.gameObject.name;

#if POLYPAINT_PROBUILDER
                if (_selectedTargets[targetIndex].proBuilderMesh != null)
                {
                    probuilderSkipped.Add(gameObjectName);
                    continue;
                }
#endif

                bool isPainted = IsInstanceMeshName(current.name);
                string sourceName = isPainted ? StripInstanceSuffixes(current.name) : current.name;

                string sourceAssetPath = null;
                if (isPainted)
                {
                    TryParseInstanceSourceGuid(current.name, out string sourceGuidHint);
                    string hintPath = !string.IsNullOrEmpty(sourceGuidHint) ? AssetDatabase.GUIDToAssetPath(sourceGuidHint) : null;
                    bool sourceIsProjectAsset = !string.IsNullOrEmpty(hintPath) && hintPath.StartsWith("Assets/", System.StringComparison.Ordinal);
                    if (sourceIsProjectAsset)
                    {
                        var lookupResult = TryFindSourceMesh(sourceName, sourceGuidHint, gameObjectName, out Mesh sourceMesh, out _);
                        if (lookupResult == MeshLookupResult.Skip)
                        {
                            SkipWithReason("source not resolved", gameObjectName);
                            continue;
                        }
                        sourceAssetPath = AssetDatabase.GetAssetPath(sourceMesh);
                    }

                    // Fallback via prefab correspondence for instances whose painted name didn't carry a resolvable GUID
                    if (string.IsNullOrEmpty(sourceAssetPath))
                    {
                        MeshFilter correspondingSourceMeshFilter = PrefabUtility.GetCorrespondingObjectFromSource(meshFilter) as MeshFilter;
                        if (correspondingSourceMeshFilter != null && correspondingSourceMeshFilter.sharedMesh != null)
                            sourceAssetPath = AssetDatabase.GetAssetPath(correspondingSourceMeshFilter.sharedMesh);
                    }
                }

                bool existingFbx = isPainted
                    && !string.IsNullOrEmpty(sourceAssetPath)
                    && sourceAssetPath.StartsWith("Assets/", System.StringComparison.Ordinal)
                    && sourceAssetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);

                BakeJob job = new BakeJob
                {
                    meshFilter = meshFilter,
                    paintedMesh = current,
                    sourceName = sourceName,
                    sourceAssetPath = sourceAssetPath,
                    gameObjectName = gameObjectName,
                };

                if (existingFbx)
                    existingFbxJobs.Add(job);
                else
                    newFbxJobs.Add(job);
            }

            if (probuilderSkipped.Count > 0)
                EditorUtility.DisplayDialog(
                    "Bake Vertex Data",
                    "Baking ProBuilder meshes isn't supported. " + probuilderSkipped.Count + " mesh" + (probuilderSkipped.Count == 1 ? "" : "es") + " will be skipped:\n\n" + string.Join("\n", probuilderSkipped),
                    "OK");

            // Signatures that tie two selected meshes to the same source
            List<string> CollectSourceSignatures(BakeJob job)
            {
                var sigs = new List<string>();
                if (!string.IsNullOrEmpty(job.sourceAssetPath)) sigs.Add("path:" + job.sourceAssetPath + "|" + job.sourceName);
                if (job.paintedMesh != null && TryParseInstanceSourceGuid(job.paintedMesh.name, out string guid) && !string.IsNullOrEmpty(guid))
                    sigs.Add("guid:" + guid + "|" + job.sourceName);
                MeshFilter correspondingMeshFilter = PrefabUtility.GetCorrespondingObjectFromSource(job.meshFilter) as MeshFilter;
                if (correspondingMeshFilter != null) sigs.Add("corr:" + correspondingMeshFilter.GetEntityId());

                // Walk the prefab chain to the ultimate source MeshFilter
                Object walker = job.meshFilter;
                for (int step = 0; step < 32; step++)
                {
                    Object next = PrefabUtility.GetCorrespondingObjectFromSource(walker);
                    if (next == null || next == walker) break;
                    walker = next;
                }
                if (walker != job.meshFilter && walker is MeshFilter ultimateMeshFilter)
                    sigs.Add("ultimate:" + ultimateMeshFilter.GetEntityId());

                return sigs;
            }

            var signatureUsers = new Dictionary<string, HashSet<int>>();
            var jobSignatures = new Dictionary<int, List<string>>();
            int jobIndex = 0;
            foreach (BakeJob job in existingFbxJobs.Concat(newFbxJobs))
            {
                List<string> sigs = CollectSourceSignatures(job);
                jobSignatures[jobIndex] = sigs;
                foreach (string sig in sigs)
                {
                    if (!signatureUsers.TryGetValue(sig, out var set)) { set = new HashSet<int>(); signatureUsers[sig] = set; }
                    set.Add(jobIndex);
                }
                jobIndex++;
            }

            var conflictIndices = new HashSet<int>();
            foreach (var kvp in signatureUsers)
                if (kvp.Value.Count > 1)
                    foreach (int idx in kvp.Value) conflictIndices.Add(idx);

            var sharedSourceSkipped = new List<string>();
            int runningIndex = 0;
            existingFbxJobs.RemoveAll(job =>
            {
                int here = runningIndex++;
                if (!conflictIndices.Contains(here)) return false;
                sharedSourceSkipped.Add(job.gameObjectName);
                return true;
            });
            newFbxJobs.RemoveAll(job =>
            {
                int here = runningIndex++;
                if (!conflictIndices.Contains(here)) return false;
                sharedSourceSkipped.Add(job.gameObjectName);
                return true;
            });
            if (sharedSourceSkipped.Count > 0)
                EditorUtility.DisplayDialog(
                    "Bake Vertex Data",
                    "Multiple selected meshes are trying to bake onto the same shared source file. These meshes will be skipped:\n\n" + string.Join("\n", sharedSourceSkipped) + "\n\nTry again and pick just one mesh per source file.",
                    "OK");

            if (existingFbxJobs.Count == 0 && newFbxJobs.Count == 0)
            {
                string noneMessage = "No meshes baked, no files overwritten.";
                foreach (var kvp in skipped)
                    noneMessage += "\n\nSkipped (" + kvp.Key + "):\n" + string.Join("\n", kvp.Value);
                EditorUtility.DisplayDialog("Bake Vertex Data", noneMessage, "OK");
                return;
            }

            // Group existing-FBX jobs by path
            var jobsByPath = new Dictionary<string, List<BakeJob>>();
            foreach (BakeJob job in existingFbxJobs)
            {
                if (!jobsByPath.TryGetValue(job.sourceAssetPath, out var list))
                {
                    list = new List<BakeJob>();
                    jobsByPath[job.sourceAssetPath] = list;
                }
                list.Add(job);
            }

            int bakedFileCount = 0;
            int bakedMeshCount = 0;
            var baked = new List<string>();

            foreach (var kvp in jobsByPath)
            {
                string fbxPath = kvp.Key;
                var fileJobs = kvp.Value;

                GameObject assetRoot = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (assetRoot == null)
                {
                    Debug.LogWarning("PolyPaint Bake: couldn't load FBX root at " + fbxPath);
                    foreach (BakeJob job in fileJobs) SkipWithReason("bake failed", job.gameObjectName);
                    continue;
                }

                // Preview scene keeps the temp hierarchy off any user scene
                UnityEngine.SceneManagement.Scene previewScene = EditorSceneManager.NewPreviewScene();
                int fileBakedCount = 0;
                try
                {
                    GameObject tempRoot = (GameObject)PrefabUtility.InstantiatePrefab(assetRoot, previewScene);
                    if (tempRoot == null)
                    {
                        Debug.LogWarning("PolyPaint Bake: couldn't instantiate FBX " + fbxPath);
                        foreach (BakeJob job in fileJobs) SkipWithReason("bake failed", job.gameObjectName);
                        continue;
                    }

                    MeshFilter[] tempMeshFilters = tempRoot.GetComponentsInChildren<MeshFilter>(true);

                    // Resolve job → temp MeshFilter before unpacking so prefab correspondence still works
                    var swapPairs = new List<(BakeJob job, MeshFilter target)>();
                    foreach (BakeJob job in fileJobs)
                    {
                        MeshFilter targetTempMeshFilter = ResolveTempMeshFilter(job, tempMeshFilters, out string reason);
                        if (targetTempMeshFilter == null)
                        {
                            SkipWithReason(reason, job.gameObjectName);
                            continue;
                        }
                        swapPairs.Add((job, targetTempMeshFilter));
                    }

                    // Unpack before export
                    PrefabUtility.UnpackPrefabInstance(tempRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                    foreach (var pair in swapPairs)
                    {
                        pair.target.sharedMesh = pair.job.paintedMesh;
                        fileBakedCount++;
                    }

                    if (fileBakedCount == 0) continue;

                    string exportedPath = UnityEditor.Formats.Fbx.Exporter.ModelExporter.ExportObject(fbxPath, tempRoot);
                    if (string.IsNullOrEmpty(exportedPath))
                    {
                        Debug.LogWarning("PolyPaint Bake: FBX export returned empty for " + fbxPath);
                        foreach (BakeJob job in fileJobs) SkipWithReason("bake failed", job.gameObjectName);
                        continue;
                    }

                    bakedFileCount++;
                    bakedMeshCount += fileBakedCount;
                    foreach (var pair in swapPairs) baked.Add(pair.job.gameObjectName);
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(previewScene);
                }

                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
            }

            foreach (BakeJob job in newFbxJobs)
            {
                string targetPath = EditorUtility.SaveFilePanelInProject(
                    "Save new baked .fbx for " + job.gameObjectName,
                    job.sourceName,
                    "fbx",
                    "Choose where to save the baked FBX for " + job.gameObjectName,
                    "Assets");
                if (string.IsNullOrEmpty(targetPath))
                {
                    SkipWithReason("save cancelled", job.gameObjectName);
                    continue;
                }

                UnityEngine.SceneManagement.Scene previewScene = EditorSceneManager.NewPreviewScene();
                try
                {
                    GameObject tempRoot = new GameObject(job.sourceName);
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(tempRoot, previewScene);
                    MeshFilter tempMeshFilter = tempRoot.AddComponent<MeshFilter>();
                    MeshRenderer tempMeshRenderer = tempRoot.AddComponent<MeshRenderer>();
                    tempMeshFilter.sharedMesh = job.paintedMesh;
                    MeshRenderer sourceMeshRenderer = job.meshFilter.GetComponent<MeshRenderer>();
                    if (sourceMeshRenderer != null) tempMeshRenderer.sharedMaterials = sourceMeshRenderer.sharedMaterials;

                    string exportedPath = UnityEditor.Formats.Fbx.Exporter.ModelExporter.ExportObject(targetPath, tempRoot);
                    if (string.IsNullOrEmpty(exportedPath))
                    {
                        SkipWithReason("bake failed", job.gameObjectName);
                        continue;
                    }

                    AssetDatabase.ImportAsset(exportedPath, ImportAssetOptions.ForceUpdate);

                    Mesh newFbxMesh = null;
                    foreach (Object loaded in AssetDatabase.LoadAllAssetsAtPath(exportedPath))
                        if (loaded is Mesh candidate) { newFbxMesh = candidate; break; }

                    if (newFbxMesh == null)
                    {
                        SkipWithReason("bake failed", job.gameObjectName);
                        continue;
                    }

                    job.meshFilter.sharedMesh = newFbxMesh;
                    EditorUtility.SetDirty(job.meshFilter);
                    bakedFileCount++;
                    bakedMeshCount++;
                    baked.Add(job.gameObjectName);
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(previewScene);
                }
            }

            int totalSkipped = probuilderSkipped.Count + sharedSourceSkipped.Count;
            foreach (var kvp in skipped) totalSkipped += kvp.Value.Count;

            string message = "Baked " + bakedMeshCount + " mesh" + (bakedMeshCount == 1 ? "" : "es") + " to " + bakedFileCount + " FBX file" + (bakedFileCount == 1 ? "" : "s") + (totalSkipped > 0 ? ", " + totalSkipped + " skipped" : "") + ".";
            if (baked.Count > 0) message += "\n\nBaked:\n" + string.Join("\n", baked);
            if (probuilderSkipped.Count > 0) message += "\n\nSkipped (ProBuilder mesh):\n" + string.Join("\n", probuilderSkipped);
            if (sharedSourceSkipped.Count > 0) message += "\n\nSkipped (shares source with another selected mesh):\n" + string.Join("\n", sharedSourceSkipped);
            foreach (var kvp in skipped) message += "\n\nSkipped (" + kvp.Key + "):\n" + string.Join("\n", kvp.Value);
            EditorUtility.DisplayDialog("Bake Vertex Data", message, "OK");

            Repaint();
        }

        private struct BakeJob
        {
            public MeshFilter meshFilter;
            public Mesh paintedMesh;
            public string sourceName;
            public string sourceAssetPath;
            public string gameObjectName;
        }

        // Find the temp MeshFilter matching the painted target
        private static MeshFilter ResolveTempMeshFilter(BakeJob job, MeshFilter[] tempMeshFilters, out string reason)
        {
            reason = null;

            // Prefab correspondence match
            MeshFilter sourceMeshFilter = PrefabUtility.GetCorrespondingObjectFromSource(job.meshFilter) as MeshFilter;
            if (sourceMeshFilter != null)
            {
                foreach (MeshFilter tempMeshFilter in tempMeshFilters)
                {
                    if (tempMeshFilter == null) continue;
                    MeshFilter tempSource = PrefabUtility.GetCorrespondingObjectFromSource(tempMeshFilter) as MeshFilter;
                    if (tempSource == sourceMeshFilter) return tempMeshFilter;
                }
            }

            // Name-match fallback
            MeshFilter firstMatch = null;
            int matchCount = 0;
            foreach (MeshFilter tempMeshFilter in tempMeshFilters)
            {
                if (tempMeshFilter == null || tempMeshFilter.sharedMesh == null) continue;
                if (tempMeshFilter.sharedMesh.name != job.sourceName) continue;
                matchCount++;
                if (firstMatch == null) firstMatch = tempMeshFilter;
            }

            if (matchCount == 0)
            {
                reason = "source mesh not found in FBX";
                return null;
            }

            if (matchCount > 1)
            {
                reason = "source mesh name is ambiguous";
                return null;
            }

            return firstMatch;
        }
#endif


        // Blend brush colour into existing vertex colour per channel mask and strength
        private Color32 BlendColour(Color32 existing, float strengthOverride = -1f)
        {
            float strength = strengthOverride >= 0f ? strengthOverride : brushStrength;

            Color e = existing;
            float r = e.r, g = e.g, b = e.b, a = e.a;

            if (paintR) r = Mathf.Lerp(r, paintColour.r, strength);
            if (paintG) g = Mathf.Lerp(g, paintColour.g, strength);
            if (paintB) b = Mathf.Lerp(b, paintColour.b, strength);
            if (paintA) a = Mathf.Lerp(a, paintColour.a, strength);

            return (Color32)new Color(r, g, b, a);
        }

        // A compare method that checks if all channels are equal
        private static bool ColoursEqual(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        // MESH

        private enum MeshLookupResult { Found, Skip }
        // Find a source mesh asset by GUID hint first, then by name - falls back to a browse/skip dialogue
        private static MeshLookupResult TryFindSourceMesh(string sourceName, string sourceGuidHint, string gameObjectName, out Mesh sourceMesh, out string resolvedSourceGuid)
        {
            sourceMesh = null;
            resolvedSourceGuid = null;

            Mesh pickedMesh = null;
            string pickedGuid = null;

            // Resolve by the recorded source GUID when present
            if (!string.IsNullOrEmpty(sourceGuidHint))
            {
                string hintPath = AssetDatabase.GUIDToAssetPath(sourceGuidHint);
                if (!string.IsNullOrEmpty(hintPath))
                {
                    foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(hintPath))
                    {
                        if (obj is Mesh hintCandidate && hintCandidate.name == sourceName)
                        {
                            sourceMesh = hintCandidate;
                            resolvedSourceGuid = sourceGuidHint;
                            return MeshLookupResult.Found;
                        }
                    }
                }
            }

            // Name search - track first match plus whether there's more than one
            string[] guids = AssetDatabase.FindAssets("t:Mesh " + sourceName);
            Mesh firstNameMatch = null;
            string firstNameMatchGuid = null;
            int nameMatchCount = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    Mesh candidate = obj as Mesh;
                    if (candidate == null || candidate.name != sourceName) continue;
                    nameMatchCount++;
                    if (firstNameMatch == null)
                    {
                        firstNameMatch = candidate;
                        firstNameMatchGuid = guid;
                    }
                    break;
                }
                if (nameMatchCount > 1) break;
            }

            // Only auto-pick when the name matches exactly one asset - multiple matches send the user to the picker to choose the right file
            if (nameMatchCount == 1)
            {
                sourceMesh = firstNameMatch;
                resolvedSourceGuid = firstNameMatchGuid;
                return MeshLookupResult.Found;
            }

            // Ambiguous name - go straight to the picker so the user chooses the right file
            if (nameMatchCount > 1)
            {
                MeshLookupResult browseResult = BrowseForSourceMesh(sourceName, gameObjectName, out pickedMesh, out pickedGuid);
                if (browseResult == MeshLookupResult.Found)
                {
                    sourceMesh = pickedMesh;
                    resolvedSourceGuid = pickedGuid;
                }
                return browseResult;
            }

            int choice = EditorUtility.DisplayDialogComplex(
                "Source File Not Found",
                "Source file for '" + gameObjectName + "' couldn't be found at its original path.\n\nWould you like to try and find it automatically by picking the first Project asset with a matching name, or browse for it manually?",
                "Auto", "Skip", "Browse...");

            if (choice == 1) return MeshLookupResult.Skip;

            // Auto-Find: broader file-name match - exact sub-asset names already handled above
            if (choice == 0)
            {
                if (TryAutoFindMeshByFileName(sourceName, out sourceMesh))
                {
                    resolvedSourceGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(sourceMesh));
                    return MeshLookupResult.Found;
                }

                bool wantBrowse = EditorUtility.DisplayDialog(
                    "Source File Not Found",
                    "No project asset was found matching the name '" + gameObjectName + "'.",
                    "Browse...", "Skip");
                if (!wantBrowse) return MeshLookupResult.Skip;

                MeshLookupResult fallbackResult = BrowseForSourceMesh(sourceName, gameObjectName, out pickedMesh, out pickedGuid);
                if (fallbackResult == MeshLookupResult.Found)
                {
                    sourceMesh = pickedMesh;
                    resolvedSourceGuid = pickedGuid;
                }
                return fallbackResult;
            }

            // Browse...
            MeshLookupResult pickerResult = BrowseForSourceMesh(sourceName, gameObjectName, out pickedMesh, out pickedGuid);
            if (pickerResult == MeshLookupResult.Found)
            {
                sourceMesh = pickedMesh;
                resolvedSourceGuid = pickedGuid;
            }
            return pickerResult;
        }

        // Open the file picker and resolve a mesh from the chosen asset - shared by the ambiguous-name path and the Not-Found dialogue's Browse button
        private static MeshLookupResult BrowseForSourceMesh(string sourceName, string gameObjectName, out Mesh pickedMesh, out string pickedGuid)
        {
            pickedMesh = null;
            pickedGuid = null;

            string absolutePath = EditorUtility.OpenFilePanel("Select Source Mesh Asset for '" + sourceName + "'", Application.dataPath, "fbx,asset,obj");
            if (string.IsNullOrEmpty(absolutePath)) return MeshLookupResult.Skip;

            string relativePath = FileUtil.GetProjectRelativePath(absolutePath);
            if (string.IsNullOrEmpty(relativePath))
            {
                EditorUtility.DisplayDialog(
                    "Source File Not Found",
                    "Selected file is outside the project folder. Pick an asset within Assets/ instead. Skipping '" + gameObjectName + "'.",
                    "OK");
                return MeshLookupResult.Skip;
            }

            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(relativePath))
            {
                Mesh candidate = obj as Mesh;
                if (candidate == null) continue;
                if (pickedMesh == null || candidate.name == sourceName)
                    pickedMesh = candidate;
                if (candidate.name == sourceName) break;
            }

            if (pickedMesh == null)
            {
                EditorUtility.DisplayDialog(
                    "Source File Not Found",
                    "No mesh found in the selected file for '" + gameObjectName + "'. Skipping.",
                    "OK");
                return MeshLookupResult.Skip;
            }

            pickedGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(pickedMesh));
            return MeshLookupResult.Found;
        }

        // Peel any trailing " (... Instance)" markers - tolerates stacked or variant suffixes
        private static string StripInstanceSuffixes(string name)
        {
            // Only peel our own suffix and Unity's default Instantiate suffix. Anything else is part of the source name
            const string unityInstance = " (Instance)";
            while (true)
            {
                if (TryStripInstanceSuffix(name, out string stripped))
                    name = stripped;
                else if (name.EndsWith(unityInstance))
                    name = name[..^unityInstance.Length];
                else break;
            }
            return name;
        }

        // Strip our instance suffix off the end of a name - false and name untouched when the suffix isn't there
        private static bool TryStripInstanceSuffix(string name, out string stripped)
        {
            stripped = name;
            if (string.IsNullOrEmpty(name) || !name.EndsWith(")")) return false;
            int open = name.LastIndexOf(EditableMeshSuffix, System.StringComparison.Ordinal);
            if (open < 0) return false;
            int tailStart = open + EditableMeshSuffix.Length;
            if (name.Length - tailStart < 1) return false;
            char next = name[tailStart];
            if (next != ')' && next != ' ') return false;
            if (name[^1] != ')') return false;
            stripped = name[..open];
            return true;
        }

        // True if the mesh name ends with our instance suffix
        private static bool IsInstanceMeshName(string name) => TryStripInstanceSuffix(name, out _);

        // Build an instance mesh name with the source-asset GUID in the suffix - GUID omitted only when the source has no asset path, e.g. a runtime-created mesh
        private static string MakeInstanceMeshName(string baseName, string sourceGuid)
        {
            string guidTail = string.IsNullOrEmpty(sourceGuid) ? "" : " " + sourceGuid;
            return baseName + EditableMeshSuffix + guidTail + ")";
        }

        // Read the source-asset GUID from an instance mesh name - false when the suffix has no GUID
        private static bool TryParseInstanceSourceGuid(string meshName, out string sourceGuid)
        {
            sourceGuid = null;
            if (string.IsNullOrEmpty(meshName) || !meshName.EndsWith(")")) return false;
            int open = meshName.LastIndexOf(EditableMeshSuffix, System.StringComparison.Ordinal);
            if (open < 0) return false;
            int tailStart = open + EditableMeshSuffix.Length;
            int close = meshName.Length - 1;
            if (close <= tailStart) return false;
            if (meshName[tailStart] != ' ') return false;
            string candidate = meshName.Substring(tailStart + 1, close - tailStart - 1);
            if (candidate.Length == 0) return false;
            sourceGuid = candidate;
            return true;
        }

        // Remove a PolyPaint instance mesh from its containing .prefab
        private static bool TryRemovePolyPaintPrefabSubAsset(Mesh mesh)
        {
            if (mesh == null) return false;
            if (!EditorUtility.IsPersistent(mesh)) return false;
            if (!IsInstanceMeshName(mesh.name)) return false;
            string path = AssetDatabase.GetAssetPath(mesh);
            if (string.IsNullOrEmpty(path)) return false;
            if (!path.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase)) return false;
            AssetDatabase.RemoveObjectFromAsset(mesh);
            return true;
        }

        // Prefab path for meshFilter's editable source - either the open prefab stage or the scene instance's source prefab, else null
        private static string GetSourcePrefabPath(MeshFilter meshFilter)
        {
            if (meshFilter == null) return null;

            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.IsPartOfPrefabContents(meshFilter.gameObject))
                return stage.assetPath;

            if (PrefabUtility.IsPartOfPrefabInstance(meshFilter))
            {
                MeshFilter sourceMeshFilter = PrefabUtility.GetCorrespondingObjectFromSource(meshFilter) as MeshFilter;
                if (sourceMeshFilter != null)
                {
                    string path = AssetDatabase.GetAssetPath(sourceMeshFilter);
                    if (!string.IsNullOrEmpty(path) && path.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase))
                        return path;
                }
            }

            return null;
        }

        // Mesh is a sub-asset of meshFilter's editable source prefab
        private static bool IsMeshInSourcePrefab(Mesh mesh, MeshFilter meshFilter)
        {
            if (mesh == null || !EditorUtility.IsPersistent(mesh)) return false;
            string meshPath = AssetDatabase.GetAssetPath(mesh);
            return !string.IsNullOrEmpty(meshPath) && meshPath == GetSourcePrefabPath(meshFilter);
        }

        // Meshes already visited by EnsureInstanceMeshGuid - keeps repeat selections from re-scanning the AssetDatabase
        private static readonly HashSet<Mesh> _meshGuidChecked = new HashSet<Mesh>();

        // Stamp the source-asset GUID into the instance mesh name when the base name matches exactly one asset
        private static void EnsureInstanceMeshGuid(Mesh mesh, MeshFilter owningMeshFilter = null)
        {
            if (mesh == null) return;
            if (EditorUtility.IsPersistent(mesh)) return;
            string name = mesh.name;
            if (!IsInstanceMeshName(name)) return;
            if (TryParseInstanceSourceGuid(name, out _)) return;
            if (!_meshGuidChecked.Add(mesh)) return;

            string strippedName = StripInstanceSuffixes(name);
            if (string.IsNullOrEmpty(strippedName)) return;

            string[] guids = AssetDatabase.FindAssets("t:Mesh " + strippedName);
            string foundGuid = null;
            int matchCount = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;
                bool pathHasMatch = false;
                foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj is Mesh candidate && candidate.name == strippedName)
                    {
                        pathHasMatch = true;
                        break;
                    }
                }
                if (!pathHasMatch) continue;
                matchCount++;
                if (matchCount > 1) return;
                foundGuid = guid;
            }

            if (matchCount != 1 || string.IsNullOrEmpty(foundGuid)) return;

            mesh.name = MakeInstanceMeshName(strippedName, foundGuid);
            EditorUtility.SetDirty(mesh);
            if (owningMeshFilter != null)
            {
                EditorUtility.SetDirty(owningMeshFilter);
                UnityEngine.SceneManagement.Scene scene = owningMeshFilter.gameObject.scene;
                if (scene.IsValid()) EditorSceneManager.MarkSceneDirty(scene);
            }
        }

        // Fallback: match by asset file name, return first mesh found
        private static bool TryAutoFindMeshByFileName(string sourceName, out Mesh sourceMesh)
        {
            sourceMesh = null;

            string[] guids = AssetDatabase.FindAssets(sourceName);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) != sourceName) continue;

                // Prefer a mesh whose sub-asset name matches, otherwise take the first mesh in the file
                foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    Mesh candidate = obj as Mesh;
                    if (candidate == null) continue;
                    if (sourceMesh == null || candidate.name == sourceName)
                        sourceMesh = candidate;
                    if (candidate.name == sourceName) return true;
                }

                if (sourceMesh != null) return true;
            }

            return false;
        }

        // Ensure the mesh filter holds an editable instance
        private Mesh EnsureEditableMesh(MeshFilter meshFilter)
        {
            if (meshFilter == null) return null;

#if POLYPAINT_PROBUILDER
            // Return PB's own mesh directly since PB manages its lifecycle
            ProBuilderMesh proBuilderMesh = meshFilter.GetComponent<ProBuilderMesh>();
            if (proBuilderMesh != null)
            {
                Mesh pbMesh = meshFilter.sharedMesh;
                if (pbMesh == null || !pbMesh.isReadable)
                {
                    proBuilderMesh.ToMesh();
                    proBuilderMesh.Refresh();
                    pbMesh = meshFilter.sharedMesh;
                }
                // Seed empty colour buffers with white so first-stroke undo has a valid baseline for the PB reproject
                if (pbMesh != null)
                {
                    int vertexCount = pbMesh.vertexCount;
                    if (vertexCount > 0)
                    {
                        Color32[] existing = pbMesh.colors32;
                        if (existing == null || existing.Length != vertexCount)
                        {
                            existing = new Color32[vertexCount];
                            for (int vertexIndex = 0; vertexIndex < vertexCount; vertexIndex++) existing[vertexIndex] = new Color32(255, 255, 255, 255);
                            pbMesh.colors32 = existing;
                        }
                        // Seed ProBuilder's own colour buffer only when absent or wrong-sized
                        int proBuilderVertexCount = proBuilderMesh.vertexCount;
                        var proBuilderExisting = proBuilderMesh.colors;
                        if (proBuilderVertexCount > 0 && (proBuilderExisting == null || proBuilderExisting.Count != proBuilderVertexCount))
                        {
                            Color[] seeded = BuildProBuilderColourBuffer(proBuilderMesh, pbMesh, existing);
                            if (seeded != null) proBuilderMesh.colors = seeded;
                        }
                    }
                }
                RegisterMeshUndo(pbMesh, meshFilter);
                return pbMesh;
            }
#endif

            Mesh shared = meshFilter.sharedMesh;

            if (shared == null) return null;

            bool alreadyInstance = IsInstanceMeshName(shared.name);

            // Reuse the existing instance mesh if it's already readable
            if (alreadyInstance && shared.isReadable && (!EditorUtility.IsPersistent(shared) || IsMeshInSourcePrefab(shared, meshFilter)))
            {
                EnsureInstanceMeshGuid(shared, meshFilter);
                RegisterMeshUndo(shared, meshFilter);
                return shared;
            }

            string undoName = _undoGroupName ?? UndoGroupNameGeneric;
            if (_undoGroup >= 0)
            {
                UnityEditor.Undo.RegisterCompleteObjectUndo(meshFilter, undoName);
                _sessionUndoMeshFilters.Add(meshFilter);
            }

            // Record the source asset's GUID for the new instance mesh name
            string sourceGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(shared));

            Mesh editable = BuildReadableCopy(shared);
            editable.name = alreadyInstance ? shared.name : MakeInstanceMeshName(shared.name, sourceGuid);

            // Scene-instance paint saves the new mesh straight into the source prefab
            string sourcePrefabPath = GetSourcePrefabPath(meshFilter);
            if (sourcePrefabPath != null)
                AssetDatabase.AddObjectToAsset(editable, sourcePrefabPath);
            else if (_undoGroup >= 0)
                _sessionUndoMeshes.Add(editable);

            meshFilter.sharedMesh = editable;
            EditorUtility.SetDirty(meshFilter);
            EditorUtility.SetDirty(editable);
            InvalidateNormalsCaches(shared);
            InvalidateNormalsCaches(editable);
            InvalidateDotCache();

            // Capture the fresh mesh state as the baseline for later edits in this group
            RegisterMeshUndo(editable, meshFilter);
            // Keep the undo entry for the mesh swap even if no colours end up being written
            NoteMeshEdit();

            return editable;
        }

        // Nuke every undo surface PolyPaint has touched this session
        private void ClearAllPolyPaintUndo()
        {
            foreach (Mesh mesh in _sessionUndoMeshes)
                if (mesh != null) UnityEditor.Undo.ClearUndo(mesh);
            foreach (MeshFilter meshFilter in _sessionUndoMeshFilters)
                if (meshFilter != null) UnityEditor.Undo.ClearUndo(meshFilter);
            DestroyOrphanSessionMeshes();
            _sessionUndoMeshes.Clear();
            _sessionUndoMeshFilters.Clear();
            if (_maskUndoStore != null) UnityEditor.Undo.ClearUndo(_maskUndoStore);
            UnityEditor.Undo.ClearUndo(this);
        }

        // Destroy tracked editable meshes no longer referenced by a tracked mesh filter
        private void DestroyOrphanSessionMeshes()
        {
            if (_sessionUndoMeshes.Count == 0) return;
            var inUse = new HashSet<Mesh>();
            foreach (MeshFilter meshFilter in _sessionUndoMeshFilters)
            {
                if (meshFilter == null) continue;
                Mesh mesh = meshFilter.sharedMesh;
                if (mesh != null) inUse.Add(mesh);
            }
            foreach (Mesh mesh in _sessionUndoMeshes)
            {
                if (mesh == null) continue;
                if (inUse.Contains(mesh)) continue;
                if (EditorUtility.IsPersistent(mesh)) continue;
                DestroyImmediate(mesh);
            }
        }

        private void OnUndoRedoPerformed()
        {
            // Ensure the backing store exists before reading from it - undo/redo may fire before any mask edit has ever created it
            EnsureMaskUndoStore();
            // Unity has already restored _maskSerial to whatever state the current undo step captured; rebuild the runtime dicts from it
            SyncMaskFromSerial();

            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                MeshFilter meshFilter = _selectedTargets[targetIndex].meshFilter;
                Mesh mesh = meshFilter != null ? meshFilter.sharedMesh : null;
                if (mesh == null) continue;

                // Force GPU re-upload of the restored vertex data
                int vc = mesh.vertexCount;
                Color32[] cols = mesh.colors32;
                if (cols != null && cols.Length == vc) mesh.colors32 = cols;
                Vector3[] norms = mesh.normals;
                if (norms != null && norms.Length == vc) mesh.normals = norms;
                Vector4[] tans = mesh.tangents;
                if (tans != null && tans.Length == vc) mesh.tangents = tans;

                InvalidateNormalsCaches(mesh);

                // Rebuild mask indices from the position snapshot in case undo shifted topology
                if (_maskPositionsByMeshFilter.TryGetValue(meshFilter, out var positions))
                    SetMaskFromPositions(meshFilter, positions);
            }
            InvalidateDotCache();

            // Re-apply visible side-effects of any tool-state that undo just restored. All idempotent so it's safe to always run. RefreshTargets is deliberately skipped - it can call ClearAllMasks (see SameTargetMeshFilters check in RefreshTargets) which modifies _maskUndoStore and desyncs Unity's captured redo state for the mask
            ApplyWireframeMode();
            RefreshDebugMaterialForMode();
#if POLYPAINT_PROBUILDER
            OnUndoRedoPerformedPbReproject();
#endif
            SceneView.RepaintAll();
            Repaint();
        }

#if POLYPAINT_PROBUILDER
        // Cache the current paint state on a PB mesh for later reprojection
        private void RecordPbPaintSnapshot(MeshFilter meshFilter, Color32[] colours)
        {
            if (meshFilter == null || colours == null) return;
            ProBuilderMesh proBuilderMesh = meshFilter.GetComponent<ProBuilderMesh>();
            if (proBuilderMesh == null) return;

            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null) return;
            int vertexCount = mesh.vertexCount;
            if (colours.Length < vertexCount) return;

            Transform transform = meshFilter.transform;
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            bool hasNormals = normals != null && normals.Length >= vertexCount;

            var points = new List<SnapshotSO.Point>(vertexCount);
            for (int vertexIndex = 0; vertexIndex < vertexCount; vertexIndex++)
            {
                points.Add(new SnapshotSO.Point
                {
                    worldPosition = transform.TransformPoint(vertices[vertexIndex]),
                    color = colours[vertexIndex],
                    normal = hasNormals ? transform.TransformDirection(normals[vertexIndex]) : Vector3.zero,
                    hasNormal = hasNormals,
                });
            }

            _pbPaintSnapshotsByMesh[proBuilderMesh] = points;

            // Mirror the paint into PB's own colour buffer so Refresh carries it through Optimize collapse
            Color[] proBuilderColours = BuildProBuilderColourBuffer(proBuilderMesh, mesh, colours);
            if (proBuilderColours != null)
            {
                proBuilderMesh.colors = proBuilderColours;
                EditorUtility.SetDirty(proBuilderMesh);
            }

            // Seed the poll baseline to match the just-painted state
            _pbLastKnownState[proBuilderMesh] = (mesh.bounds, vertexCount, ComputeColour32ArrayHash(colours), ComputeNormalArrayHash(mesh.normals));
        }

        // Cache the current normals of a PB mesh for reapplication after PB rebuilds
        private void RecordProBuilderNormalSnapshot(MeshFilter meshFilter)
        {
            if (meshFilter == null) return;
            ProBuilderMesh proBuilderMesh = meshFilter.GetComponent<ProBuilderMesh>();
            if (proBuilderMesh == null) return;

            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null) return;
            int vertexCount = mesh.vertexCount;
            if (vertexCount <= 0) return;

            Vector3[] normals = mesh.normals;
            if (normals == null || normals.Length < vertexCount) return;
            Vector3[] vertices = mesh.vertices;
            if (vertices == null || vertices.Length < vertexCount) return;

            Transform transform = meshFilter.transform;
            _proBuilderNormalSnapshotsByMesh[proBuilderMesh] = BuildProBuilderNormalSnapshotFromMesh(transform, vertices, normals, vertexCount);

            // Refresh the poll baseline to match the just-written state
            Bounds currentBounds = mesh.bounds;
            int currentColourHash = ComputeColour32ArrayHash(mesh.colors32);
            int currentNormalHash = ComputeNormalArrayHash(normals);
            _pbLastKnownState[proBuilderMesh] = (currentBounds, vertexCount, currentColourHash, currentNormalHash);
        }

        private void OnProBuilderAfterMeshModification(IEnumerable<ProBuilderMesh> meshes)
        {
            if (meshes == null) return;
            foreach (var proBuilderMesh in meshes)
                ReprojectPbPaintAfterRebuild(proBuilderMesh);
        }

        private void OnProBuilderMeshOptimized(ProBuilderMesh proBuilderMesh, Mesh unityMesh)
        {
            ReprojectPbPaintAfterRebuild(proBuilderMesh);
        }

        private void OnUndoRedoPerformedPbReproject()
        {
            if (_pbPaintSnapshotsByMesh.Count == 0 && _proBuilderNormalSnapshotsByMesh.Count == 0) return;
            if (_pbReprojectQueued) return;
            _pbReprojectQueued = true;
            EditorApplication.delayCall += ReprojectAllTrackedPbMeshes;
        }

        private void ReprojectAllTrackedPbMeshes()
        {
            _pbReprojectQueued = false;
            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                var proBuilderMesh = _selectedTargets[targetIndex].proBuilderMesh;
                if (proBuilderMesh == null) continue;
                if (!_pbPaintSnapshotsByMesh.ContainsKey(proBuilderMesh) && !_proBuilderNormalSnapshotsByMesh.ContainsKey(proBuilderMesh)) continue;
                ReprojectPbPaintAfterRebuild(proBuilderMesh);
            }
        }

        // Poll bounds, vertex count and colour hash to catch PB changes when its events don't fire
        private void PollPbMeshesForRebuilds()
        {
            for (int targetIndex = 0; targetIndex < _selectedTargets.Count; targetIndex++)
            {
                var proBuilderMesh = _selectedTargets[targetIndex].proBuilderMesh;
                if (proBuilderMesh == null) continue;
                var meshFilter = _selectedTargets[targetIndex].meshFilter;
                if (meshFilter == null || meshFilter.sharedMesh == null) continue;

                Mesh mesh = meshFilter.sharedMesh;
                Bounds currentBounds = mesh.bounds;
                int currentVertexCount = mesh.vertexCount;
                int currentColourHash = ComputeColour32ArrayHash(mesh.colors32);

                // Normals are not hashed here, PB recalculates them every frame during a vert drag
                bool changed = !_pbLastKnownState.TryGetValue(proBuilderMesh, out var prev)
                               || prev.bounds != currentBounds
                               || prev.vertexCount != currentVertexCount
                               || prev.colourHash != currentColourHash;

                _pbLastKnownState[proBuilderMesh] = (currentBounds, currentVertexCount, currentColourHash, prev.normalHash);

                if (changed && prev.vertexCount > 0)
                    ReprojectPbPaintAfterRebuild(proBuilderMesh);
            }
        }

        private static bool FindNearestPointColourExhaustive(Vector3 pos, List<SnapshotSO.Point> points, out Color32 colour)
        {
            colour = default;
            if (points == null || points.Count == 0) return false;
            float bestSqr = float.MaxValue;
            int bestIdx = -1;
            for (int i = 0; i < points.Count; i++)
            {
                float sqr = (points[i].worldPosition - pos).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; bestIdx = i; }
            }
            if (bestIdx < 0) return false;
            colour = points[bestIdx].color;
            return true;
        }

        // Position + normal match, so split verts at the same position resolve to the snapshot point owned by the same face
        private static bool FindNearestPointColourWithNormalExhaustive(Vector3 position, Vector3 normal, bool hasNormal, List<SnapshotSO.Point> points, out Color32 colour)
        {
            colour = default;
            if (points == null || points.Count == 0) return false;

            float bestSqr = float.MaxValue;
            int bestIndex = -1;
            for (int pointIndex = 0; pointIndex < points.Count; pointIndex++)
            {
                float sqr = (points[pointIndex].worldPosition - position).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; bestIndex = pointIndex; }
            }
            if (bestIndex < 0) return false;

            // Break position ties by normal alignment so split verts pick their own face's colour
            const float positionTieToleranceSqr = 1e-8f;
            if (hasNormal)
            {
                float bestDot = float.NegativeInfinity;
                int bestByNormal = bestIndex;
                for (int pointIndex = 0; pointIndex < points.Count; pointIndex++)
                {
                    float sqr = (points[pointIndex].worldPosition - position).sqrMagnitude;
                    if (sqr > bestSqr + positionTieToleranceSqr) continue;
                    if (!points[pointIndex].hasNormal) continue;
                    float dot = Vector3.Dot(normal, points[pointIndex].normal);
                    if (dot > bestDot) { bestDot = dot; bestByNormal = pointIndex; }
                }
                bestIndex = bestByNormal;
            }

            colour = points[bestIndex].color;
            return true;
        }

        private void ReprojectPbPaintAfterRebuild(ProBuilderMesh proBuilderMesh)
        {
            if (proBuilderMesh == null) return;

            MeshFilter meshFilter = proBuilderMesh.GetComponent<MeshFilter>();
            if (meshFilter == null) return;
            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null) return;

            // Drop the mapping cache since PB collapse may have moved the internal-index to mesh-index correspondence
            _proBuilderColourMapCache.Remove(proBuilderMesh);

            int newVertexCount = mesh.vertexCount;
            Transform transform = meshFilter.transform;
            Vector3[] newVerts = newVertexCount > 0 ? mesh.vertices : null;
            Vector3[] newNormals = mesh.normals;
            bool hasNewNormals = newNormals != null && newNormals.Length >= newVertexCount;

            if (newVerts != null && newVerts.Length >= newVertexCount)
            {
                Color32[] currentColours = mesh.colors32;
                bool meshHasValidColours = currentColours != null && currentColours.Length == newVertexCount;

                if (meshHasValidColours)
                    // Adopt the post-rebuild mesh state as the new snapshot
                    _pbPaintSnapshotsByMesh[proBuilderMesh] = BuildPbSnapshotFromMesh(transform, newVerts, newNormals, currentColours, newVertexCount);
                else
                {
                    // Reproject the snapshot onto the rebuilt mesh, using normal alignment so split verts pick their own face's colour
                    _pbPaintSnapshotsByMesh.TryGetValue(proBuilderMesh, out var cachedPoints);
                    if (cachedPoints != null && cachedPoints.Count > 0)
                    {
                        Color32 fallbackColour = new Color32(255, 255, 255, 255);
                        Color32[] reprojectedColours = new Color32[newVertexCount];
                        for (int vertexIndex = 0; vertexIndex < newVertexCount; vertexIndex++)
                        {
                            Vector3 worldPosition = transform.TransformPoint(newVerts[vertexIndex]);
                            Vector3 worldNormal = hasNewNormals ? transform.TransformDirection(newNormals[vertexIndex]) : Vector3.zero;
                            reprojectedColours[vertexIndex] = FindNearestPointColourWithNormalExhaustive(worldPosition, worldNormal, hasNewNormals, cachedPoints, out Color32 match) ? match : fallbackColour;
                        }

                        mesh.colors32 = reprojectedColours;

                        // Mirror the reprojected colours back into pb.m_Colors so the next Refresh keeps them
                        Color[] proBuilderColours = BuildProBuilderColourBuffer(proBuilderMesh, mesh, reprojectedColours);
                        if (proBuilderColours != null)
                        {
                            proBuilderMesh.colors = proBuilderColours;
                            EditorUtility.SetDirty(proBuilderMesh);
                        }

                        _pbPaintSnapshotsByMesh[proBuilderMesh] = BuildPbSnapshotFromMesh(transform, newVerts, newNormals, reprojectedColours, newVertexCount);

                        EditorUtility.SetDirty(mesh);
                        EditorSceneManager.MarkSceneDirty(meshFilter.gameObject.scene);
                    }
                }
            }

            // Reproject painted normals from the session snapshot
            ReprojectProBuilderNormalsAfterRebuild(proBuilderMesh, meshFilter, mesh, transform, newVerts, newVertexCount);

            // Re-baseline poll state to the post-modification mesh
            _pbLastKnownState[proBuilderMesh] = (mesh.bounds, newVertexCount, ComputeColour32ArrayHash(mesh.colors32), ComputeNormalArrayHash(mesh.normals));

            // Always invalidate so the vertex cloud follows the current mesh state, even without paint
            InvalidateNormalsCaches(mesh);
            InvalidateDotCache();
            SceneView.RepaintAll();
            Repaint();
        }

        // Restore painted normals from the session snapshot after a PB rebuild
        private void ReprojectProBuilderNormalsAfterRebuild(ProBuilderMesh proBuilderMesh, MeshFilter meshFilter, Mesh mesh, Transform transform, Vector3[] newVerts, int newVertexCount)
        {
            if (!_proBuilderNormalSnapshotsByMesh.TryGetValue(proBuilderMesh, out var cachedNormals)) return;
            if (cachedNormals == null || cachedNormals.Count == 0) return;
            if (newVerts == null || newVerts.Length < newVertexCount || newVertexCount <= 0) return;

            Vector3[] reprojected = new Vector3[newVertexCount];
            Vector3[] existing = mesh.normals;
            bool haveExisting = existing != null && existing.Length == newVertexCount;

            // Nearest-position match, index parity is not reliable across PB collapse re-ordering
            float maxSqrDistance = ComputeReprojectDistanceThresholdSqr(cachedNormals);
            for (int vertexIndex = 0; vertexIndex < newVertexCount; vertexIndex++)
            {
                Vector3 worldPosition = transform.TransformPoint(newVerts[vertexIndex]);
                if (FindNearestPointNormalExhaustive(worldPosition, cachedNormals, maxSqrDistance, out Vector3 match))
                    reprojected[vertexIndex] = transform.InverseTransformDirection(match);
                else
                    reprojected[vertexIndex] = haveExisting ? existing[vertexIndex] : Vector3.up;
            }

            mesh.normals = reprojected;
            _proBuilderNormalSnapshotsByMesh[proBuilderMesh] = BuildProBuilderNormalSnapshotFromMesh(transform, newVerts, reprojected, newVertexCount);

            EditorUtility.SetDirty(mesh);
            EditorSceneManager.MarkSceneDirty(meshFilter.gameObject.scene);
        }

        // Nearest-point normal lookup with a caller-supplied squared-distance ceiling
        private static bool FindNearestPointNormalExhaustive(Vector3 position, List<SnapshotSO.Point> points, float maxSqrDistance, out Vector3 normal)
        {
            normal = default;
            if (points == null || points.Count == 0) return false;
            float bestSqr = float.MaxValue;
            int bestIndex = -1;
            for (int pointIndex = 0; pointIndex < points.Count; pointIndex++)
            {
                float sqr = (points[pointIndex].worldPosition - position).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; bestIndex = pointIndex; }
            }
            if (bestIndex < 0 || bestSqr > maxSqrDistance) return false;
            normal = points[bestIndex].normal;
            return true;
        }

        // Distance ceiling for the nearest-normal reproject fallback, roughly twice the median snapshot edge length
        private static float ComputeReprojectDistanceThresholdSqr(List<SnapshotSO.Point> points)
        {
            if (points == null || points.Count < 2) return float.MaxValue;
            int sampleCount = Mathf.Min(points.Count - 1, 64);
            float[] samples = new float[sampleCount];
            int step = Mathf.Max(1, (points.Count - 1) / sampleCount);
            for (int sampleIndex = 0; sampleIndex < sampleCount; sampleIndex++)
            {
                int firstIndex = sampleIndex * step;
                int secondIndex = Mathf.Min(firstIndex + step, points.Count - 1);
                samples[sampleIndex] = (points[firstIndex].worldPosition - points[secondIndex].worldPosition).magnitude;
            }
            System.Array.Sort(samples);
            float median = samples[sampleCount / 2];
            float threshold = median * 2f;
            return threshold * threshold;
        }

        private static List<SnapshotSO.Point> BuildPbSnapshotFromMesh(Transform transform, Vector3[] localVerts, Vector3[] localNormals, Color32[] colours, int count)
        {
            bool hasNormals = localNormals != null && localNormals.Length >= count;
            var points = new List<SnapshotSO.Point>(count);
            for (int vertexIndex = 0; vertexIndex < count; vertexIndex++)
            {
                points.Add(new SnapshotSO.Point
                {
                    worldPosition = transform.TransformPoint(localVerts[vertexIndex]),
                    color = colours[vertexIndex],
                    normal = hasNormals ? transform.TransformDirection(localNormals[vertexIndex]) : Vector3.zero,
                    hasNormal = hasNormals,
                });
            }
            return points;
        }

        // World-space per-vertex normal snapshot for a PB mesh
        private static List<SnapshotSO.Point> BuildProBuilderNormalSnapshotFromMesh(Transform transform, Vector3[] localVerts, Vector3[] localNormals, int count)
        {
            var points = new List<SnapshotSO.Point>(count);
            for (int vertexIndex = 0; vertexIndex < count; vertexIndex++)
            {
                points.Add(new SnapshotSO.Point
                {
                    worldPosition = transform.TransformPoint(localVerts[vertexIndex]),
                    normal = transform.TransformDirection(localNormals[vertexIndex]),
                    hasNormal = true,
                });
            }
            return points;
        }

        // Mesh-vert to ProBuilder-internal-index mapping, keyed by quantised position with normal tiebreak for seam splits
        private struct ProBuilderColourMap
        {
            public int proBuilderVertexCount;
            public int sharedCount;
            public Dictionary<Vector3Int, List<int>> proBuilderPositionBuckets;
            public Vector3[] proBuilderNormals;
        }

        // Position quantisation for float-tolerant hashing
        private const float ProBuilderPositionQuantiseScale = 10000f;

        private static Vector3Int QuantiseProBuilderPosition(Vector3 position)
        {
            return new Vector3Int(
                Mathf.RoundToInt(position.x * ProBuilderPositionQuantiseScale),
                Mathf.RoundToInt(position.y * ProBuilderPositionQuantiseScale),
                Mathf.RoundToInt(position.z * ProBuilderPositionQuantiseScale));
        }

        // Expand N mesh-space colours into a pb.vertexCount buffer so PB's Refresh cycle preserves the paint
        private Color[] BuildProBuilderColourBuffer(ProBuilderMesh proBuilderMesh, Mesh mesh, Color32[] meshColours)
        {
            if (proBuilderMesh == null || mesh == null || meshColours == null) return null;
            int proBuilderVertexCount = proBuilderMesh.vertexCount;
            if (proBuilderVertexCount <= 0) return null;
            int meshVertexCount = Mathf.Min(meshColours.Length, mesh.vertexCount);

            Color[] proBuilderColours = new Color[proBuilderVertexCount];

            // Direct copy when PB's Optimize collapse hasn't run so mesh index matches pb internal index
            if (meshVertexCount == proBuilderVertexCount)
            {
                for (int vertexIndex = 0; vertexIndex < proBuilderVertexCount; vertexIndex++) proBuilderColours[vertexIndex] = meshColours[vertexIndex];
                return proBuilderColours;
            }

            // Seed from existing pb colours so unmapped indices keep their state under PB collapse
            var existing = proBuilderMesh.colors;
            if (existing != null && existing.Count == proBuilderVertexCount)
                for (int vertexIndex = 0; vertexIndex < proBuilderVertexCount; vertexIndex++) proBuilderColours[vertexIndex] = existing[vertexIndex];
            else
                for (int vertexIndex = 0; vertexIndex < proBuilderVertexCount; vertexIndex++) proBuilderColours[vertexIndex] = Color.white;

            var sharedVerts = proBuilderMesh.sharedVertices;
            int sharedCount = sharedVerts != null ? sharedVerts.Count : 0;
            if (!_proBuilderColourMapCache.TryGetValue(proBuilderMesh, out ProBuilderColourMap map)
                || map.proBuilderVertexCount != proBuilderVertexCount
                || map.sharedCount != sharedCount
                || map.proBuilderPositionBuckets == null)
            {
                var proBuilderVertices = proBuilderMesh.GetVertices();
                if (proBuilderVertices == null || proBuilderVertices.Length != proBuilderVertexCount) return proBuilderColours;

                var buckets = new Dictionary<Vector3Int, List<int>>(proBuilderVertexCount);
                var proBuilderNormals = new Vector3[proBuilderVertexCount];
                for (int vertexIndex = 0; vertexIndex < proBuilderVertexCount; vertexIndex++)
                {
                    proBuilderNormals[vertexIndex] = proBuilderVertices[vertexIndex].normal;
                    Vector3Int key = QuantiseProBuilderPosition(proBuilderVertices[vertexIndex].position);
                    if (!buckets.TryGetValue(key, out var list))
                        buckets[key] = list = new List<int>(2);
                    list.Add(vertexIndex);
                }
                map = new ProBuilderColourMap
                {
                    proBuilderVertexCount = proBuilderVertexCount,
                    sharedCount = sharedCount,
                    proBuilderPositionBuckets = buckets,
                    proBuilderNormals = proBuilderNormals,
                };
                _proBuilderColourMapCache[proBuilderMesh] = map;
            }

            Vector3[] meshVerts = mesh.vertices;
            Vector3[] meshNormals = mesh.normals;
            bool hasMeshNormals = meshNormals != null && meshNormals.Length >= meshVertexCount;

            for (int meshIndex = 0; meshIndex < meshVertexCount; meshIndex++)
            {
                Vector3Int key = QuantiseProBuilderPosition(meshVerts[meshIndex]);
                if (!map.proBuilderPositionBuckets.TryGetValue(key, out var candidates)) continue;

                Color32 paintColour = meshColours[meshIndex];
                Vector3 meshNormal = hasMeshNormals ? meshNormals[meshIndex] : Vector3.zero;

                for (int candidateIndex = 0; candidateIndex < candidates.Count; candidateIndex++)
                {
                    int proBuilderIndex = candidates[candidateIndex];
                    if (!hasMeshNormals || Vector3.Dot(meshNormal, map.proBuilderNormals[proBuilderIndex]) > 0.99f)
                        proBuilderColours[proBuilderIndex] = paintColour;
                }
            }

            return proBuilderColours;
        }

        // Full hash of a Color32 array for poll-baseline change detection
        private static int ComputeColour32ArrayHash(Color32[] colours)
        {
            if (colours == null) return 0;
            unchecked
            {
                int hash = colours.Length;
                for (int colourIndex = 0; colourIndex < colours.Length; colourIndex++)
                {
                    uint packed = (uint)(colours[colourIndex].r | (colours[colourIndex].g << 8) | (colours[colourIndex].b << 16) | (colours[colourIndex].a << 24));
                    hash = hash * 31 + (int)packed;
                }
                return hash;
            }
        }

        // Full hash of a normal array quantised to ~0.001 units for poll-baseline change detection
        private static int ComputeNormalArrayHash(Vector3[] normals)
        {
            if (normals == null) return 0;
            unchecked
            {
                int hash = normals.Length;
                for (int normalIndex = 0; normalIndex < normals.Length; normalIndex++)
                {
                    hash = hash * 31 + Mathf.RoundToInt(normals[normalIndex].x * 1000f);
                    hash = hash * 31 + Mathf.RoundToInt(normals[normalIndex].y * 1000f);
                    hash = hash * 31 + Mathf.RoundToInt(normals[normalIndex].z * 1000f);
                }
                return hash;
            }
        }
#endif

        // Fresh readable Mesh via AcquireReadOnlyMeshData - Instantiate on a non-readable source drops uv/normals/tangents
        private static Mesh BuildReadableCopy(Mesh source)
        {
            Mesh dst = new Mesh { indexFormat = source.indexFormat };

            using var dataArray = Mesh.AcquireReadOnlyMeshData(source);
            if (dataArray.Length == 0) return dst;
            var data = dataArray[0];
            int vc = data.vertexCount;
            if (vc == 0) return dst;

            var verts = new NativeArray<Vector3>(vc, Allocator.Temp);
            data.GetVertices(verts);
            dst.vertices = verts.ToArray();
            verts.Dispose();

            if (data.HasVertexAttribute(VertexAttribute.Normal))
            {
                var n = new NativeArray<Vector3>(vc, Allocator.Temp);
                data.GetNormals(n);
                dst.normals = n.ToArray();
                n.Dispose();
            }

            if (data.HasVertexAttribute(VertexAttribute.Tangent))
            {
                var tangents = new NativeArray<Vector4>(vc, Allocator.Temp);
                data.GetTangents(tangents);
                dst.tangents = tangents.ToArray();
                tangents.Dispose();
            }

            if (data.HasVertexAttribute(VertexAttribute.Color))
            {
                var colors = new NativeArray<Color32>(vc, Allocator.Temp);
                data.GetColors(colors);
                dst.colors32 = colors.ToArray();
                colors.Dispose();
            }

            // UV channels 0..7. Skip non-Vec2 channels (rare - PolyPaint doesn't author those)
            for (int channel = 0; channel < 8; channel++)
            {
                VertexAttribute attr = (VertexAttribute)((int)VertexAttribute.TexCoord0 + channel);
                if (!data.HasVertexAttribute(attr)) continue;
                if (data.GetVertexAttributeDimension(attr) != 2) continue;

                var uv = new NativeArray<Vector2>(vc, Allocator.Temp);
                data.GetUVs(channel, uv);
                Vector2[] arr = uv.ToArray();
                uv.Dispose();
                switch (channel)
                {
                    case 0: dst.uv = arr; break;
                    case 1: dst.uv2 = arr; break;
                    case 2: dst.uv3 = arr; break;
                    case 3: dst.uv4 = arr; break;
                    case 4: dst.uv5 = arr; break;
                    case 5: dst.uv6 = arr; break;
                    case 6: dst.uv7 = arr; break;
                    case 7: dst.uv8 = arr; break;
                }
            }

            dst.subMeshCount = data.subMeshCount;
            for (int sm = 0; sm < data.subMeshCount; sm++)
            {
                var subDesc = data.GetSubMesh(sm);
                var indices = new NativeArray<int>(subDesc.indexCount, Allocator.Temp);
                data.GetIndices(indices, sm);
                dst.SetTriangles(indices.ToArray(), sm);
                indices.Dispose();
            }

            dst.bounds = source.bounds;
            return dst;
        }

        // Per-vertex weld sibling lists for a mesh, cached. Null entries mean no duplicates
        private List<int>[] GetWeldSiblings(Mesh mesh)
        {
            if (mesh == null) return null;

            if (_weldSiblingCache.TryGetValue(mesh, out List<int>[] cached)) return cached;

            Vector3[] verts = mesh.vertices;
            Dictionary<(int, int, int), List<int>> buckets = new();
            for (int i = 0; i < verts.Length; i++)
            {
                var key = PosKey(verts[i]);
                if (!buckets.TryGetValue(key, out List<int> bucket))
                    buckets.Add(key, bucket = new List<int>());
                bucket.Add(i);
            }

            List<int>[] result = new List<int>[verts.Length];
            bool anyDuplicates = false;
            foreach (List<int> bucket in buckets.Values)
            {
                if (bucket.Count < 2) continue;
                anyDuplicates = true;
                for (int memberIndex = 0; memberIndex < bucket.Count; memberIndex++)
                    result[bucket[memberIndex]] = bucket;
            }

            List<int>[] toCache = anyDuplicates ? result : null;
            _weldSiblingCache[mesh] = toCache;
            return toCache;
        }

        // World-space offset from a vertex to its same-face triangle centroids, or Vector3.zero if unavailable
        private Vector3 GetFanWorldDir(MeshFilter meshFilter, int vertexIndex)
        {
            if (meshFilter == null) return Vector3.zero;
            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null || vertexIndex < 0) return Vector3.zero;

            if (!_fanDirCache.TryGetValue(mesh, out Vector3[] dirs))
            {
                Vector3[] verts = mesh.vertices;
                int[] tris = mesh.triangles;
                Vector3[] normals = mesh.normals;
                bool useNormalFilter = normals != null && normals.Length == verts.Length;
                Vector3[] sums = new Vector3[verts.Length];
                int[] counts = new int[verts.Length];
                float[] areas = new float[verts.Length];
                for (int i = 0; i < tris.Length; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    Vector3 va = verts[a], vb = verts[b], vc = verts[c];
                    Vector3 centroid = (va + vb + vc) * (1f / 3f);

                    // Filter to triangles whose normal matches the vert's own - isolates hard-edge siblings
                    Vector3 triN = Vector3.Cross(vb - va, vc - va);
                    float triMag = triN.magnitude;
                    bool filter = useNormalFilter && triMag > 1e-8f;
                    if (filter) triN /= triMag;
                    float triArea = 0.5f * triMag;

                    if (!filter || Vector3.Dot(normals[a], triN) > 0.5f) { sums[a] += centroid - va; counts[a]++; areas[a] += triArea; }
                    if (!filter || Vector3.Dot(normals[b], triN) > 0.5f) { sums[b] += centroid - vb; counts[b]++; areas[b] += triArea; }
                    if (!filter || Vector3.Dot(normals[c], triN) > 0.5f) { sums[c] += centroid - vc; counts[c]++; areas[c] += triArea; }
                }
                // Unnormalized offset so vert + offset projects to the actual centroid in screen space
                dirs = new Vector3[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                    if (counts[i] > 0) dirs[i] = sums[i] / counts[i];
                _fanDirCache[mesh] = dirs;
                _fanAreaCache[mesh] = areas;
            }

            if (vertexIndex >= dirs.Length) return Vector3.zero;
            Vector3 local = dirs[vertexIndex];
            if (local.sqrMagnitude < 1e-8f) return Vector3.zero;
            // TransformVector preserves direction under non-uniform scale
            return meshFilter.transform.TransformVector(local);
        }

        // Local-space face area for this sibling - built alongside GetFanWorldDir
        private float GetFanFaceArea(MeshFilter meshFilter, int vertexIndex)
        {
            if (meshFilter == null) return 0f;
            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null || vertexIndex < 0) return 0f;
            if (!_fanAreaCache.ContainsKey(mesh)) GetFanWorldDir(meshFilter, vertexIndex);
            if (!_fanAreaCache.TryGetValue(mesh, out float[] areas)) return 0f;
            return vertexIndex < areas.Length ? areas[vertexIndex] : 0f;
        }

        // Ensure the mesh has a writable colours array - any existing array is returned as-is
        private static Color32[] EnsureColours(Mesh mesh)
        {
            Color32[] colours = mesh.colors32;
            if (colours == null || colours.Length != mesh.vertexCount)
            {
                colours = new Color32[mesh.vertexCount];
                for (int i = 0; i < colours.Length; i++) colours[i] = new Color32(255, 255, 255, 255);
            }
            return colours;
        }


        // NORMAL TOPOLOGY

        // Mutable working copy of every per-vert array + triangle buffer - used by strokes that split or merge verts
        private class MeshEditState
        {
            public List<Vector3> vertices = new();
            public List<Vector3> normals = new();
            public List<Color32> colours = new();
            public List<Vector4> tangents = new();
            public List<Vector2>[] uvs = new List<Vector2>[8];
            public List<int> triangles = new();
            public int[] submeshIndexCounts = new int[1]; // Per-submesh index counts, matching the concatenated `triangles` list

            public bool hasNormals;
            public bool hasColours;
            public bool hasTangents;

            public HashSet<int> orphans = new(); // Verts orphaned by MergeSiblingsSubset during the stroke, compacted away at stroke end

            // Stroke-scoped position caches - rebuilt after compaction
            public Dictionary<(int, int, int), List<int>> siblingsByPos = new();
            public Dictionary<(int, int, int), List<int>> incidentTrisByPos = new();
        }

        // Quantised position key, matches GetWeldSiblings precision
        private static (int, int, int) PosKey(Vector3 p)
            => (Mathf.RoundToInt(p.x * PosKeyScale), Mathf.RoundToInt(p.y * PosKeyScale), Mathf.RoundToInt(p.z * PosKeyScale));

        // Snapshot every per-vert channel via legacy property API - strict GetUVs enforces isReadable on Instantiate'd copies
        private static MeshEditState ReadMeshState(Mesh mesh)
        {
            var meshEditState = new MeshEditState();
            int vc = mesh.vertexCount;

            Vector3[] v = mesh.vertices;
            meshEditState.vertices = new List<Vector3>(vc);
            if (v != null) meshEditState.vertices.AddRange(v);

            Vector3[] n = mesh.normals;
            meshEditState.hasNormals = n != null && n.Length == vc;
            if (meshEditState.hasNormals) { meshEditState.normals = new List<Vector3>(vc); meshEditState.normals.AddRange(n); }

            Color32[] meshColours32 = mesh.colors32;
            meshEditState.hasColours = meshColours32 != null && meshColours32.Length == vc;
            if (meshEditState.hasColours) { meshEditState.colours = new List<Color32>(vc); meshEditState.colours.AddRange(meshColours32); }

            Vector4[] tan = mesh.tangents;
            meshEditState.hasTangents = tan != null && tan.Length == vc;
            if (meshEditState.hasTangents) { meshEditState.tangents = new List<Vector4>(vc); meshEditState.tangents.AddRange(tan); }

            Vector2[] u0 = mesh.uv; if (u0 != null && u0.Length == vc) { meshEditState.uvs[0] = new List<Vector2>(vc); meshEditState.uvs[0].AddRange(u0); }
            Vector2[] u1 = mesh.uv2; if (u1 != null && u1.Length == vc) { meshEditState.uvs[1] = new List<Vector2>(vc); meshEditState.uvs[1].AddRange(u1); }
            Vector2[] u2 = mesh.uv3; if (u2 != null && u2.Length == vc) { meshEditState.uvs[2] = new List<Vector2>(vc); meshEditState.uvs[2].AddRange(u2); }
            Vector2[] u3 = mesh.uv4; if (u3 != null && u3.Length == vc) { meshEditState.uvs[3] = new List<Vector2>(vc); meshEditState.uvs[3].AddRange(u3); }
            Vector2[] u4 = mesh.uv5; if (u4 != null && u4.Length == vc) { meshEditState.uvs[4] = new List<Vector2>(vc); meshEditState.uvs[4].AddRange(u4); }
            Vector2[] u5 = mesh.uv6; if (u5 != null && u5.Length == vc) { meshEditState.uvs[5] = new List<Vector2>(vc); meshEditState.uvs[5].AddRange(u5); }
            Vector2[] u6 = mesh.uv7; if (u6 != null && u6.Length == vc) { meshEditState.uvs[6] = new List<Vector2>(vc); meshEditState.uvs[6].AddRange(u6); }
            Vector2[] u7 = mesh.uv8; if (u7 != null && u7.Length == vc) { meshEditState.uvs[7] = new List<Vector2>(vc); meshEditState.uvs[7].AddRange(u7); }

            // Per-submesh tris concatenated with cached counts for WriteMeshState
            int smCount = Mathf.Max(1, mesh.subMeshCount);
            meshEditState.submeshIndexCounts = new int[smCount];
            meshEditState.triangles = new List<int>();
            for (int sm = 0; sm < smCount; sm++)
            {
                int[] subTris = mesh.GetTriangles(sm);
                if (subTris == null) subTris = System.Array.Empty<int>();
                meshEditState.triangles.AddRange(subTris);
                meshEditState.submeshIndexCounts[sm] = subTris.Length;
            }
            return meshEditState;
        }

        // Push working state back into the mesh - preserves submesh structure so multi-material meshes don't collapse
        private static void WriteMeshState(MeshEditState s, Mesh mesh)
        {
            mesh.Clear();
            mesh.vertices = s.vertices.ToArray();
            if (s.hasNormals) mesh.normals = s.normals.ToArray();
            if (s.hasColours) mesh.colors32 = s.colours.ToArray();
            if (s.hasTangents) mesh.tangents = s.tangents.ToArray();
            if (s.uvs[0] != null) mesh.uv = s.uvs[0].ToArray();
            if (s.uvs[1] != null) mesh.uv2 = s.uvs[1].ToArray();
            if (s.uvs[2] != null) mesh.uv3 = s.uvs[2].ToArray();
            if (s.uvs[3] != null) mesh.uv4 = s.uvs[3].ToArray();
            if (s.uvs[4] != null) mesh.uv5 = s.uvs[4].ToArray();
            if (s.uvs[5] != null) mesh.uv6 = s.uvs[5].ToArray();
            if (s.uvs[6] != null) mesh.uv7 = s.uvs[6].ToArray();
            if (s.uvs[7] != null) mesh.uv8 = s.uvs[7].ToArray();

            int smCount = s.submeshIndexCounts != null && s.submeshIndexCounts.Length > 0 ? s.submeshIndexCounts.Length : 1;
            mesh.subMeshCount = smCount;
            int[] flat = s.triangles.ToArray();
            int offset = 0;
            for (int sm = 0; sm < smCount; sm++)
            {
                int indexCount = s.submeshIndexCounts[sm];
                int[] subTris = new int[indexCount];
                if (indexCount > 0) System.Array.Copy(flat, offset, subTris, 0, indexCount);
                mesh.SetTriangles(subTris, sm);
                offset += indexCount;
            }
            mesh.RecalculateBounds();
        }

        // Build the per-position lookups: which verts share each position, and which triangles touch each position
        private static void RebuildPositionCaches(MeshEditState s)
        {
            s.siblingsByPos.Clear();
            s.incidentTrisByPos.Clear();

            for (int i = 0; i < s.vertices.Count; i++)
            {
                var positionKey = PosKey(s.vertices[i]);
                if (!s.siblingsByPos.TryGetValue(positionKey, out var list))
                    s.siblingsByPos[positionKey] = list = new List<int>();
                list.Add(i);
            }

            for (int i = 0; i < s.triangles.Count; i += 3)
            {
                int a = s.triangles[i], b = s.triangles[i + 1], c = s.triangles[i + 2];
                var ka = PosKey(s.vertices[a]);
                var kb = PosKey(s.vertices[b]);
                var kc = PosKey(s.vertices[c]);
                AddIncidentTri(s, ka, i);
                if (!kb.Equals(ka)) AddIncidentTri(s, kb, i);
                if (!kc.Equals(ka) && !kc.Equals(kb)) AddIncidentTri(s, kc, i);
            }
        }

        private static void AddIncidentTri(MeshEditState s, (int, int, int) positionKey, int triOffset)
        {
            if (!s.incidentTrisByPos.TryGetValue(positionKey, out var list))
                s.incidentTrisByPos[positionKey] = list = new List<int>();
            list.Add(triOffset);
        }

        // Locate which corner of the given triangle (0/1/2) sits at the target position. Returns -1 if none
        private static int FindCornerAtPos(MeshEditState s, int triOffset, (int, int, int) posKey)
        {
            for (int cornerIndex = 0; cornerIndex < 3; cornerIndex++)
                if (PosKey(s.vertices[s.triangles[triOffset + cornerIndex]]).Equals(posKey)) return cornerIndex;
            return -1;
        }

        // per-triangle sibling split: each incident triangle gets its own sibling vert at this position
        private static void SplitVertAtPosition(MeshEditState s, (int, int, int) posKey)
        {
            if (!s.incidentTrisByPos.TryGetValue(posKey, out var incident) || incident.Count <= 1) return;
            if (!s.siblingsByPos.TryGetValue(posKey, out var siblings)) return;
            if (siblings.Count >= incident.Count) return;

            var assigned = new HashSet<int>();
            for (int triangleIndex = 0; triangleIndex < incident.Count; triangleIndex++)
            {
                int triOffset = incident[triangleIndex];
                int corner = FindCornerAtPos(s, triOffset, posKey);
                if (corner < 0) continue;

                int v = s.triangles[triOffset + corner];
                if (assigned.Add(v)) continue; // first triangle to use this sibling keeps it

                int newIdx = s.vertices.Count;
                s.vertices.Add(s.vertices[v]);
                if (s.hasNormals) s.normals.Add(s.normals[v]);
                if (s.hasColours) s.colours.Add(s.colours[v]);
                if (s.hasTangents) s.tangents.Add(s.tangents[v]);
                for (int channelIndex = 0; channelIndex < 8; channelIndex++) if (s.uvs[channelIndex] != null) s.uvs[channelIndex].Add(s.uvs[channelIndex][v]);

                s.triangles[triOffset + corner] = newIdx;
                siblings.Add(newIdx);
                assigned.Add(newIdx);
            }
        }

        // Average sibling colours across an explicit subset (one UV partition) so the merged corner reads as the visual blend
        private static Color32 AverageColorsAcrossSiblings(MeshEditState s, List<int> siblings)
        {
            int r = 0, g = 0, b = 0, a = 0;
            for (int i = 0; i < siblings.Count; i++)
            {
                Color32 c = s.colours[siblings[i]];
                r += c.r; g += c.g; b += c.b; a += c.a;
            }
            int n = siblings.Count;
            int half = n / 2;
            return new Color32((byte)((r + half) / n), (byte)((g + half) / n), (byte)((b + half) / n), (byte)((a + half) / n));
        }

        private static void MergeSiblingsSubset(MeshEditState s, (int, int, int) posKey, List<int> subset)
        {
            if (subset == null || subset.Count <= 1) return;
            if (!s.siblingsByPos.TryGetValue(posKey, out var siblings)) return;
            if (!s.incidentTrisByPos.TryGetValue(posKey, out var incident)) return;

            // lowest-indexed sibling is the keeper
            int keeper = subset[0];
            for (int i = 1; i < subset.Count; i++) if (subset[i] < keeper) keeper = subset[i];

            // merged vert carries blended colour
            if (s.hasColours) s.colours[keeper] = AverageColorsAcrossSiblings(s, subset);

            var orphanSet = new HashSet<int>();
            for (int i = 0; i < subset.Count; i++)
            {
                if (subset[i] == keeper) continue;
                orphanSet.Add(subset[i]);
                s.orphans.Add(subset[i]);
            }

            for (int triangleIndex = 0; triangleIndex < incident.Count; triangleIndex++)
            {
                int triOffset = incident[triangleIndex];
                for (int cornerIndex = 0; cornerIndex < 3; cornerIndex++)
                {
                    if (orphanSet.Contains(s.triangles[triOffset + cornerIndex]))
                        s.triangles[triOffset + cornerIndex] = keeper;
                }
            }

            // Drop only the orphaned subset from siblingsByPos so other UV partitions at this position stay mergeable
            for (int i = siblings.Count - 1; i >= 0; i--)
                if (orphanSet.Contains(siblings[i])) siblings.RemoveAt(i);
        }

        // Drop orphan verts and renumber triangle indices. Called once at stroke end if any merges happened
        private static void CompactOrphans(MeshEditState s)
        {
            if (s.orphans.Count == 0) return;

            int oldCount = s.vertices.Count;
            int[] remap = new int[oldCount];
            int newIdx = 0;
            for (int oldI = 0; oldI < oldCount; oldI++)
            {
                if (s.orphans.Contains(oldI)) { remap[oldI] = -1; continue; }
                remap[oldI] = newIdx++;
            }

            var newVerts = new List<Vector3>(newIdx);
            var newNormals = s.hasNormals ? new List<Vector3>(newIdx) : null;
            var newColours = s.hasColours ? new List<Color32>(newIdx) : null;
            var newTangents = s.hasTangents ? new List<Vector4>(newIdx) : null;
            var newUvs = new List<Vector2>[8];
            for (int channelIndex = 0; channelIndex < 8; channelIndex++) if (s.uvs[channelIndex] != null) newUvs[channelIndex] = new List<Vector2>(newIdx);

            for (int oldI = 0; oldI < oldCount; oldI++)
            {
                if (remap[oldI] < 0) continue;
                newVerts.Add(s.vertices[oldI]);
                if (newNormals != null) newNormals.Add(s.normals[oldI]);
                if (newColours != null) newColours.Add(s.colours[oldI]);
                if (newTangents != null) newTangents.Add(s.tangents[oldI]);
                for (int channelIndex = 0; channelIndex < 8; channelIndex++) if (newUvs[channelIndex] != null) newUvs[channelIndex].Add(s.uvs[channelIndex][oldI]);
            }

            s.vertices = newVerts;
            if (newNormals != null) s.normals = newNormals;
            if (newColours != null) s.colours = newColours;
            if (newTangents != null) s.tangents = newTangents;
            for (int channelIndex = 0; channelIndex < 8; channelIndex++) if (newUvs[channelIndex] != null) s.uvs[channelIndex] = newUvs[channelIndex];

            for (int i = 0; i < s.triangles.Count; i++)
            {
                int newI = remap[s.triangles[i]];
                if (newI < 0) throw new System.InvalidOperationException("PolyPaint: orphan vert " + s.triangles[i] + " still referenced after merge - triangle index " + i);
                s.triangles[i] = newI;
            }

            s.orphans.Clear();
            // Position caches point at old indices after renumber - force a rebuild before next use
            s.siblingsByPos.Clear();
            s.incidentTrisByPos.Clear();
        }




        // HISTORY

        // Snapshot this window's serialised state onto Unity's undo stack so tool toggles undo alongside scene edits
        private void RecordWindowUndo(string actionName)
        {
            UnityEditor.Undo.RegisterCompleteObjectUndo(this, actionName);
        }

        private void PushUndo(string groupName)
        {
            if (_undoGroup >= 0) FinaliseUndo();
            UnityEditor.Undo.IncrementCurrentGroup();
            _undoGroup = UnityEditor.Undo.GetCurrentGroup();
            _undoGroupName = string.IsNullOrEmpty(groupName) ? UndoGroupNameGeneric : groupName;
            UnityEditor.Undo.SetCurrentGroupName(_undoGroupName);
            _undoRegisteredMeshes.Clear();
            _undoAnyEdit = false;
        }

        private void FinaliseUndo()
        {
            if (_undoGroup < 0) return;
            int group = _undoGroup;
            bool anyEdit = _undoAnyEdit;
            _undoGroup = -1;
            _undoGroupName = null;
            _undoRegisteredMeshes.Clear();
            _undoAnyEdit = false;
            if (anyEdit)
                UnityEditor.Undo.CollapseUndoOperations(group);
            else
                UnityEditor.Undo.RevertAllInCurrentGroup();
        }

        // Call the moment a mesh is actually changed so FinaliseUndo can tell real work from a no-op group
        private void NoteMeshEdit() => _undoAnyEdit = true;

        private void RegisterMeshUndo(Mesh mesh, MeshFilter meshFilter)
        {
            if (_undoGroup < 0 || mesh == null) return;
            if (!_undoRegisteredMeshes.Add(mesh)) return;
            string undoName = _undoGroupName ?? UndoGroupNameGeneric;
            UnityEditor.Undo.RegisterCompleteObjectUndo(mesh, undoName);
            _sessionUndoMeshes.Add(mesh);
            if (meshFilter != null) _sessionUndoMeshFilters.Add(meshFilter);
#if POLYPAINT_PROBUILDER
            // Capture PB's internal colour buffer so undo reverts m_Colors alongside mesh.colors32
            ProBuilderMesh proBuilderMesh = meshFilter != null ? meshFilter.GetComponent<ProBuilderMesh>() : null;
            if (proBuilderMesh != null)
                UnityEditor.Undo.RegisterCompleteObjectUndo(proBuilderMesh, undoName);
#endif
        }

        // Serialises the current vertex colours of all selected meshes to the assigned snapshot asset on disk
        private void SaveToSnapshot()
        {
            if (pointCloudAsset == null) return;

            List<MeshFilter> saveTargets = GetSaveSourceMeshFilters();
            if (saveTargets == null || saveTargets.Count == 0) return;

            var points = new List<SnapshotSO.Point>();

            foreach (MeshFilter meshFilter in saveTargets)
            {
                if (meshFilter == null) continue;

                Mesh mesh = meshFilter.sharedMesh;

                if (mesh == null) continue;
                Transform meshTransform = meshFilter.transform;
                Vector3[] verts = mesh.vertices;
                Color32[] colours = EnsureColours(mesh);
                Vector3[] normals = mesh.normals;
                bool hasNormals = normals != null && normals.Length == verts.Length;

                for (int i = 0; i < verts.Length; i++)
                {
                    points.Add(new SnapshotSO.Point
                    {
                        worldPosition = meshTransform.TransformPoint(verts[i]),
                        color = colours[i],
                        normal = hasNormals ? meshTransform.TransformDirection(normals[i]).normalized : Vector3.zero,
                        hasNormal = hasNormals
                    });
                }
            }

            pointCloudAsset.SetPoints(points);
            EditorUtility.SetDirty(pointCloudAsset);
            AssetDatabase.SaveAssets();
            _snapshotFlashTime = EditorApplication.timeSinceStartup;
            _snapshotFlashColour = SaveButtonColour;
            Repaint();
        }

        // Returns the list of MeshFilters to save based on the current snapshotSaveSource setting
        private List<MeshFilter> GetSaveSourceMeshFilters()
        {
            if (snapshotSaveSource == SnapshotSaveSource.SelectionSet && snapshotSelectionSetAsset != null && snapshotSelectionSetAsset.Count > 0)
            {
                var result = new List<MeshFilter>();
                foreach (MeshFilter meshFilter in snapshotSelectionSetAsset.MeshFilters)
                {
                    if (meshFilter != null)
                        result.Add(meshFilter);
                }
                return result;
            }

            var current = new List<MeshFilter>();
            foreach (var target in _selectedTargets)
                if (target.meshFilter != null)
                    current.Add(target.meshFilter);
            return current;
        }

        // Deserialises vertex colours from the assigned snapshot asset and applies them to the selected meshes
        private void LoadFromSnapshot()
        {
            if (pointCloudAsset == null || pointCloudAsset.Count == 0) return;

            List<MeshFilter> applyTargets = GetSaveSourceMeshFilters();
            if (applyTargets == null || applyTargets.Count == 0) return;

            // Reset to white first so results are deterministic (unmatched verts become white rather than keeping old colours)
            Color32 white = new(255, 255, 255, 255);
            foreach (MeshFilter meshFilter in applyTargets)
            {
                Mesh mesh = EnsureEditableMesh(meshFilter);
                if (mesh == null) continue;
                Color32[] reset = new Color32[mesh.vertexCount];
                for (int i = 0; i < reset.Length; i++) reset[i] = white;
                mesh.colors32 = reset;
                NoteMeshEdit();
#if POLYPAINT_PROBUILDER
                RecordPbPaintSnapshot(meshFilter, reset);
#endif
            }

            ApplyPointList(pointCloudAsset.Points, applyTargets);
            _snapshotFlashTime = EditorApplication.timeSinceStartup;
            _snapshotFlashColour = LoadButtonColour;
            Repaint();
        }

        // Apply a world-space point list to selected meshes by nearest-match per vert (writes colour + normal + topology when present)
        private bool ApplyPointList(List<SnapshotSO.Point> points, List<MeshFilter> applyTargets = null, float tol = float.MaxValue)
        {
            if (points == null || points.Count == 0) return false;

            bool useOverride = applyTargets != null && applyTargets.Count > 0;

            if (!useOverride && !HasTargets()) return false;

            // Normal-aware path: match up topology in both directions, then assign colour + normal per sibling
            if (points[0].hasNormal) return ApplyPointListWithNormals(points, useOverride ? applyTargets : null);

            var grid = BuildSpatialGrid(points, tol);
            float tolSqr = tol * tol;
            bool changed = false;

            int count = useOverride ? applyTargets.Count : _selectedTargets.Count;
            for (int targetIndex = 0; targetIndex < count; targetIndex++)
            {
                MeshFilter meshFilter = useOverride ? applyTargets[targetIndex] : _selectedTargets[targetIndex].meshFilter;
                if (meshFilter == null) continue;

                Mesh mesh = EnsureEditableMesh(meshFilter);
                if (mesh == null) continue;

                Transform meshTransform = meshFilter.transform;
                Vector3[] verts = mesh.vertices;
                Color32[] colours = EnsureColours(mesh);
                bool useMask = TryGetActionableVerts(meshFilter, out var applyActionable);

                bool dirty = false;
                for (int i = 0; i < verts.Length; i++)
                {
                    if (useMask && !applyActionable.Contains(i)) continue;

                    Vector3 wp = meshTransform.TransformPoint(verts[i]);

                    if (!FindNearestPointColour(wp, tol, tolSqr, grid, out Color32 match)) continue;
                    if (ColoursEqual(colours[i], match)) continue;

                    colours[i] = match;
                    dirty = true;
                }

                if (!dirty) continue;

                mesh.colors32 = colours;
#if POLYPAINT_PROBUILDER
                RecordPbPaintSnapshot(meshFilter, colours);
#endif
                EditorUtility.SetDirty(mesh);
                NoteMeshEdit();
                changed = true;
            }

            if (!changed) return false;

            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            InvalidateDotCache();
            SceneView.RepaintAll();
            Repaint();
            return true;
        }

        // preserveColours skips the colour write and the smooth-over-hard merge so target colours and sibling count never decrease
        private bool ApplyPointListWithNormals(List<SnapshotSO.Point> points, List<MeshFilter> applyTargets, bool preserveColours = false)
        {
            bool useOverride = applyTargets != null && applyTargets.Count > 0;
            int count = useOverride ? applyTargets.Count : _selectedTargets.Count;
            bool anyChanged = false;

            for (int targetIndex = 0; targetIndex < count; targetIndex++)
            {
                MeshFilter meshFilter = useOverride ? applyTargets[targetIndex] : _selectedTargets[targetIndex].meshFilter;
                if (meshFilter == null) continue;

                Mesh mesh = EnsureEditableMesh(meshFilter);
                if (mesh == null) continue;

                var meshState = ReadMeshState(mesh);
                if (!meshState.hasNormals)
                {
                    // Fabricate a normals slot
                    meshState.normals = new List<Vector3>(meshState.vertices.Count);
                    for (int i = 0; i < meshState.vertices.Count; i++) meshState.normals.Add(Vector3.up);
                    meshState.hasNormals = true;
                }
                if (!preserveColours && !meshState.hasColours)
                {
                    meshState.colours = new List<Color32>(meshState.vertices.Count);
                    for (int i = 0; i < meshState.vertices.Count; i++) meshState.colours.Add(default);
                    meshState.hasColours = true;
                }
                RebuildPositionCaches(meshState);

                Transform meshTransform = meshFilter.transform;

                // Group snapshot points by mesh-local quantised position
                var snapByPosKey = new Dictionary<(int, int, int), List<SnapshotSO.Point>>();
                for (int i = 0; i < points.Count; i++)
                {
                    Vector3 local = meshTransform.InverseTransformPoint(points[i].worldPosition);
                    var positionKey = PosKey(local);
                    if (!snapByPosKey.TryGetValue(positionKey, out var list))
                        snapByPosKey[positionKey] = list = new List<SnapshotSO.Point>();
                    list.Add(points[i]);
                }

                // Position-scoped mask gate, which stays coherent through the split/merge topology fix-up below
                if (TryGetActionableVerts(meshFilter, out var normalsActionable))
                {
                    var allowedPosKeys = new HashSet<(int, int, int)>();
                    foreach (int vertexIndex in normalsActionable)
                        if (vertexIndex >= 0 && vertexIndex < meshState.vertices.Count)
                            allowedPosKeys.Add(PosKey(meshState.vertices[vertexIndex]));

                    var filteredKeys = new List<(int, int, int)>(snapByPosKey.Keys);
                    foreach (var key in filteredKeys)
                        if (!allowedPosKeys.Contains(key))
                            snapByPosKey.Remove(key);
                }

                // Match up topology per touched position
                float thresholdCos = Mathf.Cos(HardEdgeAngleThresholdDeg * Mathf.Deg2Rad);
                bool topologyChanged = false;
                // Iterate a copy of keys since we may modify sibling lists during merge
                var positionsToMatch = new List<(int, int, int)>(snapByPosKey.Keys);
                foreach (var posKey in positionsToMatch)
                {
                    if (!meshState.siblingsByPos.TryGetValue(posKey, out var siblings)) continue;
                    int currentSiblings = siblings.Count;
                    int incidentTris = meshState.incidentTrisByPos.TryGetValue(posKey, out var inc) ? inc.Count : 1;

                    int distinctClusters = CountDistinctNormalClusters(snapByPosKey[posKey], meshTransform, thresholdCos);

                    if (distinctClusters > 1 && currentSiblings < incidentTris)
                    {
                        SplitVertAtPosition(meshState, posKey);
                        topologyChanged = true;
                    }
                    else if (!preserveColours && distinctClusters == 1 && currentSiblings > 1)
                    {
                        // UV-aware merge: only collapse siblings within the same UV partition so seams are preserved
                        List<List<int>> partitions = PartitionSiblingsByUV(meshState, siblings);
                        for (int g = 0; g < partitions.Count; g++)
                        {
                            if (partitions[g].Count <= 1) continue;
                            MergeSiblingsSubset(meshState, posKey, partitions[g]);
                            topologyChanged = true;
                        }
                    }
                }

                if (topologyChanged)
                {
                    CompactOrphans(meshState);
                    RebuildPositionCaches(meshState);
                }

                // Per-vert: best snapshot point chosen by face-normal alignment - pre-compute each vert's own face normal first
                var vertFaceNormal = new Vector3[meshState.vertices.Count];
                for (int triOffset = 0; triOffset < meshState.triangles.Count; triOffset += 3)
                {
                    Vector3 fn = ComputeFaceNormal(meshState, triOffset);
                    if (fn.sqrMagnitude < 1e-12f) continue;
                    Vector3 n = fn.normalized;
                    int v0 = meshState.triangles[triOffset];
                    int v1 = meshState.triangles[triOffset + 1];
                    int v2 = meshState.triangles[triOffset + 2];
                    // accumulate face normals - post-split each vert belongs to one tri so the sum is deterministic
                    vertFaceNormal[v0] += n;
                    vertFaceNormal[v1] += n;
                    vertFaceNormal[v2] += n;
                }
                for (int i = 0; i < vertFaceNormal.Length; i++)
                    if (vertFaceNormal[i].sqrMagnitude > 1e-12f) vertFaceNormal[i] = vertFaceNormal[i].normalized;

                for (int vertexIndex = 0; vertexIndex < meshState.vertices.Count; vertexIndex++)
                {
                    var positionKey = PosKey(meshState.vertices[vertexIndex]);
                    if (!snapByPosKey.TryGetValue(positionKey, out var candidates) || candidates.Count == 0) continue;

                    SnapshotSO.Point best = candidates[0];
                    if (candidates.Count > 1)
                    {
                        float bestDot = -2f;
                        for (int ci = 0; ci < candidates.Count; ci++)
                        {
                            Vector3 ptLocalNormal = meshTransform.InverseTransformDirection(candidates[ci].normal).normalized;
                            float dot = Vector3.Dot(ptLocalNormal, vertFaceNormal[vertexIndex]);
                            if (dot > bestDot) { bestDot = dot; best = candidates[ci]; }
                        }
                    }

                    if (!preserveColours)
                        meshState.colours[vertexIndex] = best.color;
                    if (best.hasNormal)
                    {
                        Vector3 n = meshTransform.InverseTransformDirection(best.normal);
                        if (n.sqrMagnitude > 1e-12f) meshState.normals[vertexIndex] = n.normalized;
                    }
                }

                WriteMeshState(meshState, mesh);
                EditorUtility.SetDirty(mesh);
                NoteMeshEdit();
                InvalidateNormalsCaches(mesh);

                // Rebuild mask indices from stored positions since split/merge/compact reshuffled the vertex array
                RestoreMaskFromPositions(meshFilter, SnapshotMaskPositions(meshFilter));

                anyChanged = true;
            }

            if (anyChanged)
            {
                EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                InvalidateDotCache();
                SceneView.RepaintAll();
                Repaint();
            }
            return anyChanged;
        }

        // Distinct normal clusters at a position - two normals cluster if within HardEdgeAngleThresholdDeg
        private static int CountDistinctNormalClusters(List<SnapshotSO.Point> vertsAtPos, Transform meshTransform, float thresholdCos)
        {
            if (vertsAtPos == null || vertsAtPos.Count == 0) return 0;
            var clusterNormals = new List<Vector3>();
            for (int i = 0; i < vertsAtPos.Count; i++)
            {
                if (!vertsAtPos[i].hasNormal) continue;
                Vector3 n = meshTransform.InverseTransformDirection(vertsAtPos[i].normal);
                if (n.sqrMagnitude < 1e-12f) continue;
                n = n.normalized;
                bool merged = false;
                for (int clusterIndex = 0; clusterIndex < clusterNormals.Count; clusterIndex++)
                    if (Vector3.Dot(clusterNormals[clusterIndex], n) >= thresholdCos) { merged = true; break; }
                if (!merged) clusterNormals.Add(n);
            }
            return Mathf.Max(1, clusterNormals.Count);
        }

        // Prompts for a save location and creates a new empty snapshot asset, assigning it as the active snapshot
        private void CreateSnapshotAsset()
        {
            string path = EditorUtility.SaveFilePanelInProject("Create Paint Snapshot", "Vertex Paint Snapshot", "asset", "Choose a location for the new snapshot asset.");

            if (string.IsNullOrEmpty(path)) return;

            SnapshotSO asset = ScriptableObject.CreateInstance<SnapshotSO>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            RecordWindowUndo(UndoNameSnapshotAsset);
            pointCloudAsset = asset;
            Repaint();
        }




        // OBJECT SETS

        // Prompts for a save location and creates an Selection Set asset from the current selection
        private void CreateSelectionSetAsset()
        {
            if (!HasTargets()) return;

            string path = EditorUtility.SaveFilePanelInProject("Create Selection Set", "PolyPaint Selection Set", "asset", "Choose a location for the new Selection Set asset.");

            if (string.IsNullOrEmpty(path)) return;

            SelectionSetSO asset = ScriptableObject.CreateInstance<SelectionSetSO>();
            var filters = new List<MeshFilter>();

            foreach (var target in _selectedTargets)
            {
                if (target.meshFilter != null)
                    filters.Add(target.meshFilter);
            }

            // Store the current selection mask alongside the object list. Meshes without a mask serialize as objects-only.
            asset.SetMeshFiltersWithMasks(filters, _selectionMaskByMeshFilter);
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();

            Repaint();
        }

        // Select all GameObjects from the given Selection Set and restore any saved vertex masks
        private void LoadSelectionFromSelectionSet(SelectionSetSO asset)
        {
            if (asset == null || asset.Count == 0) return;

            var entries = new List<(MeshFilter meshFilter, IReadOnlyList<Vector3> maskPositions)>();
            foreach (var entry in asset.EnumerateEntries())
                entries.Add(entry);

            int foundCount = entries.Count;
            int expected = asset.Count;
            int missingObjects = expected - foundCount;

            if (foundCount == 0)
            {
                Debug.LogWarning("PolyPaint: None of the objects in the Selection Set exist in the current scene.");
                Repaint();
                return;
            }

            var objects = new List<Object>(foundCount);
            for (int i = 0; i < entries.Count; i++)
                objects.Add(entries[i].meshFilter.gameObject);

            // Apply the selection then rebuild targets synchronously so masks bind to the fresh instanceIDs
            Selection.objects = objects.ToArray();
            _targetsDirty = true;
            RefreshTargets();

            // Match up masks: for each saved local position, look it up by PosKey in the current mesh
            int restoredMaskCount = 0;
            int droppedMaskPointCount = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                var (meshFilter, positions) = entries[i];
                if (positions == null || positions.Count == 0) continue;
                if (meshFilter.sharedMesh == null) continue;

                Vector3[] verts = meshFilter.sharedMesh.vertices;

                // Build PosKey -> first-matching-vert-index dict once per mesh
                var posKeyToIndex = new Dictionary<(int, int, int), int>(verts.Length);
                for (int vertexIndex = 0; vertexIndex < verts.Length; vertexIndex++)
                {
                    var key = PosKey(verts[vertexIndex]);
                    if (!posKeyToIndex.ContainsKey(key))
                        posKeyToIndex[key] = vertexIndex;
                }

                var restored = new HashSet<int>();
                for (int positionIndex = 0; positionIndex < positions.Count; positionIndex++)
                {
                    var key = PosKey(positions[positionIndex]);
                    if (posKeyToIndex.TryGetValue(key, out int vertexIndex))
                        restored.Add(vertexIndex);
                    else
                        droppedMaskPointCount++;
                }

                if (restored.Count > 0)
                {
                    SetMaskFromIndices(meshFilter, restored);
                    restoredMaskCount += restored.Count;
                }
            }

            if (missingObjects > 0)
                Debug.LogWarning("PolyPaint: " + missingObjects + " object(s) in the Selection Set no longer exist in the scene and were skipped.");
            if (droppedMaskPointCount > 0)
                Debug.LogWarning("PolyPaint: " + droppedMaskPointCount + " saved mask position(s) did not match any vert in the current mesh(es) and were skipped.");

            Repaint();
            SceneView.RepaintAll();
        }




        // SPATIAL GRID

        // Cell size for a reimport-style nearest match
        private static float ComputeReimportCellSize(List<SnapshotSO.Point> points)
        {
            if (points == null || points.Count == 0) return 1f;
            Bounds b = new(points[0].worldPosition, Vector3.zero);
            for (int i = 1; i < points.Count; i++) b.Encapsulate(points[i].worldPosition);
            float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            return Mathf.Max(0.0001f, longest / 8f);
        }

        // Build a spatial grid for nearest-point lookup by world position
        private static Dictionary<GridKey, List<SnapshotSO.Point>> BuildSpatialGrid(
            List<SnapshotSO.Point> points, float cellSize)
        {
            var grid = new Dictionary<GridKey, List<SnapshotSO.Point>>();
            for (int i = 0; i < points.Count; i++)
            {
                GridKey key = ToGridKey(points[i].worldPosition, cellSize);
                if (!grid.TryGetValue(key, out List<SnapshotSO.Point> bucket))
                    grid.Add(key, bucket = new List<SnapshotSO.Point>());
                bucket.Add(points[i]);
            }
            return grid;
        }

        // Nearest point colour in the grid within tolSqr. Returns false if none
        private static bool FindNearestPointColour(Vector3 pos, float cellSize, float tolSqr,
            Dictionary<GridKey, List<SnapshotSO.Point>> grid, out Color32 colour)
        {
            bool found = FindNearestSnapshotPoint(pos, cellSize, tolSqr, grid, out SnapshotSO.Point p);
            colour = found ? p.color : default;
            return found;
        }

        // Nearest full snapshot point (position + colour + optional normal) in the grid within tolSqr
        private static bool FindNearestSnapshotPoint(Vector3 pos, float cellSize, float tolSqr,
            Dictionary<GridKey, List<SnapshotSO.Point>> grid, out SnapshotSO.Point point)
        {
            point = default;
            GridKey center = ToGridKey(pos, cellSize);
            float bestSqr = float.MaxValue;
            bool found = false;

            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                    {
                        GridKey key = new GridKey(center.x + x, center.y + y, center.z + z);

                        if (!grid.TryGetValue(key, out List<SnapshotSO.Point> bucket)) continue;

                        for (int i = 0; i < bucket.Count; i++)
                        {
                            float sqr = (bucket[i].worldPosition - pos).sqrMagnitude;
                            if (sqr > tolSqr || sqr >= bestSqr) continue;

                            bestSqr = sqr; point = bucket[i]; found = true;
                        }
                    }

            return found;
        }

        // Convert a world position to a grid key based on the cell size
        private static GridKey ToGridKey(Vector3 pos, float cellSize) =>
            new GridKey(Mathf.FloorToInt(pos.x / cellSize), Mathf.FloorToInt(pos.y / cellSize), Mathf.FloorToInt(pos.z / cellSize));




        // TOOLBAR API

        private static Window _activeWindow; // Live PolyPaint window for SceneView toolbar buttons, or null if none is open
        public static Window ActiveWindow
        {
            get
            {
                if (_activeWindow != null) return _activeWindow;
                if (!HasOpenInstances<Window>()) return null;
                Window[] windows = Resources.FindObjectsOfTypeAll<Window>();
                _activeWindow = windows.Length > 0 ? windows[0] : null;
                return _activeWindow;
            }
        }

        // Tool-state colour and description for the SceneView toolbar indicator - matches the window border
        public static Color CurrentStateColour
        {
            get
            {
                Window window = ActiveWindow;
                Color baseColour;
                if (IsBlockedByPlayMode)
                    baseColour = ToolDisabledColour;
                else if (window == null || !window.toolEnabled)
                    baseColour = ToolDisabledColour;
                else if (!window.HasTargets())
                    baseColour = ToolWarningColour;
                else
                    baseColour = ToolEnabledColour;
                // Light mode mirrors the main tool button, dark mode mirrors the strip - both at full saturation
                baseColour.a = 1f;
                return baseColour;
            }
        }

        public bool ToolsAvailable => !IsBlockedByPlayMode && toolEnabled && HasTargets();
        public bool DebugMaterialActive => _debugMaterialActive;
        public bool IsolatedActive => SceneVisibilityManager.instance.IsCurrentStageIsolated();
        public bool VertexCloudActive => showVertexCloud;
        public bool WireframeActive => showWireframe;

        // Paint section - target vert/edge/face, shared verts, eyedropper
        public bool TargetVertexActive => brushTarget == BrushTarget.Vertex;
        public bool TargetEdgeActive => brushTarget == BrushTarget.Edge;
        public bool TargetFaceActive => brushTarget == BrushTarget.Face;
        public void SetTargetVertex() => SetBrushTarget(BrushTarget.Vertex);
        public void SetTargetEdge() => SetBrushTarget(BrushTarget.Edge);
        public void SetTargetFace() => SetBrushTarget(BrushTarget.Face);

        public bool SharedVertsMerged => mergeSharedVerts;
        public void SetSharedVertsMerged(bool merged) => SetMergeSharedVerts(merged);

        public bool BrushEyedropperActive => eyedropperMode;
        public bool BrushEyedropperAvailable => ToolsAvailable && brushMode == BrushMode.VertexColour && !AnySelectionModeActive();
        public void SetBrushEyedropperActive(bool on)
        {
            if (on == eyedropperMode) return;
            SetEyedropperActive(ref eyedropperMode, on);
            Repaint();
        }

        public void SetDebugMaterialActive(bool on)
        {
            if (on == _debugMaterialActive) return;
            if (on)
                ApplyDebugMaterial();
            else
                RestoreOriginalMaterials();
            Repaint();
        }

        public void SetIsolatedActive(bool on)
        {
            SceneVisibilityManager sceneVisibilityManager = SceneVisibilityManager.instance;
            if (on == sceneVisibilityManager.IsCurrentStageIsolated()) return;
            if (on) sceneVisibilityManager.Isolate(Selection.gameObjects, true);
            else sceneVisibilityManager.ExitIsolation();
            Repaint();
        }

        public void SetVertexCloudActive(bool on)
        {
            if (on == showVertexCloud) return;
            RecordWindowUndo(UndoNameToggleVertexCloud);
            showVertexCloud = on;
            if (showVertexCloud)
            {
                InvalidateDotCache();
                SceneView.RepaintAll();
            }
            Repaint();
        }

        public void SetWireframeActive(bool on)
        {
            if (on == showWireframe) return;
            RecordWindowUndo(UndoNameToggleWireframe);
            showWireframe = on;
            ApplyWireframeMode();
            SceneView.RepaintAll();
            Repaint();
        }

        // Flip toolEnabled and run the same setup/teardown the in-window tool toggle button does
        public void ToggleToolEnabled()
        {
            if (IsBlockedByPlayMode) return;
            RecordWindowUndo(UndoNameToggleTool);
            toolEnabled = !toolEnabled;
            _scrollPos = Vector2.zero;

            if (!toolEnabled)
            {
                ResetViewState();

                // Disable autosave and reset timer when tool is disabled
                autosaveEnabled = false;
                _lastAutosaveTime = EditorApplication.timeSinceStartup;
            }
            else
            {
                // Set certain options by default when enabling the tool
                showWireframe = true;
                ApplyWireframeMode();
                if (!showVertexCloud)
                {
                    showVertexCloud = true;
                    InvalidateDotCache();
                }
                if (!frontVertsOnly)
                    frontVertsOnly = true;
                if (!realtimeVisualisation)
                    realtimeVisualisation = true;
            }

            SceneView.RepaintAll();
            Repaint();
        }

    }
}