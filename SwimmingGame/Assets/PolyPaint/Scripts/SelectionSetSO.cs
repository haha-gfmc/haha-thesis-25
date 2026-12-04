using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;

// Part of PolyPaint, a vertex colour painting tool for Unity by @artofsully

namespace PolyPaint
{

// A saved list of MeshFilters (with optional per-mesh vertex masks) that PolyPaint can restore later
[CreateAssetMenu(fileName = "PolyPaintSelectionSet", menuName = "PolyPaint/Selection Set")]
public class SelectionSetSO : ScriptableObject
{
    // Per-object mask stored as local vert positions to survive mesh re-imports with the same topology
    [Serializable]
    public class VertexMask
    {
        public List<Vector3> localPositions = new List<Vector3>();
    }

    [SerializeField] private int assetVersion = 2;

    [SerializeField] private List<string> globalObjectIds = new List<string>();

    // Legacy v1 hierarchy lookup, retained so pre-GUID assets can migrate on first use
    [SerializeField] private List<string> objectPaths = new List<string>();

    [SerializeField] private List<VertexMask> vertexMasks = new List<VertexMask>();

    public int AssetVersion => assetVersion;

    // Total entry count, including any legacy paths not yet migrated
    public int Count
    {
        get
        {
            MigrateLegacyPathsIfPresent();
            int count = globalObjectIds != null ? globalObjectIds.Count : 0;
            if (objectPaths != null)
                foreach (string path in objectPaths)
                    if (!string.IsNullOrEmpty(path)) count++;
            return count;
        }
    }

    // Resolves and returns all MeshFilters in the set, skipping any that can't be found in the current scene
    public List<MeshFilter> MeshFilters
    {
        get
        {
            var result = new List<MeshFilter>();
            MigrateLegacyPathsIfPresent();
            if (globalObjectIds == null) return result;
            foreach (string idString in globalObjectIds)
            {
                GameObject gameObject = ResolveGlobalObjectId(idString);
                if (gameObject == null) continue;
                MeshFilter meshFilter = gameObject.GetComponent<MeshFilter>();
                if (meshFilter != null) result.Add(meshFilter);
            }
            return result;
        }
    }

    public int TotalMaskCount
    {
        get
        {
            if (vertexMasks == null) return 0;
            int total = 0;
            foreach (VertexMask vertexMask in vertexMasks)
                if (vertexMask?.localPositions != null) total += vertexMask.localPositions.Count;
            return total;
        }
    }

    // Yields each resolved (MeshFilter, mask positions) pair, skipping entries that can't be resolved
    public IEnumerable<(MeshFilter meshFilter, IReadOnlyList<Vector3> maskPositions)> EnumerateEntries()
    {
        MigrateLegacyPathsIfPresent();
        if (globalObjectIds == null) yield break;
        for (int entryIndex = 0; entryIndex < globalObjectIds.Count; entryIndex++)
        {
            GameObject gameObject = ResolveGlobalObjectId(globalObjectIds[entryIndex]);
            if (gameObject == null) continue;
            MeshFilter meshFilter = gameObject.GetComponent<MeshFilter>();
            if (meshFilter == null) continue;

            IReadOnlyList<Vector3> positions = null;
            if (vertexMasks != null && entryIndex < vertexMasks.Count && vertexMasks[entryIndex] != null)
                positions = vertexMasks[entryIndex].localPositions;
            yield return (meshFilter, positions);
        }
    }

    // Save a set of MeshFilters with no per-object vertex masks
    public void SetMeshFilters(List<MeshFilter> filters)
    {
        globalObjectIds = new List<string>();
        objectPaths = new List<string>();
        vertexMasks = new List<VertexMask>();
        assetVersion = 2;
        if (filters == null) return;
        foreach (MeshFilter meshFilter in filters)
            if (meshFilter != null)
            {
                globalObjectIds.Add(GetGlobalObjectIdString(meshFilter.gameObject));
                vertexMasks.Add(null);
            }
    }

    // Save a set of MeshFilters and capture each provided vertex index mask as local positions
    public void SetMeshFiltersWithMasks(List<MeshFilter> filters, Dictionary<MeshFilter, HashSet<int>> masksByMeshFilter)
    {
        globalObjectIds = new List<string>();
        objectPaths = new List<string>();
        vertexMasks = new List<VertexMask>();
        assetVersion = 2;
        if (filters == null) return;

        foreach (MeshFilter meshFilter in filters)
        {
            if (meshFilter == null) continue;
            globalObjectIds.Add(GetGlobalObjectIdString(meshFilter.gameObject));

            VertexMask maskEntry = null;
            if (masksByMeshFilter != null && meshFilter.sharedMesh != null &&
                masksByMeshFilter.TryGetValue(meshFilter, out HashSet<int> mask) && mask != null && mask.Count > 0)
            {
                Vector3[] verts = meshFilter.sharedMesh.vertices;
                maskEntry = new VertexMask();
                foreach (int vertexIndex in mask)
                    if (vertexIndex >= 0 && vertexIndex < verts.Length)
                        maskEntry.localPositions.Add(verts[vertexIndex]);
                if (maskEntry.localPositions.Count == 0)
                    maskEntry = null;
            }
            vertexMasks.Add(maskEntry);
        }
    }

    private static string GetGlobalObjectIdString(GameObject target)
    {
        return GlobalObjectId.GetGlobalObjectIdSlow(target).ToString();
    }

    private static GameObject ResolveGlobalObjectId(string idString)
    {
        if (string.IsNullOrEmpty(idString)) return null;
        if (!GlobalObjectId.TryParse(idString, out GlobalObjectId id)) return null;
        UnityEngine.Object resolved = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id);
        if (resolved is GameObject go) return go;
        if (resolved is Component component) return component.gameObject;
        return null;
    }

    // Migrate legacy hierarchy selection sets to the new GUID version
    private void MigrateLegacyPathsIfPresent()
    {
        if (objectPaths == null || objectPaths.Count == 0) return;

        globalObjectIds ??= new List<string>();
        int migratedCount = globalObjectIds.Count;

        VertexMask MaskAt(int flatIndex) =>
            (vertexMasks != null && flatIndex >= 0 && flatIndex < vertexMasks.Count) ? vertexMasks[flatIndex] : null;

        var newGlobalIds = new List<string>(globalObjectIds);
        var newMigratedMasks = new List<VertexMask>(migratedCount);
        for (int k = 0; k < migratedCount; k++) newMigratedMasks.Add(MaskAt(k));

        var remainingPaths = new List<string>();
        var remainingMasks = new List<VertexMask>();

        bool anyMigrated = false;
        for (int i = 0; i < objectPaths.Count; i++)
        {
            string path = objectPaths[i];
            VertexMask legacyMask = MaskAt(migratedCount + i);

            if (string.IsNullOrEmpty(path)) continue;

            GameObject gameObject = FindByPath(path);
            if (gameObject == null)
            {
                remainingPaths.Add(path);
                remainingMasks.Add(legacyMask);
                continue;
            }

            newGlobalIds.Add(GlobalObjectId.GetGlobalObjectIdSlow(gameObject).ToString());
            newMigratedMasks.Add(legacyMask);
            anyMigrated = true;
        }

        if (!anyMigrated && remainingPaths.Count == objectPaths.Count) return;

        newMigratedMasks.AddRange(remainingMasks);
        globalObjectIds = newGlobalIds;
        vertexMasks = newMigratedMasks;
        objectPaths = remainingPaths;
        if (objectPaths.Count == 0) assetVersion = 2;

        EditorUtility.SetDirty(this);
    }

    private const string SceneSeparator = "::";

    // Legacy hierarchy-path lookup
    private static GameObject FindByPath(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;

        string targetSceneName = null;
        int sceneSep = path.IndexOf(SceneSeparator, System.StringComparison.Ordinal);
        if (sceneSep >= 0)
        {
            targetSceneName = path.Substring(0, sceneSep);
            path = path.Substring(sceneSep + SceneSeparator.Length);
        }

        int sep = path.IndexOf('/');
        string rootName = sep >= 0 ? path.Substring(0, sep) : path;
        string childPath = sep >= 0 ? path.Substring(sep + 1) : null;

        if (targetSceneName != null)
        {
            for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
            {
                Scene scene = SceneManager.GetSceneAt(sceneIndex);
                if (!scene.isLoaded || scene.name != targetSceneName) continue;
                GameObject hit = FindInScene(scene, rootName, childPath);
                if (hit != null) return hit;
            }
        }

        for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
        {
            Scene scene = SceneManager.GetSceneAt(sceneIndex);
            if (!scene.isLoaded) continue;
            if (targetSceneName != null && scene.name == targetSceneName) continue;
            GameObject hit = FindInScene(scene, rootName, childPath);
            if (hit != null) return hit;
        }
        return null;
    }

    private static GameObject FindInScene(Scene scene, string rootName, string childPath)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name != rootName) continue;
            if (childPath == null) return root;
            Transform child = root.transform.Find(childPath);
            if (child != null) return child.gameObject;
        }
        return null;
    }
}

}
