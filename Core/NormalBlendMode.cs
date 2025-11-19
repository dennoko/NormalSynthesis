using UnityEngine;

namespace NormalSynthesis
{
    /// <summary>
    /// All supported strategies for combining the second normal map onto the base.
    /// </summary>
    public enum NormalBlendMode
    {
        Add,
        Replace,
        VectorAverage,
        PreferSteeper,
        PreferFlatter,
        WeightedBySlope,
    }
}
