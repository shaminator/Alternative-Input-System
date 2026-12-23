using System;
using UnityEngine;
using UnityEngine.Events;

namespace Shaminator.AlternativeInputSystem
{
    // One value in the line, and what it means.
    // A plain class rather than a component, so the same thing can live on a GameObject
    // (AnalogInput, BinaryInput) or in the project-wide profile.
    [Serializable]
    public abstract class Channel
    {
        [Tooltip("Position in the comma-separated line (0 = first value)")]
        public int index;

        [Header("Live values (read only)")]
        [SerializeField] protected float raw;
        [SerializeField] protected float value;

        [HideInInspector] public UnityEvent<float> onValueChanged = new UnityEvent<float>();

        public string Name { get; internal set; }
        public float Raw => raw;
        public float Value => value;

        private bool _hasReading;

        // The source calls this for every channel, whatever its type
        public void SetRaw(float newRaw)
        {
            if (_hasReading && Mathf.Approximately(newRaw, raw)) return;
            _hasReading = true;

            float previous = value;
            raw = newRaw;
            value = Convert(raw);
            onValueChanged.Invoke(value);
            OnValueUpdated(previous);
        }

        // Each type says how to turn the raw number into a 0 to 1 value
        protected abstract float Convert(float rawValue);

        // Optional extra behaviour after each update (BinaryChannel uses it for press and release)
        protected virtual void OnValueUpdated(float previousValue) { }
    }

    [Serializable]
    public class AnalogChannel : Channel
    {
        [Header("Input range")]
        public float inMin = 0f;
        public float inMax = 1023f;

        protected override float Convert(float rawValue) => Mathf.InverseLerp(inMin, inMax, rawValue);
    }

    [Serializable]
    public class BinaryChannel : Channel
    {
        [Header("Values for On and Off")]
        public float offNumber = 0f;
        public float onNumber = 1f;

        public UnityEvent onPressed = new UnityEvent();
        public UnityEvent onReleased = new UnityEvent();

        private int _pressedFrame = -1;
        private int _releasedFrame = -1;

        public bool IsOn => value > 0.5f;
        public bool WasPressedThisFrame => _pressedFrame == Time.frameCount;
        public bool WasReleasedThisFrame => _releasedFrame == Time.frameCount;

        protected override float Convert(float rawValue) => Mathf.InverseLerp(offNumber, onNumber, rawValue);

        protected override void OnValueUpdated(float previousValue)
        {
            bool wasOn = previousValue > 0.5f;
            if (IsOn && !wasOn)
            {
                _pressedFrame = Time.frameCount;
                onPressed.Invoke();
            }
            if (!IsOn && wasOn)
            {
                _releasedFrame = Time.frameCount;
                onReleased.Invoke();
            }
        }
    }
}
