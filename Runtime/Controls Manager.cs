using System.Collections.Generic;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // The Hierarchy front end: one manager, with a Connection dropdown.
    // It describes a connection; SerialControl owns the connection itself, so it stays
    // open across scenes. The inputs underneath become channels on it.
    // The Port Picker and Input Overlay live on their own child objects; switch them on or off in the Inspector.
    [Icon("Packages/com.shaminator.alternativeinputsystem/Assets/Icons/icons-01.png")]
    [AddComponentMenu("Alt Input/Manager")]
    [DisallowMultipleComponent]
    public class ControlsManager : MonoBehaviour
    {
        public enum ConnectionType { NativeSerial, SerialBridge }

        [SerializeField] private ConnectionType connection = ConnectionType.SerialBridge;

        [Tooltip("Managers with the same name share the port the player picks, in every scene and on the next launch.")]
        [SerializeField] private string connectionName = "Controller";

        [Header("Native Serial")]
        [Tooltip("The port to use until the player picks one with the Port Picker.")]
        [SerializeField] private string portName = "/dev/cu.usbserial-210";
        [SerializeField] private int baudRate = 115200;

        [Header("Serial Bridge")]
        [Tooltip("The port Serial Bridge sends to (3333 unless changed in the app).")]
        [SerializeField] private int bridgePort = 3333;

        [Tooltip("The board's ID in Serial Bridge. The app calls its first board device_1, but it can be renamed there. Leave empty to accept every board.")]
        [SerializeField] private string deviceId = "device_1";

        [Tooltip("The port Serial Bridge listens on for messages to the board (3334 unless changed in the app).")]
        [SerializeField] private int bridgeSendPort = 3334;

        public ConnectionType Connection => connection;
        public string ConnectionName => connectionName;
        public string DeviceId => deviceId;
        public Source Source { get; private set; }
        public IReadOnlyList<SerialInput> Inputs => _inputs;   // the inputs underneath, while playing
        public bool IsConnected => Source != null && Source.IsOpen;

        // The player's saved choice if there is one, otherwise the port set in the Inspector
        public string CurrentPort => SerialControl.TryGetSavedPort(connectionName, out var saved) ? saved : portName;
        public bool UsingSavedPort => SerialControl.TryGetSavedPort(connectionName, out _);

        protected SourceSettings Settings
        {
            get
            {
                if (Connection == ConnectionType.NativeSerial)
                    return new NativeSerialSourceSettings { portName = CurrentPort, baudRate = baudRate };
                return new SerialBridgeSourceSettings { port = bridgePort, deviceId = deviceId, sendPort = bridgeSendPort };
            }
        }

        private readonly List<SerialInput> _inputs = new List<SerialInput>();
        private readonly Dictionary<string, SerialInput> _byName = new Dictionary<string, SerialInput>();

        protected virtual void OnEnable()
        {
            Connect();
            SerialControl.PortChanged += OnPortChanged;
        }

        protected virtual void OnDisable()
        {
            SerialControl.PortChanged -= OnPortChanged;
            Disconnect();
        }

        // What the Port Picker, a menu button or your own script calls.
        // Saves the choice, so this manager and every other one with the same
        // Connection Name switch over now, in later scenes, and on the next launch.
        public void ChangePort(string newPort)
        {
            if (Connection != ConnectionType.NativeSerial)
            {
                Debug.LogWarning($"{name}: ChangePort only applies to Native Serial connections.", this);
                return;
            }
            SerialControl.SavePort(connectionName, newPort);
        }

        private void OnPortChanged(string changedConnection, string newPort)
        {
            if (changedConnection != connectionName || Connection != ConnectionType.NativeSerial) return;
            Disconnect();   // the old port closes a second later, unless something else still uses it
            Connect();
        }

        private void Connect()
        {
            Source = SerialControl.Acquire(Settings);   // reuses the open connection if another scene left it open
            SerialControl.SetConnection(connectionName, Source);
            foreach (var input in _inputs) Source.Bind(input.Channel);
        }

        private void Disconnect()
        {
            if (Source == null) return;
            foreach (var input in _inputs) Source.Unbind(input.Channel);
            SerialControl.ClearConnection(connectionName, Source);
            SerialControl.Release(Source);
            Source = null;
        }

        // Inputs call these from their own OnEnable and OnDisable,
        // so it doesn't matter whether the manager or the input wakes first
        internal void Register(SerialInput input)
        {
            if (_inputs.Contains(input)) return;
            _inputs.Add(input);
            if (!_byName.TryAdd(input.name, input))
                Debug.LogWarning($"Two inputs are named '{input.name}'.", this);
            Source?.Bind(input.Channel);
        }

        internal void Unregister(SerialInput input)
        {
            _inputs.Remove(input);
            if (_byName.TryGetValue(input.name, out var existing) && existing == input) _byName.Remove(input.name);
            Source?.Unbind(input.Channel);
        }

        public T Get<T>(string inputName) where T : SerialInput =>
            _byName.TryGetValue(inputName, out var input) ? input as T : null;

        public void Send(string line) => Source?.Send(line);
    }
}
