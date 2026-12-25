// EmoteTests.cs - unit tests of the emote lists and of finding an emote for a word.

using System.Collections.Generic;
using System.Linq;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.Emotes.Domain;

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
            Assert.That(emotes[0].StillPicture, Is.EqualTo("https://cdn.betterttv.net/emote/54fa/2x.png"));
            Assert.That(emotes[0].IsAnimated, Is.False);
            Assert.That(emotes[1].MovingPicture, Is.EqualTo("https://cdn.betterttv.net/emote/566c/2x.gif"));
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
            Assert.That(read.StillPicture, Is.EqualTo("https://cdn.7tv.app/emote/01F/2x_static.png"));
            Assert.That(read.MovingPicture, Is.EqualTo("https://cdn.7tv.app/emote/01F/2x.gif"));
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
        Assert.That(read.StillPicture, Is.EqualTo("https://cdn.7tv.app/emote/a/2x.png"));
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
            Assert.That(room[0].StillPicture, Is.EqualTo("https://cdn.frankerfacez.com/emote/9/2"));
            Assert.That(room[0].IsAnimated, Is.False);
            Assert.That(room[1].MovingPicture, Is.EqualTo("https://cdn.frankerfacez.com/emote/10/animated/2.gif"));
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
        book.Set(EmoteService.Ffz, ChatPlatform.Game, new[] { Make(EmoteService.Ffz, "f", "Kek") });
        Assert.That(book.Find("Kek").Id, Is.EqualTo("f"));
        book.Set(EmoteService.SevenTv, ChatPlatform.Game, new[] { Make(EmoteService.SevenTv, "s", "Kek") });
        book.Set(EmoteService.Bttv, ChatPlatform.Game, new[] { Make(EmoteService.Bttv, "b", "Kek") });
        Assert.That(book.Find("Kek").Id, Is.EqualTo("s"));
        book.Set(EmoteService.Ffz, ChatPlatform.Twitch, new[] { Make(EmoteService.Ffz, "c", "Kek") });
        Assert.That(book.Find("Kek").Id, Is.EqualTo("c"));
        Assert.That(book.Count, Is.EqualTo(4));
        Assert.That(book.Find("kek"), Is.Null, "capital letters count");
    }

    [Test]
    public void AnEmoteThatComesWhileWatching_IsFoundAtOnce()
    {
        EmoteBook book = new();
        int version = book.Version;
        Assert.That(book.Apply(Come("1", "New"), ChatPlatform.Kick), Is.EqualTo(1));
        Assert.That(book.Find("New").Id, Is.EqualTo("1"));
        Assert.That(book.Version, Is.GreaterThan(version));
    }

    [Test]
    public void TheSameListAgain_ChangesNothing_ANewEmoteInItDoes()
    {
        EmoteBook book = new();
        ChatEmote[] list = { Make(EmoteService.Bttv, "1", "Head"), Make(EmoteService.Bttv, "2", "Tail") };
        book.Set(EmoteService.Bttv, ChatPlatform.Twitch, list);
        int version = book.Version;
        Assert.That(book.Set(EmoteService.Bttv, ChatPlatform.Twitch, list), Is.EqualTo(2));
        Assert.That(book.Version, Is.EqualTo(version), "the text is not written again for nothing");

        book.Set(EmoteService.Bttv, ChatPlatform.Twitch, list.Append(Make(EmoteService.Bttv, "3", "Body")));
        Assert.That(book.Find("Body").Id, Is.EqualTo("3"));
        Assert.That(book.Version, Is.GreaterThan(version));
    }

    [TestCase("2", "Other", Description = "another name")]
    [TestCase("9", "Tail", Description = "another picture")]
    public void AListOfTheSameLength_WithAnotherEmote_IsTaken(string id, string name)
    {
        EmoteBook book = new();
        ChatEmote head = Make(EmoteService.Bttv, "1", "Head");
        book.Set(EmoteService.Bttv, ChatPlatform.Twitch, new[] { head, Make(EmoteService.Bttv, "2", "Tail") });
        book.Set(EmoteService.Bttv, ChatPlatform.Twitch, new[] { head, Make(EmoteService.Bttv, id, name) });
        Assert.That(book.Find(name).Id, Is.EqualTo(id));
    }

    [Test]
    public void ANewName_ReplacesTheOldOne()
    {
        EmoteBook book = new();
        book.Apply(Come("1", "Old"), ChatPlatform.Twitch);
        book.Apply(new EmoteChange { Service = EmoteService.SevenTv, Id = "1", NewName = "New" }, ChatPlatform.Twitch);
        Assert.That(book.Find("Old"), Is.Null);
        Assert.That(book.Find("New").Id, Is.EqualTo("1"));
        Assert.That(book.Apply(Come("1", "Newest"), ChatPlatform.Twitch), Is.EqualTo(1));
    }

    [Test]
    public void AnEmoteThatLeaves_IsGoneFromItsListOnly()
    {
        EmoteBook book = new();
        book.Apply(Come("1", "A"), ChatPlatform.Twitch);
        book.Apply(Come("1", "B"), ChatPlatform.Kick);
        EmoteChange gone = new() { Service = EmoteService.SevenTv, Id = "1" };
        Assert.That(book.Apply(gone, ChatPlatform.Kick), Is.Zero);
        Assert.That(book.Find("B"), Is.Null);
        Assert.That(book.Find("A"), Is.Not.Null);
        Assert.That(book.Apply(gone, ChatPlatform.YouTube), Is.Zero);
    }

    [Test]
    public void Forget_KeepsTheEmotesOfTheOthers()
    {
        EmoteBook book = new();
        book.Set(EmoteService.Bttv, ChatPlatform.Game, new[] { Make(EmoteService.Bttv, "g", "Global") });
        book.Apply(Come("c", "Channel"), ChatPlatform.Twitch);
        Assert.That(book.Forget(ChatPlatform.Twitch), Is.EqualTo(1));
        Assert.That(book.Find("Channel"), Is.Null);
        Assert.That(book.Find("Global"), Is.Not.Null);
    }

    [Test]
    public void SevenTvNews_TellWhatCameLeftAndChanged()
    {
        const string news = @"{""op"":0,""d"":{""type"":""emote_set.update"",""body"":{""id"":""set1"",
            ""pushed"":[{""key"":""emotes"",""value"":{""id"":""n1"",""name"":""New"",""data"":{""animated"":true}}}],
            ""updated"":[{""key"":""emotes"",""old_value"":{""id"":""u1"",""name"":""Old""},""value"":{""id"":""u1"",
                ""name"":""Changed""}}],
            ""pulled"":[{""key"":""emotes"",""old_value"":{""id"":""p1"",""name"":""Gone""}},{""key"":""name""}]}}}";
        List<EmoteChange> changes = EmoteChanges.SevenTv(JsonReader.Read(news));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(changes.Select(c => c.Id), Is.EqualTo(new[] { "p1", "n1", "u1" }));
            Assert.That(changes.Select(c => c.Added?.Name), Is.EqualTo(new[] { null, "New", "Changed" }));
            Assert.That(changes.Select(c => c.Source), Is.All.EqualTo("set1"));
            Assert.That(changes[1].Added.IsAnimated, Is.True);
            Assert.That(EmoteChanges.SevenTv(JsonReader.Read(@"{""op"":1,""d"":{""heartbeat_interval"":45000}" +
                                                             @"}")), Is.Empty);
        }
    }

    [TestCase(@"{""name"":""emote_create"",""data"":{""emote"":{""id"":""a"",""code"":""New"",""imageType"":""gif""}" +
              @",""channel"":""twitch:7""}}",
        "a", "New", "")]
    [TestCase(@"{""name"":""emote_update"",""data"":{""emote"":{""id"":""a"",""code"":""Other""},""channel"":""twitch" +
              @":7""}}", "a", null,
        "Other")]
    [TestCase(@"{""name"":""emote_delete"",""data"":{""emoteId"":""a"",""channel"":""twitch:7""}}", "a", null, "")]
    public void BttvNews_TellWhatHappened(string news, string id, string added, string newName)
    {
        EmoteChange change = EmoteChanges.Bttv(JsonReader.Read(news)).Single();
        Assert.That(new[] { change.Id, change.Added?.Name, change.NewName, change.Source },
            Is.EqualTo(new[] { id, added, newName, "twitch:7" }));
        Assert.That(EmoteChanges.Bttv(JsonReader.Read(@"{""name"":""lookup_user""}")), Is.Empty);
    }

    [Test]
    public void TheQuestions_AreReadableJson()
    {
        Assert.That(JsonReader.Read(EmoteChanges.SevenTvAsk("s1"))["d"]["condition"]["object_i" +
            "d"].Text, Is.EqualTo("s1"));
        Assert.That(JsonReader.Read(EmoteChanges.BttvAsk("7"))["data"]["name"].Text, Is.EqualTo("twitch:7"));
    }

    [TestCase("<3", "/9/")]
    [TestCase(":)", "/1/")]
    [TestCase(":-P", "/12/")]
    [TestCase("hello", "")]
    [TestCase(":x", "")]
    public void Smileys_HaveAPicture(string word, string part)
    {
        Assert.That(Emoticons.Address(word), part.Length == 0 ? Is.Empty : Does.Contain(part));
    }

    [TestCase(1, ":) :-)")]
    [TestCase(2, ":( :-(")]
    [TestCase(3, ":D :-D")]
    [TestCase(4, ">(")]
    [TestCase(5, ":| :-|")]
    [TestCase(6, "O_o o_O O_O o_o")]
    [TestCase(7, "B) B-)")]
    [TestCase(8, ":O :o :-O")]
    [TestCase(9, "<3")]
    [TestCase(10, ":/ :-/")]
    [TestCase(11, ";) ;-)")]
    [TestCase(12, ":P :p :-P")]
    [TestCase(13, ";P ;p")]
    [TestCase(14, "R)")]
    public void EverySmileyOfTwitch_HasItsOwnPicture(int number, string words)
    {
        foreach (string word in words.Split(' '))
        {
            Assert.That(Emoticons.Address(word),
                Is.EqualTo($"https://static-cdn.jtvnw.net/emoticons/v2/{number}/default/dark/2.0"), word);
        }
    }

    private static EmoteChange Come(string id, string name)
    {
        ChatEmote emote = Make(EmoteService.SevenTv, id, name);
        return new EmoteChange { Service = EmoteService.SevenTv, Id = id, Added = emote };
    }
}
