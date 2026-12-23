using UnityEngine;
using UnityEngine.Events;

namespace Shaminator.AlternativeInputSystem
{
    // Something that's on or off, such as a button or a switch, with press and release events
    [Icon("Packages/com.shaminator.alternativeinputsystem/Assets/Icons/icons-02.png")]
    [AddComponentMenu("Alt Input/Binary Input")]
    public class BinaryInput : SerialInput
    {
        [SerializeField] private BinaryChannel channel = new BinaryChannel();
        public override Channel Channel => channel;

        public bool IsOn => channel.IsOn;
        public bool WasPressedThisFrame => channel.WasPressedThisFrame;
        public bool WasReleasedThisFrame => channel.WasReleasedThisFrame;
        public UnityEvent onPressed => channel.onPressed;
        public UnityEvent onReleased => channel.onReleased;
    }
}
