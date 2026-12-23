using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace Shaminator.AlternativeInputSystem
{
    // The global system, the equivalent of the Input System runtime.
    // Owns every open connection, ticks once per frame before any script's Update,
    // and lets code find a channel by name from anywhere. Needs nothing in the scene.
    [NoAutoStaticsCleanup]   // resets itself: see ResetStatics and Shutdown
    public static partial class SerialControl
    {
        // A source with no users stays open this long, so loading a scene whose
        // manager uses the same port doesn't close and reopen it (which resets an Uno)
        private const float CloseDelay = 1f;

        private static readonly Dictionary<string, Source> _sources = new Dictionary<string, Source>();
        private static readonly Dictionary<string, Source> _profileSources = new Dictionary<string, Source>();
        private static readonly Dictionary<string, Channel> _profileChannels = new Dictionary<string, Channel>();
        private static readonly List<Source> _tickList = new List<Source>();
        private static readonly Dictionary<string, Source> _connections = new Dictionary<string, Source>();

        private const string SavedPortPrefix = "AltInput.Port.";

        public static SerialControlProfile Profile { get; private set; }
        public static IReadOnlyCollection<Source> Sources => _sources.Values;

        // ------------------------------------------------------------------ code access

        // Profile channels first, then channels made by inputs in the Hierarchy
        public static T Get<T>(string channelName) where T : Channel
        {
            if (string.IsNullOrEmpty(channelName)) return null;
            if (_profileChannels.TryGetValue(channelName, out var channel)) return channel as T;
            foreach (var source in _sources.Values)
            {
                if (source.Find(channelName) is T found) return found;
            }
            return null;
        }

        public static AnalogChannel Analog(string channelName) => Get<AnalogChannel>(channelName);
        public static BinaryChannel Binary(string channelName) => Get<BinaryChannel>(channelName);

        // A source from the profile, by the name given to it there
        public static Source GetSource(string sourceName) =>
            _profileSources.TryGetValue(sourceName, out var source) ? source : null;

        // ------------------------------------------------------------------ saved ports
        // A port the player picks is saved against a connection name (such as "Controller"),
        // so every manager with that name uses it: in later scenes and on the next launch.

        // Raised with (connection name, new port). The port is null when the saved choice is cleared.
        public static event System.Action<string, string> PortChanged;

        public static bool TryGetSavedPort(string connectionName, out string port)
        {
            port = PlayerPrefs.GetString(SavedPortPrefix + connectionName, "");
            return port != "";
        }

        public static void SavePort(string connectionName, string port)
        {
            PlayerPrefs.SetString(SavedPortPrefix + connectionName, port);
            PlayerPrefs.Save();
            PortChanged?.Invoke(connectionName, port);
        }

        public static void ClearSavedPort(string connectionName)
        {
            PlayerPrefs.DeleteKey(SavedPortPrefix + connectionName);
            PlayerPrefs.Save();
            PortChanged?.Invoke(connectionName, null);
        }

        // The source a named connection is using right now, for port pickers and status displays
        public static Source GetConnection(string connectionName) =>
            _connections.TryGetValue(connectionName, out var source) ? source : null;

        internal static void SetConnection(string connectionName, Source source) => _connections[connectionName] = source;

        internal static void ClearConnection(string connectionName, Source source)
        {
            if (_connections.TryGetValue(connectionName, out var current) && current == source)
                _connections.Remove(connectionName);
        }

        // ------------------------------------------------------------------ connections

        public static Source Acquire(SourceSettings settings)
        {
            if (!_sources.TryGetValue(settings.Key, out var source))
            {
                source = new Source(settings);
                _sources.Add(settings.Key, source);
            }
            else if (source.Description != settings.Description)
            {
                Debug.LogWarning($"Serial Control: {source.Description} is already open, " +
                                 $"so the request for {settings.Description} shares it as it is.");
            }
            source.users++;
            source.closeAt = -1f;
            return source;
        }

        public static void Release(Source source)
        {
            if (source == null) return;
            source.users--;
            if (source.users <= 0 && !source.Persistent)
                source.closeAt = Time.unscaledTime + CloseDelay;
        }

        // ------------------------------------------------------------------ lifecycle

        // Statics survive between Play sessions with domain reload off, so start clean
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Shutdown();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            InsertIntoPlayerLoop();
            LoadProfile();
        }

        // Runs on leaving Play mode, before a code reload in Play mode, and when a built Player quits
        [OnExitingPlayMode]
        private static void Shutdown()
        {
            foreach (var source in _sources.Values) source.Close();
            _sources.Clear();
            _profileSources.Clear();
            _profileChannels.Clear();
            _connections.Clear();
            PortChanged = null;
            if (Profile != null) UnityEngine.Object.DestroyImmediate(Profile);
            Profile = null;
            RemoveFromPlayerLoop();
        }

        private static void LoadProfile()
        {
            var asset = Resources.Load<SerialControlProfile>("AltInputProfile");
            if (asset == null) return;   // fine: a Hierarchy-only project doesn't need one

            Profile = UnityEngine.Object.Instantiate(asset);   // a copy, so live values never save into the asset
            foreach (var entry in Profile.sources)
            {
                if (entry.settings == null) continue;
                var source = Acquire(entry.settings);
                source.Persistent = true;
                _profileSources[entry.name] = source;
            }

            foreach (var entry in Profile.channels)
            {
                if (entry.channel == null) continue;
                if (!_profileSources.TryGetValue(entry.source, out var source))
                {
                    Debug.LogWarning($"Serial Control: channel '{entry.name}' uses source '{entry.source}', which isn't in the profile.");
                    continue;
                }
                if (_profileChannels.ContainsKey(entry.name))
                {
                    Debug.LogWarning($"Serial Control: two profile channels are named '{entry.name}'.");
                    continue;
                }
                entry.channel.Name = entry.name;
                source.Bind(entry.channel);
                _profileChannels.Add(entry.name, entry.channel);
            }
        }

        // ------------------------------------------------------------------ per frame

        private static void Tick()
        {
            if (!Application.isPlaying) return;

            // Copy first: an event handler might enable a manager and add a source mid-loop
            _tickList.Clear();
            _tickList.AddRange(_sources.Values);

            foreach (var source in _tickList)
            {
                source.Tick();
                if (source.closeAt >= 0f && Time.unscaledTime >= source.closeAt)
                {
                    source.Close();
                    _sources.Remove(source.Key);
                }
            }
        }

        private static void InsertIntoPlayerLoop()
        {
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            Strip(ref loop);   // never add it twice
            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                if (loop.subSystemList[i].type != typeof(PreUpdate)) continue;
                var preUpdate = loop.subSystemList[i];
                var list = new List<PlayerLoopSystem>(preUpdate.subSystemList)
                {
                    new PlayerLoopSystem { type = typeof(SerialControl), updateDelegate = Tick }
                };
                preUpdate.subSystemList = list.ToArray();
                loop.subSystemList[i] = preUpdate;
            }
            PlayerLoop.SetPlayerLoop(loop);
        }

        private static void RemoveFromPlayerLoop()
        {
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            Strip(ref loop);
            PlayerLoop.SetPlayerLoop(loop);
        }

        private static void Strip(ref PlayerLoopSystem system)
        {
            if (system.subSystemList == null) return;
            var kept = new List<PlayerLoopSystem>();
            foreach (var sub in system.subSystemList)
            {
                if (sub.type == typeof(SerialControl)) continue;
                var copy = sub;
                Strip(ref copy);
                kept.Add(copy);
            }
            system.subSystemList = kept.ToArray();
        }
    }
}
