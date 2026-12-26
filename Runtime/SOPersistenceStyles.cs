#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public static class SOPersistenceStyles
    {
        private static GUIStyle quiet;
        private static GUIStyle loud;

        public static readonly Color savedColor = new Color(0.24f, 0.62f, 0.36f);
        public static readonly Color configColor = new Color(0.38f, 0.40f, 0.44f);
        public static readonly Color blockedColor = new Color(0.33f, 0.45f, 0.58f);
        public static readonly Color mismatchColor = new Color(0.72f, 0.22f, 0.20f);
        public static readonly Color disabledColor = new Color(0.32f, 0.32f, 0.34f);

        private static bool IsDark => EditorGUIUtility.isProSkin;

        private static Color ChipBackground => IsDark
            ? new Color(0.24f, 0.24f, 0.26f)
            : new Color(0.84f, 0.84f, 0.86f);

        public static GUIStyle Quiet
        {
            get
            {
                if (quiet == null)
                {
                    quiet = new GUIStyle(GUI.skin.label)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontSize = 9,
                        fontStyle = FontStyle.Normal,
                        padding = new RectOffset(0, 0, 0, 0),
                        margin = new RectOffset(0, 0, 0, 0),
                        richText = false
                    };
                }

                return quiet;
            }
        }

        public static GUIStyle Loud
        {
            get
            {
                if (loud == null)
                {
                    loud = new GUIStyle(Quiet)
                    {
                        fontStyle = FontStyle.Bold
                    };
                    loud.normal.textColor = Color.white;
                }

                return loud;
            }
        }

        public static GUIStyle Pill => Quiet;

        public static Color TextColorFor(SOPersistenceState state, bool savingEnabled)
        {
            if (savingEnabled == false)
            {
                return IsDark ? new Color(0.46f, 0.46f, 0.49f) : new Color(0.45f, 0.45f, 0.48f);
            }

            switch (state)
            {
                case SOPersistenceState.Saved:
                    return IsDark ? new Color(0.45f, 0.75f, 0.52f) : new Color(0.16f, 0.45f, 0.24f);
                case SOPersistenceState.Blocked:
                    return IsDark ? new Color(0.48f, 0.66f, 0.85f) : new Color(0.16f, 0.36f, 0.60f);
                case SOPersistenceState.Mismatch:
                    return Color.white;
                default:
                    return IsDark ? new Color(0.56f, 0.57f, 0.61f) : new Color(0.38f, 0.39f, 0.42f);
            }
        }

        public static Color ColorFor(SOPersistenceState state, bool savingEnabled)
        {
            if (savingEnabled == false)
            {
                return disabledColor;
            }

            switch (state)
            {
                case SOPersistenceState.Saved:
                    return savedColor;
                case SOPersistenceState.Blocked:
                    return blockedColor;
                case SOPersistenceState.Mismatch:
                    return mismatchColor;
                default:
                    return configColor;
            }
        }

        public static string LabelFor(SOPersistenceState state, bool savingEnabled)
        {
            if (savingEnabled == false)
            {
                return "off";
            }

            switch (state)
            {
                case SOPersistenceState.Saved:
                    return "saved";
                case SOPersistenceState.Blocked:
                    return "asset";
                case SOPersistenceState.Mismatch:
                    return "FIX ME";
                default:
                    return "config";
            }
        }

        public static string TooltipFor(SOMemberPersistence member, bool savingEnabled)
        {
            if (savingEnabled == false)
            {
                return $"{member.MemberName}: Enable Saving is off for this asset, so nothing is persisted.";
            }

            if (string.IsNullOrEmpty(member.Fix))
            {
                return $"{member.MemberName}: {member.Reason}";
            }

            return $"{member.MemberName}: {member.Reason}\n\nFix: {member.Fix}";
        }

        private static readonly string[] allLabels = { "saved", "config", "asset", "off", "FIX ME" };
        private static float chipWidth;

        public static float ChipWidth(string text)
        {
            if (chipWidth <= 0.0f)
            {
                float widest = 0.0f;

                for (int i = 0; i < allLabels.Length; i++)
                {
                    widest = Mathf.Max(widest, Loud.CalcSize(new GUIContent(allLabels[i])).x);
                }

                chipWidth = widest + 12.0f;
            }

            return chipWidth;
        }

        public static void DrawChip(Rect rect, SOPersistenceState state, bool savingEnabled, string text, string tooltip)
        {
            bool isLoud = savingEnabled && state == SOPersistenceState.Mismatch;

            EditorGUI.DrawRect(rect, isLoud ? mismatchColor : ChipBackground);

            GUIStyle style = isLoud ? Loud : Quiet;
            Color previous = style.normal.textColor;
            style.normal.textColor = TextColorFor(state, savingEnabled);
            GUI.Label(rect, text, style);
            style.normal.textColor = previous;

            GUI.Label(rect, new GUIContent(string.Empty, tooltip));
        }

        public static void DrawPill(Rect rect, string text, Color color, string tooltip)
        {
            EditorGUI.DrawRect(rect, color);
            Color previous = Loud.normal.textColor;
            Loud.normal.textColor = Color.white;
            GUI.Label(rect, text, Loud);
            Loud.normal.textColor = previous;
            GUI.Label(rect, new GUIContent(string.Empty, tooltip));
        }
    }
}
#endif
