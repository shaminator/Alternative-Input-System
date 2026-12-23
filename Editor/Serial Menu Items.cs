using UnityEditor;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    public static class SerialMenuItems
    {
        // One Manager, set to Serial Bridge; switch with its Connection dropdown
        [MenuItem("GameObject/Alt Input/Manager", false, 10)]
        static void CreateManager() =>
            SerialEditorUtility.CreateManager(ControlsManager.ConnectionType.SerialBridge, "Manager");

        [MenuItem("GameObject/Alt Input/Analog Input", false, 12)]
        static void CreateAnalog(MenuCommand cmd) =>
            SerialEditorUtility.CreateInput<AnalogInput>(FindOrCreateManager(cmd), "Analog Input");

        [MenuItem("GameObject/Alt Input/Binary Input", false, 13)]
        static void CreateBinary(MenuCommand cmd) =>
            SerialEditorUtility.CreateInput<BinaryInput>(FindOrCreateManager(cmd), "Binary Input");

        // Right-clicked a manager (or one of its inputs)? Use that one.
        // Otherwise use the scene's manager, or create one if there isn't any.
        static ControlsManager FindOrCreateManager(MenuCommand cmd)
        {
            var clicked = cmd.context as GameObject;
            var manager = clicked ? clicked.GetComponentInParent<ControlsManager>() : null;
            if (manager == null) manager = Object.FindAnyObjectByType<ControlsManager>();
            if (manager == null)
                manager = SerialEditorUtility.CreateManager(ControlsManager.ConnectionType.SerialBridge, "Manager");
            return manager;
        }
    }
}
