using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.UnityLinker;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public sealed class SOLoaderLinker : IUnityLinkerProcessor
    {
        public int callbackOrder => 0;

        public string GenerateAdditionalLinkXmlFile(BuildReport report, UnityLinkerBuildPipelineData data)
        {
            return SOLinkXml.Generate();
        }
    }

    public static class SOLinkXml
    {
        [MenuItem("Tools/ProjectLibrary/ScriptableObject/Update Link XML", priority = 4)]
        public static void UpdateLinkFile()
        {
            Debug.Log("[SOLoader] Generated linker entries at " + Generate());
        }

        internal static string Generate()
        {
            XElement root = new XElement("linker");
            foreach (IGrouping<string, Type> group in RequiredTypes().GroupBy(type => type.Assembly.GetName().Name))
            {
                XElement assembly = new XElement("assembly", new XAttribute("fullname", group.Key), new XAttribute("ignoreIfMissing", "1"));
                foreach (Type type in group)
                {
                    assembly.Add(new XElement("type", new XAttribute("fullname", type.FullName.Replace('+', '/')),
                        new XAttribute("preserve", "all")));
                }

                root.Add(assembly);
            }

            string path = Path.GetFullPath("Library/SOLoader/link.xml");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            new XDocument(root).Save(path);
            return path;
        }

        public static List<string> RequiredNamespaces()
        {
            return RequiredTypes().Select(type => type.Namespace ?? "(global)").Distinct()
                .OrderBy(name => name, StringComparer.Ordinal).ToList();
        }

        private static IEnumerable<Type> RequiredTypes()
        {
            HashSet<string> assemblies = SOCreator.PlayerAssemblies();
            HashSet<Type> result = new HashSet<Type>();
            foreach (Type type in SOCreator.LoaderTypes())
            {
                Collect(type, assemblies, result);
            }

            return result.OrderBy(type => type.Assembly.GetName().Name, StringComparer.Ordinal)
                .ThenBy(type => type.FullName, StringComparer.Ordinal);
        }

        private static void Collect(Type type, HashSet<string> assemblies, HashSet<Type> seen)
        {
            if (type == null || type.IsGenericParameter || type.IsPrimitive || type == typeof(string))
            {
                return;
            }

            if (type.IsArray)
            {
                Collect(type.GetElementType(), assemblies, seen);
                return;
            }

            if (type.IsGenericType)
            {
                foreach (Type argument in type.GetGenericArguments())
                {
                    Collect(argument, assemblies, seen);
                }

                type = type.GetGenericTypeDefinition();
            }

            if (assemblies.Contains(type.Assembly.GetName().Name) == false || seen.Add(type) == false)
            {
                return;
            }

            if (type.IsEnum || typeof(Delegate).IsAssignableFrom(type))
            {
                return;
            }

            Collect(type.BaseType, assemblies, seen);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (FieldInfo field in type.GetFields(flags))
            {
                if (field.IsPublic || field.IsDefined(typeof(SerializeField)) || field.IsDefined(typeof(JsonPropertyAttribute)))
                {
                    Collect(field.FieldType, assemblies, seen);
                }
            }

            foreach (PropertyInfo property in type.GetProperties(flags))
            {
                if (property.IsDefined(typeof(JsonIgnoreAttribute)) == false &&
                    (property.GetGetMethod() != null || property.IsDefined(typeof(JsonPropertyAttribute))))
                {
                    Collect(property.PropertyType, assemblies, seen);
                }
            }
        }
    }
}
