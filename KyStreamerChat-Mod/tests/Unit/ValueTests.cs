// ValueTests.cs - two rectangles or plans are the same only when every part is.

using KyStreamerChat.Features.ChatBox.Domain;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>The small value types: every part counts.</summary>
[TestFixture]
internal sealed class ValueTests
{
    [TestCase(1f, 2f, 3f, 4f, true)]
    [TestCase(9f, 2f, 3f, 4f, false)]
    [TestCase(1f, 9f, 3f, 4f, false)]
    [TestCase(1f, 2f, 9f, 4f, false)]
    [TestCase(1f, 2f, 3f, 9f, false)]
    public void Rectangles(float x, float y, float width, float height, bool same)
    {
        var one = new BoxRect(1f, 2f, 3f, 4f);
        var other = new BoxRect(x, y, width, height);
        Assert.That(one.Equals(other), Is.EqualTo(same));
        Assert.That(one.Equals((object)other), Is.EqualTo(same));
        Assert.That(one.GetHashCode() == other.GetHashCode(), Is.EqualTo(same));
        Assert.That(one.Equals("a text"), Is.False);
        Assert.That(one.ToString(), Is.EqualTo("x=1, y=2, width=3, height=4"));
    }

    [TestCase(true, false, true, false, true)]
    [TestCase(false, false, true, false, false)]
    [TestCase(true, true, true, false, false)]
    [TestCase(true, false, false, false, false)]
    [TestCase(true, false, true, true, false)]
    public void Plans(bool stream, bool hide, bool above, bool lines, bool same)
    {
        var one = new LayoutPlan(true, false, true, false);
        var other = new LayoutPlan(stream, hide, above, lines);
        Assert.That(one.Equals(other), Is.EqualTo(same));
        Assert.That(one.Equals((object)other), Is.EqualTo(same));
        Assert.That(one.GetHashCode() == other.GetHashCode(), Is.EqualTo(same));
        Assert.That(one.Equals("a text"), Is.False);
        Assert.That(one.ToString(), Is.EqualTo("stream=True, gameHidden=False, above=True, gameLines=False"));
    }
}
