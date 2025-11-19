using System;
using UnityEngine;

namespace NormalSynthesis
{
    internal static class NormalBlendProcessor
    {
        public static Texture2D Synthesize(NormalSynthesisOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (options.BaseNormal == null)
            {
                throw new ArgumentException("Base normal map is required.");
            }

            if (options.DetailNormal == null)
            {
                throw new ArgumentException("Detail normal map is required.");
            }

            var width = options.BaseNormal.width;
            var height = options.BaseNormal.height;

            using var baseReadable = new TextureReadableScope(options.BaseNormal);
            using var detailReadable = new TextureReadableScope(options.DetailNormal);
            using var maskReadable = new TextureReadableScope(options.Mask);

            var basePixels = options.BaseNormal.GetPixels(0, 0, width, height);
            var output = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
            {
                name = $"{options.BaseNormal.name}_Synthesis"
            };

            var outputPixels = new Color[basePixels.Length];
            var tiling = new Vector2(
                Mathf.Approximately(options.DetailTiling.x, 0f) ? 1f : options.DetailTiling.x,
                Mathf.Approximately(options.DetailTiling.y, 0f) ? 1f : options.DetailTiling.y);

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var pixelIndex = y * width + x;
                    var baseColor = basePixels[pixelIndex];
                    var correctedBase = SwapRedBlue(baseColor);
                    var baseNormal = ApplyStrength(NormalEncoding.Decode(correctedBase), options.BaseStrength);

                    var u = (x + 0.5f) / width;
                    var v = (y + 0.5f) / height;
                    var sampledDetail = NormalSampler.Sample(options.DetailNormal, u * tiling.x, v * tiling.y);
                    var correctedDetail = SwapRedBlue(sampledDetail);
                    var detailNormal = ApplyStrength(NormalEncoding.Decode(correctedDetail), options.DetailStrength);

                    var blended = Blend(baseNormal, detailNormal, options.BlendMode);

                    var maskWeight = 1f;
                    if (options.Mask != null)
                    {
                        var maskSample = NormalSampler.Sample(options.Mask, u, v, wrap: false);
                        maskWeight = Mathf.Clamp01(maskSample.grayscale);
                    }

                    var finalNormal = Vector3.Lerp(baseNormal, blended, maskWeight).normalized;
                    outputPixels[pixelIndex] = NormalEncoding.Encode(finalNormal);
                }
            }

            output.SetPixels(outputPixels);
            output.Apply();
            return output;
        }

        private static Vector3 Blend(Vector3 baseNormal, Vector3 detailNormal, NormalBlendMode mode)
        {
            return mode switch
            {
                NormalBlendMode.Add => NormalizeSafe(baseNormal + detailNormal - Vector3.forward),
                NormalBlendMode.Replace => detailNormal,
                NormalBlendMode.VectorAverage => NormalizeSafe(baseNormal + detailNormal),
                NormalBlendMode.PreferSteeper => PreferSlope(baseNormal, detailNormal, preferSteeper: true),
                NormalBlendMode.PreferFlatter => PreferSlope(baseNormal, detailNormal, preferSteeper: false),
                NormalBlendMode.WeightedBySlope => BlendWithSlopeWeights(baseNormal, detailNormal),
                _ => detailNormal,
            };
        }

        private static Vector3 PreferSlope(Vector3 a, Vector3 b, bool preferSteeper)
        {
            var slopeA = NormalEncoding.SlopeMagnitude(a);
            var slopeB = NormalEncoding.SlopeMagnitude(b);
            var chosen = preferSteeper
                ? (slopeA >= slopeB ? a : b)
                : (slopeA <= slopeB ? a : b);
            return NormalizeSafe(chosen);
        }

        private static Vector3 BlendWithSlopeWeights(Vector3 a, Vector3 b)
        {
            var slopeA = NormalEncoding.SlopeMagnitude(a) + 1e-3f;
            var slopeB = NormalEncoding.SlopeMagnitude(b) + 1e-3f;
            var combined = a * slopeA + b * slopeB;
            return NormalizeSafe(combined);
        }

        private static Vector3 NormalizeSafe(Vector3 value)
        {
            return value.sqrMagnitude < 1e-6f ? Vector3.forward : value.normalized;
        }

        private static Vector3 ApplyStrength(Vector3 normal, float strength)
        {
            var deviation = normal - Vector3.forward;
            var scaled = Vector3.forward + deviation * Mathf.Max(strength, 0f);
            return NormalizeSafe(scaled);
        }

        private static Color SwapRedBlue(Color source)
        {
            return new Color(source.b, source.g, source.r, source.a);
        }
    }
}
