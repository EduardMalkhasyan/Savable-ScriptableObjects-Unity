#if UNITY_EDITOR
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public class SOReserveStatus
    {
        public bool HasReserve { get; private set; }
        public IReadOnlyList<string> MissingKeys { get; private set; }
        public IReadOnlyList<string> ObsoleteKeys { get; private set; }
        public bool IsStale => HasReserve && (MissingKeys.Count > 0 || ObsoleteKeys.Count > 0);

        public SOReserveStatus(bool hasReserve, List<string> missingKeys, List<string> obsoleteKeys)
        {
            HasReserve = hasReserve;
            MissingKeys = missingKeys;
            ObsoleteKeys = obsoleteKeys;
        }
    }

    public static class SOReserveValidator
    {
        private const double refreshInterval = 0.5;

        private static readonly Dictionary<Type, SOReserveStatus> cache = new Dictionary<Type, SOReserveStatus>();
        private static readonly Dictionary<Type, double> stamps = new Dictionary<Type, double>();

        public static void Invalidate()
        {
            cache.Clear();
            stamps.Clear();
        }

        public static bool IsStale(ScriptableObject asset)
        {
            SOReserveStatus status = Get(asset);
            return status != null && status.IsStale;
        }

        public static SOReserveStatus Get(ScriptableObject asset)
        {
            if (asset == null)
            {
                return null;
            }

            Type type = asset.GetType();
            double now = EditorApplication.timeSinceStartup;

            if (stamps.TryGetValue(type, out double stamp) && now - stamp < refreshInterval)
            {
                if (cache.TryGetValue(type, out SOReserveStatus cached))
                {
                    return cached;
                }
            }

            SOReserveStatus status = Build(asset, type);
            cache[type] = status;
            stamps[type] = now;
            return status;
        }

        private static SOReserveStatus Build(ScriptableObject asset, Type type)
        {
            string reservePath = SOProps.ReserveFilePath(type.FullName);

            if (File.Exists(reservePath) == false)
            {
                return new SOReserveStatus(false, new List<string>(), new List<string>());
            }

            string liveJson = SOLoaderJsonUtility.ToJson(asset);
            string reserveJson = ReadFile(reservePath);

            if (SOLoaderJsonUtility.TryParse(liveJson, out JObject live) == false)
            {
                return new SOReserveStatus(true, new List<string>(), new List<string>());
            }

            if (SOLoaderJsonUtility.TryParse(reserveJson, out JObject reserve) == false)
            {
                return new SOReserveStatus(true, new List<string> { "<reserve file is not valid JSON>" }, new List<string>());
            }

            HashSet<string> livePaths = new HashSet<string>();
            HashSet<string> reservePaths = new HashSet<string>();
            HashSet<string> mapMembers = CollectMapMembers(type);

            AddEmptyObjects(reserve, string.Empty, mapMembers);
            CollectPaths(live, string.Empty, livePaths, mapMembers);
            CollectPaths(reserve, string.Empty, reservePaths, mapMembers);

            List<string> missing = new List<string>();
            List<string> obsolete = new List<string>();

            foreach (string path in livePaths)
            {
                if (reservePaths.Contains(path) == false)
                {
                    missing.Add(path);
                }
            }

            foreach (string path in reservePaths)
            {
                if (livePaths.Contains(path) == false)
                {
                    obsolete.Add(path);
                }
            }

            missing.Sort();
            obsolete.Sort();

            return new SOReserveStatus(true, missing, obsolete);
        }

        private static HashSet<string> CollectMapMembers(Type type)
        {
            HashSet<string> members = new HashSet<string>();
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            for (Type current = type; current != null && current != typeof(ScriptableObject); current = current.BaseType)
            {
                foreach (FieldInfo field in current.GetFields(flags))
                {
                    AddMapMember(members, field, field.FieldType);
                }

                foreach (PropertyInfo property in current.GetProperties(flags))
                {
                    AddMapMember(members, property, property.PropertyType);
                }
            }

            return members;
        }

        private static void AddMapMember(HashSet<string> members, MemberInfo member, Type memberType)
        {
            JsonPropertyAttribute attribute = member.GetCustomAttribute<JsonPropertyAttribute>();

            if (attribute == null || typeof(IDictionary).IsAssignableFrom(memberType) == false)
            {
                return;
            }

            members.Add(string.IsNullOrEmpty(attribute.PropertyName) ? member.Name : attribute.PropertyName);
        }

        private static void AddEmptyObjects(JObject source, string prefix, HashSet<string> members)
        {
            foreach (KeyValuePair<string, JToken> pair in source)
            {
                if (pair.Value is JObject nested)
                {
                    string path = string.IsNullOrEmpty(prefix) ? pair.Key : $"{prefix}.{pair.Key}";

                    if (nested.Count == 0)
                    {
                        members.Add(path);
                    }

                    AddEmptyObjects(nested, path, members);
                }
            }
        }

        private static void CollectPaths(JToken token, string prefix, HashSet<string> paths, HashSet<string> mapMembers)
        {
            if (token is JObject obj)
            {
                foreach (KeyValuePair<string, JToken> pair in obj)
                {
                    if (pair.Key == SOProps.schemaKey || pair.Key == "name" || pair.Key == "hideFlags")
                    {
                        continue;
                    }

                    string path = string.IsNullOrEmpty(prefix) ? pair.Key : $"{prefix}.{pair.Key}";

                    if (pair.Value is JObject nested && mapMembers.Contains(path) == false)
                    {
                        CollectPaths(nested, path, paths, mapMembers);
                    }
                    else
                    {
                        paths.Add(path);
                    }
                }
            }
        }

        public static string Describe(ScriptableObject asset)
        {
            SOReserveStatus status = Get(asset);

            if (status == null || status.IsStale == false)
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder();
            builder.Append("Reserve is out of date. It is applied on top of the asset defaults, so nothing is lost, but these keys will not come from the reserve:");

            if (status.MissingKeys.Count > 0)
            {
                builder.AppendLine();
                builder.Append($"Missing from reserve ({status.MissingKeys.Count}): {string.Join(", ", status.MissingKeys)}");
            }

            if (status.ObsoleteKeys.Count > 0)
            {
                builder.AppendLine();
                builder.Append($"No longer on the asset ({status.ObsoleteKeys.Count}): {string.Join(", ", status.ObsoleteKeys)}");
            }

            builder.AppendLine();
            builder.Append("Press Update Reserve Data once the inspector values are the defaults you want to ship.");
            return builder.ToString();
        }

        public static string Prettify(string json)
        {
            if (SOLoaderJsonUtility.TryParse(json, out JObject parsed) == false)
            {
                return json;
            }

            return parsed.ToString(Formatting.Indented);
        }

        private static string ReadFile(string path)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[SOLoader] Could not read reserve file {path}: {exception.Message}");
                return string.Empty;
            }
        }
    }
}
#endif
