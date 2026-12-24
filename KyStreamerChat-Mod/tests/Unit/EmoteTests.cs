// EmoteTests.cs - unit tests of the emote lists and of finding an emote for a word.

using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.Emotes.Domain;
using NUnit.Framework;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the emote lists and of finding an emote for a word.</summary>
[TestFixture]
public class EmoteTests
{
    private static ChatEmote Make(EmoteService service, string id, string name)
    {
        return new ChatEmote { Service = service, Id = id, Name = name };
    }

    [Test]
    public void Bttv_ReadsTheGlobalList()
    {
        List<ChatEmote> emotes = EmoteLists.Bttv(JsonReader.Read(
            @"[{""id"":""54fa"",""code"":"":tf:"",""imageType"":""png"",""animated"":false},
               {""id"":""566c"",""code"":""SourPls"",""imageType"":""gif"",""animated"":true}]"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(emotes.Select(e => e.Name), Is.EqualTo(new[] { ":tf:", "SourPls" }));
            Assert.That(emotes[0].StillUrl, Is.EqualTo("https://cdn.betterttv.net/emote/54fa/2x.png"));
            Assert.That(emotes[0].IsAnimated, Is.False);
            Assert.That(emotes[1].AnimatedUrl, Is.EqualTo("https://cdn.betterttv.net/emote/566c/2x.gif"));
            Assert.That(emotes[1].Service, Is.EqualTo(EmoteService.Bttv));
        }
    }

    [Test]
    public void Bttv_ReadsBothListsOfAChannel()
    {
        List<ChatEmote> emotes = EmoteLists.Bttv(JsonReader.Read(
            @"{""id"":""x"",""channelEmotes"":[{""id"":""a1"",""code"":""One""}],
               ""sharedEmotes"":[{""id"":""b2"",""code"":""Two"",""imageType"":""gif""}]}"));
        Assert.That(emotes.Select(e => e.Name + e.IsAnimated), Is.EqualTo(new[] { "OneFalse", "TwoTrue" }));
    }

    [TestCase(@"{""id"":""set"",""emotes"":[EMOTE]}")]
    [TestCase(@"{""id"":""user"",""emote_set"":{""id"":""set"",""emotes"":[EMOTE]}}")]
    public void SevenTv_ReadsASetAndAChannel(string answer)
    {
        const string emote = @"{""id"":""01F"",""name"":""catJAM"",""flags"":0,""data"":{""animated"":true,""flags"":" +
            @"0}}";
        ChatEmote read = EmoteLists.SevenTv(JsonReader.Read(answer.Replace("EMOTE", emote))).Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(read.Name, Is.EqualTo("catJAM"));
            Assert.That(read.StillUrl, Is.EqualTo("https://cdn.7tv.app/emote/01F/2x_static.png"));
            Assert.That(read.AnimatedUrl, Is.EqualTo("https://cdn.7tv.app/emote/01F/2x.gif"));
            Assert.That(read.OnTop, Is.False);
            Assert.That(read.Service, Is.EqualTo(EmoteService.SevenTv));
        }
    }

    [TestCase("1", "0", true)]
    [TestCase("0", "256", true)]
    [TestCase("0", "1", false)]
    [TestCase("null", "null", false)]
    public void SevenTv_KnowsTheEmotesThatGoOnTop(string active, string own, bool onTop)
    {
        string one = $@"{{""id"":""a"",""name"":""n"",""flags"":{active},""data"":{{""animated"":false,""flag" +
            $@"s"":{own}}}}}";
        ChatEmote read = EmoteLists.SevenTvEmote(JsonReader.Read(one));
        Assert.That(read.OnTop, Is.EqualTo(onTop));
        Assert.That(read.StillUrl, Is.EqualTo("https://cdn.7tv.app/emote/a/2x.png"));
    }

    [Test]
    public void Ffz_TakesOnlyTheDefaultSetsOfTheGlobalAnswer()
    {
        const string sets = @"""sets"":{""3"":{""emoticons"":[{""id"":9,""name"":""ZrehplaR""}]},
            ""4"":{""emoticons"":[{""id"":10,""name"":""Other"",""animated"":{""1"":""x""}}]}}}";
        Assert.That(EmoteLists.Ffz(JsonReader.Read(@"{""default_sets"":[3]," + sets)).Select(e => e.Name),
            Is.EqualTo(new[] { "ZrehplaR" }));
        List<ChatEmote> room = EmoteLists.Ffz(JsonReader.Read("{" + sets));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(room.Select(e => e.Name), Is.EqualTo(new[] { "ZrehplaR", "Other" }));
            Assert.That(room[0].StillUrl, Is.EqualTo("https://cdn.frankerfacez.com/emote/9/2"));
            Assert.That(room[0].IsAnimated, Is.False);
            Assert.That(room[1].AnimatedUrl, Is.EqualTo("https://cdn.frankerfacez.com/emote/10/animated/2.gif"));
        }
    }

    [Test]
    public void AnEmoteWithoutANameOrWithAStrangeId_IsLeftOut()
    {
        JsonValue answer = JsonReader.Read(
            @"[{""id"":""a"",""code"":""""},{""id"":"""",""code"":""x""},{""id"":""../a"",""code"":""y""},{}]");
        Assert.That(EmoteLists.Bttv(answer), Is.Empty);
    }

    [Test]
    public void AnAnswerWithoutEmotes_IsAnEmptyList()
    {
        JsonValue nothing = JsonReader.Read(@"{""message"":""not found""}");
        Assert.That(EmoteLists.Bttv(nothing).Count + EmoteLists.SevenTv(nothing).Count + EmoteLists.Ffz(nothing).Count,
            Is.Zero);
    }

    [Test]
    public void Find_PrefersTheChannel_ThenTheStrongerService()
    {
        EmoteBook book = new();
        book.Set(EmoteService.Ffz, false, new[] { Make(EmoteService.Ffz, "f", "Kek") });
        Assert.That(book.Find("Kek").Id, Is.EqualTo("f"));
        book.Set(EmoteService.SevenTv, false, new[] { Make(EmoteService.SevenTv, "s", "Kek") });
        book.Set(EmoteService.Bttv, false, new[] { Make(EmoteService.Bttv, "b", "Kek") });
        Assert.That(book.Find("Kek").Id, Is.EqualTo("s"));
        book.Set(EmoteService.Ffz, true, new[] { Make(EmoteService.Ffz, "c", "Kek") });
        Assert.That(book.Find("Kek").Id, Is.EqualTo("c"));
        Assert.That(book.Count, Is.EqualTo(4));
        Assert.That(book.Find("kek"), Is.Null, "capital letters count");
    }

    [Test]
    public void AnEmoteThatIsAddedWhileWatching_IsFoundAtOnce()
    {
        EmoteBook book = new();
        int version = book.Version;
        Assert.That(book.Add(Make(EmoteService.SevenTv, "1", "New")), Is.EqualTo(1));
        Assert.That(book.Find("New").Id, Is.EqualTo("1"));
        Assert.That(book.Version, Is.GreaterThan(version));
    }

    [Test]
    public void ANewName_ReplacesTheOldOne()
    {
        EmoteBook book = new();
        book.Add(Make(EmoteService.SevenTv, "1", "Old"));
        Assert.That(book.Add(Make(EmoteService.SevenTv, "1", "New")), Is.EqualTo(1));
        Assert.That(book.Find("Old"), Is.Null);
    }

    [Test]
    public void Remove_TakesTheEmoteOfThatServiceOnly()
    {
        EmoteBook book = new();
        book.Add(Make(EmoteService.SevenTv, "1", "A"));
        book.Add(Make(EmoteService.Bttv, "1", "B"));
        int version = book.Version;
        Assert.That(book.Remove(EmoteService.Bttv, "2"), Is.False);
        Assert.That(book.Version, Is.EqualTo(version));
        Assert.That(book.Remove(EmoteService.Bttv, "1"), Is.True);
        Assert.That(book.Find("B"), Is.Null);
        Assert.That(book.Find("A"), Is.Not.Null);
    }

    [Test]
    public void ForgetChannel_KeepsTheGlobalEmotes()
    {
        EmoteBook book = new();
        book.Set(EmoteService.Bttv, false, new[] { Make(EmoteService.Bttv, "g", "Global") });
        book.Add(Make(EmoteService.Bttv, "c", "Channel"));
        Assert.That(book.ForgetChannel(), Is.EqualTo(1));
        Assert.That(book.Find("Channel"), Is.Null);
        Assert.That(book.Find("Global"), Is.Not.Null);
    }
}
