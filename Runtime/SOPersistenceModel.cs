#if UNITY_EDITOR
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;

namespace Project.Tools.SOHelp
{
    public enum SOPersistenceState
    {
        Saved,
        Config,
        Blocked,
        Mismatch
    }

    public class SOMemberPersistence
    {
        public string MemberName { get; private set; }
        public string JsonName { get; private set; }
        public SOPersistenceState State { get; private set; }
        public string Reason { get; private set; }
        public string Fix { get; private set; }

        public SOMemberPersistence(string memberName, string jsonName, SOPersistenceState state, string reason, string fix)
        {
            MemberName = memberName;
            JsonName = jsonName;
            State = state;
            Reason = reason;
            Fix = fix;
        }
    }

    public class SOPersistenceReport
    {
        public Type Type { get; private set; }
        public IReadOnlyList<SOMemberPersistence> Members { get; private set; }
        public int SavedCount { get; private set; }
        public int MismatchCount { get; private set; }

        public SOPersistenceReport(Type type, List<SOMemberPersistence> members)
        {
            Type = type;
            Members = members;

            for (int i = 0; i < members.Count; i++)
            {
                if (members[i].State == SOPersistenceState.Saved)
                {
                    SavedCount++;
                }

                if (members[i].State == SOPersistenceState.Mismatch)
                {
                    MismatchCount++;
                }
            }
        }

        public SOMemberPersistence Find(string memberName)
        {
            string normalized = SOPersistenceModel.NormalizeMemberName(memberName);

            for (int i = 0; i < Members.Count; i++)
            {
                if (string.Equals(Members[i].MemberName, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return Members[i];
                }
            }

            return null;
        }
    }

    public static class SOPersistenceModel
    {
        private static readonly Dictionary<Type, SOPersistenceReport> cache = new Dictionary<Type, SOPersistenceReport>();

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= Invalidate;
            AssemblyReloadEvents.beforeAssemblyReload += Invalidate;
        }

        public static void Invalidate()
        {
            cache.Clear();
        }

        public static string NormalizeMemberName(string memberName)
        {
            if (string.IsNullOrEmpty(memberName))
            {
                return memberName;
            }

            if (memberName[0] != '<')
            {
                return memberName;
            }

            int end = memberName.IndexOf('>');

            if (end <= 1)
            {
                return memberName;
            }

            return memberName.Substring(1, end - 1);
        }

        public static SOPersistenceReport Get(Type type)
        {
            if (type == null)
            {
                return null;
            }

            if (cache.TryGetValue(type, out SOPersistenceReport cached))
            {
                return cached;
            }

            SOPersistenceReport report = Build(type);
            cache[type] = report;
            return report;
        }

        private static SOPersistenceReport Build(Type type)
        {
            List<SOMemberPersistence> members = new List<SOMemberPersistence>();
            HashSet<string> covered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            JsonObjectContract contract = SOLoaderJsonUtility.Resolver.ResolveContract(type) as JsonObjectContract;

            if (contract != null)
            {
                foreach (JsonProperty property in contract.Properties)
                {
                    if (IsInfrastructure(property.DeclaringType))
                    {
                        continue;
                    }

                    string memberName = NormalizeMemberName(property.UnderlyingName);
                    covered.Add(memberName);

                    if (property.Ignored)
                    {
                        members.Add(new SOMemberPersistence(
                            memberName,
                            property.PropertyName,
                            SOPersistenceState.Config,
                            "Excluded from the save by [JsonIgnore].",
                            string.Empty));
                        continue;
                    }

                    if (UnityObjectResolver.ContainsReference(property.PropertyType))
                    {
                        members.Add(new SOMemberPersistence(
                            memberName,
                            property.PropertyName,
                            SOPersistenceState.Blocked,
                            "Asset references are never written to a save.",
                            "Mark it [JsonIgnore] to make the intent explicit."));
                        continue;
                    }

                    bool written = property.Readable;
                    bool restorable = property.Writable || IsPopulatableInPlace(property);

                    if (written && restorable == false)
                    {
                        members.Add(new SOMemberPersistence(
                            memberName,
                            property.PropertyName,
                            SOPersistenceState.Mismatch,
                            "Written to the save but never read back: the setter is not reachable.",
                            "Add [JsonProperty] to the property to expose its private setter, or [JsonIgnore] on both the property and the field to exclude it."));
                        continue;
                    }

                    if (written == false)
                    {
                        members.Add(new SOMemberPersistence(
                            memberName,
                            property.PropertyName,
                            SOPersistenceState.Config,
                            "Not readable, so nothing is written to the save.",
                            string.Empty));
                        continue;
                    }

                    members.Add(new SOMemberPersistence(
                        memberName,
                        property.PropertyName,
                        SOPersistenceState.Saved,
                        "Written to and restored from the save.",
                        string.Empty));
                }
            }

            FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            for (int i = 0; i < fields.Length; i++)
            {
                if (IsInfrastructure(fields[i].DeclaringType))
                {
                    continue;
                }

                string memberName = NormalizeMemberName(fields[i].Name);

                if (covered.Contains(memberName))
                {
                    continue;
                }

                covered.Add(memberName);

                if (fields[i].GetCustomAttribute<UnityEngine.SerializeField>() == null && fields[i].IsPublic == false)
                {
                    continue;
                }

                if (UnityObjectResolver.ContainsReference(fields[i].FieldType))
                {
                    members.Add(new SOMemberPersistence(
                        memberName,
                        string.Empty,
                        SOPersistenceState.Blocked,
                        "Asset references are never written to a save.",
                        string.Empty));
                    continue;
                }

                members.Add(new SOMemberPersistence(
                    memberName,
                    string.Empty,
                    SOPersistenceState.Config,
                    "Invisible to the save: it ships with the build and always comes from the asset.",
                    string.Empty));
            }

            return new SOPersistenceReport(type, members);
        }

        private static bool IsInfrastructure(Type declaringType)
        {
            if (declaringType == null)
            {
                return true;
            }

            if (declaringType == typeof(UnityEngine.Object) || declaringType == typeof(UnityEngine.ScriptableObject))
            {
                return true;
            }

            if (declaringType.IsGenericType && declaringType.GetGenericTypeDefinition() == typeof(SOLoader<>))
            {
                return true;
            }

            return false;
        }

        private static bool IsPopulatableInPlace(JsonProperty property)
        {
            if (property.ObjectCreationHandling == ObjectCreationHandling.Replace)
            {
                return false;
            }

            if (property.PropertyType == null || property.PropertyType == typeof(string))
            {
                return false;
            }

            if (property.PropertyType.IsValueType)
            {
                return false;
            }

            JsonContract nested = SOLoaderJsonUtility.Resolver.ResolveContract(property.PropertyType);
            return nested is JsonObjectContract;
        }
    }
}
#endif
