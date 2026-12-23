using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shaminator.AlternativeInputSystem
{
    // One Inspector for every manager: the Connection dropdown, only the settings that
    // apply to it, the Port Picker toggle, the connection status in Play mode, and the live inputs.
    [CustomEditor(typeof(ControlsManager), true)]
    public class ControlsManagerEditor : UnityEditor.Editor
    {
        private SerializedProperty _connection, _connectionName, _portName, _baudRate;
        private SerializedProperty _bridgePort, _deviceId, _bridgeSendPort;

        void OnEnable()
        {
            _connection = serializedObject.FindProperty("connection");
            _connectionName = serializedObject.FindProperty("connectionName");
            _portName = serializedObject.FindProperty("portName");
            _baudRate = serializedObject.FindProperty("baudRate");
            _bridgePort = serializedObject.FindProperty("bridgePort");
            _deviceId = serializedObject.FindProperty("deviceId");
            _bridgeSendPort = serializedObject.FindProperty("bridgeSendPort");
        }

        public override bool RequiresConstantRepaint() => Application.isPlaying;   // live values

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var manager = (ControlsManager)target;
            bool native = manager.Connection == ControlsManager.ConnectionType.NativeSerial;

            DrawConnectionPopup();

            if (!NativeSerialTransport.IsAvailable) DrawDotNetNotice(native);

            using (new EditorGUI.DisabledScope(Application.isPlaying))   // changes apply on the next Play
            {
                EditorGUILayout.PropertyField(_connectionName);
                if (native)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.PropertyField(_portName);
                        if (GUILayout.Button("Choose", EditorStyles.miniButton, GUILayout.Width(56)))
                            ShowPortMenu(_portName);
                    }
                    EditorGUILayout.PropertyField(_baudRate);
                }
                else
                {
                    EditorGUILayout.PropertyField(_deviceId, new GUIContent("Device ID", _deviceId.tooltip));
                    EditorGUILayout.PropertyField(_bridgePort, new GUIContent("Receive Port", _bridgePort.tooltip));
                    EditorGUILayout.PropertyField(_bridgeSendPort, new GUIContent("Send Port", _bridgeSendPort.tooltip));
                }
            }
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            DrawPortPickerToggle(manager);
            DrawInputOverlayToggle(manager);

            // A port saved by the Port Picker wins over the Inspector, in the Editor too
            if (native && manager.UsingSavedPort)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.HelpBox($"Using the port the player picked: {manager.CurrentPort}", MessageType.Info);
                    if (GUILayout.Button("Clear", GUILayout.Width(56), GUILayout.Height(38)))
                        SerialControl.ClearSavedPort(manager.ConnectionName);
                }
            }

            if (Application.isPlaying)
            {
                var source = manager.Source;
                string status = source == null ? "Not started"
                    : source.IsOpen ? $"Connected: {source.Description}, {source.LinesPerSecond:F0} lines a second"
                    : $"Not connected: {source.Description}";
                EditorGUILayout.HelpBox(status, source != null && source.IsOpen ? MessageType.None : MessageType.Warning);
            }

            var inputs = manager.GetComponentsInChildren<SerialInput>(true).OrderBy(i => i.index).ToArray();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Inputs ({inputs.Length})", EditorStyles.boldLabel);

            foreach (var input in inputs)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(input.index.ToString(), GUILayout.Width(24));
                    EditorGUILayout.ObjectField(input, typeof(SerialInput), true);   // click to select
                    EditorGUILayout.LabelField(input.GetType().Name, GUILayout.Width(80));
                    EditorGUILayout.LabelField(input.Value.ToString("F2"), GUILayout.Width(40));
                }
            }

            var duplicates = inputs.GroupBy(i => i.index).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
            if (duplicates.Length > 0)
                EditorGUILayout.HelpBox($"Duplicate index: {string.Join(", ", duplicates)}", MessageType.Warning);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("+ Analog Input"))
                {
                    SerialEditorUtility.CreateInput<AnalogInput>(manager, "Analog Input");
                    GUIUtility.ExitGUI();   // selection changed; stop drawing this Inspector
                }
                if (GUILayout.Button("+ Binary Input"))
                {
                    SerialEditorUtility.CreateInput<BinaryInput>(manager, "Binary Input");
                    GUIUtility.ExitGUI();
                }
            }
        }

        // The Port Picker lives on a child object. This toggle adds it, or switches it on and off.
        static void DrawPortPickerToggle(ControlsManager manager)
        {
            var picker = SerialEditorUtility.FindPortPicker(manager);
            bool isOn = picker != null && picker.gameObject.activeSelf;
            using (new EditorGUILayout.HorizontalScope())
            {
                bool wantOn = EditorGUILayout.Toggle(
                    new GUIContent("Port Picker", "An on-screen connection status and port list for players, " +
                                                  "on a child object. Its key shows or hides it in Play mode."), isOn);
                if (picker != null && GUILayout.Button("Select", EditorStyles.miniButton, GUILayout.Width(56)))
                    Selection.activeGameObject = picker.gameObject;

                if (wantOn == isOn) return;
                if (picker == null)
                {
                    SerialEditorUtility.CreatePortPicker(manager);
                }
                else
                {
                    Undo.RecordObject(picker.gameObject, "Toggle Port Picker");
                    picker.gameObject.SetActive(wantOn);
                }
            }
        }

        // Native Serial is greyed out until the project's .NET setting supports it
        void DrawConnectionPopup()
        {
            var current = (ControlsManager.ConnectionType)_connection.enumValueIndex;
            var picked = (ControlsManager.ConnectionType)EditorGUILayout.EnumPopup(
                new GUIContent("Connection", "Serial Bridge: data from the Serial Bridge app over OSC. " +
                                             "Native Serial: Unity opens the serial port itself."),
                current,
                option => (ControlsManager.ConnectionType)option != ControlsManager.ConnectionType.NativeSerial
                          || NativeSerialTransport.IsAvailable,
                false);
            if (picked != current) _connection.enumValueIndex = (int)picked;
        }

        static void DrawDotNetNotice(bool nativeSelected)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.HelpBox("Native Serial needs Api Compatibility Level set to .NET Framework " +
                                        "(Project Settings > Player > Other Settings).",
                    nativeSelected ? MessageType.Warning : MessageType.Info);
                if (GUILayout.Button("Switch", GUILayout.Width(56), GUILayout.Height(38)))
                    PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Unity_4_8);
            }
        }

        static void DrawInputOverlayToggle(ControlsManager manager)
        {
            var overlay = SerialEditorUtility.FindInputOverlay(manager);
            bool isOn = overlay != null && overlay.gameObject.activeSelf;
            using (new EditorGUILayout.HorizontalScope())
            {
                bool wantOn = EditorGUILayout.Toggle(
                    new GUIContent("Input Overlay", "A developer overlay of every input's live values, on a child object. " +
                                                    "Its key shows or hides it in Play mode."), isOn);
                if (overlay != null && GUILayout.Button("Select", EditorStyles.miniButton, GUILayout.Width(56)))
                    Selection.activeGameObject = overlay.gameObject;

                if (wantOn == isOn) return;
                if (overlay == null)
                {
                    SerialEditorUtility.CreateInputOverlay(manager);
                }
                else
                {
                    Undo.RecordObject(overlay.gameObject, "Toggle Input Overlay");
                    overlay.gameObject.SetActive(wantOn);
                }
            }
        }

        // Lists the ports on this computer; picking one fills in Port Name
        static void ShowPortMenu(SerializedProperty portName)
        {
            var target = portName.serializedObject.targetObject;
            string current = portName.stringValue;
            var menu = new GenericMenu();
            var ports = NativeSerialTransport.ListPorts();
            if (ports.Length == 0) menu.AddDisabledItem(new GUIContent("No ports found"));
            foreach (var port in ports)
            {
                string chosen = port;
                // "/" would make submenus, so show a look-alike slash instead
                menu.AddItem(new GUIContent(port.Replace("/", "\u2215")), port == current, () =>
                {
                    var so = new SerializedObject(target);
                    so.FindProperty("portName").stringValue = chosen;
                    so.ApplyModifiedProperties();
                });
            }
            menu.ShowAsContext();
        }
    }
}
