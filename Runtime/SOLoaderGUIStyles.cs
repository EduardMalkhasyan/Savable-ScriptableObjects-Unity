#if UNITY_EDITOR && ODIN_INSPECTOR
using UnityEditor;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public static class SOLoaderGUIStyles
    {
        private static GUIStyle savedDataJson;
        private static bool builtForProSkin;

        public static GUIStyle SavedDataJson
        {
            get
            {
                Validate();

                if (savedDataJson == null)
                {
                    savedDataJson = new GUIStyle(EditorStyles.textArea)
                    {
                        alignment = TextAnchor.UpperLeft,
                        padding = new RectOffset(8, 8, 6, 6),
                        wordWrap = true
                    };
                }

                return savedDataJson;
            }
        }

        private static void Validate()
        {
            bool isProSkin = EditorGUIUtility.isProSkin;
            bool skinChanged = builtForProSkin != isProSkin;
            bool backgroundLost = savedDataJson != null &&
                                  savedDataJson.normal.background == null &&
                                  EditorStyles.textArea.normal.background != null;

            if (skinChanged || backgroundLost)
            {
                savedDataJson = null;
                builtForProSkin = isProSkin;
            }
        }
    }
}
#endif
