using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // The profile's Inspector: add Native Serial or Serial Bridge sources and Analog or Binary channels with buttons,
    // since Unity has no built-in picker for choosing the type of a [SerializeReference] field.
    [CustomEditor(typeof(SerialControlProfile))]
    public class SerialControlProfileEditor : UnityEditor.Editor
    {
        // Live values and scene events don't belong in an asset
        private static readonly string[] SkipInProfile = { "raw", "value", "onPressed", "onReleased" };

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var sources = serializedObject.FindProperty("sources");
            var channels = serializedObject.FindProperty("channels");

            // ------------------------------------------------------------ sources
            EditorGUILayout.LabelField("Sources", EditorStyles.boldLabel);
            for (int i = 0; i < sources.arraySize; i++)
            {
                var entry = sources.GetArrayElementAtIndex(i);
                var settings = entry.FindPropertyRelative("settings");
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.PropertyField(entry.FindPropertyRelative("name"), GUIContent.none);
                        EditorGUILayout.LabelField(SourceType(settings), GUILayout.Width(90));
                        if (GUILayout.Button("Remove", GUILayout.Width(64))) Remove(sources, i);
                    }
                    SerialEditorUtility.DrawChildren(settings, null);
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!NativeSerialTransport.IsAvailable))   // needs the .NET Framework level
                {
                    if (GUILayout.Button("+ Native Serial source")) Add(sources, "settings", new NativeSerialSourceSettings(), "board");
                }
                if (GUILayout.Button("+ Serial Bridge source")) Add(sources, "settings", new SerialBridgeSourceSettings(), "bridge");
            }

            // ------------------------------------------------------------ channels
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Channels", EditorStyles.boldLabel);
            string[] sourceNames = Names(sources);
            for (int i = 0; i < channels.arraySize; i++)
            {
                var entry = channels.GetArrayElementAtIndex(i);
                var channel = entry.FindPropertyRelative("channel");
                var source = entry.FindPropertyRelative("source");
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.PropertyField(entry.FindPropertyRelative("name"), GUIContent.none);
                        EditorGUILayout.LabelField(ChannelType(channel), GUILayout.Width(50));
                        if (GUILayout.Button("Remove", GUILayout.Width(64))) Remove(channels, i);
                    }

                    int current = System.Array.IndexOf(sourceNames, source.stringValue);
                    int picked = EditorGUILayout.Popup("Source", current, sourceNames);
                    if (picked >= 0 && picked != current) source.stringValue = sourceNames[picked];
                    if (current < 0)
                        EditorGUILayout.HelpBox("Pick a source for this channel.", MessageType.Warning);

                    SerialEditorUtility.DrawChildren(channel, SkipInProfile);
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                string firstSource = sourceNames.Length > 0 ? sourceNames[0] : "";
                if (GUILayout.Button("+ Analog channel")) AddChannel(channels, new AnalogChannel(), "pot", firstSource);
                if (GUILayout.Button("+ Binary channel")) AddChannel(channels, new BinaryChannel(), "button", firstSource);
            }

            var duplicates = Names(channels).GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
            if (duplicates.Length > 0)
                EditorGUILayout.HelpBox($"Channel names must be unique: {string.Join(", ", duplicates)}", MessageType.Warning);

            serializedObject.ApplyModifiedProperties();
        }

        // ------------------------------------------------------------ helpers

        static string SourceType(SerializedProperty p) =>
            string.IsNullOrEmpty(p.managedReferenceFullTypename) ? "Missing"
            : p.managedReferenceFullTypename.EndsWith("SerialBridgeSourceSettings") ? "Serial Bridge" : "Native Serial";

        static string ChannelType(SerializedProperty p) =>
            string.IsNullOrEmpty(p.managedReferenceFullTypename) ? "Missing"
            : p.managedReferenceFullTypename.EndsWith("BinaryChannel") ? "Binary" : "Analog";

        static string[] Names(SerializedProperty list)
        {
            var names = new string[list.arraySize];
            for (int i = 0; i < list.arraySize; i++)
                names[i] = list.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue;
            return names;
        }

        static string UniqueName(SerializedProperty list, string baseName)
        {
            var taken = new HashSet<string>(Names(list));
            for (int n = 1; ; n++)
            {
                string candidate = baseName + n;
                if (!taken.Contains(candidate)) return candidate;
            }
        }

        static SerializedProperty Add(SerializedProperty list, string field, object value, string baseName)
        {
            string name = UniqueName(list, baseName);
            int i = list.arraySize;
            list.arraySize++;
            var entry = list.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("name").stringValue = name;
            entry.FindPropertyRelative(field).managedReferenceValue = value;   // a new object, never shared with the row above
            return entry;
        }

        static void AddChannel(SerializedProperty list, Channel channel, string baseName, string source)
        {
            channel.index = NextIndex(list, source);
            var entry = Add(list, "channel", channel, baseName);
            entry.FindPropertyRelative("source").stringValue = source;
        }

        // Counts up from 0 within each source, the same way the Hierarchy's + buttons do:
        // the first channel on a source is 0, then one more than the highest index already used.
        static int NextIndex(SerializedProperty list, string source)
        {
            int next = 0;
            for (int i = 0; i < list.arraySize; i++)
            {
                var entry = list.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("source").stringValue != source) continue;
                var index = entry.FindPropertyRelative("channel").FindPropertyRelative("index");
                if (index != null) next = Mathf.Max(next, index.intValue + 1);
            }
            return next;
        }

        void Remove(SerializedProperty list, int i)
        {
            list.DeleteArrayElementAtIndex(i);
            serializedObject.ApplyModifiedProperties();
            GUIUtility.ExitGUI();
        }
    }
}
