using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // Two rows: an input from the Hierarchy, or a dropdown of the profile's channel names.
    [CustomPropertyDrawer(typeof(ChannelReference))]
    public class ChannelReferenceDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var input = property.FindPropertyRelative("input");
            var channelName = property.FindPropertyRelative("channelName");

            EditorGUI.BeginProperty(position, label, property);

            var row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            var field = EditorGUI.PrefixLabel(row, label);
            EditorGUI.PropertyField(field, input, GUIContent.none);

            row.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            using (new EditorGUI.DisabledScope(input.objectReferenceValue != null))
            {
                field = EditorGUI.PrefixLabel(row, new GUIContent("  or profile channel"));
                string[] names = ProfileChannelNames();
                var options = new List<string> { "None" };
                options.AddRange(names);

                int current = string.IsNullOrEmpty(channelName.stringValue) ? 0 : options.IndexOf(channelName.stringValue);
                if (current < 0)
                {
                    options.Add(channelName.stringValue + " (missing)");
                    current = options.Count - 1;
                }

                int picked = EditorGUI.Popup(field, current, options.ToArray());
                if (picked != current) channelName.stringValue = picked == 0 ? "" : names[picked - 1];
            }

            EditorGUI.EndProperty();
        }

        static string[] ProfileChannelNames()
        {
            var profile = AssetDatabase.LoadAssetAtPath<SerialControlProfile>(SerialControlSettingsProvider.AssetPath);
            return profile == null ? new string[0] : profile.channels.Select(c => c.name).ToArray();
        }
    }
}
