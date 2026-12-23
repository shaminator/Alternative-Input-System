using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;
#if ENABLE_INPUT_SYSTEM && ALT_INPUT_HAS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Shaminator.AlternativeInputSystem
{
    // An on-screen connection status, with a port list for players of a built game.
    // Usually a child of a Manager (the Manager's Port Picker toggle adds it), but it works
    // anywhere: away from a Manager it uses the Connection Name set below.
    // The layout is UI/PortPicker.uxml and the look is UI/PortPicker.uss.
    //
    // The status bar always shows while this object is active. Click it to open or close the
    // port list, which also opens by itself when the controller isn't connected. The toggle key
    // hides or shows the whole thing. Picking a port saves it, so later scenes and the next
    // launch use it too.
    [AddComponentMenu("Alt Input/Port Picker")]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PanelRenderer))]
    public class PortPicker : MonoBehaviour
    {
        [Tooltip("Only used when this isn't under a Manager: the Connection Name of the Managers it controls.")]
        [SerializeField] private string connectionName = "Controller";

        [Tooltip("Open the port list by itself when the controller isn't connected.")]
        [SerializeField] private bool openWhenNotConnected = true;

        [Tooltip("Shows or hides the Port Picker while the game is running.")]
    #if ENABLE_INPUT_SYSTEM && ALT_INPUT_HAS_INPUT_SYSTEM
        [SerializeField] private Key toggleKey = Key.F1;
    #else
        [SerializeField] private KeyCode toggleKey = KeyCode.F1;
    #endif

        public UnityEvent<string> onPortChosen = new UnityEvent<string>();

        private PanelRenderer _panel;
        private ControlsManager _manager;   // the Manager above this, if there is one
        private int _uiVersion = -1;

        private VisualElement _root, _body, _light, _top;
        private ScrollView _portList;
        private Label _status, _detail, _empty, _hint;
        private Button _refresh;

        private bool _expanded, _hidden, _dismissed;
        private float _autoOpenAt;
        private string _listedPort;

        public string ConnectionName => _manager != null ? _manager.ConnectionName : connectionName;

        // ------------------------------------------------------------------ lifecycle

        void Awake()
        {
            _panel = GetComponent<PanelRenderer>();
            _manager = GetComponentInParent<ControlsManager>(true);
            _panel.enabled = enabled;   // a switched-off picker hides its panel too
            _panel.RegisterUIReloadCallback(OnUIReload);
        }

        void OnDestroy()
        {
            if (_panel != null) _panel.UnregisterUIReloadCallback(OnUIReload);
        }

        void OnEnable()
        {
            if (_panel != null) _panel.enabled = true;
            _autoOpenAt = Time.unscaledTime + 1f;   // give a saved port a moment to connect first
        }

        void OnDisable()
        {
            if (_panel != null) _panel.enabled = false;
        }

        // Called by the Panel Renderer once the UXML is on screen, and again if it reloads
        private void OnUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            if (version == _uiVersion) return;
            _uiVersion = version;

            _root = root.Q<VisualElement>("PortPicker");
            _top = root.Q<VisualElement>("Top");
            _body = root.Q<VisualElement>("Body");
            _light = root.Q<VisualElement>("Light");
            _status = root.Q<Label>("Status");
            _detail = root.Q<Label>("Detail");
            _empty = root.Q<Label>("Empty");
            _hint = root.Q<Label>("Hint");
            _portList = root.Q<ScrollView>("Ports");
            _refresh = root.Q<Button>("Refresh");

            if (_root == null)
            {
                Debug.LogError("Port Picker: the layout is missing its PortPicker element. Is PortPicker.uxml assigned to the Panel Renderer?", this);
                return;
            }

            _top?.RegisterCallback<ClickEvent>(_ => SetExpanded(!_expanded));
            if (_refresh != null) _refresh.clicked += BuildPortList;
            var close = root.Q<Button>("Close");
            if (close != null) close.clicked += () => { SetExpanded(false); _dismissed = true; };
            if (_hint != null) _hint.text = $"Press {toggleKey} to show or hide";

            SetExpanded(false);
            SetHidden(_hidden);
        }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            if (TogglePressed()) SetHidden(!_hidden);
            if (_root == null) return;

            string label = ConnectionName;
            var source = SerialControl.GetConnection(label);
            bool open = source != null && source.IsOpen;
            bool receiving = open && source.LinesPerSecond > 0f;
            bool native = IsNative(source);

            _status.text = receiving ? $"{label} connected"
                : open ? $"{label} waiting for data"
                : $"{label} not connected";

            SetLight(receiving ? "circle_icon--connected" : open ? "circle_icon--waiting" : "circle_icon--disconnected");

            if (_detail != null)
            {
                if (native)
                {
                    string port = CurrentPort(source);
                    _detail.text = receiving ? $"{port}, {source.LinesPerSecond:F0} lines a second"
                        : open ? $"{port} is open, but no data has arrived yet. Is the sketch running at the same baud rate?"
                        : source == null ? "No Manager with this Connection Name is running. Pick a port to use when one starts."
                        : $"Couldn't open {port}. Pick the board's port below.";
                }
                else
                {
                    string device = source?.Settings is SerialBridgeSourceSettings bridge && bridge.deviceId != ""
                        ? bridge.deviceId : "any device";
                    _detail.text = receiving ? $"Serial Bridge, {device}, {source.LinesPerSecond:F0} lines a second"
                        : open ? $"Listening for {device}. Is Serial Bridge running, and is the board connected in it?"
                        : "Couldn't listen for Serial Bridge. Is another app using the port?";
                }
            }

            // Port choice only applies to Native Serial; Serial Bridge picks its port in the app
            if (_portList != null) _portList.style.display = native ? DisplayStyle.Flex : DisplayStyle.None;
            if (_refresh != null) _refresh.style.display = native ? DisplayStyle.Flex : DisplayStyle.None;
            if (!native && _empty != null) _empty.style.display = DisplayStyle.None;
            if (native && _expanded && _listedPort != CurrentPort(source)) BuildPortList();

            if (openWhenNotConnected && !_dismissed && !_expanded && !open && Time.unscaledTime >= _autoOpenAt)
                SetExpanded(true);
        }

        // ------------------------------------------------------------------ public controls

        public bool Visible
        {
            get => !_hidden;
            set => SetHidden(!value);
        }

        public void Open()
        {
            SetHidden(false);
            SetExpanded(true);
        }

        // ------------------------------------------------------------------ helpers

        private bool IsNative(Source source)
        {
            if (_manager != null) return _manager.Connection == ControlsManager.ConnectionType.NativeSerial;
            return !(source?.Settings is SerialBridgeSourceSettings);
        }

        private string CurrentPort(Source source)
        {
            if (_manager != null) return _manager.CurrentPort;
            if (source?.Settings is NativeSerialSourceSettings native) return native.portName;
            return SerialControl.TryGetSavedPort(connectionName, out var saved) ? saved : "";
        }

        private void SetExpanded(bool expanded)
        {
            _expanded = expanded;
            _body?.EnableInClassList("body--hidden", !expanded);
            if (expanded) BuildPortList();
        }

        private void SetHidden(bool hidden)
        {
            _hidden = hidden;
            if (_root != null) _root.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void SetLight(string state)
        {
            if (_light == null) return;
            _light.EnableInClassList("circle_icon--connected", state == "circle_icon--connected");
            _light.EnableInClassList("circle_icon--waiting", state == "circle_icon--waiting");
            _light.EnableInClassList("circle_icon--disconnected", state == "circle_icon--disconnected");
        }

        private void BuildPortList()
        {
            if (_portList == null) return;
            _portList.Clear();
            _listedPort = CurrentPort(SerialControl.GetConnection(ConnectionName));

            string[] ports = NativeSerialTransport.ListPorts();
            foreach (var port in ports)
            {
                string chosen = port;
                var button = new Button(() => Choose(chosen)) { text = port };
                button.AddToClassList("port_button");
                if (port == _listedPort) button.AddToClassList("port_button--current");
                _portList.Add(button);
            }
            if (_empty != null) _empty.style.display = ports.Length == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Choose(string port)
        {
            SerialControl.SavePort(ConnectionName, port);   // every Manager with this name switches over
            onPortChosen.Invoke(port);
            BuildPortList();
        }

        private bool TogglePressed() => SerialControlUI.WasPressed(toggleKey);

        // ------------------------------------------------------------------ setting up in the Editor
    #if UNITY_EDITOR
        // Points the Panel Renderer at UI/PortPicker.uxml when the picker is added
        void Reset() => UnityEditor.EditorApplication.delayCall += AssignDefaultAssets;

        void OnValidate()
        {
            var panel = GetComponent<PanelRenderer>();
            if (panel != null && (panel.panelSettings == null || panel.visualTreeAsset == null))
                UnityEditor.EditorApplication.delayCall += AssignDefaultAssets;
        }

        public void AssignDefaultAssets() => SerialControlUI.AssignAssets(this, "PortPicker.uxml");
    #endif
    }
}
