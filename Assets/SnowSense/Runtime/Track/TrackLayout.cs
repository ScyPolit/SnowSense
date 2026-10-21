using System;
using UnityEngine;

namespace SnowSense.Track
{
    [Serializable] public sealed class TrackLayout
    {
        public string schemaVersion; public string trackId; public string displayName; public float lengthTarget; public float halfWidth;
        public PoseData spawn; public PoseData finish; public RoutePoint[] route; public GateData[] gates;
    }
    [Serializable] public sealed class PoseData { public float[] position; public float yawDegrees; public Vector3 Position => ToVector(position); internal static Vector3 ToVector(float[] p) => p != null && p.Length >= 3 ? new Vector3(p[0], p[1], p[2]) : Vector3.zero; }
    [Serializable] public sealed class RoutePoint { public float[] position; public float halfWidth; public Vector3 Position => PoseData.ToVector(position); }
    [Serializable] public sealed class GateData { public int order; public float[] position; public float yawDegrees; public float width; public Vector3 Position => PoseData.ToVector(position); }
}
