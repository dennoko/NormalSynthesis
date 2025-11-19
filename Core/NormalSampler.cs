using UnityEngine;

namespace NormalSynthesis
{
    internal static class NormalSampler
    {
        public static Color Sample(Texture2D texture, float u, float v, bool wrap = true)
        {
            if (texture == null)
            {
                return Color.clear;
            }

            var sampleU = wrap ? Mathf.Repeat(u, 1f) : Mathf.Clamp01(u);
            var sampleV = wrap ? Mathf.Repeat(v, 1f) : Mathf.Clamp01(v);
            return texture.GetPixelBilinear(sampleU, sampleV);
        }
    }
}
