using UnityEngine;

namespace NormalSynthesis
{
    internal static class NormalEncoding
    {
        public static Vector3 Decode(Color color)
        {
            var vector = new Vector3(
                color.r * 2f - 1f,
                color.g * 2f - 1f,
                color.b * 2f - 1f);

            if (vector.sqrMagnitude < 1e-4f)
            {
                vector = Vector3.forward;
            }

            return vector.normalized;
        }

        public static Color Encode(Vector3 normal)
        {
            normal.Normalize();
            return new Color(
                normal.x * 0.5f + 0.5f,
                normal.y * 0.5f + 0.5f,
                normal.z * 0.5f + 0.5f,
                1f);
        }

        public static float SlopeMagnitude(Vector3 normal)
        {
            return Mathf.Sqrt(Mathf.Max(normal.sqrMagnitude - normal.z * normal.z, 0f));
        }
    }
}
