using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    public static class SerialEditorUtility
    {
        public static T CreateInput<T>(ControlsManager manager, string baseName) where T : SerialInput
        {
            var go = new GameObject(GameObjectUtility.GetUniqueNameForSibling(manager.transform, baseName));
            go.transform.SetParent(manager.transform, false);
            var input = go.AddComponent<T>();
            input.index = NextIndex(manager);
            Undo.RegisterCreatedObjectUndo(go, $"Create {baseName}");
            Selection.activeGameObject = go;
            return input;
        }

        public static int NextIndex(ControlsManager manager)
        {
            var inputs = manager.GetComponentsInChildren<SerialInput>(true);
            return inputs.Length == 0 ? 0 : inputs.Max(i => i.index) + 1;
        }

        public static ControlsManager CreateManager(ControlsManager.ConnectionType connection, string name)
        {
            var go = new GameObject(name);
            var manager = go.AddComponent<ControlsManager>();
            var so = new SerializedObject(manager);
            so.FindProperty("connection").enumValueIndex = (int)connection;
            so.ApplyModifiedPropertiesWithoutUndo();
            // Both UI children start switched off; turn them on with the Manager's toggles
            CreatePortPicker(manager, false).gameObject.SetActive(false);
            CreateInputOverlay(manager, false).gameObject.SetActive(false);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            Selection.activeGameObject = go;
            return manager;
        }

        // The manager's UI children (Port Picker, Input Overlay), each on its own child object
        // so they stay apart from the inputs
        public static T FindUIChild<T>(ControlsManager manager) where T : Component
        {
            foreach (var child in manager.GetComponentsInChildren<T>(true))
                if (child.GetComponentInParent<ControlsManager>(true) == manager) return child;
            return null;
        }

        public static PortPicker FindPortPicker(ControlsManager manager) => FindUIChild<PortPicker>(manager);
        public static InputOverlay FindInputOverlay(ControlsManager manager) => FindUIChild<InputOverlay>(manager);

        public static PortPicker CreatePortPicker(ControlsManager manager, bool registerUndo = true)
        {
            var picker = CreateUIChild<PortPicker>(manager, "Port Picker", 0, registerUndo);
            picker.AssignDefaultAssets();
            return picker;
        }

        public static InputOverlay CreateInputOverlay(ControlsManager manager, bool registerUndo = true)
        {
            int sibling = FindPortPicker(manager) != null ? 1 : 0;   // just after the Port Picker
            var overlay = CreateUIChild<InputOverlay>(manager, "Input Overlay", sibling, registerUndo);
            overlay.AssignDefaultAssets();
            return overlay;
        }

        static T CreateUIChild<T>(ControlsManager manager, string name, int sibling, bool registerUndo) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(manager.transform, false);
            go.transform.SetSiblingIndex(sibling);
            var component = go.AddComponent<T>();   // adds its Panel Renderer too
            if (registerUndo) Undo.RegisterCreatedObjectUndo(go, $"Add {name}");
            return component;
        }

        // Draws the fields inside a nested object (a channel, or source settings) one by one.
        // Names in `skip` are left out; names in `readOnly` are drawn greyed out.
        public static void DrawChildren(SerializedProperty parent, string[] skip, params string[] readOnly)
        {
            var child = parent.Copy();
            var end = parent.GetEndProperty();
            bool enter = true;
            while (child.NextVisible(enter) && !SerializedProperty.EqualContents(child, end))
            {
                enter = false;
                if (skip != null && skip.Contains(child.name)) continue;
                using (new EditorGUI.DisabledScope(readOnly.Contains(child.name)))
                    EditorGUILayout.PropertyField(child, true);
            }
        }
    }
}
