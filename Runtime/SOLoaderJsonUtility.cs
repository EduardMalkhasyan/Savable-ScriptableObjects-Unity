using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using System.Collections.Generic;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public static class SOLoaderJsonUtility
    {
        private static readonly UnityObjectResolver resolver = new UnityObjectResolver();
        private static readonly JsonSerializerSettings writeSettings = BuildSettings(Formatting.None, tolerant: false);
        private static readonly JsonSerializerSettings prettyWriteSettings = BuildSettings(Formatting.Indented, tolerant: false);
        private static readonly JsonSerializerSettings readSettings = BuildSettings(Formatting.None, tolerant: true);

        public static IContractResolver Resolver => resolver;

        private static JsonSerializerSettings BuildSettings(Formatting formatting, bool tolerant)
        {
            JsonSerializerSettings settings = new JsonSerializerSettings
            {
                Formatting = formatting,
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore,
                ObjectCreationHandling = ObjectCreationHandling.Auto,
                ContractResolver = resolver,
                Converters = BuildConverters()
            };

            if (tolerant)
            {
                settings.Error = SkipBrokenMember;
            }

            return settings;
        }

        private static void SkipBrokenMember(object sender, Newtonsoft.Json.Serialization.ErrorEventArgs args)
        {
            if (args.CurrentObject == null || args.CurrentObject != args.ErrorContext.OriginalObject)
            {
                return;
            }

            string path = string.IsNullOrEmpty(args.ErrorContext.Path) ? "<root>" : args.ErrorContext.Path;
            Debug.LogWarning($"[SOLoader] Skipped saved value at '{path}': {args.ErrorContext.Error.Message}");
            args.ErrorContext.Handled = true;
        }

        private static List<JsonConverter> BuildConverters()
        {
            return new List<JsonConverter>
            {
                new Vector2Converter(),
                new Vector2IntConverter(),
                new Vector3Converter(),
                new Vector3IntConverter(),
                new Vector4Converter(),
                new ColorConverter(),
                new Color32Converter(),
                new QuaternionConverter(),
                new RectConverter(),
                new RectIntConverter(),
                new BoundsConverter(),
                new BoundsIntConverter(),
                new LayerMaskConverter(),
                new GradientConverter()
            };
        }

        public static string ToJson(object obj, bool prettyPrint = false)
        {
            if (obj == null)
            {
                return string.Empty;
            }

            try
            {
                return JsonConvert.SerializeObject(obj, prettyPrint ? prettyWriteSettings : writeSettings);
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[SOLoader] Failed to serialize {obj.GetType().FullName}: {exception.Message}");
                return string.Empty;
            }
        }

        public static bool TryPopulate(string json, object target)
        {
            if (target == null || string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            try
            {
                JsonConvert.PopulateObject(json, target, readSettings);
                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"[SOLoader] Failed to apply JSON to {target.GetType().FullName}: {exception.Message}");
                return false;
            }
        }

        public static bool TryParse(string json, out JObject parsed)
        {
            parsed = null;

            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            try
            {
                parsed = JObject.Parse(json);
                return true;
            }
            catch (System.Exception)
            {
                return false;
            }
        }

        public static void FromJsonOverwrite(string json, object obj)
        {
            TryPopulate(json, obj);
        }
    }
}
