using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public static class SOCreator
    {
        [MenuItem("Tools/ProjectLibrary/ScriptableObject/CreateSOs", priority = 1)]
        public static void Create()
        {
            int created = 0;
            foreach (Type type in LoaderTypes())
            {
                if (Create(type))
                {
                    created++;
                }
            }

            Debug.Log($"[SOLoader] Created {created} loader asset(s). Existing assets and reserves were kept.");
        }

        public static bool Create(Type type)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || type == null || type.IsAbstract ||
                type.ContainsGenericParameters || typeof(ScriptableObject).IsAssignableFrom(type) == false ||
                typeof(ISOLoaderState).IsAssignableFrom(type) == false)
            {
                throw new ArgumentException("Choose a concrete SOLoader type in Edit Mode.");
            }

            string folder = "Assets/Resources/" + SOProps.folderName;
            string path = folder + "/" + type.FullName + ".asset";
            UnityEngine.Object existing = Resources.Load(SOProps.AssetResourcePath(type.FullName), type);
            if (existing != null)
            {
                return false;
            }

            if (File.Exists(path) || AssetDatabase.LoadMainAssetAtPath(path) != null)
            {
                throw new IOException("The loader path already contains a different asset. " + path);
            }

            if (AssetDatabase.IsValidFolder("Assets/Resources") == false)
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }

            if (AssetDatabase.IsValidFolder(folder) == false)
            {
                AssetDatabase.CreateFolder("Assets/Resources", SOProps.folderName);
            }

            ScriptableObject asset = ScriptableObject.CreateInstance(type);
            AssetDatabase.CreateAsset(asset, path);
            if (AssetDatabase.Contains(asset) == false)
            {
                UnityEngine.Object.DestroyImmediate(asset);
                throw new IOException("Could not create " + path);
            }

            ISOLoaderState loader = (ISOLoaderState)asset;
            if (loader.Savable && File.Exists(SOProps.ReserveFilePath(type.FullName)) == false)
            {
                loader.SaveReserveData();
            }

            return true;
        }

        public static List<Type> LoaderTypes()
        {
            HashSet<string> assemblies = PlayerAssemblies();
            return TypeCache.GetTypesDerivedFrom<ISOLoaderState>()
                .Where(type => type.IsAbstract == false && type.ContainsGenericParameters == false &&
                    typeof(ScriptableObject).IsAssignableFrom(type) && assemblies.Contains(type.Assembly.GetName().Name))
                .OrderBy(type => type.FullName, StringComparer.Ordinal).ToList();
        }

        internal static HashSet<string> PlayerAssemblies()
        {
            return new HashSet<string>(CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies)
                .Select(assembly => assembly.name), StringComparer.Ordinal);
        }
    }
}
