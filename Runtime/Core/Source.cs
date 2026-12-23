using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // One open connection, plus the channels listening to it.
    // Owned by SerialControl rather than a scene, so it survives scene loads.
    public class Source
    {
        public SourceSettings Settings { get; }
        public string Key => Settings.Key;
        public string Description => Settings.Description;
        public bool IsOpen => _transport.IsOpen;
        public bool Persistent { get; internal set; }        // true for sources from the profile
        public int Users => users;
        public float LinesPerSecond { get; private set; }     // handy for checking the board's data rate
        public IReadOnlyList<Channel> Channels => _channels;

        internal int users;
        internal float closeAt = -1f;

        private readonly ILineTransport _transport;
        private readonly List<Channel> _channels = new List<Channel>();
        private float[] _latest = new float[0];   // last value seen at each position
        private int _lineCount;
        private float _rateWindowStart;

        internal Source(SourceSettings settings)
        {
            Settings = settings;
            _transport = settings.CreateTransport();
            _transport.Open();
            _rateWindowStart = Time.unscaledTime;
        }

        public void Bind(Channel channel)
        {
            if (_channels.Contains(channel)) return;
            _channels.Add(channel);
            // A channel that joins after a scene load gets the last known value straight away
            if (channel.index < _latest.Length) channel.SetRaw(_latest[channel.index]);
        }

        public void Unbind(Channel channel) => _channels.Remove(channel);

        public Channel Find(string channelName)
        {
            foreach (var channel in _channels)
                if (channel.Name == channelName) return channel;
            return null;
        }

        public void Send(string line) => _transport.Send(line);

        // Called once per frame by SerialControl, on the main thread
        internal void Tick()
        {
            while (_transport.TryReadLine(out string line))
            {
                _lineCount++;
                string[] parts = line.Trim().Split(',');
                if (_latest.Length < parts.Length) Array.Resize(ref _latest, parts.Length);

                for (int i = 0; i < parts.Length; i++)
                {
                    if (float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                        _latest[i] = v;
                }

                // Backwards, so a listener that disables its own input doesn't break the loop
                for (int i = _channels.Count - 1; i >= 0; i--)
                {
                    if (i >= _channels.Count) continue;
                    var channel = _channels[i];
                    if (channel.index < parts.Length) channel.SetRaw(_latest[channel.index]);
                }
            }

            float elapsed = Time.unscaledTime - _rateWindowStart;
            if (elapsed >= 1f)
            {
                LinesPerSecond = _lineCount / elapsed;
                _lineCount = 0;
                _rateWindowStart = Time.unscaledTime;
            }
        }

        internal void Close() => _transport.Dispose();
    }
}
