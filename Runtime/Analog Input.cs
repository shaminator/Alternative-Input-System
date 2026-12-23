using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // A value that varies, such as a potentiometer or a light sensor, turned into 0 to 1
    [Icon("Packages/com.shaminator.alternativeinputsystem/Assets/Icons/icons-03.png")]
    [AddComponentMenu("Alt Input/Analog Input")]
    public class AnalogInput : SerialInput
    {
        [SerializeField] private AnalogChannel channel = new AnalogChannel();
        public override Channel Channel => channel;

        public float inMin { get => channel.inMin; set => channel.inMin = value; }
        public float inMax { get => channel.inMax; set => channel.inMax = value; }
    }
}
