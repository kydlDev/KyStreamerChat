// JsonReaderTests.cs - unit tests of the JSON reader.

using System;
using System.Linq;
using KyStreamerChat.Core.Json;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the JSON reader.</summary>
[TestFixture]
public class JsonReaderTests
{
    [Test]
    public void Read_FindsMembersItemsAndWords()
    {
        JsonValue answer = JsonReader.Read(
            " { \"set\" : { \"emotes\" : [ { \"id\":\"a1\", \"on\":true }, 12, -1.5e3, null, [], {} ] } } ");
        JsonValue emotes = answer["set"]["emotes"];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(emotes.Items, Has.Count.EqualTo(6));
            Assert.That(emotes.Items[0]["id"].Text, Is.EqualTo("a1"));
            Assert.That(emotes.Items[0]["on"].IsTrue, Is.True);
            Assert.That(emotes.Items[1].Text, Is.EqualTo("12"));
            Assert.That(emotes.Items[2].Text, Is.EqualTo("-1.5e3"));
            Assert.That(emotes.Items[3], Is.SameAs(JsonValue.None));
            Assert.That(emotes.Items[5].Members, Is.Empty);
        }
    }

    [Test]
    public void WhatIsNotThere_IsEmpty()
    {
        JsonValue answer = JsonReader.Read("{\"a\":false}");
        Assert.That(answer["b"]["c"].Items, Is.Empty);
        Assert.That(answer["b"].Text, Is.Empty);
        Assert.That(answer["a"].IsTrue, Is.False);
        Assert.That(answer["a"]["x"], Is.SameAs(JsonValue.None));
    }

    [Test]
    public void Text_ReadsEveryEscape()
    {
        Assert.That(JsonReader.Read(@"""a\""\\\/\b\f\n\r\t\u00e9\ud83d\ude00z""").Text,
            Is.EqualTo("a\"\\/\b\f\n\r\t\u00e9\U0001F600z"));
    }

    [TestCase("")]
    [TestCase(null)]
    [TestCase("{")]
    [TestCase("[1")]
    [TestCase("[1,]")]
    [TestCase("[1 2]")]
    [TestCase("{\"a\" 1}")]
    [TestCase("{\"a\":1,}")]
    [TestCase("{a:1}")]
    [TestCase("\"open")]
    [TestCase("\"\\x\"")]
    [TestCase("\"\\u12\"")]
    [TestCase("\"\\u12zz\"")]
    [TestCase("nothing")]
    [TestCase("1 2")]
    [TestCase("<html>")]
    public void BrokenText_IsAFormatException(string text)
    {
        Assert.That(() => JsonReader.Read(text), Throws.InstanceOf<FormatException>());
    }

    [Test]
    public void Depth_HasALimit()
    {
        string fits = string.Concat(Enumerable.Repeat("[", JsonReader.MostDepth)) +
                      string.Concat(Enumerable.Repeat("]", JsonReader.MostDepth));
        Assert.That(JsonReader.Read(fits).Items, Has.Count.EqualTo(1));
        Assert.That(() => JsonReader.Read("[" + fits + "]"), Throws.InstanceOf<FormatException>());
    }

    [Test]
    public void ManyNeighbours_AreNotDepth()
    {
        string many = "[" + string.Join(",", Enumerable.Repeat("[1]", 500)) + "]";
        Assert.That(JsonReader.Read(many).Items, Has.Count.EqualTo(500));
    }
}
