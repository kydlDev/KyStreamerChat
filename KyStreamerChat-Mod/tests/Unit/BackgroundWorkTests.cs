// BackgroundWorkTests.cs - the game thread gets the answer or the problem of background work and never waits.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using KyStreamerChat.Core;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Background work: its answer, its problem, and what happens when nobody needs it any more.</summary>
[TestFixture]
internal sealed class BackgroundWorkTests
{
    [Test]
    public void AnAnswer_IsThere_OnceItIsOver()
    {
        var source = new TaskCompletionSource<int>();
        var work = new BackgroundWork<int>(source.Task);
        Assert.That(work.IsOver, Is.False);
        source.SetResult(7);
        Assert.That(() => work.IsOver, Is.True.After(2000, 5));
        Assert.That((work.Answer, work.Problem), Is.EqualTo((7, (Exception)null)));
    }

    [Test]
    public void AProblem_IsHandedOver_AsItWas()
    {
        var problem = new IOException("gone");
        var work = new BackgroundWork<int>(Task.FromException<int>(problem));
        Assert.That(work.IsOver, Is.True);
        Assert.That(work.Problem, Is.SameAs(problem));
    }

    [Test]
    public void Leave_CleansUpWhatIsThere_AndWhatStillComes()
    {
        var cleaned = new List<int>();
        Assert.That(new BackgroundWork<int>(Task.FromResult(1)).Leave(cleaned.Add), Is.True);
        Assert.That(cleaned, Is.EqualTo(new[] { 1 }));

        var source = new TaskCompletionSource<int>();
        var late = new BackgroundWork<int>(source.Task);
        Assert.That(late.Leave(cleaned.Add), Is.False);
        Assert.That(cleaned, Has.Count.EqualTo(1));
        source.SetResult(2);
        Assert.That(() => cleaned.Count, Is.EqualTo(2).After(2000, 5));
    }

    [Test]
    public void Leave_HasNothingToCleanUp_AfterAProblem()
    {
        var cleaned = new List<int>();
        Assert.That(new BackgroundWork<int>(Task.FromException<int>(new IOException())).Leave(cleaned.Add), Is.False);
        var source = new TaskCompletionSource<int>();
        var late = new BackgroundWork<int>(source.Task);
        late.Leave(cleaned.Add);
        source.SetException(new IOException());
        Assert.That(() => late.IsOver, Is.True.After(2000, 5));
        Assert.That(cleaned, Is.Empty);
    }

    // the game thread has a queue of its own; an answer that waited in it would come a frame late, or never on a quit
    [Test]
    public void TheAnswer_DoesNotWaitForTheThreadThatAsked()
    {
        SynchronizationContext usual = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new DeadContext());
        try
        {
            var source = new TaskCompletionSource<int>();
            var work = new BackgroundWork<int>(source.Task);
            BackgroundWork<bool> end = BackgroundTasks.Follow(source.Task);
            new Thread(() => source.SetResult(1)).Start(); // like the network: from another thread
            Assert.That(() => work.IsOver && end.IsOver, Is.True.After(2000, 5));
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(usual);
        }
    }

    private sealed class DeadContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object state)
        {
            // nothing is ever done here
        }
    }

    [Test]
    public void ATaskWithoutAnAnswer_IsFollowedToo()
    {
        Assert.That(BackgroundTasks.Follow(Task.CompletedTask).Answer, Is.True);
        Assert.That(BackgroundTasks.Follow(Task.FromException(new IOException("x"))).Problem, Is.TypeOf<IOException>());
        Assert.That(BackgroundTasks.Follow(new TaskCompletionSource<int>().Task).IsOver, Is.False);
    }
}
