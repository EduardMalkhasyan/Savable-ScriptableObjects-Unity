using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public class SOLoaderBuildValidator : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        private int failures;

        public void OnPreprocessBuild(BuildReport report)
        {
            failures = 0;
            SOReserveValidator.Invalidate();
            SOPersistenceModel.Invalidate();
            ValidateAssets();

            if (failures == 0)
            {
                return;
            }

#if SOLOADER_STRICT_BUILDS
            if (report != null && (report.summary.options & BuildOptions.Development) == 0)
            {
                throw new BuildFailedException("[SOLoader] Resolve the listed persistence warnings before shipping.");
            }
#endif
        }

        private void ValidateAssets()
        {
            List<string> problems = new List<string>();
            Object[] assets = Resources.LoadAll(SOProps.folderName, typeof(ScriptableObject));

            foreach (System.Type type in SOCreator.LoaderTypes())
            {
                if (Resources.Load(SOProps.AssetResourcePath(type.FullName), type) == null)
                {
                    problems.Add($"- Missing {type.FullName}. Run CreateSOs.");
                }
            }

            for (int i = 0; i < assets.Length; i++)
            {
                ScriptableObject asset = assets[i] as ScriptableObject;

                if (asset == null)
                {
                    continue;
                }

                ISOLoaderState loader = asset as ISOLoaderState;

                if (loader == null || loader.Savable == false)
                {
                    continue;
                }

                Inspect(asset, loader, problems);
            }

            if (problems.Count == 0)
            {
                return;
            }

            StringBuilder builder = new StringBuilder();
            builder.Append($"[SOLoader] {problems.Count} persistence problem(s) before build. Saved data will not match the shipped defaults:");

            for (int i = 0; i < problems.Count; i++)
            {
                builder.AppendLine();
                builder.Append(problems[i]);
            }

            builder.AppendLine();
            builder.Append("Open Tools/ProjectLibrary/ScriptableObject/SO System Status to fix them.");
            Debug.LogWarning(builder.ToString());
            failures++;
        }

        private static void Inspect(ScriptableObject asset, ISOLoaderState loader, List<string> problems)
        {
            SOReserveStatus reserve = SOReserveValidator.Get(asset);

            if (reserve != null && reserve.HasReserve == false)
            {
                problems.Add($"- {loader.TypeFullName}: no reserve file — press Update Reserve Data on the asset.");
            }

            if (reserve != null && reserve.IsStale && reserve.MissingKeys.Count > 0)
            {
                problems.Add($"- {loader.TypeFullName}: {reserve.MissingKeys.Count} persisted member(s) missing from the reserve — {string.Join(", ", reserve.MissingKeys)}. Press Update Reserve Data on the asset.");
            }

            if (reserve != null && reserve.IsStale && reserve.ObsoleteKeys.Count > 0)
            {
                problems.Add($"- {loader.TypeFullName}: reserve holds {reserve.ObsoleteKeys.Count} key(s) the asset no longer has — {string.Join(", ", reserve.ObsoleteKeys)}. Press Update Reserve Data on the asset.");
            }

            SOPersistenceReport persistence = SOPersistenceModel.Get(asset.GetType());

            if (persistence != null && persistence.MismatchCount > 0)
            {
                problems.Add($"- {loader.TypeFullName}: {persistence.MismatchCount} member(s) are written to the save but can never be read back — open the asset and read the Persistence Map.");
            }
        }
    }
}
