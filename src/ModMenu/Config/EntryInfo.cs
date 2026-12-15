using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;

namespace ModMenu.Config
{
    /// <summary>
    /// How one config entry should be shown: its config values merged with the display hints a
    /// plugin attached as a ConfigurationManagerAttributes tag. Plugins copy that class into their
    /// own assembly, so it is found by type name and read by reflection; no reference needed.
    /// </summary>
    internal sealed class EntryInfo
    {
        public ConfigEntryBase Entry;
        public string Name;
        public string Category;
        public string Description;
        public int Order;
        public bool Browsable = true;
        public bool ReadOnly;
        public bool IsAdvanced;
        public bool HideDefaultButton;
        public bool ShowRangeAsPercent;
        public bool HasCustomDrawer;
        public bool RestartRequired;
        public object DefaultValue;
        public Func<object, string> ObjToStr;

        private const string AttributesTypeName = "ConfigurationManagerAttributes";

        private static readonly string[] RestartMemberNames =
            { "RestartRequired", "IsRestartRequired", "RequiresRestart", "RequireRestart", "NeedsRestart" };

        // Getters per tag type and member name, built once per type.
        private static readonly Dictionary<Type, Dictionary<string, Func<object, object>>> MemberCache =
            new Dictionary<Type, Dictionary<string, Func<object, object>>>();

        public static EntryInfo Read(ConfigEntryBase entry)
        {
            var info = new EntryInfo
            {
                Entry = entry,
                // Readable defaults; DispName and Category from the plugin replace them as written.
                Name = ConfigValues.Readable(entry.Definition.Key),
                Category = ConfigValues.Readable(entry.Definition.Section),
                Description = entry.Description?.Description ?? "",
                DefaultValue = entry.DefaultValue,
            };

            string cfgText = info.Description;
            foreach (object tag in entry.Description?.Tags ?? Array.Empty<object>())
            {
                switch (tag)
                {
                    case null:
                        break;
                    case string text:
                        // Plain string tags some plugins use instead of the attributes class.
                        if (text == "Advanced")
                            info.IsAdvanced = true;
                        else if (MentionsRestart(text))
                            info.RestartRequired = true;
                        break;
                    default:
                        if (RestartMemberNames.Any(name => Get(tag, name) is bool restart && restart))
                            info.RestartRequired = true;
                        if (tag.GetType().Name == AttributesTypeName)
                            info.ApplyAttributes(tag);
                        break;
                }
            }

            // Plugins rarely flag restarts formally; their descriptions usually say so.
            if (MentionsRestart(info.Description) || MentionsRestart(cfgText))
                info.RestartRequired = true;
            return info;
        }

        private static bool MentionsRestart(string text)
        {
            return text.IndexOf("restart", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void ApplyAttributes(object tag)
        {
            if (Get(tag, "Browsable") is bool browsable) Browsable = browsable;
            if (Get(tag, "ReadOnly") is bool readOnly) ReadOnly = readOnly;
            if (Get(tag, "IsAdvanced") is bool advanced) IsAdvanced = advanced;
            if (Get(tag, "HideDefaultButton") is bool hideDefault) HideDefaultButton = hideDefault;
            if (Get(tag, "ShowRangeAsPercent") is bool percent) ShowRangeAsPercent = percent;
            if (Get(tag, "Order") is int order) Order = order;
            if (Get(tag, "Category") is string category && category.Length > 0) Category = category;
            if (Get(tag, "DispName") is string dispName && dispName.Length > 0) Name = dispName;
            // In-game tooltip wording ("Tick to ..."); the ConfigDescription text stays the .cfg wording.
            if (Get(tag, "Description") is string description && description.Length > 0) Description = description;
            if (Get(tag, "DefaultValue") is object defaultValue) DefaultValue = defaultValue;
            if (Get(tag, "CustomDrawer") != null) HasCustomDrawer = true;
            if (Get(tag, "ObjToStr") is Func<object, string> objToStr) ObjToStr = objToStr;
        }

        /// <summary>Reads a public instance field or property by name, or null if there is none.</summary>
        private static object Get(object tag, string name)
        {
            Dictionary<string, Func<object, object>> members;
            Type type = tag.GetType();
            lock (MemberCache)
            {
                if (!MemberCache.TryGetValue(type, out members))
                {
                    members = BuildMembers(type);
                    MemberCache[type] = members;
                }
            }
            if (!members.TryGetValue(name, out Func<object, object> getter))
                return null;
            try
            {
                return getter(tag);
            }
            catch (Exception e)
            {
                Plugin.Log.LogDebug($"Reading {type.Name}.{name} failed: {e.GetBaseException().Message}");
                return null;
            }
        }

        private static Dictionary<string, Func<object, object>> BuildMembers(Type type)
        {
            var members = new Dictionary<string, Func<object, object>>();
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
            foreach (FieldInfo field in type.GetFields(flags))
                members[field.Name] = field.GetValue;
            foreach (PropertyInfo property in type.GetProperties(flags))
            {
                if (property.CanRead && property.GetIndexParameters().Length == 0 && !members.ContainsKey(property.Name))
                    members[property.Name] = o => property.GetValue(o, null);
            }
            return members;
        }
    }
}
