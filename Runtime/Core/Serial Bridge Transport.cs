using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // Serial Bridge: lines from a board, relayed by the Serial Bridge app as OSC.
    // Serial Bridge sends /serial [deviceId, line] to port 3333 and listens for
    // /send [deviceId, line] on port 3334. Each transport takes the lines for one device ID,
    // so several boards through one Serial Bridge become separate connections.
    public class SerialBridgeTransport : ILineTransport
    {
        private readonly int _port;
        private readonly string _deviceId;
        private readonly int _sendPort;
        private readonly ConcurrentQueue<string> _lines = new ConcurrentQueue<string>();
        private bool _open;
        private UdpClient _sender;
        private bool _warnedNoDevice;

        public SerialBridgeTransport(int port, string deviceId, int sendPort)
        {
            _port = port;
            _deviceId = deviceId ?? "";
            _sendPort = sendPort;
        }

        public bool IsOpen => _open;

        public void Open() => _open = Listener.Join(_port, this);

        public bool TryReadLine(out string line) => _lines.TryDequeue(out line);

        public void Send(string line)
        {
            if (!_open) return;
            if (_deviceId == "")
            {
                if (!_warnedNoDevice) Debug.LogWarning("Serial Bridge: set a Device ID to send to a board.");
                _warnedNoDevice = true;
                return;
            }
            try
            {
                if (_sender == null) _sender = new UdpClient();
                byte[] packet = OscMessage("/send", _deviceId, line);
                _sender.Send(packet, packet.Length, new IPEndPoint(IPAddress.Loopback, _sendPort));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Serial Bridge: couldn't send ({e.Message})");
            }
        }

        public void Dispose()
        {
            if (_open) Listener.Leave(_port, this);
            _open = false;
            _sender?.Close();
            _sender = null;
        }

        // Called by the listener thread for every /serial message on this port
        private void Deliver(string deviceId, string line)
        {
            if (_deviceId == "" || _deviceId == deviceId) _lines.Enqueue(line);
        }

        // An OSC message whose arguments are all strings: each part is null-ended
        // and padded with zeros to a multiple of 4 bytes
        private static byte[] OscMessage(string address, params string[] args)
        {
            var bytes = new List<byte>();
            void AddPadded(string text)
            {
                byte[] b = Encoding.UTF8.GetBytes(text);
                bytes.AddRange(b);
                int padding = 4 - (b.Length % 4);
                for (int i = 0; i < padding; i++) bytes.Add(0);
            }
            AddPadded(address);
            AddPadded("," + new string('s', args.Length));
            foreach (var arg in args) AddPadded(arg);
            return bytes.ToArray();
        }

        // One UDP socket per port, shared by every device listening on it,
        // because a port can only be opened once
        [NoAutoStaticsCleanup]   // emptied as each connection closes
        private class Listener
        {
            private static readonly Dictionary<int, Listener> _all = new Dictionary<int, Listener>();
            private static readonly object _lock = new object();

            private readonly UdpClient _socket;
            private readonly List<SerialBridgeTransport> _subscribers = new List<SerialBridgeTransport>();

            private Listener(UdpClient socket)
            {
                _socket = socket;
                var thread = new Thread(Listen) { IsBackground = true, Name = "Serial Bridge Listener" };
                thread.Start();
            }

            public static bool Join(int port, SerialBridgeTransport transport)
            {
                lock (_lock)
                {
                    if (!_all.TryGetValue(port, out var listener))
                    {
                        try
                        {
                            listener = new Listener(new UdpClient(new IPEndPoint(IPAddress.Loopback, port)));
                        }
                        catch (SocketException e)
                        {
                            Debug.LogError($"Serial Bridge: could not listen on port {port}. Is another app using it? ({e.Message})");
                            return false;
                        }
                        _all.Add(port, listener);
                    }
                    lock (listener._subscribers) listener._subscribers.Add(transport);
                    return true;
                }
            }

            public static void Leave(int port, SerialBridgeTransport transport)
            {
                lock (_lock)
                {
                    if (!_all.TryGetValue(port, out var listener)) return;
                    bool empty;
                    lock (listener._subscribers)
                    {
                        listener._subscribers.Remove(transport);
                        empty = listener._subscribers.Count == 0;
                    }
                    if (!empty) return;
                    listener._socket.Close();   // wakes the thread from Receive() so it can finish
                    _all.Remove(port);
                }
            }

            // Runs on its own thread: reads packets only. No Unity API.
            private void Listen()
            {
                var sender = new IPEndPoint(IPAddress.Any, 0);
                while (true)
                {
                    byte[] packet;
                    try
                    {
                        packet = _socket.Receive(ref sender);
                    }
                    catch (SocketException) { return; }
                    catch (ObjectDisposedException) { return; }

                    // "/serial", ",ss", device id, data line
                    string[] parts = Encoding.UTF8.GetString(packet)
                        .Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 4 || parts[0] != "/serial") continue;

                    lock (_subscribers)
                    {
                        foreach (var subscriber in _subscribers) subscriber.Deliver(parts[2], parts[3]);
                    }
                }
            }
        }
    }
}
