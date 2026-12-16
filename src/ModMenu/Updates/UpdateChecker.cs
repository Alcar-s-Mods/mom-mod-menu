using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Bootstrap;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace ModMenu.Updates
{
    /// <summary>A newer version of an installed mod, and where to get it (https links or null).</summary>
    internal sealed class AvailableUpdate
    {
        [JsonConverter(typeof(VersionConverter))] public Version Version;
        public string PageUrl;
        public string NexusUrl;
    }

    /// <summary>
    /// Once per game launch, looks up the latest version of every mod that opted in with
    /// <c>[assembly: AssemblyMetadata("ModMenu.UpdateUrl", url)]</c> (and optionally
    /// <c>"ModMenu.NexusUrl"</c>). The url is a GitHub repository, whose latest release is read, or
    /// an https JSON file <c>{ "version": "1.2.0", "url": "https://..." }</c>. The last answer per
    /// mod is saved for offline launches.
    /// </summary>
    internal static class UpdateChecker
    {
        private const string UpdateUrlKey = "ModMenu.UpdateUrl";
        private const string NexusUrlKey = "ModMenu.NexusUrl";
        private const int TimeoutSeconds = 10;

        private static readonly Regex GitHubRepo =
            new Regex(@"^https://github\.com/([\w.-]+)/([\w.-]+?)(?:\.git)?/?$", RegexOptions.IgnoreCase);

        private static string CacheFile => Path.Combine(Paths.CachePath, Plugin.Guid + ".updates.json");

        private static Dictionary<string, AvailableUpdate> _latest = new Dictionary<string, AvailableUpdate>();
        private static bool _started;

        /// <summary>Goes up whenever the results change, so an open Mods tab knows to rebuild.</summary>
        public static int Revision { get; private set; }

        /// <summary>The update for a mod, if its latest version is newer than the installed one.</summary>
        public static AvailableUpdate Find(string guid, Version installed)
        {
            return Settings.CheckForUpdates.Value && installed != null &&
                   _latest.TryGetValue(guid, out AvailableUpdate latest) && latest.Version > Normalize(installed)
                ? latest
                : null;
        }

        public static void StartIfEnabled(MonoBehaviour host)
        {
            if (_started || !Settings.CheckForUpdates.Value)
                return;
            _started = true;
            host.StartCoroutine(CheckAll());
        }

        /// <summary>Tells open pages to redraw (<see cref="Find"/> depends on the CheckForUpdates setting).</summary>
        public static void MarkChanged() => Revision++;

        /// <summary>Forgets everything (the mod is being unloaded; its coroutine stops with it).</summary>
        public static void Reset()
        {
            _latest = new Dictionary<string, AvailableUpdate>();
            _started = false;
            Revision = 0;
        }

        private static IEnumerator CheckAll()
        {
            yield return null; // every plugin has loaded by the next frame
            Dictionary<string, AvailableUpdate> saved = LoadSaved();
            var latest = new Dictionary<string, AvailableUpdate>();

            foreach (PluginInfo plugin in Chainloader.PluginInfos.Values.ToList())
            {
                string guid = plugin.Metadata.GUID;
                if (!TryGetSource(plugin, out string url, out string nexus))
                    continue;

                string json = null;
                yield return Download(url, text => json = text);
                AvailableUpdate update = json != null ? Read(json, url, nexus) : null;
                if (update != null)
                    latest[guid] = update;
                else if (saved.TryGetValue(guid, out AvailableUpdate old))
                    latest[guid] = old;
            }

            _latest = latest;
            Revision++;
            Save(latest);
            Plugin.Log.LogInfo($"Update check: latest version known for {latest.Count} mod(s).");
        }

        private static bool TryGetSource(PluginInfo plugin, out string url, out string nexus)
        {
            url = nexus = null;
            if (plugin.Instance == null)
                return false;
            Dictionary<string, string> metadata = plugin.Instance.GetType().Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .GroupBy(a => a.Key).ToDictionary(g => g.Key, g => g.Last().Value);
            metadata.TryGetValue(UpdateUrlKey, out url);
            metadata.TryGetValue(NexusUrlKey, out nexus);

            nexus = Https(nexus);
            url = url?.Trim();
            return url != null && Https(url) != null;
        }

        private static IEnumerator Download(string url, Action<string> done)
        {
            Match repo = GitHubRepo.Match(url);
            string requestUrl = repo.Success
                ? $"https://api.github.com/repos/{repo.Groups[1].Value}/{repo.Groups[2].Value}/releases/latest"
                : url;
            using (UnityWebRequest request = UnityWebRequest.Get(requestUrl))
            {
                request.timeout = TimeoutSeconds;
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                    done(request.downloadHandler.text);
                else
                    Plugin.Log.LogInfo($"Update check: could not reach {requestUrl} ({request.error}).");
            }
        }

        // GitHub: tag_name and html_url; a mod's own file: version and url. Only a version number
        // and https links are kept.
        private static AvailableUpdate Read(string json, string url, string nexus)
        {
            try
            {
                JObject root = JObject.Parse(json);
                bool github = GitHubRepo.IsMatch(url);
                Version version = ParseVersion((string)root[github ? "tag_name" : "version"]);
                string page = Https((string)root[github ? "html_url" : "url"]);
                return version == null ? null : new AvailableUpdate { Version = version, PageUrl = page, NexusUrl = nexus };
            }
            catch (JsonException e)
            {
                Plugin.Log.LogInfo($"Update check: the answer from {url} is not valid JSON ({e.Message}).");
                return null;
            }
        }

        /// <summary>"1.2", "1.2.3" or "v1.2.3-beta"; anything after '-' or '+' is ignored.</summary>
        internal static Version ParseVersion(string text)
        {
            string core = text?.Trim().TrimStart('v', 'V').Split('-', '+')[0];
            if (core != null && !core.Contains("."))
                core += ".0";
            return Version.TryParse(core, out Version version) ? Normalize(version) : null;
        }

        // Missing parts count as 0, so 1.1 equals 1.1.0.
        private static Version Normalize(Version v) =>
            new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));

        private static string Https(string url) =>
            url != null && url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? url : null;

        private static Dictionary<string, AvailableUpdate> LoadSaved()
        {
            try
            {
                return File.Exists(CacheFile)
                    ? JsonConvert.DeserializeObject<Dictionary<string, AvailableUpdate>>(File.ReadAllText(CacheFile))
                      ?? new Dictionary<string, AvailableUpdate>()
                    : new Dictionary<string, AvailableUpdate>();
            }
            catch (Exception e) when (e is IOException || e is JsonException)
            {
                return new Dictionary<string, AvailableUpdate>();
            }
        }

        private static void Save(Dictionary<string, AvailableUpdate> latest)
        {
            try
            {
                Directory.CreateDirectory(Paths.CachePath);
                File.WriteAllText(CacheFile, JsonConvert.SerializeObject(latest));
            }
            catch (IOException e)
            {
                Plugin.Log.LogInfo($"Update check: could not save the results ({e.Message}).");
            }
        }
    }
}
