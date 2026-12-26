namespace Project.Tools.SOHelp
{
    public static class SOProps
    {
        public static readonly string folderName = "SOLoaderHub";
        public static readonly string reserveSuffix = "_Reserve";
        public static readonly string prefsPrefix = "SOLoader_";
        public static readonly string schemaKey = "__schema";

        public static string AssetResourcePath(string typeFullName)
        {
            return $"{folderName}/{typeFullName}";
        }

        public static string ReserveResourcePath(string typeFullName)
        {
            return $"{folderName}/{typeFullName}{reserveSuffix}";
        }

        public static string ReserveFilePath(string typeFullName)
        {
            return $"{UnityEngine.Application.dataPath}/Resources/{folderName}/{typeFullName}{reserveSuffix}.json";
        }

        public static string PrefsKey(string typeFullName)
        {
            return $"{prefsPrefix}{typeFullName}";
        }
    }
}
