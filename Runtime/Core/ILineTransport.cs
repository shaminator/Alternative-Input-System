using System;

namespace Shaminator.AlternativeInputSystem
{
    // Where lines of text come from. One implementation per way of connecting.
    // TryReadLine and Send are only called on the main thread; a transport that
    // reads on its own thread hands lines over through a queue.
    public interface ILineTransport : IDisposable
    {
        bool IsOpen { get; }
        void Open();
        bool TryReadLine(out string line);
        void Send(string line);
    }
}
