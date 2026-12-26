using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections;
using System.Reflection;

namespace Project.Tools.SOHelp
{
    public class UnityObjectResolver : DefaultContractResolver
    {
        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
        {
            JsonProperty property = base.CreateProperty(member, memberSerialization);
            if (member.DeclaringType == typeof(UnityEngine.Object) || member.DeclaringType == typeof(UnityEngine.ScriptableObject))
            {
                property.Ignored = true;
                return property;
            }

            if (ContainsReference(property.PropertyType))
            {
                property.ShouldSerialize = value => false;
                property.ShouldDeserialize = value => false;
                property.Writable = false;
                return property;
            }

            Type type = property.PropertyType;
            if (type.IsArray || typeof(IList).IsAssignableFrom(type) || typeof(IDictionary).IsAssignableFrom(type))
            {
                property.ObjectCreationHandling = ObjectCreationHandling.Replace;
                if (property.Readable && property.Writable && property.Ignored == false)
                {
                    property.ValueProvider = new CollectionProvider(property.ValueProvider);
                }
            }

            return property;
        }

        internal static bool ContainsReference(Type type)
        {
            if (type.IsArray)
            {
                return ContainsReference(type.GetElementType());
            }

            if (type.IsGenericType && typeof(IEnumerable).IsAssignableFrom(type))
            {
                foreach (Type item in type.GetGenericArguments())
                {
                    if (ContainsReference(item))
                    {
                        return true;
                    }
                }
            }

            return typeof(UnityEngine.Object).IsAssignableFrom(type);
        }

        private sealed class CollectionProvider : IValueProvider
        {
            private readonly IValueProvider provider;

            internal CollectionProvider(IValueProvider provider)
            {
                this.provider = provider;
            }

            public object GetValue(object target)
            {
                return provider.GetValue(target);
            }

            public void SetValue(object target, object value)
            {
                object previous = provider.GetValue(target);
                if (previous is IList before && value is IList after)
                {
                    int count = Math.Min(before.Count, after.Count);
                    for (int i = 0; i < count; i++)
                    {
                        KeepConfig(before[i], after[i]);
                    }
                }
                else if (previous is IDictionary originals && value is IDictionary replacements)
                {
                    foreach (DictionaryEntry item in replacements)
                    {
                        if (originals.Contains(item.Key))
                        {
                            KeepConfig(originals[item.Key], item.Value);
                        }
                    }
                }

                provider.SetValue(target, value);
            }

            private static void KeepConfig(object original, object replacement)
            {
                if (original == null || replacement == null || original.GetType() != replacement.GetType())
                {
                    return;
                }

                Type type = original.GetType();
                if (type.IsValueType || type == typeof(string) || original is IEnumerable)
                {
                    return;
                }

                for (Type current = type; current != null && current != typeof(object); current = current.BaseType)
                {
                    const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                    foreach (FieldInfo field in current.GetFields(flags))
                    {
                        if (field.IsInitOnly || field.IsStatic)
                        {
                            continue;
                        }

                        if (field.IsDefined(typeof(JsonIgnoreAttribute)) || ContainsReference(field.FieldType))
                        {
                            field.SetValue(replacement, field.GetValue(original));
                        }
                    }
                }
            }
        }
    }
}
