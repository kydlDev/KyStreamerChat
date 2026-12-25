// DeferredLog.cs - carries the debug lines of background work to the game thread, where they are written.

using System;
using System.Collections.Concurrent;
using System.Threading;

namespace KyStreamerChat.Core;

/// <summary>
///     Debug lines may only be written on the game thread (a background writer froze the game on a relog). Lines from
///     another thread wait here until Flush. Like a BepInEx ILogListener it receives log lines, so it never logs.
/// </summary>
internal sealed class DeferredLog
{
    internal const int MostWaiting = 500;
    private readonly int _gameThread;
    private readonly ConcurrentQueue<string> _waiting = new();
    private readonly Action<string> _write;

    /// Made on the game thread: that is how it knows which one it is.
    internal DeferredLog(Action<string> write)
    {
        _write = write ?? throw new ArgumentNullException(nameof(write));
        _gameThread = Thread.CurrentThread.ManagedThreadId;
    }

    internal int Waiting => _waiting.Count;

    /// Writes the line at once on the game thread; keeps it for Flush on any other thread.
    internal void Write(string entry)
    {
        if (Thread.CurrentThread.ManagedThreadId == _gameThread)
        {
            _write(entry);
        }
        else if (_waiting.Count < MostWaiting)
        {
            _waiting.Enqueue(entry);
        }
        else
        {
            // too many wait already: a lost debug line is better than memory that only grows
        }
    }

    /// Writes the waiting lines (call it on the game thread). Returns how many were written.
    internal int Flush()
    {
        int written = 0;
        while (_waiting.TryDequeue(out string entry))
        {
            _write(entry);
            written++;
        }

        return written;
    }
}
