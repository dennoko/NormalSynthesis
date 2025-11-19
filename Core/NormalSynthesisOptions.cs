using UnityEngine;

namespace NormalSynthesis
{
    /// <summary>
    /// Immutable settings required to run a synthesis pass.
    /// </summary>
    public class NormalSynthesisOptions
    {
        public Texture2D BaseNormal { get; }
        public Texture2D DetailNormal { get; }
        public Texture2D Mask { get; }
        public Vector2 DetailTiling { get; }
        public NormalBlendMode BlendMode { get; }
        public float BaseStrength { get; }
        public float DetailStrength { get; }

        public NormalSynthesisOptions(
            Texture2D baseNormal,
            Texture2D detailNormal,
            Texture2D mask,
            Vector2 detailTiling,
            NormalBlendMode blendMode,
            float baseStrength,
            float detailStrength)
        {
            BaseNormal = baseNormal;
            DetailNormal = detailNormal;
            Mask = mask;
            DetailTiling = detailTiling;
            BlendMode = blendMode;
            BaseStrength = baseStrength;
            DetailStrength = detailStrength;
        }
    }
}
