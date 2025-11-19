using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using NormalSynthesis.Localization;

namespace NormalSynthesis
{
    public class NormalSynthesisWindow : EditorWindow
    {
        private static readonly NormalBlendMode[] BlendModes = (NormalBlendMode[])Enum.GetValues(typeof(NormalBlendMode));

        private Texture2D _baseNormal;
        private Texture2D _detailNormal;
        private Texture2D _mask;
        private Vector2 _detailTiling = Vector2.one;
        private NormalBlendMode _blendMode = NormalBlendMode.Add;

        private string _outputFolder = string.Empty;
        private string _outputFileName = string.Empty;
        private bool _userModifiedOutputFolder;
        private bool _userModifiedFileName;
        private float _baseStrength = 1f;
        private float _detailStrength = 1f;
        private bool _overwriteExisting = true;
        private bool _englishMode;

        private string _statusMessage;
        private MessageType _statusType = MessageType.Info;

        [MenuItem("Tools/Normal Map Synthesis", priority = 1200)]
        public static void ShowWindow()
        {
            var window = GetWindow<NormalSynthesisWindow>();
            window._englishMode = LocalizationService.EnglishEnabled;
            window.titleContent = new GUIContent(LocalizationService.Get("Window.Title"));
            window.minSize = new Vector2(350, 260);
            window.Show();
        }

        private void OnEnable()
        {
            _englishMode = LocalizationService.EnglishEnabled;
            titleContent = new GUIContent(LocalizationService.Get("Window.Title"));
        }

        private void OnGUI()
        {
            titleContent = new GUIContent(LocalizationService.Get("Window.Title"));
            DrawLanguageToggle();

            EditorGUILayout.LabelField(LocalizationService.Get("Section.Textures"), EditorStyles.boldLabel);
            var baseContent = LocalizationService.Content("Textures.Base.Label", "Textures.Base.Tooltip");
            var selectedBase = (Texture2D)EditorGUILayout.ObjectField(baseContent, _baseNormal, typeof(Texture2D), false);
            if (selectedBase != _baseNormal)
            {
                _baseNormal = selectedBase;
                OnBaseTextureChanged();
            }

            using (new EditorGUI.IndentLevelScope())
            {
                var baseStrengthContent = LocalizationService.Content("Textures.BaseStrength.Label", "Textures.BaseStrength.Tooltip");
                _baseStrength = EditorGUILayout.Slider(baseStrengthContent, _baseStrength, 0f, 2f);
            }

            var detailContent = LocalizationService.Content("Textures.Detail.Label", "Textures.Detail.Tooltip");
            _detailNormal = (Texture2D)EditorGUILayout.ObjectField(detailContent, _detailNormal, typeof(Texture2D), false);
            using (new EditorGUI.IndentLevelScope())
            {
                var detailStrengthContent = LocalizationService.Content("Textures.DetailStrength.Label", "Textures.DetailStrength.Tooltip");
                _detailStrength = EditorGUILayout.Slider(detailStrengthContent, _detailStrength, 0f, 2f);
            }

            var maskContent = LocalizationService.Content("Textures.Mask.Label", "Textures.Mask.Tooltip");
            _mask = (Texture2D)EditorGUILayout.ObjectField(maskContent, _mask, typeof(Texture2D), false);

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField(LocalizationService.Get("Section.BlendSettings"), EditorStyles.boldLabel);
            var tilingContent = LocalizationService.Content("Blend.DetailTiling.Label", "Blend.DetailTiling.Tooltip");
            _detailTiling = EditorGUILayout.Vector2Field(tilingContent, _detailTiling);
            DrawBlendModeField();

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField(LocalizationService.Get("Section.Output"), EditorStyles.boldLabel);
            DrawOutputControls();

            EditorGUILayout.Space(12f);
            using (new EditorGUI.DisabledScope(!CanSynthesize()))
            {
                var buttonContent = LocalizationService.Content("Button.Synthesize.Label", "Button.Synthesize.Tooltip");
                if (GUILayout.Button(buttonContent, GUILayout.Height(32f)))
                {
                    RunSynthesis();
                }
            }

            if (!string.IsNullOrEmpty(_statusMessage))
            {
                EditorGUILayout.HelpBox(_statusMessage, _statusType);
            }
        }

        private bool CanSynthesize()
        {
            return _baseNormal != null && _detailNormal != null;
        }

        private void RunSynthesis()
        {
            _statusMessage = string.Empty;

            if (!CanSynthesize())
            {
                return;
            }

            try
            {
                var resolvedFolder = ResolveOutputFolderAbsolute();
                if (string.IsNullOrEmpty(resolvedFolder))
                {
                    _statusMessage = LocalizationService.Get("Status.OutputFolderMissing");
                    _statusType = MessageType.Error;
                    return;
                }

                var fileName = BuildOutputFileName();
                if (string.IsNullOrEmpty(fileName))
                {
                    _statusMessage = LocalizationService.Get("Status.FileNameMissing");
                    _statusType = MessageType.Error;
                    return;
                }

                var options = new NormalSynthesisOptions(
                    _baseNormal,
                    _detailNormal,
                    _mask,
                    _detailTiling,
                    _blendMode,
                    _baseStrength,
                    _detailStrength);

                var result = NormalBlendProcessor.Synthesize(options);
                var savePath = ResolveSavePath(resolvedFolder, fileName);
                Directory.CreateDirectory(resolvedFolder);

                File.WriteAllBytes(savePath, result.EncodeToPNG());
                DestroyImmediate(result);
                AssetDatabase.Refresh();

                var assetPath = GetAssetPathIfInProject(savePath);
                if (!string.IsNullOrEmpty(assetPath))
                {
                    var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
                    if (asset != null)
                    {
                        EditorUtility.FocusProjectWindow();
                        Selection.activeObject = asset;
                        EditorGUIUtility.PingObject(asset);
                    }
                }

                var displayPath = GetDisplayPath(savePath);
                EditorUtility.DisplayDialog(
                    LocalizationService.Get("Dialog.SaveCompleted.Title"),
                    LocalizationService.Get("Dialog.SaveCompleted.Message", displayPath),
                    LocalizationService.Get("Dialog.SaveCompleted.Ok"));

                _statusMessage = LocalizationService.Get("Status.Completed");
                _statusType = MessageType.Info;
            }
            catch (Exception ex)
            {
                _statusMessage = ex.Message;
                _statusType = MessageType.Error;
            }
        }

        private void DrawOutputControls()
        {
            EnsureOutputDefaults();

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                var folderLabel = LocalizationService.Content("Output.Folder.Label", "Output.Folder.Tooltip");
                var newFolder = EditorGUILayout.TextField(folderLabel, _outputFolder);
                if (newFolder != _outputFolder)
                {
                    _outputFolder = newFolder;
                    _userModifiedOutputFolder = !string.IsNullOrWhiteSpace(newFolder);

                    if (!_userModifiedOutputFolder)
                    {
                        EnsureOutputDefaults();
                    }
                }

                var fileLabel = LocalizationService.Content("Output.FileName.Label", "Output.FileName.Tooltip");
                var newFileName = EditorGUILayout.TextField(fileLabel, _outputFileName);
                if (newFileName != _outputFileName)
                {
                    _outputFileName = newFileName;
                    _userModifiedFileName = !string.IsNullOrWhiteSpace(newFileName);

                    if (!_userModifiedFileName)
                    {
                        EnsureOutputDefaults();
                    }
                }

                _overwriteExisting = EditorGUILayout.ToggleLeft(
                    LocalizationService.Content("Output.Overwrite.Label", "Output.Overwrite.Tooltip"),
                    _overwriteExisting);

                var previewPath = BuildPreviewPath();
                if (!string.IsNullOrEmpty(previewPath))
                {
                    var previewLabel = LocalizationService.Content("Output.Preview.Label", "Output.Preview.Tooltip");
                    EditorGUILayout.LabelField(previewLabel, new GUIContent(previewPath));
                }
            }
        }

        private void DrawBlendModeField()
        {
            var displayNames = LocalizationService.GetBlendModeDisplayNames();
            var blendLabel = LocalizationService.Content("Blend.Mode.Label");
            blendLabel.tooltip = LocalizationService.GetBlendModeTooltip(_blendMode);
            var currentIndex = Array.IndexOf(BlendModes, _blendMode);
            currentIndex = currentIndex < 0 ? 0 : currentIndex;

            var newIndex = EditorGUILayout.Popup(blendLabel, currentIndex, displayNames);
            if (newIndex >= 0 && newIndex < BlendModes.Length)
            {
                _blendMode = BlendModes[newIndex];
            }
        }

        private void DrawLanguageToggle()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                var toggleContent = LocalizationService.Content("Language.Toggle.Label", "Language.Toggle.Tooltip");
                var newValue = EditorGUILayout.ToggleLeft(toggleContent, _englishMode, GUILayout.ExpandWidth(false));
                if (newValue != _englishMode)
                {
                    _englishMode = newValue;
                    LocalizationService.EnglishEnabled = newValue;
                    titleContent = new GUIContent(LocalizationService.Get("Window.Title"));
                    Repaint();
                }
            }

            EditorGUILayout.Space(4f);
        }

        private void OnBaseTextureChanged()
        {
            EnsureOutputDefaults();
        }

        private void EnsureOutputDefaults()
        {
            if (_baseNormal == null)
            {
                return;
            }

            var folder = GetFolderFromTexture(_baseNormal);
            if (!_userModifiedOutputFolder || string.IsNullOrWhiteSpace(_outputFolder))
            {
                _outputFolder = folder;
            }

            if (!_userModifiedFileName || string.IsNullOrWhiteSpace(_outputFileName))
            {
                _outputFileName = BuildDefaultFileName();
            }
        }

        private string BuildDefaultFileName()
        {
            var baseName = _baseNormal != null ? _baseNormal.name : "SynthesizedNormal";
            return baseName + "_Synthesized";
        }

        private string BuildOutputFileName()
        {
            var fileName = string.IsNullOrWhiteSpace(_outputFileName)
                ? BuildDefaultFileName()
                : _outputFileName.Trim();

            if (string.IsNullOrEmpty(fileName))
            {
                return string.Empty;
            }

            if (!fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                fileName += ".png";
            }

            return fileName;
        }

        private string ResolveOutputFolderAbsolute()
        {
            if (string.IsNullOrWhiteSpace(_outputFolder))
            {
                return null;
            }

            var trimmed = _outputFolder.Trim();

            if (Path.IsPathRooted(trimmed))
            {
                return Path.GetFullPath(trimmed);
            }

            var projectRoot = GetProjectRoot();
            return Path.GetFullPath(Path.Combine(projectRoot, trimmed));
        }

        private string BuildPreviewPath()
        {
            var folder = ResolveOutputFolderAbsolute();
            if (string.IsNullOrEmpty(folder))
            {
                return string.Empty;
            }

            var fileName = BuildOutputFileName();
            if (string.IsNullOrEmpty(fileName))
            {
                return folder;
            }

            var previewSavePath = ResolveSavePath(folder, fileName);
            return GetDisplayPath(previewSavePath);
        }

        private static string GetFolderFromTexture(Texture2D texture)
        {
            if (texture == null)
            {
                return string.Empty;
            }

            var assetPath = AssetDatabase.GetAssetPath(texture);
            if (string.IsNullOrEmpty(assetPath))
            {
                return string.Empty;
            }

            var projectRoot = GetProjectRoot();
            var absolute = Path.GetFullPath(Path.Combine(projectRoot, assetPath));
            var directory = Path.GetDirectoryName(absolute);
            return directory ?? string.Empty;
        }

        private static string GetProjectRoot()
        {
            var dataPath = Application.dataPath;
            return Path.GetDirectoryName(dataPath) ?? dataPath;
        }

        private static string GetDisplayPath(string absolutePath)
        {
            var projectRoot = GetProjectRoot();
            if (absolutePath.StartsWith(projectRoot, StringComparison.OrdinalIgnoreCase))
            {
                var relative = absolutePath.Substring(projectRoot.Length)
                    .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                return relative.Replace('\\', '/');
            }

            return absolutePath.Replace('\\', '/');
        }

        private static string GetAssetPathIfInProject(string absolutePath)
        {
            var projectRoot = GetProjectRoot();
            if (!absolutePath.StartsWith(projectRoot, StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            var relative = absolutePath.Substring(projectRoot.Length)
                .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var assetPath = relative.Replace('\\', '/');
            return assetPath.StartsWith("Assets", StringComparison.OrdinalIgnoreCase)
                ? assetPath
                : string.Empty;
        }

        private string ResolveSavePath(string folder, string fileName)
        {
            var basePath = Path.Combine(folder, fileName);

            if (_overwriteExisting || !File.Exists(basePath))
            {
                return basePath;
            }

            var nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
            var extension = Path.GetExtension(fileName);
            if (string.IsNullOrEmpty(extension))
            {
                extension = ".png";
            }

            var counter = 1;
            string candidate;
            do
            {
                candidate = Path.Combine(folder, $"{nameWithoutExtension}_{counter}{extension}");
                counter++;
            }
            while (File.Exists(candidate));

            return candidate;
        }

    }
}
