using System;
using UnityEditor;
using UnityEngine;

namespace NormalSynthesis
{
    /// <summary>
    /// Temporarily forces a texture asset to be readable, restoring the original flag afterwards.
    /// </summary>
    internal sealed class TextureReadableScope : IDisposable
    {
        private readonly TextureImporter _importer;
        private readonly bool _hadImporter;
        private readonly bool _originalReadable;
        private readonly bool _shouldRevert;

        public TextureReadableScope(Texture2D texture)
        {
            if (texture == null)
            {
                return;
            }

            var assetPath = AssetDatabase.GetAssetPath(texture);
            _importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            _hadImporter = _importer != null;

            if (!_hadImporter)
            {
                return;
            }

            _originalReadable = _importer.isReadable;

            if (_originalReadable)
            {
                return;
            }

            _importer.isReadable = true;
            _importer.SaveAndReimport();
            _shouldRevert = true;
        }

        public void Dispose()
        {
            if (!_hadImporter || !_shouldRevert)
            {
                return;
            }

            _importer.isReadable = _originalReadable;
            _importer.SaveAndReimport();
        }
    }
}
