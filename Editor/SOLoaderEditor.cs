using System.IO;
using UnityEditor;
using UnityEngine;

namespace Project.Tools.SOHelp
{
#if !ODIN_INSPECTOR
    [CustomEditor(typeof(SOLoader<>), true)]
    public class SOLoaderEditor : Editor
    {
        private SerializedProperty savableProperty;
        private SerializedProperty autoSaveProperty;
        private SerializedProperty debugProperty;

        private const string savableFieldName = "savable";
        private const string autoSaveFieldName = "autoSave";
        private const string debugFieldName = "debug";
        private const string scriptFieldName = "m_Script";

        private bool showControlGroup = true;
        private bool showSavedJsonGroup;
        private bool showReserveGroup;
        private float savedJsonViewWidth;

        private GUIStyle foldoutStyle;
        private GUIStyle buttonStyle;
        private GUIStyle boxStyle;
        private GUIStyle jsonStyle;
        private GUIStyle sectionLabelStyle;

        private static readonly Color saveButtonColor = new Color(0.35f, 0.70f, 1.0f);
        private static readonly Color resetButtonColor = new Color(1.0f, 0.45f, 0.40f);
        private static readonly Color reserveButtonColor = new Color(1.0f, 0.70f, 0.25f);
        private static readonly Color utilityButtonColor = new Color(0.45f, 0.75f, 1.0f);

        protected void OnEnable()
        {
            savableProperty = serializedObject.FindProperty(savableFieldName);
            autoSaveProperty = serializedObject.FindProperty(autoSaveFieldName);
            debugProperty = serializedObject.FindProperty(debugFieldName);
        }

        public override void OnInspectorGUI()
        {
            InitializeStyles();
            serializedObject.Update();

            DrawScriptReference();
            SOPersistenceInspectorGUI.Draw((ScriptableObject)target);

            showControlGroup = EditorGUILayout.BeginFoldoutHeaderGroup(
                showControlGroup,
                new GUIContent("Control", "Saving, reset, and protected reserve-data controls."));

            if (showControlGroup)
            {
                DrawControlGroup();
            }

            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space(8);
            DrawInheritedClassFields();

            serializedObject.ApplyModifiedProperties();
        }

        private void InitializeStyles()
        {
            if (foldoutStyle == null)
            {
                foldoutStyle = new GUIStyle(EditorStyles.foldout)
                {
                    fontStyle = FontStyle.Bold,
                    fontSize = 12,
                    padding = new RectOffset(15, 0, 3, 3)
                };
            }

            if (buttonStyle == null)
            {
                buttonStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    fixedHeight = 30,
                    padding = new RectOffset(10, 10, 5, 5)
                };
            }

            if (boxStyle == null)
            {
                boxStyle = new GUIStyle(GUI.skin.box)
                {
                    padding = new RectOffset(10, 10, 10, 10),
                    margin = new RectOffset(5, 5, 5, 5)
                };
            }

            if (sectionLabelStyle == null)
            {
                sectionLabelStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 11,
                    margin = new RectOffset(2, 0, 2, 4)
                };
            }

            if (jsonStyle == null)
            {
                jsonStyle = new GUIStyle(EditorStyles.textArea)
                {
                    alignment = TextAnchor.UpperLeft,
                    padding = new RectOffset(8, 8, 6, 6),
                    wordWrap = true
                };
            }
        }

        private void DrawControlGroup()
        {
            using (new EditorGUILayout.VerticalScope(boxStyle))
            {
                EditorGUILayout.PropertyField(
                    savableProperty,
                    new GUIContent("Enable Saving", "Allow this settings asset to persist data in PlayerPrefs."));

                if (savableProperty.boolValue == false)
                {
                    EditorGUILayout.HelpBox("Persistence is disabled for this asset.", MessageType.Info);
                    return;
                }

                EditorGUILayout.PropertyField(
                    autoSaveProperty,
                    new GUIContent("Auto Save", "Queue changed values for saving at the end of the frame when Value is accessed."));
                EditorGUILayout.PropertyField(
                    debugProperty,
                    new GUIContent("Debug Logs", "Log save, load, reset, and reserve operations to the Console."));

                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("Saved Data", sectionLabelStyle);
                DrawSavedDataActions();

                DrawSavedDataPreview();

                EditorGUILayout.Space(8);
                showReserveGroup = EditorGUILayout.Foldout(
                    showReserveGroup,
                    new GUIContent("Reserve Data (Protected)", "Packaged fallback data used when no saved data exists."),
                    true,
                    foldoutStyle);

                if (showReserveGroup)
                {
                    DrawReserveDataAction();
                }
            }
        }

        private void DrawSavedDataActions()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (DrawColoredButton(
                        new GUIContent("Save Current Data", "Write the current inspector values to this asset's PlayerPrefs key."),
                        saveButtonColor))
                {
                    ((ISOLoaderState)target).ManualSaveData();
                    Repaint();
                }

                if (DrawColoredButton(
                        new GUIContent("Reset Saved Data", "Delete this asset's PlayerPrefs entry and restore its reserve values."),
                        resetButtonColor))
                {
                    ((ISOLoaderState)target).ManualDeleteData();
                    EditorUtility.SetDirty(target);
                    Repaint();
                }
            }
        }

        private void DrawSavedDataPreview()
        {
            EditorGUILayout.Space(8);
            showSavedJsonGroup = EditorGUILayout.Foldout(
                showSavedJsonGroup,
                new GUIContent("Saved JSON Preview", "Inspect the live PlayerPrefs JSON stored for this asset."),
                true,
                foldoutStyle);

            if (showSavedJsonGroup == false)
            {
                return;
            }

            string prefsKey = GetPrefsKey();
            bool hasSavedData = PlayerPrefs.HasKey(prefsKey);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                string status = hasSavedData
                    ? "Saved PlayerPrefs data is available."
                    : "No saved PlayerPrefs data exists yet. Use Save Current Data to create it.";
                EditorGUILayout.HelpBox(status, MessageType.Info);

                EditorGUILayout.LabelField("PlayerPrefs Key", sectionLabelStyle);
                EditorGUILayout.SelectableLabel(
                    prefsKey,
                    EditorStyles.textField,
                    GUILayout.Height(EditorGUIUtility.singleLineHeight));

                if (hasSavedData == false)
                {
                    return;
                }

                string savedJson = SOReserveValidator.Prettify(PlayerPrefs.GetString(prefsKey));

                EditorGUILayout.LabelField("Saved JSON", sectionLabelStyle);

                Rect widthProbe = GUILayoutUtility.GetRect(1.0f, 0.0f, GUILayout.ExpandWidth(true));

                if (Event.current.type == EventType.Repaint)
                {
                    savedJsonViewWidth = widthProbe.width;
                }

                float jsonWidth = savedJsonViewWidth > 1.0f
                    ? savedJsonViewWidth
                    : Mathf.Max(100.0f, EditorGUIUtility.currentViewWidth - 40.0f);
                float jsonHeight = jsonStyle.CalcHeight(new GUIContent(savedJson), jsonWidth);

                EditorGUILayout.SelectableLabel(
                    savedJson,
                    jsonStyle,
                    GUILayout.Height(jsonHeight),
                    GUILayout.ExpandWidth(true));

                if (DrawColoredButton(
                        new GUIContent("Copy Saved JSON", "Copy the complete saved PlayerPrefs JSON to the clipboard."),
                        utilityButtonColor))
                {
                    GUIUtility.systemCopyBuffer = savedJson;
                }
            }
        }

        private void DrawReserveDataAction()
        {
            string reservePath = GetReserveFullPath();
            bool hasReserveData = File.Exists(reservePath);
            bool isStale = SOReserveValidator.IsStale((ScriptableObject)target);

            if (isStale)
            {
                EditorGUILayout.HelpBox(SOReserveValidator.Describe((ScriptableObject)target), MessageType.Error);
            }
            else
            {
                string status = hasReserveData
                    ? "Reserve is in sync. It is the packaged fallback applied on top of the asset defaults."
                    : "No reserve file exists yet. Update Reserve Data will create the packaged fallback JSON.";

                EditorGUILayout.HelpBox(status, MessageType.Warning);
            }

            using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                if (DrawColoredButton(
                        new GUIContent("Update Reserve Data", "Overwrite the packaged reserve JSON with the current inspector values."),
                        reserveButtonColor))
                {
                    bool shouldSave = EditorUtility.DisplayDialog(
                        "Update Reserve Data?",
                        $"This overwrites the packaged fallback for {target.GetType().Name} with the current inspector values. Use this only when the new defaults are ready.",
                        "Update Reserve",
                        "Cancel");

                    if (shouldSave)
                    {
                        ((ISOLoaderState)target).SaveReserveData();
                        SOReserveValidator.Invalidate();
                        Repaint();
                    }
                }
            }

            if (hasReserveData)
            {
                if (DrawColoredButton(
                        new GUIContent("Select Reserve File", "Select and ping the exact reserve JSON asset in the Project window."),
                        utilityButtonColor))
                {
                    reservePath.SelectReserveFile();
                }
            }

            if (EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Reserve data cannot be updated in Play Mode.", MessageType.Info);
            }
        }

        private bool DrawColoredButton(GUIContent content, Color color)
        {
            Color previousColor = GUI.backgroundColor;
            GUI.backgroundColor = color;
            bool clicked = GUILayout.Button(content, buttonStyle);
            GUI.backgroundColor = previousColor;
            return clicked;
        }

        private string GetPrefsKey()
        {
            return SOProps.PrefsKey(target.GetType().FullName);
        }

        private string GetReserveFullPath()
        {
            return SOProps.ReserveFilePath(target.GetType().FullName);
        }

        private void DrawScriptReference()
        {
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField("Script", MonoScript.FromScriptableObject((ScriptableObject)target), typeof(MonoScript), false);
            }
            EditorGUILayout.Space(10);
        }

        private void DrawInheritedClassFields()
        {
            SerializedProperty property = serializedObject.GetIterator();
            bool enterChildren = true;

            while (property.NextVisible(enterChildren))
            {
                if (property.name == scriptFieldName ||
                    property.name == savableFieldName ||
                    property.name == autoSaveFieldName ||
                    property.name == debugFieldName)
                {
                    continue;
                }

                EditorGUILayout.PropertyField(property, true);
                enterChildren = false;
            }
        }
    }
#endif
}
