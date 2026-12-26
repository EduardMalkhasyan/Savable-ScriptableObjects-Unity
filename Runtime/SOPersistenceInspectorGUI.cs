#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public static class SOPersistenceInspectorGUI
    {
        private const float pillWidth = 54.0f;
        private const float rowHeight = 18.0f;

        private static readonly HashSet<Type> expanded = new HashSet<Type>();

        public static void Draw(ScriptableObject asset)
        {
            if (asset == null)
            {
                return;
            }

            ISOLoaderState loader = asset as ISOLoaderState;

            if (loader == null)
            {
                return;
            }

            SOPersistenceReport report = SOPersistenceModel.Get(asset.GetType());

            if (report == null)
            {
                return;
            }

            DrawSummary(report, loader);
            DrawMismatches(report, loader);
            DrawMap(report, loader);
        }

        private static void DrawSummary(SOPersistenceReport report, ISOLoaderState loader)
        {
            if (loader.Savable == false)
            {
                EditorGUILayout.HelpBox(
                    $"Saving is off for this asset. All {report.Members.Count} members ship with the build and always come from the asset.",
                    MessageType.None);
                return;
            }

            string autoSaveNote = loader.AutoSave
                ? "Auto Save is on: changes are written at the end of the frame."
                : "Auto Save is off: call SaveData() after you change a value.";

            EditorGUILayout.HelpBox(
                $"{report.SavedCount} of {report.Members.Count} members are persisted. {autoSaveNote}",
                report.MismatchCount > 0 ? MessageType.Warning : MessageType.Info);
        }

        private static void DrawMismatches(SOPersistenceReport report, ISOLoaderState loader)
        {
            if (report.MismatchCount == 0 || loader.Savable == false)
            {
                return;
            }

            StringBuilder builder = new StringBuilder();
            builder.Append($"{report.MismatchCount} member(s) are written to the save but can never be read back:");

            for (int i = 0; i < report.Members.Count; i++)
            {
                if (report.Members[i].State != SOPersistenceState.Mismatch)
                {
                    continue;
                }

                builder.AppendLine();
                builder.Append($"- {report.Members[i].MemberName}: {report.Members[i].Fix}");
            }

            EditorGUILayout.HelpBox(builder.ToString(), MessageType.Error);
        }

        private static void DrawMap(SOPersistenceReport report, ISOLoaderState loader)
        {
            bool isExpanded = expanded.Contains(report.Type);
            bool next = EditorGUILayout.Foldout(isExpanded, $"Persistence Map ({report.Members.Count})", true);

            if (next != isExpanded)
            {
                if (next)
                {
                    expanded.Add(report.Type);
                }
                else
                {
                    expanded.Remove(report.Type);
                }
            }

            if (next == false)
            {
                return;
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if (report.Members.Count == 0)
                {
                    EditorGUILayout.LabelField("This asset has no inspectable members.");
                    return;
                }

                for (int i = 0; i < report.Members.Count; i++)
                {
                    DrawMapRow(report.Members[i], loader.Savable);
                }
            }
        }

        private static void DrawMapRow(SOMemberPersistence member, bool savingEnabled)
        {
            Rect row = GUILayoutUtility.GetRect(1.0f, rowHeight, GUILayout.ExpandWidth(true));

            Rect pill = new Rect(row.x, row.y + 2.0f, pillWidth, rowHeight - 4.0f);
            Rect name = new Rect(row.x + pillWidth + 6.0f, row.y, row.width - pillWidth - 6.0f, row.height);

            SOPersistenceStyles.DrawChip(
                pill,
                member.State,
                savingEnabled,
                SOPersistenceStyles.LabelFor(member.State, savingEnabled),
                SOPersistenceStyles.TooltipFor(member, savingEnabled));

            EditorGUI.LabelField(name, new GUIContent(member.MemberName, SOPersistenceStyles.TooltipFor(member, savingEnabled)));
        }
    }
}
#endif
