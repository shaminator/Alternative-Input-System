using System;
using System.Collections.Generic;
using System.IO;
#if NET_4_6
using System.IO.Ports;
#endif
using UnityEngine;

namespace Shaminator.AlternativeInputSystem
{
    // Native Serial: reads newline-ended lines straight from a serial port.
    // This is the one class to swap for the package's own backend later; nothing else changes.
    public class NativeSerialTransport : ILineTransport
    {
        private readonly string _portName;
        private readonly int _baudRate;
        private readonly Queue<string> _ready = new Queue<string>();
        private string _buffer = "";
    #if NET_4_6
        private SerialPort _port;
    #endif

        // The serial ports on this computer that could be a board, for a port picker.
        // On a Mac, only the cu. devices (opening a tty. device can hang), minus the built-in ones.
        // True when Native Serial can work in this project: for now, the Api Compatibility Level
        // must be .NET Framework, because that's where Unity 6.7 has System.IO.Ports
        public static bool IsAvailable
        {
            get
            {
    #if NET_4_6
                return true;
    #else
                return false;
    #endif
            }
        }

        public static string[] ListPorts()
        {
            var ports = new List<string>();
            try
            {
                switch (Application.platform)
                {
                    case RuntimePlatform.OSXEditor:
                    case RuntimePlatform.OSXPlayer:
                        foreach (var port in Directory.GetFiles("/dev", "cu.*"))
                            if (!port.Contains("Bluetooth") && !port.Contains("debug-console")) ports.Add(port);
                        break;
                    case RuntimePlatform.LinuxEditor:
                    case RuntimePlatform.LinuxPlayer:
                        ports.AddRange(Directory.GetFiles("/dev", "ttyACM*"));
                        ports.AddRange(Directory.GetFiles("/dev", "ttyUSB*"));
                        break;
                    default:
    #if NET_4_6
                        ports.AddRange(SerialPort.GetPortNames());   // Windows: COM3, COM4 ...
    #endif
                        break;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Native Serial: couldn't list ports ({e.Message})");
            }
            ports.Sort();
            return ports.ToArray();
        }

        public NativeSerialTransport(string portName, int baudRate)
        {
            _portName = portName;
            _baudRate = baudRate;
        }

        public bool IsOpen
        {
            get
            {
    #if NET_4_6
                return _port != null && _port.IsOpen;
    #else
                return false;
    #endif
            }
        }

        public void Open()
        {
    #if NET_4_6
            _port = new SerialPort(_portName, _baudRate) { DtrEnable = true, RtsEnable = true };
            try
            {
                _port.Open();
            }
            catch (Exception e)
            {
                Debug.LogError($"Native Serial: could not open {_portName}: {e.Message}");
                _port = null;
            }
    #else
            Debug.LogError("Native Serial: set Api Compatibility Level to .NET Framework " +
                           "(Edit > Project Settings > Player > Other Settings).");
    #endif
        }

        public bool TryReadLine(out string line)
        {
    #if NET_4_6
            if (_ready.Count == 0 && IsOpen && _port.BytesToRead > 0)
            {
                _buffer += _port.ReadExisting();
                int newline;
                while ((newline = _buffer.IndexOf('\n')) >= 0)
                {
                    _ready.Enqueue(_buffer.Substring(0, newline));
                    _buffer = _buffer.Substring(newline + 1);
                }
            }
    #endif
            if (_ready.Count > 0)
            {
                line = _ready.Dequeue();
                return true;
            }
            line = null;
            return false;
        }

        public void Send(string line)
        {
    #if NET_4_6
            if (IsOpen) _port.Write(line + "\n");
    #endif
        }

        public void Dispose()
        {
    #if NET_4_6
            if (IsOpen) _port.Close();
            _port = null;
    #endif
        }
    }
}
