using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
#if ENABLE_INPUT_SYSTEM && ALT_INPUT_HAS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Shaminator.AlternativeInputSystem
{
    // A developer overlay: every input under the Manager, with its raw number and its
    // 0 to 1 value as a bar, updated live. Handy for checking wiring and ranges while playing.
    // Lives on a child of the Manager; switch it on with the Manager's Input Overlay toggle.
    // The layout is UI/InputOverlay.uxml and the look is UI/InputOverlay.uss.
    [AddComponentMenu("Alt Input/Input Overlay")]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PanelRenderer))]
    public class InputOverlay : MonoBehaviour
    {
        [Tooltip("Shows or hides the overlay while the game is running.")]
    #if ENABLE_INPUT_SYSTEM && ALT_INPUT_HAS_INPUT_SYSTEM
        [SerializeField] private Key toggleKey = Key.F2;
    #else
        [SerializeField] private KeyCode toggleKey = KeyCode.F2;
    #endif

        private class Row
        {
            public SerialInput input;
            public VisualElement element, fill;
            public Label raw, value;
        }

        private PanelRenderer _panel;
        private ControlsManager _manager;
        private int _uiVersion = -1;

        private VisualElement _root, _rows;
        private Label _title, _rate, _empty, _hint;
        private readonly List<Row> _rowViews = new List<Row>();
        private bool _hidden;

        // ------------------------------------------------------------------ lifecycle

        void Awake()
        {
            _panel = GetComponent<PanelRenderer>();
            _manager = GetComponentInParent<ControlsManager>(true);
            _panel.enabled = enabled;
            _panel.RegisterUIReloadCallback(OnUIReload);
        }

        void OnDestroy()
        {
            if (_panel != null) _panel.UnregisterUIReloadCallback(OnUIReload);
        }

        void OnEnable()
        {
            if (_panel != null) _panel.enabled = true;
        }

        void OnDisable()
        {
            if (_panel != null) _panel.enabled = false;
        }

        private void OnUIReload(PanelRenderer panelRenderer, VisualElement root, int version)
        {
            if (version == _uiVersion) return;
            _uiVersion = version;

            _root = root.Q<VisualElement>("InputOverlay");
            _rows = root.Q<VisualElement>("Rows");
            _title = root.Q<Label>("Title");
            _rate = root.Q<Label>("Rate");
            _empty = root.Q<Label>("Empty");
            _hint = root.Q<Label>("Hint");

            if (_root == null || _rows == null)
            {
                Debug.LogError("Input Overlay: the layout is missing its InputOverlay or Rows element. Is InputOverlay.uxml assigned to the Panel Renderer?", this);
                return;
            }
            if (_hint != null) _hint.text = $"Press {toggleKey} to show or hide";

            _rowViews.Clear();
            _rows.Clear();
            SetHidden(_hidden);
        }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            if (SerialControlUI.WasPressed(toggleKey)) SetHidden(!_hidden);
            if (_root == null || _hidden) return;

            if (_manager == null)
            {
                if (_title != null) _title.text = "Input Overlay: no Manager above this object";
                return;
            }

            var source = _manager.Source;
            if (_title != null) _title.text = _manager.name;
            if (_rate != null)
            {
                _rate.text = source == null ? "not started"
                    : !source.IsOpen ? "not connected"
                    : $"{source.LinesPerSecond:F0} lines a second";
            }

            var inputs = _manager.Inputs;
            if (NeedsRebuild(inputs)) Rebuild(inputs);
            if (_empty != null) _empty.style.display = _rowViews.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;

            foreach (var row in _rowViews)
            {
                if (row.input == null) continue;
                float value = Mathf.Clamp01(row.input.Value);
                row.fill.style.width = Length.Percent(value * 100f);
                row.raw.text = row.input.Raw.ToString("0.##");
                row.value.text = row.input.Value.ToString("F2");
                row.element.EnableInClassList("overlay_row--on", row.input is BinaryInput binary && binary.IsOn);
            }
        }

        public bool Visible
        {
            get => !_hidden;
            set => SetHidden(!value);
        }

        // ------------------------------------------------------------------ helpers

        private bool NeedsRebuild(IReadOnlyList<SerialInput> inputs)
        {
            if (inputs.Count != _rowViews.Count) return true;
            foreach (var row in _rowViews)
                if (row.input == null || !inputs.Contains(row.input)) return true;
            return false;
        }

        // One row per input, ordered by index: index, name, bar, raw number, value
        private void Rebuild(IReadOnlyList<SerialInput> inputs)
        {
            _rows.Clear();
            _rowViews.Clear();
            foreach (var input in inputs.Where(i => i != null).OrderBy(i => i.index))
            {
                var row = new Row { input = input, element = new VisualElement() };
                row.element.AddToClassList("overlay_row");
                if (input is BinaryInput) row.element.AddToClassList("overlay_row--binary");

                row.element.Add(MakeLabel(input.index.ToString(), "overlay_index"));
                row.element.Add(MakeLabel(input.name, "overlay_name"));

                var bar = new VisualElement();
                bar.AddToClassList("overlay_bar");
                row.fill = new VisualElement();
                row.fill.AddToClassList("overlay_fill");
                bar.Add(row.fill);
                row.element.Add(bar);

                row.raw = MakeLabel("", "overlay_raw");
                row.value = MakeLabel("", "overlay_value");
                row.element.Add(row.raw);
                row.element.Add(row.value);

                _rows.Add(row.element);
                _rowViews.Add(row);
            }
        }

        private static Label MakeLabel(string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            return label;
        }

        private void SetHidden(bool hidden)
        {
            _hidden = hidden;
            if (_root != null) _root.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // ------------------------------------------------------------------ setting up in the Editor
    #if UNITY_EDITOR
        void Reset() => UnityEditor.EditorApplication.delayCall += AssignDefaultAssets;

        void OnValidate()
        {
            var panel = GetComponent<PanelRenderer>();
            if (panel != null && (panel.panelSettings == null || panel.visualTreeAsset == null))
                UnityEditor.EditorApplication.delayCall += AssignDefaultAssets;
        }

        public void AssignDefaultAssets() => SerialControlUI.AssignAssets(this, "InputOverlay.uxml");
    #endif
    }
}
