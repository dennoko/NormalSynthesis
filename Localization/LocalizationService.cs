using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;

namespace NormalSynthesis.Localization
{
    internal static class LocalizationService
    {
        private const string LocalizationRelativePath = "Assets/Editor/NormalSynthesis/Localization/LocalizationStrings.xml";
        private const string EnglishPrefKey = "NormalSynthesis_EnableEnglish";

        private static readonly Dictionary<string, LocalizationEntry> Entries = new Dictionary<string, LocalizationEntry>(StringComparer.Ordinal);

        private static DateTime _lastFileTimestampUtc = DateTime.MinValue;
        private static bool _languageInitialized;
        private static bool _englishEnabled;

        private static readonly NormalBlendMode[] CachedBlendModes = (NormalBlendMode[])Enum.GetValues(typeof(NormalBlendMode));

        public static bool EnglishEnabled
        {
            get
            {
                if (!_languageInitialized)
                {
                    _englishEnabled = EditorPrefs.GetBool(EnglishPrefKey, false);
                    _languageInitialized = true;
                }

                return _englishEnabled;
            }
            set
            {
                if (_languageInitialized && _englishEnabled == value)
                {
                    return;
                }

                _englishEnabled = value;
                _languageInitialized = true;
                EditorPrefs.SetBool(EnglishPrefKey, value);
            }
        }

        public static string Get(string key, params object[] args)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            EnsureEntries();
            if (!Entries.TryGetValue(key, out var entry))
            {
                return key;
            }

            var raw = EnglishEnabled ? entry.English : entry.Japanese;
            if (string.IsNullOrEmpty(raw))
            {
                raw = entry.Japanese ?? entry.English ?? key;
            }

            if (args != null && args.Length > 0)
            {
                try
                {
                    return string.Format(raw, args);
                }
                catch (FormatException)
                {
                    return raw;
                }
            }

            return raw;
        }

        public static GUIContent Content(string textKey, string tooltipKey = null, object[] textArgs = null, object[] tooltipArgs = null)
        {
            var text = Get(textKey, textArgs ?? Array.Empty<object>());
            var tooltip = string.IsNullOrEmpty(tooltipKey)
                ? string.Empty
                : Get(tooltipKey, tooltipArgs ?? Array.Empty<object>());
            return new GUIContent(text, tooltip);
        }

        public static string[] GetBlendModeDisplayNames()
        {
            EnsureEntries();
            var names = new string[CachedBlendModes.Length];
            for (var i = 0; i < CachedBlendModes.Length; i++)
            {
                names[i] = Get($"BlendMode.{CachedBlendModes[i]}.Label");
            }

            return names;
        }

        public static string GetBlendModeTooltip(NormalBlendMode mode)
        {
            return Get($"BlendMode.{mode}.Tooltip");
        }

        private static void EnsureEntries()
        {
            var absolutePath = GetLocalizationAbsolutePath();
            var timestamp = File.Exists(absolutePath)
                ? File.GetLastWriteTimeUtc(absolutePath)
                : DateTime.MinValue;

            if (Entries.Count > 0 && timestamp == _lastFileTimestampUtc)
            {
                return;
            }

            Entries.Clear();
            _lastFileTimestampUtc = timestamp;

            if (!File.Exists(absolutePath))
            {
                return;
            }

            try
            {
                var document = XDocument.Load(absolutePath);
                if (document.Root == null)
                {
                    return;
                }

                foreach (var element in document.Root.Elements("String"))
                {
                    var key = element.Attribute("key")?.Value;
                    if (string.IsNullOrEmpty(key))
                    {
                        continue;
                    }

                    var entry = new LocalizationEntry(
                        (element.Element("Japanese")?.Value ?? string.Empty).Trim(),
                        (element.Element("English")?.Value ?? string.Empty).Trim());

                    Entries[key] = entry;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[NormalSynthesis] Failed to load localization: {ex.Message}");
            }
        }

        private static string GetLocalizationAbsolutePath()
        {
            var projectRoot = Path.GetDirectoryName(Application.dataPath) ?? Application.dataPath;
            return Path.GetFullPath(Path.Combine(projectRoot, LocalizationRelativePath));
        }

        private readonly struct LocalizationEntry
        {
            public readonly string Japanese;
            public readonly string English;

            public LocalizationEntry(string japanese, string english)
            {
                Japanese = japanese;
                English = english;
            }
        }
    }
}
