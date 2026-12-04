using System;
using System.Collections.Generic;
using UnityEngine;

// Part of PolyPaint, a vertex colour painting tool for Unity by @artofsully

namespace PolyPaint
{

[CreateAssetMenu(fileName = "PolyPaintVertexColourSnapshot", menuName = "PolyPaint/Vertex Colour Snapshot")]
public class SnapshotSO : ScriptableObject
{
    [Serializable]
    public struct Point
    {
        public Vector3 worldPosition;
        public Color32 color;
        public Vector3 normal;
        public bool hasNormal;
    }

    [SerializeField] private List<Point> points = new List<Point>();

    public List<Point> Points => points;

    public void Clear()
    {
        points.Clear();
    }

    public void SetPoints(List<Point> newPoints)
    {
        points = newPoints != null ? new List<Point>(newPoints) : new List<Point>();
    }

    public int Count
    {
        get { return points != null ? points.Count : 0; }
    }
}

}