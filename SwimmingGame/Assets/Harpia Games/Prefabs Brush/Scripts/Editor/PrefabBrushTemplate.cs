using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Serialization;
#if UNITY_EDITOR
using UnityEditor;

// ReSharper disable Unity.RedundantFormerlySerializedAsAttribute
// ReSharper disable MemberCanBePrivate.Global
#endif

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public class PrefabBrushTemplate : ScriptableObject
    {
        //Favorite
        public const string Favorite = "favorite";

        //Lists
        public const string Prefabs = "prefabs";

        //Strings
        public const string ParentName = "parentName";

        //Objects
        public const string AllowedTextures = "allowedTextures";

        public const string ParentObject = "parentObject";

        public const string Template = "template";

        //Colors
        public const string ClippingBoundsColor = "clippingBoundsColor";

        // public const string BrushColor = "BrushColor";
        // [FormerlySerializedAs(BrushColor)]
        // public Color brushColor;
        //
        // public const string BrushBorderColor = "BrushBorderColor";
        // [FormerlySerializedAs(BrushBorderColor)]
        // public Color brushBorderColor;
        //
        // public const string EraserColor = "EraserColor";
        // [FormerlySerializedAs(EraserColor)]
        // public Color eraserColor;
        //
        // public const string GridColor = "GridColor";
        // [FormerlySerializedAs(GridColor)]
        // public Color gridColor; 
        //
        // public const string InvalidColor = "InvalidColor";
        // [FormerlySerializedAs(InvalidColor)]
        // public Color invalidColor;

        //Enums
        public const string PivotModeValue = "pivotModeValue";

        public const string PaintMode = "paintMode";

        public const string RaycastMode = "raycastMode";

        public const string ParentMode = "parentMode";

        public const string RotationMode = "rotationMode";

        public const string ScaleMode = "scaleMode";

        public const string OffsetMode = "offsetMode";

        public const string ImpulseMode = "impulseMode";

        public const string PhysicsAffectMode = "physicsAffectMode";

        public const string PhysicsSimulationMode = "physicsSimulationMode";

        public const string SnapMode = "snapMode";

        //ints
        public const string TagMask = "tagMask";

        public const string LayerMask = "layerMask";

        public const string EraserMask = "eraserMask";

        public const string EraserTagMask = "eraserTagMask";

        //Edit Mode
        public const string EditMask = "editMask";

        public const string EditTagMask = "editTagMask";

        public const string EditUseBoundsSizeFilter = "editUseBoundsSizeFilter";

        public const string EditBoundsSizeFilter = "editBoundsSizeFilter";

        public const string EditRadius = "editRadius";

        public const string EditAlignWithGround = "editAlignWithGround";

        public const string EditGroundLayer = "editGroundLayer";

        public const string EditAlignToNormal = "editAlignToNormal";

        public const string EditOffsetMode = "editOffsetMode";

        public const string EditOffsetFixed = "editOffsetFixed";

        public const string EditOffsetMax = "editOffsetMax";

        public const string EditOffsetMin = "editOffsetMin";

        public const string EditUseMove = "editUseMove";

        public const string EditMoveMode = "editMoveMode";

        public const string EditMoveFixed = "editMoveFixed";

        public const string EditMoveMax = "editMoveMax";

        public const string EditMoveMin = "editMoveMin";

        public const string EditUseScale = "editUseScale";

        public const string EditScaleMode = "editScaleMode";

        public const string EditScaleFixed = "editScaleFixed";

        public const string EditScaleMax = "editScaleMax";

        public const string EditScaleMin = "editScaleMin";

        public const string EditScaleRelative = "editScaleRelative";

        public const string EditScaleMaxUniform = "editScaleMaxUniform";

        public const string EditScaleMinUniform = "editScaleMinUniform";

        public const string EditUseRotation = "editUseRotation";

        public const string EditRotationMode = "editRotationMode";

        public const string EditRotationFixed = "editRotationFixed";

        public const string EditRotationMax = "editRotationMax";

        public const string EditRotationMin = "editRotationMin";

        public const string ParentInstanceID = "parentInstanceID";

        public const string PhysicsCustomLayer = "physicsCustomLayer";

        public const string VertexSnapLayerMask = "vertexSnapLayerMask";

        public const string VertexSnapTagMask = "vertexSnapTagMask";

        //floats
        public const string BrushSize = "brushSize";

        public const string BrushStrength = "brushStrength";

        public const string ClippingStrenght = "clippingStreght";

        public const string EraserSize = "eraserSize";

        public const string EraserClipping = "eraserClipping";

        public const string EraserDeleteChance = "eraserDeleteChance";

        //Erase With Physics
        public const string EraseWithPhysics = "eraseWithPhysics";

        public const string ErasePhysicsLayerMask = "erasePhysicsLayerMask";

        public const string ErasePhysicsTagMask = "erasePhysicsTagMask";

        public const string EraseAddPhysicsComponents = "eraseAddPhysicsComponents";

        public const string FakePlaneYPosition = "fakePlaneYPosition";

        public const string FakePlanePriority = "fakePlanePriority";

        public const string GridSnapValue = "gridSnapValue";

        public const string PhysicsImpulseForce = "physicsImpulseForce";

        public const string PhysicsStepValue = "physicsStepValue";

        public const string ScaleMaxUniform = "scaleMaxUniform";

        public const string ScaleMinUniform = "scaleMinUniform";

        public const string VertexSnapDistance = "vertexSnapDistance";

        public const string WorldLinesDistance = "worldLinesDistance";

        public const string PrecisionModeRotationAngle = "precisionModeRotationAngle";

        //bools
        public const string AddToClippingTest = "addToClippingTest";

        public const string AlignWithGround = "alignWithGround";

        public const string AlignWithHitAxisX = "alignWithHitAxisX";

        public const string AlignWithHitAxisY = "alignWithHitAxisY";

        public const string AlignWithHitAxisZ = "alignWithHitAxisZ";

        public const string AlignWithHitDistance = "alignWithHitDistance";

        public const string ConstrainedScaleFixed = "constrainedScaleFixed";

        public const string ConstrainedScaleMax = "constrainedScaleMax";

        public const string ConstrainedScaleMin = "constrainedScaleMin";

        public const string MakeErasable = "makeErasable";

        public const string MakeStatic = "makeStatic";

        public const string PhysicsUseCustomLayer = "physicsUseCustomLayer";

        public const string PrecisionModeAddMesh = "precisionModeAddMesh";

        public const string PrecisionModeChangePrefabAfterPlacing = "precisionModeChangePrefabAfterPlacing";

        public const string KeepPrecisionOffsets = "keepPrecisionOffsets";

        public const string PrecisionRotationOffset = "precisionRotationOffset";

        public const string PrecisionHeightOffset = "precisionHeightOffset";

        public const string ShowClippingBounds = "showClippingBounds";

        public const string ShowRaycastHitPoint = "showRaycastHitPoint";

        public const string ShowWorldLines = "showWorldLines";

        public const string UniformScaleParent = "uniformScaleParent";

        public const string UseAngleLimits = "useAngleLimits";

        public const string UseFakePlaneIfNoHit = "useFakePlaneIfNoHit";

        public const string UseImpulse = "useImpulse";

        public const string UseTextureMask = "useTextureMask";

        //Vectors
        public const string FixedOffset = "fixedOffset";

        public const string MaxRotation = "maxRotation";

        public const string MinScale = "minScale";

        public const string MinScaleUniform = "minScaleUniform";

        public const string AngleLimits = "angleLimits";

        public const string GridRotation = "gridRotation";

        public const string GridOffset = "gridOffset";

        public const string FixedPhysicsImpulse = "fixedPhysicsImpulse";

        public const string FixedRotation = "fixedRotation";

        public const string FixedScale = "fixedScale";

        public const string LookAtForward = "lookAtForward";

        public const string LookAtForwardFix = "lookAtForwardFix";

        public const string LookAtRotObject = "lookAtRotObject";

        public const string MaxOffset = "maxOffset";

        public const string MaxPhysicsImpulse = "maxPhysicsImpulse";

        public const string MaxScale = "maxScale";

        public const string MaxScaleUniform = "maxScaleUniform";

        public const string MinOffset = "minOffset";

        public const string MinPhysicsImpulse = "minPhysicsImpulse";

        public const string MinRotation = "minRotation";

        //physics
        public const string ImpulseFixed = "impulseFixed";

        public const string ImpulseMax = "impulseMax";

        public const string ImpulseMin = "impulseMin";

        // Advanced settings
        public const string ScrollRotationSpeed = "scrollRotationSpeed";

        //Pen
        public const string UsePenToogle = "usePenToogle";

        public const string PenPressureMode = "penPressureMode";

        //Terrain deformation
        public const string UseDeformationToggle = "useDeformationToggle";

        public const string RemoveTreesToggle = "removeTrees";

        public const string DeformationSize = "deformationSize";

        public const string DeformationSmoothness = "deformationSmoothness";

        public const string DeformationOffset = "deformationOffset";

        //Custom props (hidden in inspector)
        public const string CustomPivotMode = "customPivotMode";

        public const string CustomPropsOffsetMode = "customPropsOffsetMode";

        public const string CustomPropsOffsetFixed = "customPropsOffsetFixed";

        public const string CustomPropsOffsetMax = "customPropsOffsetMax";

        public const string CustomPropsOffsetMin = "customPropsOffsetMin";

        public const string CustomPropsScaleMode = "customPropsScaleMode";

        public const string CustomPropsScaleFixed = "customPropsScaleFixed";

        public const string CustomPropsScaleMax = "customPropsScaleMax";

        public const string CustomPropsScaleMaxUniform = "customPropsScaleMaxUniform";

        public const string CustomPropsScaleMin = "customPropsScaleMin";

        public const string CustomPropsScaleMinUniform = "customPropsScaleMinUniform";

        public const string CustomPropsRotationMode = "customPropsRotationMode";

        public const string CustomPropsRotationFixed = "customPropsRotationFixed";

        public const string CustomPropsRotationMax = "customPropsRotationMax";

        public const string CustomPropsRotationMin = "customPropsRotationMin";

        //Foldouts
        public const string FoldoutMainSettings = "foldoutMainSetings";

        public const string FoldoutParenting = "foldoutParenting";

        public const string FoldoutBrushMultipleMode = "foldoutBrushMultipleMode";

        public const string FoldoutPlacement = "foldoutPlacement";

        public const string FoldoutTransforms = "foldoutTransforms";

        public const string FoldoutPhysics = "foldoutPhysics";

        public const string FoldoutAdvancedSettings = "foldoutAdvancedSettings";

        public const string FoldoutEraseMode = "foldoutEraseMode";

        public const string FoldoutTemplateSelection = "foldoutTemplateSelection";

        public const string FoldoutTemplateSection = "foldoutTemplateSection";

        public const string FoldoutPrecisionSection = "foldoutPrecisionSection";

        //Special Effects
        public const string UseSpecialEffects = "useSpecialEffects";

        public const string SpecialEffectsVolume = "specialEffectsVolume";

        public const string LightIntensity = "lightIntensity";

        public const string LightRange = "lightRange";

        public const string LightColor = "lightColor";

        public const string SoundClipField = "soundClipField";

        //Const
        public const string NoPresetsFound = "No presets found";
        private const string KeyLastTemplate = "PBLastTemplate";
        private const string KeyLastTemplatePath = "PBLastTemplatePath";

        //Static
        private static List<PrefabBrushTemplate> _allPresets;
        private static List<string> _presetNames;
        private static bool _presetCacheDirty = true;

        [Header("Favorite")]
        [Tooltip("When enabled, this preset shows in the Quick Favorite Presets bar. Enabled by default.")]
        public bool favorite = true;

        [Header("Prefabs")]
        [FormerlySerializedAs(Prefabs)]
        [Space]
        public List<PbPrefabUI> prefabs;

        [Header("Strings")]
        [FormerlySerializedAs(ParentName)]
        public string parentName;

        [Header("Objects")]
        [FormerlySerializedAs(AllowedTextures)]
        public List<Texture> allowedTextures;

        [FormerlySerializedAs(ParentObject)]
        public Transform parentObject;

        [FormerlySerializedAs(Template)]
        public PrefabBrushTemplate template;

        [Header("Colors")]
        [FormerlySerializedAs(ClippingBoundsColor)]
        public Color clippingBoundsColor = Color.yellow;

        [Header("Enums")]
        [FormerlySerializedAs(PivotModeValue)]
        public PrefabBrush.PivotMode pivotModeValue;

        [FormerlySerializedAs(PaintMode)]
        public PrefabBrush.PaintMode paintMode;

        [FormerlySerializedAs(RaycastMode)]
        public PrefabBrush.RaycastMode raycastMode;

        [FormerlySerializedAs(ParentMode)]
        public PrefabBrush.ParentMode parentMode;

        [FormerlySerializedAs(RotationMode)]
        public PrefabBrush.RotationTypes rotationMode;

        [FormerlySerializedAs(ScaleMode)]
        public PrefabBrush.Vector3ModeUniform scaleMode;

        [FormerlySerializedAs(OffsetMode)]
        public PrefabBrush.Vector3Mode offsetMode;

        [FormerlySerializedAs(ImpulseMode)]
        public PrefabBrush.Vector3Mode impulseMode;

        [FormerlySerializedAs(PhysicsAffectMode)]
        public PbPhysicsSimulator.AffectMode physicsAffectMode;

        [FormerlySerializedAs(PhysicsSimulationMode)]
        public PbPhysicsSimulator.SimulationMode physicsSimulationMode;

        [FormerlySerializedAs(SnapMode)]
        public PB_SnappingManager.SnapModeEnum snapMode;

        [Header("Masks")]
        [FormerlySerializedAs(TagMask)]
        public int tagMask;

        [FormerlySerializedAs(LayerMask)]
        public LayerMask layerMask;

        [FormerlySerializedAs(EraserMask)]
        public LayerMask eraserMask;

        [FormerlySerializedAs(EraserTagMask)]
        public int eraserTagMask;

        [Header("Edit Mode")]
        [FormerlySerializedAs(EditMask)]
        public LayerMask editMask = -1;

        [FormerlySerializedAs(EditTagMask)]
        public int editTagMask = -1;

        [FormerlySerializedAs(EditUseBoundsSizeFilter)]
        public bool editUseBoundsSizeFilter;

        [FormerlySerializedAs(EditBoundsSizeFilter)]
        public float editBoundsSizeFilter = 1f;

        [FormerlySerializedAs(EditRadius)]
        public float editRadius = 2f;

        [FormerlySerializedAs(EditAlignWithGround)]
        public bool editAlignWithGround = true;

        [FormerlySerializedAs(EditGroundLayer)]
        public LayerMask editGroundLayer = -1;

        [FormerlySerializedAs(EditAlignToNormal)]
        public bool editAlignToNormal;

        [FormerlySerializedAs(EditOffsetMode)]
        public PrefabBrush.Vector3Mode editOffsetMode;

        [FormerlySerializedAs(EditOffsetFixed)]
        public Vector3 editOffsetFixed;

        [FormerlySerializedAs(EditOffsetMax)]
        public Vector3 editOffsetMax;

        [FormerlySerializedAs(EditOffsetMin)]
        public Vector3 editOffsetMin;

        [FormerlySerializedAs(EditUseMove)]
        public bool editUseMove;

        [FormerlySerializedAs(EditMoveMode)]
        public PrefabBrush.Vector3Mode editMoveMode;

        [FormerlySerializedAs(EditMoveFixed)]
        public Vector3 editMoveFixed;

        [FormerlySerializedAs(EditMoveMax)]
        public Vector3 editMoveMax;

        [FormerlySerializedAs(EditMoveMin)]
        public Vector3 editMoveMin;

        [FormerlySerializedAs(EditUseScale)]
        public bool editUseScale;

        [FormerlySerializedAs(EditScaleMode)]
        public PrefabBrush.Vector3ModeUniform editScaleMode;

        [FormerlySerializedAs(EditScaleFixed)]
        public Vector3 editScaleFixed = Vector3.one;

        [FormerlySerializedAs(EditScaleMax)]
        public Vector3 editScaleMax = new(1.2f, 1.2f, 1.2f);

        [FormerlySerializedAs(EditScaleMin)]
        public Vector3 editScaleMin = new(0.8f, 0.8f, 0.8f);

        [FormerlySerializedAs(EditScaleRelative)]
        public bool editScaleRelative;

        [FormerlySerializedAs(EditScaleMaxUniform)]
        public Vector3 editScaleMaxUniform = new(1.2f, 1.2f, 1.2f);

        [FormerlySerializedAs(EditScaleMinUniform)]
        public Vector3 editScaleMinUniform = new(0.8f, 0.8f, 0.8f);

        [FormerlySerializedAs(EditUseRotation)]
        public bool editUseRotation;

        [FormerlySerializedAs(EditRotationMode)]
        public PrefabBrush.Vector3Mode editRotationMode;

        [FormerlySerializedAs(EditRotationFixed)]
        public Vector3 editRotationFixed;

        [FormerlySerializedAs(EditRotationMax)]
        public Vector3 editRotationMax = new(0f, 360f, 0f);

        [FormerlySerializedAs(EditRotationMin)]
        public Vector3 editRotationMin;

        [FormerlySerializedAs(ParentInstanceID)]
        public int parentInstanceID;

        [FormerlySerializedAs(PhysicsCustomLayer)]
        public int physicsCustomLayer;

        [FormerlySerializedAs(VertexSnapLayerMask)]
        public LayerMask vertexSnapLayerMask = -1;

        [FormerlySerializedAs(VertexSnapTagMask)]
        public int vertexSnapTagMask = -1;

        [Header("Floats")]
        [FormerlySerializedAs(BrushSize)]
        public float brushSize = 1;

        [FormerlySerializedAs(BrushStrength)]
        public float brushStrength = .5f;

        [FormerlySerializedAs(ClippingStrenght)]
        public float clippingStreght = .5f;

        [FormerlySerializedAs(EraserSize)]
        public float eraserSize;

        [FormerlySerializedAs(EraserClipping)]
        [Range(0, 1f)]
        public float eraserClipping;

        [FormerlySerializedAs(EraserDeleteChance)]
        [Range(0, 1f)]
        public float eraserDeleteChance = 1f;

        [FormerlySerializedAs(EraseWithPhysics)]
        public bool eraseWithPhysics;

        [FormerlySerializedAs(ErasePhysicsLayerMask)]
        public LayerMask erasePhysicsLayerMask = -1;

        [FormerlySerializedAs(ErasePhysicsTagMask)]
        public int erasePhysicsTagMask = -1;

        [FormerlySerializedAs(EraseAddPhysicsComponents)]
        public bool eraseAddPhysicsComponents;

        [FormerlySerializedAs(FakePlaneYPosition)]
        public float fakePlaneYPosition;

        [FormerlySerializedAs(FakePlanePriority)]
        public bool fakePlanePriority;

        [FormerlySerializedAs(GridSnapValue)]
        public float gridSnapValue;

        [FormerlySerializedAs(PhysicsImpulseForce)]
        public float physicsImpulseForce;

        [FormerlySerializedAs(PhysicsStepValue)]
        public float physicsStepValue;

        [FormerlySerializedAs(ScaleMaxUniform)]
        public float scaleMaxUniform = 1;

        [FormerlySerializedAs(ScaleMinUniform)]
        public float scaleMinUniform;

        [FormerlySerializedAs(VertexSnapDistance)]
        public float vertexSnapDistance = 1;

        [FormerlySerializedAs(WorldLinesDistance)]
        public float worldLinesDistance = 1;

        [FormerlySerializedAs(PrecisionModeRotationAngle)]
        public float precisionModeRotationAngle = 15;

        [Header("Bools")]
        [FormerlySerializedAs(AddToClippingTest)]
        public bool addToClippingTest = true;

        [FormerlySerializedAs(AlignWithGround)]
        public bool alignWithGround;

        [FormerlySerializedAs(AlignWithHitAxisX)]
        public bool alignWithHitAxisX = true;

        [FormerlySerializedAs(AlignWithHitAxisY)]
        public bool alignWithHitAxisY = true;

        [FormerlySerializedAs(AlignWithHitAxisZ)]
        public bool alignWithHitAxisZ = true;

        [FormerlySerializedAs(AlignWithHitDistance)]
        public float alignWithHitDistance;

        [FormerlySerializedAs(ConstrainedScaleFixed)]
        public bool constrainedScaleFixed;

        [FormerlySerializedAs(ConstrainedScaleMax)]
        public bool constrainedScaleMax;

        [FormerlySerializedAs(ConstrainedScaleMin)]
        public bool constrainedScaleMin;

        [FormerlySerializedAs(MakeErasable)]
        public bool makeErasable = true;

        [FormerlySerializedAs(MakeStatic)]
        public bool makeStatic;

        [FormerlySerializedAs(PhysicsUseCustomLayer)]
        public bool physicsUseCustomLayer;

        [FormerlySerializedAs(PrecisionModeAddMesh)]
        public bool precisionModeAddMesh;

        [FormerlySerializedAs(PrecisionModeChangePrefabAfterPlacing)]
        public bool precisionModeChangePrefabAfterPlacing;

        [FormerlySerializedAs(KeepPrecisionOffsets)]
        public bool keepPrecisionOffsets;

        [FormerlySerializedAs(PrecisionRotationOffset)]
        public Vector3 precisionRotationOffset;

        [FormerlySerializedAs(PrecisionHeightOffset)]
        public float precisionHeightOffset;

        [FormerlySerializedAs(ShowClippingBounds)]
        public bool showClippingBounds;

        [FormerlySerializedAs(ShowRaycastHitPoint)]
        public bool showRaycastHitPoint;

        [FormerlySerializedAs(ShowWorldLines)]
        public bool showWorldLines;

        [FormerlySerializedAs(UniformScaleParent)]
        public bool uniformScaleParent;

        [FormerlySerializedAs(UseAngleLimits)]
        public bool useAngleLimits;

        [FormerlySerializedAs(UseFakePlaneIfNoHit)]
        public bool useFakePlaneIfNoHit;

        [FormerlySerializedAs(UseImpulse)]
        public bool useImpulse;

        [FormerlySerializedAs(UseTextureMask)]
        public bool useTextureMask;

        [Header("Vectors")]
        [FormerlySerializedAs(FixedOffset)]
        [Space]
        public Vector3 fixedOffset;

        [FormerlySerializedAs(MaxRotation)]
        public Vector3 maxRotation;

        [FormerlySerializedAs(MinScale)]
        public Vector3 minScale = new(0.8f, 0.8f, 0.8f);

        [FormerlySerializedAs(MinScaleUniform)]
        public Vector3 minScaleUniform;

        [FormerlySerializedAs(AngleLimits)]
        public Vector2 angleLimits;

        [FormerlySerializedAs(GridRotation)]
        public float gridRotation;

        [FormerlySerializedAs(GridOffset)]
        public Vector2 gridOffset;

        [FormerlySerializedAs(FixedPhysicsImpulse)]
        public Vector3 fixedPhysicsImpulse;

        [FormerlySerializedAs(FixedRotation)]
        public Vector3 fixedRotation;

        [FormerlySerializedAs(FixedScale)]
        public Vector3 fixedScale = Vector3.one;

        [FormerlySerializedAs(LookAtForward)]
        public Vector3 lookAtForward;

        [FormerlySerializedAs(LookAtForwardFix)]
        public Vector3 lookAtForwardFix;

        [FormerlySerializedAs(LookAtRotObject)]
        public Transform lookAtRotObject;

        [FormerlySerializedAs(MaxOffset)]
        public Vector3 maxOffset;

        [FormerlySerializedAs(MaxPhysicsImpulse)]
        public Vector3 maxPhysicsImpulse;

        [FormerlySerializedAs(MaxScale)]
        public Vector3 maxScale = new(1.2f, 1.2f, 1.2f);

        [FormerlySerializedAs(MaxScaleUniform)]
        public Vector3 maxScaleUniform;

        [FormerlySerializedAs(MinOffset)]
        public Vector3 minOffset;

        [FormerlySerializedAs(MinPhysicsImpulse)]
        public Vector3 minPhysicsImpulse;

        [FormerlySerializedAs(MinRotation)]
        public Vector3 minRotation;

        [Header("Physics")]
        [FormerlySerializedAs(ImpulseFixed)]
        public Vector3 impulseFixed;

        [FormerlySerializedAs(ImpulseMax)]
        public Vector3 impulseMax;

        [FormerlySerializedAs(ImpulseMin)]
        public Vector3 impulseMin;

        [Header("Advanced Settings")]
        [FormerlySerializedAs(ScrollRotationSpeed)]
        public float scrollRotationSpeed;

        [Header("Pen")]
        [FormerlySerializedAs(UsePenToogle)]
        public bool usePenToogle;

        [FormerlySerializedAs(PenPressureMode)]
        public PB_PressurePen.PenPressureUseMode penPressureMode;

        [Header("Terrain Deformation")]
        [FormerlySerializedAs(UseDeformationToggle)]
        public bool useDeformationToggle;

        [FormerlySerializedAs(RemoveTreesToggle)]
        public bool removeTrees;

        [FormerlySerializedAs(DeformationSize)]
        public float deformationSize = 1f;

        [FormerlySerializedAs(DeformationSmoothness)]
        public float deformationSmoothness;

        [FormerlySerializedAs(DeformationOffset)]
        public float deformationOffset;

        [FormerlySerializedAs(CustomPivotMode)]
        [HideInInspector]
        public PrefabBrush.PivotMode customPivotMode;

        [FormerlySerializedAs(CustomPropsOffsetMode)]
        [HideInInspector]
        public PrefabBrush.Vector3Mode customPropsOffsetMode;

        [FormerlySerializedAs(CustomPropsOffsetFixed)]
        [HideInInspector]
        public Vector3 customPropsOffsetFixed;

        [FormerlySerializedAs(CustomPropsOffsetMax)]
        [HideInInspector]
        public Vector3 customPropsOffsetMax;

        [FormerlySerializedAs(CustomPropsOffsetMin)]
        [HideInInspector]
        public Vector3 customPropsOffsetMin;

        [FormerlySerializedAs(CustomPropsScaleMode)]
        [HideInInspector]
        public PrefabBrush.Vector3Mode customPropsScaleMode;

        [FormerlySerializedAs(CustomPropsScaleFixed)]
        [HideInInspector]
        public Vector3 customPropsScaleFixed;

        [FormerlySerializedAs(CustomPropsScaleMax)]
        [HideInInspector]
        public Vector3 customPropsScaleMax;

        [FormerlySerializedAs(CustomPropsScaleMaxUniform)]
        [HideInInspector]
        public Vector3 customPropsScaleMaxUniform;

        [FormerlySerializedAs(CustomPropsScaleMin)]
        [HideInInspector]
        public Vector3 customPropsScaleMin;

        [FormerlySerializedAs(CustomPropsScaleMinUniform)]
        [HideInInspector]
        public Vector3 customPropsScaleMinUniform;

        [FormerlySerializedAs(CustomPropsRotationMode)]
        [HideInInspector]
        public PrefabBrush.RotationTypes customPropsRotationMode;

        [FormerlySerializedAs(CustomPropsRotationFixed)]
        [HideInInspector]
        public Vector3 customPropsRotationFixed;

        [FormerlySerializedAs(CustomPropsRotationMax)]
        [HideInInspector]
        public Vector3 customPropsRotationMax;

        [FormerlySerializedAs(CustomPropsRotationMin)]
        [HideInInspector]
        public Vector3 customPropsRotationMin;

        [FormerlySerializedAs(FoldoutMainSettings)]
        [HideInInspector]
        public bool foldoutMainSetings = true;

        [FormerlySerializedAs(FoldoutParenting)]
        [HideInInspector]
        public bool foldoutParenting = true;

        [FormerlySerializedAs(FoldoutBrushMultipleMode)]
        [HideInInspector]
        public bool foldoutBrushMultipleMode = true;

        [FormerlySerializedAs(FoldoutPlacement)]
        [HideInInspector]
        public bool foldoutPlacement = true;

        [FormerlySerializedAs(FoldoutTransforms)]
        [HideInInspector]
        public bool foldoutTransforms = true;

        [FormerlySerializedAs(FoldoutPhysics)]
        [HideInInspector]
        public bool foldoutPhysics = true;

        [FormerlySerializedAs(FoldoutAdvancedSettings)]
        [HideInInspector]
        public bool foldoutAdvancedSettings = true;

        [FormerlySerializedAs(FoldoutEraseMode)]
        [HideInInspector]
        public bool foldoutEraseMode = true;

        [FormerlySerializedAs(FoldoutTemplateSelection)]
        [HideInInspector]
        public bool foldoutTemplateSelection = true;

        [FormerlySerializedAs(FoldoutTemplateSection)]
        [HideInInspector]
        public bool foldoutTemplateSection = true;

        [FormerlySerializedAs(FoldoutPrecisionSection)]
        [HideInInspector]
        public bool foldoutPrecisionSection = true;

        [Header("Special Effects")]
        [FormerlySerializedAs(UseSpecialEffects)]
        public bool useSpecialEffects = true;

        [FormerlySerializedAs(SpecialEffectsVolume)]
        [Range(0, 1)]
        public float specialEffectsVolume = 1.0f;

        [FormerlySerializedAs(LightIntensity)]
        public float lightIntensity = 1.0f;

        [FormerlySerializedAs(LightRange)]
        public float lightRange = 10.0f;

        [FormerlySerializedAs(LightColor)]
        public Color lightColor = Color.white;

        [FormerlySerializedAs(SoundClipField)]
        public AudioClip soundClipField;

        private static PrefabBrushTemplate LoadedPreset => PrefabBrush._lastLoadedTemplate;

        public void CopyDataFrom(PrefabBrush model)
        {
            FieldInfo[] fields = typeof(PrefabBrushTemplate).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (FieldInfo field in fields)
            {
                try
                {
                    FieldInfo modelField = model.GetType().GetField(field.Name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (modelField == null) continue;
                    field.SetValue(this, modelField.GetValue(model));
                }
#if HARPIA_DEBUG
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to initialize field {field.Name}: {ex.Message}");
                }
#else
                catch (Exception)
                {
                    // ignored
                }
#endif
            }

#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrushTemplate)}] Preset cloned. If any variables were not saved please check here");
#endif
        }

        public bool SaveScriptableObject()
        {
            string openPath = GetLastPath().Replace("Assets", Application.dataPath) + "/";
            string path = EditorUtility.SaveFilePanelInProject("Save Brush Preset", GetFileName(), "asset", "Save Preset", openPath);

            if (string.IsNullOrEmpty(path)) return false;

            EditorPrefs.SetString(KeyLastTemplate, path);

            PrefabBrushTemplate asset = CreateInstance<PrefabBrushTemplate>();
            asset.name = Path.GetFileNameWithoutExtension(path);
            asset.CloneFrom(this);
            asset.hideFlags = HideFlags.DontSaveInBuild;
            AssetDatabase.CreateAsset(asset, path);
            InvalidatePresetCache();

            //load asset at path
            PrefabBrushTemplate loadedAsset = AssetDatabase.LoadAssetAtPath<PrefabBrushTemplate>(path);
            PrefabBrush._lastLoadedTemplate = loadedAsset;
            PrefabBrush.instance._templatesDropdown.value = loadedAsset.name;

            Debug.Log($"Prefab Brush: Preset saved to {path}", loadedAsset);
            return true;

            string GetFileName()
            {
                if (PrefabBrush._lastLoadedTemplate != null)
                    return PrefabBrush._lastLoadedTemplate.name;

                return "Prefab Brush Preset - ";
            }

            string GetLastPath()
            {
                string lastPath = EditorPrefs.GetString(KeyLastTemplatePath, "Assets");
                if (PrefabBrush._lastLoadedTemplate != null) lastPath = AssetDatabase.GetAssetPath(PrefabBrush._lastLoadedTemplate);
                return Path.GetDirectoryName(lastPath);
            }
        }

        public void CloneFrom(PrefabBrushTemplate other)
        {
            if (other == null) return;
            if (this == null) return;
#if HARPIA_DEBUG
            Debug.Log($"[{nameof(PrefabBrushTemplate)}] Clone from {other.name} to {name}");
#endif
            FieldInfo[] fields = typeof(PrefabBrushTemplate).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (FieldInfo field in fields)
            {
                if (field.Name.Equals("template")) continue;
                //Favorite is asset-level, not brush state.
                if (field.Name.Equals("favorite")) continue;

                try
                {
#if HARPIA_DEBUG
                    //Color c = Color.cyan;
                    //string value = field.GetValue(other).ToString();
                    //Debug.Log($"[{nameof(PrefabBrushTemplate)}]  Cloning field {PrefabBrushTool.GetColorfulText(field.Name, c)} From {PrefabBrushTool.GetColorfulText(other.name, c)} to {PrefabBrushTool.GetColorfulText(name, c)} - {field.Name} {field.FieldType} {value}");
#endif
                    field.SetValue(this, field.GetValue(other));
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to copy field {field.Name}: {ex.Message}");
                }
            }

            prefabs = other.prefabs;
            brushSize = other.brushSize;

            //force the reserialization of the object
            EditorUtility.SetDirty(this);
        }

        public static List<string> GetAllPresetsNames()
        {
            EnsurePresetCache();
            return new List<string>(_presetNames);
        }

        /// <summary>Marks the preset discovery cache dirty after an asset change.</summary>
        public static void InvalidatePresetCache()
        {
            _presetCacheDirty = true;
        }

        private static void EnsurePresetCache()
        {
            if (!_presetCacheDirty && _allPresets != null && _presetNames != null) return;

            string[] guids = AssetDatabase.FindAssets("t:PrefabBrushTemplate");
            _presetNames = new List<string>();
            _allPresets = new List<PrefabBrushTemplate>();
            _presetCacheDirty = false;

            if (guids.Length == 0)
            {
                _presetNames.Add(NoPresetsFound);
                return;
            }

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;
                PrefabBrushTemplate template = AssetDatabase.LoadAssetAtPath<PrefabBrushTemplate>(path);
                if (template == null) continue;

                _presetNames.Add(template.name);
                _allPresets.Add(template);
            }
        }

        //Names of favorite presets.
        public static List<string> GetFavoritePresetsNames()
        {
            EnsurePresetCache();
            List<string> favorites = new();
            if (_allPresets == null) return favorites;
            foreach (PrefabBrushTemplate template in _allPresets)
                if (template != null && template.favorite)
                    favorites.Add(template.name);

            return favorites;
        }

        public static void DeleteTemplate(string templatesDropdownValue)
        {
            throw new NotImplementedException();
        }

        public static void SetLastTemplate(string evtNewValue)
        {
            EditorPrefs.SetString(KeyLastTemplate, evtNewValue);
        }

        public static void RevealCurrentTemplate()
        {
            if (LoadedPreset == null)
            {
                EditorUtility.DisplayDialog("Prefab Brush", "No template is currently selected.", "OK");
                return;
            }

            Debug.Log("[Prefab Brush] Make Sure a project tab is available");
            EditorUtility.FocusProjectWindow();
            Selection.activeObject = LoadedPreset;
        }

        public static PrefabBrushTemplate LoadTemplate(string presetName)
        {
            if (string.IsNullOrEmpty(presetName)) return null;
            if (presetName == "None") return null;

            EnsurePresetCache();

            PrefabBrushTemplate t = _allPresets.Find(x => x.name == presetName);

            if (t != null) return t;

            PrefabBrush.DisplayError($"Template {presetName} not found! Did you renamed or delete it?");
            return null;
        }

        public static string GetCurrentTemplateName()
        {
            if (LoadedPreset == null) return "None";
            return LoadedPreset.name;
        }

        [ContextMenu("Open Brush with this template")]
        public void OpenWithThisTemplate()
        {
            PrefabBrush.ShowWindow();
            PrefabBrush.instance.LoadTemplate(this);
        }

        public void SetAllFoldoutsOpen(bool b)
        {
            foldoutParenting = b;
            foldoutMainSetings = b;
            foldoutBrushMultipleMode = b;
            foldoutPlacement = b;
            foldoutTransforms = b;
            foldoutPhysics = b;
            foldoutAdvancedSettings = b;
            foldoutEraseMode = b;
            foldoutTemplateSelection = b;
            foldoutTemplateSection = b;
            foldoutPrecisionSection = b;
        }
    }

#if UNITY_EDITOR

    internal sealed class PrefabBrushTemplateCachePostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
            string[] movedAssets, string[] movedFromAssetPaths)
        {
            if (importedAssets.Length == 0 && deletedAssets.Length == 0 && movedAssets.Length == 0) return;
            PrefabBrushTemplate.InvalidatePresetCache();
        }
    }

    [CustomEditor(typeof(PrefabBrushTemplate))]
    [CanEditMultipleObjects]
    public class PrefabBrushTemplateEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.LabelField("Prefab Brush Template", EditorStyles.boldLabel);

            //button GUI
            if (targets.Length == 1)
                if (GUILayout.Button("Open Prefab Brush With this template"))
                {
                    PrefabBrushTemplate script = (PrefabBrushTemplate)target;
                    script.OpenWithThisTemplate();
                }

            //space
            GUILayout.Space(20);

            DrawDefaultInspector();
        }
    }

#endif
}