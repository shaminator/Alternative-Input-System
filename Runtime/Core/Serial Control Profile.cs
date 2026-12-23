using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // The project-wide setup, like the Input System's project-wide actions asset.
    // Lives at Resources/AltInputProfile. Edit it in Edit > Project Settings > Alternative Input System.
    // Optional: managers in the Hierarchy work without it.
    [CreateAssetMenu(menuName = "Alt Input/Profile", fileName = "AltInputProfile")]
    public class SerialControlProfile : ScriptableObject
    {
        [Serializable]
        public class SourceEntry
        {
            public string name = "board";
            [SerializeReference] public SourceSettings settings = new NativeSerialSourceSettings();
        }

        [Serializable]
        public class ChannelEntry
        {
            public string name = "pot1";
            public string source = "board";
            [SerializeReference] public Channel channel = new AnalogChannel();
        }

        public List<SourceEntry> sources = new List<SourceEntry>();
        public List<ChannelEntry> channels = new List<ChannelEntry>();
    }
}
