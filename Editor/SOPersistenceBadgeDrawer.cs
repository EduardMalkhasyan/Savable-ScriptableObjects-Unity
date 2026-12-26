#if ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
using System;
using System.Collections;
using UnityEditor;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public static class SOPersistenceBadgeContext
    {
        private const float pillHeight = 13.0f;
        private const float pillInset = 6.0f;
        private const float minimumLabelRoom = 30.0f;

        public static bool CanDraw(InspectorProperty property)
        {
            if (property == null || property.Info == null || property.Parent == null)
            {
                return false;
            }

            InspectorProperty root = property.SerializationRoot;

            if (root == null || root.ValueEntry == null)
            {
                return false;
            }

            if (typeof(ISOLoaderState).IsAssignableFrom(root.ValueEntry.TypeOfValue) == false)
            {
                return false;
            }

            Type owner = property.Info.TypeOfOwner;

            if (owner == null || owner.IsPrimitive || owner == typeof(string))
            {
                return false;
            }

            if (typeof(IEnumerable).IsAssignableFrom(owner))
            {
                return false;
            }

            return true;
        }

        public static bool TryResolve(InspectorProperty property, out SOPersistenceState state, out string tooltip)
        {
            state = SOPersistenceState.Config;
            tooltip = string.Empty;

            InspectorProperty root = property.SerializationRoot;

            if (root == null || root.ValueEntry == null)
            {
                return false;
            }

            ISOLoaderState loader = root.ValueEntry.WeakSmartValue as ISOLoaderState;

            if (loader == null)
            {
                return false;
            }

            SOPersistenceReport report = SOPersistenceModel.Get(property.Info.TypeOfOwner);

            if (report == null)
            {
                return false;
            }

            SOMemberPersistence member = report.Find(property.Name);

            if (member == null)
            {
                return false;
            }

            string blocker = UnsavedAncestor(property);

            if (blocker == null)
            {
                state = member.State;
                tooltip = SOPersistenceStyles.TooltipFor(member, loader.Savable);
                return true;
            }

            state = SOPersistenceState.Config;
            tooltip = $"{property.Name}: not persisted, because its parent {blocker} is not saved.";
            return true;
        }

        public static void Draw(InspectorProperty property, Rect row)
        {
            if (row.width <= 0.0f || row.height <= 0.0f)
            {
                return;
            }

            InspectorProperty root = property.SerializationRoot;

            if (root == null || root.ValueEntry == null)
            {
                return;
            }

            ISOLoaderState loader = root.ValueEntry.WeakSmartValue as ISOLoaderState;

            if (loader == null)
            {
                return;
            }

            if (TryResolve(property, out SOPersistenceState state, out string tooltip) == false)
            {
                return;
            }

            string text = SOPersistenceStyles.LabelFor(state, loader.Savable);
            float width = SOPersistenceStyles.ChipWidth(text);
            float columnWidth = GUIHelper.BetterLabelWidth;

            if (columnWidth - width - pillInset < minimumLabelRoom)
            {
                return;
            }

            Rect chip = new Rect(
                row.x + columnWidth - width - pillInset,
                row.y + 2.0f,
                width,
                pillHeight);

            SOPersistenceStyles.DrawChip(chip, state, loader.Savable, text, tooltip);
        }

        private static string UnsavedAncestor(InspectorProperty property)
        {
            InspectorProperty root = property.SerializationRoot;
            InspectorProperty current = property.Parent;

            while (current != null && current != root)
            {
                if (current.Info != null && current.Info.TypeOfOwner != null)
                {
                    SOPersistenceReport ownerReport = SOPersistenceModel.Get(current.Info.TypeOfOwner);

                    if (ownerReport != null)
                    {
                        SOMemberPersistence ancestor = ownerReport.Find(current.Name);

                        if (ancestor != null && ancestor.State != SOPersistenceState.Saved)
                        {
                            return current.Name;
                        }
                    }
                }

                current = current.Parent;
            }

            return null;
        }
    }

    [DrawerPriority(0.0, 0.0, 3000.0)]
    public class SOPersistenceBadgeDrawer<T> : OdinValueDrawer<T>
    {
        protected override bool CanDrawValueProperty(InspectorProperty property)
        {
            return SOPersistenceBadgeContext.CanDraw(property);
        }

        protected override void DrawPropertyLayout(GUIContent label)
        {
            Rect row = EditorGUILayout.BeginVertical();
            CallNextDrawer(label);
            EditorGUILayout.EndVertical();

            if (Event.current.type != EventType.Repaint && Event.current.type != EventType.MouseMove)
            {
                return;
            }

            SOPersistenceBadgeContext.Draw(Property, row);
        }
    }
}
#endif
