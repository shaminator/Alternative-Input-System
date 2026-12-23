using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // Edit > Project Settings > Serial Control: create and edit the project-wide profile.
    [NoAutoStaticsCleanup]
    static class SerialControlSettingsProvider
    {
        public const string AssetPath = "Assets/Resources/AltInputProfile.asset";
        private static UnityEditor.Editor _profileEditor;

        [SettingsProvider]
        static SettingsProvider Create() =>
            new SettingsProvider("Project/Alternative Input System", SettingsScope.Project)
            {
                guiHandler = _ => Draw(),
                keywords = new[] { "Serial", "Serial Bridge", "OSC", "Arduino", "Profile", "Channel" }
            };

        static void Draw()
        {
            EditorGUILayout.HelpBox(
                "The profile sets up connections and named channels for the whole project, so scenes " +
                "don't need a manager. Code reads them with SerialControl.Analog(\"pot1\") and similar. " +
                "It's optional: managers in the Hierarchy work without it. Changes apply the next time you enter Play mode.",
                MessageType.Info);

            var profile = AssetDatabase.LoadAssetAtPath<SerialControlProfile>(AssetPath);
            if (profile == null)
            {
                if (GUILayout.Button("Create profile", GUILayout.Height(28))) CreateProfile();
                return;
            }

            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField("Profile asset", profile, typeof(SerialControlProfile), false);
            EditorGUILayout.Space();

            UnityEditor.Editor.CreateCachedEditor(profile, null, ref _profileEditor);
            _profileEditor.OnInspectorGUI();
        }

        public static SerialControlProfile CreateProfile()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            var profile = ScriptableObject.CreateInstance<SerialControlProfile>();
            AssetDatabase.CreateAsset(profile, AssetPath);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
