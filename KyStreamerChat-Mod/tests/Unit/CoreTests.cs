// CoreTests.cs - unit tests of the network lines, the retry wait and the log of background work.

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using KyStreamerChat.Core;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the network lines, the retry wait and the log of background work.</summary>
[TestFixture]
public class CoreTests
{
    private static IReadOnlyList<string> Feed(LineBuffer buffer, string text)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        return buffer.Add(bytes, bytes.Length);
    }

    [Test]
    public void LineBuffer_GivesWholeLinesOnly()
    {
        LineBuffer buffer = new();
        Assert.That(Feed(buffer, "one\r\ntwo\r\nthr"), Is.EqualTo(new[] { "one", "two" }));
        Assert.That(Feed(buffer, "ee\r\n"), Is.EqualTo(new[] { "three" }));
    }

    [Test]
    public void LineBuffer_JoinsACharacterThatWasCutInTwo()
    {
        LineBuffer buffer = new();
        byte[] bytes = Encoding.UTF8.GetBytes("h\u00e9llo\n");
        Assert.That(buffer.Add(bytes, 2), Is.Empty);
        byte[] rest = new byte[bytes.Length - 2];
        Array.Copy(bytes, 2, rest, 0, rest.Length);
        Assert.That(buffer.Add(rest, rest.Length), Is.EqualTo(new[] { "h\u00e9llo" }));
    }

    [Test]
    public void LineBuffer_ReadsOnlyTheCountedBytes()
    {
        LineBuffer buffer = new();
        Assert.That(buffer.Add(Encoding.UTF8.GetBytes("a\nb\n"), 2), Is.EqualTo(new[] { "a" }));
    }

    [Test]
    public void LineBuffer_DropsALineWithoutAnEnd()
    {
        LineBuffer buffer = new();
        Feed(buffer, new string('x', LineBuffer.MostBytes + 1));
        Assert.That(Feed(buffer, "next\n"), Is.EqualTo(new[] { "next" }));
    }

    [Test]
    public void LineBuffer_KeepsALineOfExactlyTheLimit()
    {
        LineBuffer buffer = new();
        Feed(buffer, new string('x', LineBuffer.MostBytes));
        Assert.That(Feed(buffer, "\n")[0], Has.Length.EqualTo(LineBuffer.MostBytes));
    }

    [Test]
    public void LineBuffer_Clear_ForgetsTheOpenLine()
    {
        LineBuffer buffer = new();
        Feed(buffer, "old");
        Assert.That(buffer.Clear(), Is.EqualTo(3));
        Assert.That(Feed(buffer, "new\n"), Is.EqualTo(new[] { "new" }));
    }

    [Test]
    public void RetryDelay_DoublesUpToAMinute_AndStartsAgain()
    {
        RetryDelay retry = new();
        double[] waits = { retry.Next(), retry.Next(), retry.Next(), retry.Next(), retry.Next(), retry.Next() };
        Assert.That(waits, Is.EqualTo(new[] { 2d, 4d, 8d, 16d, 32d, 60d }));
        Assert.That(retry.Next(), Is.EqualTo(RetryDelay.MostSeconds));
        Assert.That(retry.Reset(), Is.EqualTo(RetryDelay.FirstSeconds));
        Assert.That(retry.Next(), Is.EqualTo(RetryDelay.FirstSeconds));
    }

    [Test]
    public void DeferredLog_WritesAtOnceOnTheGameThread()
    {
        List<string> written = new();
        DeferredLog log = new(written.Add);
        log.Write("now");
        Assert.That(written, Is.EqualTo(new[] { "now" }));
        Assert.That(log.Flush(), Is.Zero);
    }

    [Test]
    public void DeferredLog_KeepsBackgroundLinesForTheGameThread()
    {
        List<string> written = new();
        DeferredLog log = new(written.Add);
        OnAnotherThread(() => log.Write("later"));
        Assert.That(written, Is.Empty);
        Assert.That(log.Waiting, Is.EqualTo(1));
        Assert.That(log.Flush(), Is.EqualTo(1));
        Assert.That(written, Is.EqualTo(new[] { "later" }));
    }

    [Test]
    public void DeferredLog_DoesNotGrowWithoutEnd()
    {
        DeferredLog log = new(_ => { });
        OnAnotherThread(() =>
        {
            for (int i = 0; i < DeferredLog.MostWaiting + 5; i++)
            {
                log.Write("line");
            }
        });
        Assert.That(log.Waiting, Is.EqualTo(DeferredLog.MostWaiting));
    }

    [Test]
    public void DeferredLog_NeedsAWriter()
    {
        Assert.That(() => new DeferredLog(null), Throws.ArgumentNullException);
    }

    private static void OnAnotherThread(ThreadStart work)
    {
        Thread thread = new(work);
        thread.Start();
        thread.Join();
    }
}
