using UnityEditor;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // Window > Serial Control: every open connection and channel, live, in Play mode.
    // The place to look when nothing in the scene shows the values (the profile route).
    public class SerialControlWindow : EditorWindow
    {
        private Vector2 _scroll;

        [MenuItem("Window/Alternative Input System")]
        static void Open() => GetWindow<SerialControlWindow>("Alt Input");

        void Update()
        {
            if (Application.isPlaying) Repaint();
        }

        void OnGUI()
        {
            if (GUILayout.Button("Open Project Settings > Alternative Input System"))
                SettingsService.OpenProjectSettings("Project/Alternative Input System");

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play mode to see live connections and values.", MessageType.Info);
                return;
            }

            if (SerialControl.Sources.Count == 0)
            {
                EditorGUILayout.HelpBox("No connections. Add a manager to the scene, or add sources to the profile.", MessageType.Info);
                return;
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var source in SerialControl.Sources)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField(source.Description, EditorStyles.boldLabel);
                    string state = source.IsOpen ? $"Connected, {source.LinesPerSecond:F0} lines a second" : "Not connected";
                    string owner = source.Persistent ? "from the profile" : $"used by {source.Users} manager(s)";
                    EditorGUILayout.LabelField($"{state}, {owner}");

                    foreach (var channel in source.Channels)
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            EditorGUILayout.LabelField(channel.index.ToString(), GUILayout.Width(20));
                            EditorGUILayout.LabelField(channel.Name, GUILayout.Width(110));
                            EditorGUILayout.LabelField(channel.GetType().Name.Replace("Channel", ""), GUILayout.Width(50));
                            EditorGUILayout.LabelField(channel.Raw.ToString("F0"), GUILayout.Width(50));
                            var bar = GUILayoutUtility.GetRect(60, EditorGUIUtility.singleLineHeight, GUILayout.ExpandWidth(true));
                            EditorGUI.ProgressBar(bar, channel.Value, channel.Value.ToString("F2"));
                        }
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
