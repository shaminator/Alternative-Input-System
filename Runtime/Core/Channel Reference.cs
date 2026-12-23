using System;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // A field that points at a channel either way:
    // drag in an input from the Hierarchy, or pick a channel name from the profile.
    [Serializable]
    public class ChannelReference
    {
        [Tooltip("An input from the Hierarchy. Leave empty to use a profile channel instead.")]
        public SerialInput input;

        [Tooltip("A channel name from the Serial Control profile.")]
        public string channelName = "";

        public Channel Channel => input != null ? input.Channel : SerialControl.Get<Channel>(channelName);
        public float Value => Channel?.Value ?? 0f;
    }
}
