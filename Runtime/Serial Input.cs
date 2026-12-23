using UnityEngine;
using UnityEngine.Events;

namespace Shaminator.AlternativeInputSystem
{
    // A GameObject wrapper around a Channel, placed under a Controls Manager.
    // The GameObject's name is the channel's name.
    [DisallowMultipleComponent]
    public abstract class SerialInput : MonoBehaviour
    {
        public abstract Channel Channel { get; }

        public int index { get => Channel.index; set => Channel.index = value; }
        public float Raw => Channel.Raw;
        public float Value => Channel.Value;
        public UnityEvent<float> onValueChanged => Channel.onValueChanged;

        private ControlsManager _manager;

        protected virtual void OnEnable()
        {
            Channel.Name = name;
            _manager = GetComponentInParent<ControlsManager>();
            if (_manager == null)
            {
                Debug.LogError($"{name}: {GetType().Name} isn't under a Manager and won't receive data.", this);
                return;
            }
            _manager.Register(this);
        }

        protected virtual void OnDisable()
        {
            if (_manager != null) _manager.Unregister(this);
            _manager = null;
        }
    }
}
