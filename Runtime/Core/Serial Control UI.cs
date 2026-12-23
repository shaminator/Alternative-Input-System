using UnityEngine;
using UnityEngine.UIElements;
#if ENABLE_INPUT_SYSTEM && ALT_INPUT_HAS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Shaminator.AlternativeInputSystem
{
    // Shared by the Port Picker and Input Overlay: reading their toggle key, and,
    // in the Editor, pointing their Panel Renderer at the UI files in the UI folder.
    public static class SerialControlUI
    {
    #if ENABLE_INPUT_SYSTEM && ALT_INPUT_HAS_INPUT_SYSTEM
        public static bool WasPressed(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
    #else
        public static bool WasPressed(KeyCode key) => Input.GetKeyDown(key);
    #endif

    #if UNITY_EDITOR
        // Fills in the Panel Renderer's Source Asset and Panel Settings if they're empty
        public static void AssignAssets(MonoBehaviour owner, string uxmlFileName)
        {
            if (owner == null) return;
            var panel = owner.GetComponent<PanelRenderer>();
            if (panel == null) return;

            string script = UnityEditor.AssetDatabase.GetAssetPath(UnityEditor.MonoScript.FromMonoBehaviour(owner));
            string folder = System.IO.Path.GetDirectoryName(script).Replace('\\', '/') + "/UI";

            bool changed = false;
            if (panel.visualTreeAsset == null)
            {
                panel.visualTreeAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{folder}/{uxmlFileName}");
                changed = true;
            }
            if (panel.panelSettings == null)
            {
                panel.panelSettings = GetOrCreatePanelSettings(folder);
                changed = true;
            }
            if (panel.panelSettings != null && panel.panelSettings.themeStyleSheet == null)
            {
                var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(folder + "/Alt Input Theme.tss");
                if (theme != null)
                {
                    panel.panelSettings.themeStyleSheet = theme;
                    UnityEditor.EditorUtility.SetDirty(panel.panelSettings);
                }
            }
            if (changed) UnityEditor.EditorUtility.SetDirty(panel);
        }

        // One Panel Settings for all of Serial Control's UI, drawn above the game's own UI
        private static PanelSettings GetOrCreatePanelSettings(string folder)
        {
            string path = folder + "/Alt Input PanelSettings.asset";
            var settings = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (settings != null) return settings;

            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1200, 800);
            settings.sortingOrder = 100;
            settings.themeStyleSheet = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(folder + "/Alt Input Theme.tss");
            UnityEditor.AssetDatabase.CreateAsset(settings, path);
            return settings;
        }
    #endif
    }
}
