using UnityEngine;

namespace SnowSense.Track
{
    public static class TrackSampler
    {
        public static Vector3 Center(TrackLayout layout, float z, out float halfWidth)
        {
            halfWidth = 12;
            if (layout?.route == null || layout.route.Length < 2) return new Vector3(0, 0, z);
            for (int i = 1; i < layout.route.Length; i++)
            {
                var a = layout.route[i - 1]; var b = layout.route[i];
                if (z > b.Position.z && i < layout.route.Length - 1) continue;
                float t = Mathf.InverseLerp(a.Position.z, b.Position.z, z);
                halfWidth = Mathf.Lerp(a.halfWidth, b.halfWidth, t);
                return Vector3.Lerp(a.Position, b.Position, t);
            }
            return Vector3.zero;
        }
    }
}
