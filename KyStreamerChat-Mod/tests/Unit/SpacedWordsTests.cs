// SpacedWordsTests.cs - unit tests of the words shown in a drop-down.

using System;
using System.Linq;
using KyStreamerChat.Core;
using KyStreamerChat.Features.ChatBox.Domain;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the words shown in a drop-down.</summary>
[TestFixture]
public class SpacedWordsTests
{
    [TestCase("InPlaceOfGameChat", "In place of game chat")]
    [TestCase("After15Seconds", "After 15 seconds")]
    [TestCase("Tabs", "Tabs")]
    [TestCase("", "")]
    [TestCase(null, "")]
    public void Of_PutsSpacesBetweenTheWords(string name, string expected)
    {
        Assert.That(SpacedWords.Of(name), Is.EqualTo(expected));
    }

    [TestCase(typeof(ChatLayout))]
    [TestCase(typeof(ChatView))]
    [TestCase(typeof(FadeDelay))]
    public void EveryChoice_IsMadeOfWords(Type choices)
    {
        Assert.That(Enum.GetNames(choices).Select(SpacedWords.Of), Has.All.Match("^[A-Z][a-z]*( [a-z0-9]+)*$"));
    }
}
