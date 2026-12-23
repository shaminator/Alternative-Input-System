using System;

namespace Shaminator.AlternativeInputSystem
{
    // Describes one connection without opening it.
    // Key: settings with the same key are the same connection, so it stays open across scenes.
    // CreateTransport: makes the object that does the real work, only when no matching connection is open.
    [Serializable]
    public abstract class SourceSettings
    {
        public abstract string Key { get; }
        public virtual string Description => Key;
        public abstract ILineTransport CreateTransport();
    }

    [Serializable]
    public class NativeSerialSourceSettings : SourceSettings
    {
        public string portName = "/dev/cu.usbmodem1101";
        public int baudRate = 115200;

        // The port alone decides which connection this is: a port can only be opened once
        public override string Key => $"native:{portName}";
        public override string Description => $"Native Serial {portName} at {baudRate}";
        public override ILineTransport CreateTransport() => new NativeSerialTransport(portName, baudRate);
    }

    [Serializable]
    public class SerialBridgeSourceSettings : SourceSettings
    {
        public int port = 3333;
        public string deviceId = "device_1";
        public int sendPort = 3334;

        public override string Key => $"bridge:{port}:{deviceId}";
        public override string Description =>
            deviceId == "" ? $"Serial Bridge, any device, port {port}" : $"Serial Bridge {deviceId}, port {port}";
        public override ILineTransport CreateTransport() => new SerialBridgeTransport(port, deviceId, sendPort);
    }
}
