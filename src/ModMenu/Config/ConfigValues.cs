using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx.Configuration;
using UnityEngine;

namespace ModMenu.Config
{
    /// <summary>Reading, formatting, parsing and writing config values for the Mods tab.</summary>
    internal static class ConfigValues
    {
        /// <summary>
        /// Writes a value through BoxedValue, so the plugin's SettingChanged fires and BepInEx saves
        /// the .cfg (or saves it here if the plugin turned SaveOnConfigSet off).
        /// </summary>
        public static bool TrySet(ConfigEntryBase entry, object value)
        {
            try
            {
                entry.BoxedValue = value;
                if (!entry.ConfigFile.SaveOnConfigSet)
                    entry.ConfigFile.Save();
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Could not set [{entry.Definition.Section}] {entry.Definition.Key}: {e.GetBaseException().Message}");
                return false;
            }
        }

        /// <summary>Text for a value, using the plugin's ObjToStr if it gave one, else the .cfg form.</summary>
        public static string Format(EntryInfo info, object value)
        {
            try
            {
                if (info.ObjToStr != null)
                    return info.ObjToStr(value);
                if (value is KeyboardShortcut shortcut)
                    return FormatShortcut(shortcut);
                return TomlTypeConverter.ConvertToString(value, info.Entry.SettingType);
            }
            catch (Exception)
            {
                // A plugin's ObjToStr or an odd type failed: plain ToString still says something useful.
                return value?.ToString() ?? "";
            }
        }

        // Display labels per enum value: the member's [Description] if it has one, else its name as words.
        private static readonly Dictionary<Type, Dictionary<object, string>> EnumLabels =
            new Dictionary<Type, Dictionary<object, string>>();

        /// <summary>
        /// A dropdown choice. Enum values show their [Description] attribute when present (as
        /// ConfigurationManager does), otherwise the name as words ("GameDefault" -> "Game default").
        /// </summary>
        public static string FormatChoice(EntryInfo info, object value)
        {
            if (info.ObjToStr == null && value is Enum)
                return EnumLabel(value);
            return Format(info, value);
        }

        private static string EnumLabel(object value)
        {
            Type type = value.GetType();
            if (!EnumLabels.TryGetValue(type, out Dictionary<object, string> labels))
            {
                labels = new Dictionary<object, string>();
                foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    var description = (DescriptionAttribute)Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute));
                    labels[field.GetValue(null)] = !string.IsNullOrEmpty(description?.Description)
                        ? description.Description
                        : Readable(field.Name);
                }
                EnumLabels[type] = labels;
            }
            return labels.TryGetValue(value, out string label) ? label : Readable(value.ToString());
        }

        /// <summary>
        /// Turns a code-style name into player text: splits CamelCase, underscores and digits,
        /// keeps acronyms, sentence case ("RunOnUntestedGameVersion" -> "Run on untested game
        /// version", "UIScale" -> "UI scale"). Text that already has spaces is left alone.
        /// </summary>
        public static string Readable(string name)
        {
            if (string.IsNullOrEmpty(name) || name.IndexOf(' ') >= 0)
                return name;

            var words = new List<string>();
            var word = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c == '_' || c == '-' || c == '.')
                {
                    Flush(words, word);
                    continue;
                }
                if (word.Length > 0)
                {
                    char prev = word[word.Length - 1];
                    bool nextIsLower = i + 1 < name.Length && char.IsLower(name[i + 1]);
                    bool boundary =
                        (char.IsUpper(c) && (char.IsLower(prev) || char.IsDigit(prev))) ||
                        (char.IsUpper(c) && char.IsUpper(prev) && nextIsLower) ||
                        (char.IsDigit(c) && char.IsLetter(prev)) ||
                        (char.IsLetter(c) && char.IsDigit(prev));
                    if (boundary)
                        Flush(words, word);
                }
                word.Append(c);
            }
            Flush(words, word);
            if (words.Count == 0)
                return name;

            for (int i = 0; i < words.Count; i++)
            {
                string w = words[i];
                bool acronym = w.Length > 1 && w.All(ch => !char.IsLower(ch)) && w.Any(char.IsLetter);
                if (acronym)
                    continue;
                w = w.ToLowerInvariant();
                words[i] = i == 0 ? char.ToUpperInvariant(w[0]) + w.Substring(1) : w;
            }
            return string.Join(" ", words);
        }

        private static void Flush(List<string> words, StringBuilder word)
        {
            if (word.Length == 0)
                return;
            words.Add(word.ToString());
            word.Length = 0;
        }

        /// <summary>
        /// Parses text typed into a field. Fails if the text does not convert or the plugin's
        /// AcceptableValues reject it.
        /// </summary>
        public static bool TryParse(ConfigEntryBase entry, string text, out object value)
        {
            value = null;
            try
            {
                value = TomlTypeConverter.ConvertToValue(text.Trim(), entry.SettingType);
            }
            catch (Exception)
            {
                return false; // not a valid value for this type; the field shows the stored value again
            }
            AcceptableValueBase acceptable = entry.Description?.AcceptableValues;
            return value != null && (acceptable == null || acceptable.IsValid(value));
        }

        /// <summary>True if the entry holds its default (the plugin's DefaultValue hint, if it gave one).</summary>
        public static bool IsDefault(EntryInfo info)
        {
            return Equals(info.Entry.BoxedValue, info.DefaultValue);
        }

        /// <summary>A shortcut as the player reads it: "Left Ctrl + F5", or "Not set".</summary>
        public static string FormatShortcut(KeyboardShortcut shortcut)
        {
            if (shortcut.MainKey == KeyCode.None)
                return "Not set";
            return string.Join(" + ", shortcut.Modifiers.Concat(new[] { shortcut.MainKey }).Select(KeyName));
        }

        private static string KeyName(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.LeftControl: return "Left Ctrl";
                case KeyCode.RightControl: return "Right Ctrl";
                case KeyCode.LeftShift: return "Left Shift";
                case KeyCode.RightShift: return "Right Shift";
                case KeyCode.LeftAlt: return "Left Alt";
                case KeyCode.RightAlt: return "Right Alt";
                default: return key.ToString();
            }
        }
    }
}
