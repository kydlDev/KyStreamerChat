// YouTubeTests.cs - unit tests of the YouTube channel name, the pages and the chat.

using System.Linq;
using System.Text;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.YouTube.Domain;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the YouTube channel name, the pages and the chat.</summary>
[TestFixture]
public class YouTubeTests
{
    private const string ChannelId = "UC1234567890123456789012";

    private static byte[] Bytes(string text)
    {
        return Encoding.UTF8.GetBytes(text);
    }

    private static YouTubeAnswer Chat(string actions, string next = @"{""timedContinuationData"":{""timeoutMs"":2500" +
                                                                    @",""continuation"":""T2""}}")
    {
        return YouTubeChat.Read(Bytes(
            $@"{{""continuationContents"":{{""liveChatContinuation"":{{""continuations"":[{next}],""actions"":" +
            $@"[{actions}]}}}}}}"));
    }

    [TestCase("MyChannel", "@MyChannel")]
    [TestCase("@my.channel-1", "@my.channel-1")]
    [TestCase("https://www.youtube.com/@Name/live", "@Name")]
    [TestCase("youtube.com/channel/" + ChannelId + "?x=1", ChannelId)]
    [TestCase(ChannelId, ChannelId)]
    [TestCase("two words", "")]
    [TestCase("", "")]
    [TestCase(null, "")]
    public void Name_IsFoundInWhatThePlayerTyped(string typed, string expected)
    {
        Assert.That(YouTubeChannel.Name(typed), Is.EqualTo(expected));
    }

    [Test]
    public void Addresses_LeadToTheLiveStreamAndItsChat()
    {
        Assert.That(YouTubeChannel.LiveAddress("@Name"), Is.EqualTo("https://www.youtube.com/@Name/live"));
        Assert.That(YouTubeChannel.LiveAddress(ChannelId), Is.EqualTo($"https://www.youtube.com/channel/{ChannelId}" +
                                                                      $"/live"));
        Assert.That(YouTubeChannel.ChatAddress("abc"), Is.EqualTo("https://www.youtube.com/live_chat?v=abc&is_popout=" +
                                                                  "1"));
        JsonValue question = JsonReader.Read(YouTubeChannel.Question("T1", "2.1"));
        Assert.That(question["continuation"].Text + question["context"]["client"]["clientVersio" +
            "n"].Text, Is.EqualTo("T12.1"));
    }

    [Test]
    public void LivePage_TellsTheVideo_OnlyWhileTheChannelIsLive()
    {
        string page = $@"<link rel=""canonical"" href=""https://www.youtube.com/watch?v=abc-DEF_123""> " +
                      $@"""channelId"":""{ChannelId}""";
        YouTubeAnswer live = YouTubePages.Live(Bytes(page));
        Assert.That(live.Video, Is.EqualTo("abc-DEF_123"));
        Assert.That(live.ChannelId, Is.EqualTo(ChannelId));
        Assert.That(YouTubePages.Live(Bytes(@"<link rel=""canonical"" " +
                                            @"href=""https://www.youtube.com/@Name"">")).Video, Is.Empty);
    }

    [Test]
    public void ChatPage_LeadsToAllMessages_NotOnlyTheTopOnes()
    {
        const string page = @"<script>""INNERTUBE_CLIENT_VERSION"":""2.2026.1""; window[""ytInitialData""] = " +
                            @"{""contents"":{""liveChatRenderer"":{
            ""continuations"":[{""invalidationContinuationData"":{""continuation"":""TOP""}}],
            ""header"":{""liveChatHeaderRenderer"":{""viewSelector"":{""sortFilterSubMenuRenderer"":{""subMenuItems"":[
              {""continuation"":{""reloadContinuationData"":{""continuation"":""TOP""}}},
              {""continuation"":{""reloadContinuationData"":{""continuation"":""ALL""}}}]}}}}}}};</script> more";
        YouTubeAnswer chat = YouTubePages.Chat(Bytes(page));
        Assert.That(chat.Token + chat.Version, Is.EqualTo("ALL2.2026.1"));
        const string plain = @"ytInitialData = " +
                             @"{""contents"":{""liveChatRenderer"":{""continuations"":[{""a"":{""continuation"":""ON" +
                             @"E""}}]}}};";
        Assert.That(YouTubePages.Chat(Bytes(plain)).Token, Is.EqualTo("ONE"));
        Assert.That(YouTubePages.Chat(Bytes("update your browser")).Token, Is.Empty);
    }

    [Test]
    public void AMessage_CarriesEverythingTheBoxNeeds()
    {
        YouTubeAnswer answer = Chat(@"{""addChatItemAction"":{""item"":{""liveChatTextMessageRenderer"":{""id"":""m1"",
            ""authorExternalChannelId"":""UCa"",""authorName"":{""simpleText"":""@Ann""},
            ""authorBadges"":[{""liveChatAuthorBadgeRenderer"":{""icon"":{""iconType"":""MODERATOR""}}}],
            ""message"":{""runs"":[{""text"":""hi""},{""emoji"":{""emojiId"":""\ud83d\ude00"",
                ""shortcuts"":["":grin:""],""image"":{""thumbnails"":[{""url"":""s""},{""url"":""big""}]}}},
              {""emoji"":{""emojiId"":""UCx/1"",""isCustomEmoji"":true,""shortcuts"":["":_cat:""],
                  ""image"":{""thumbnails"":[{""url"":""cat""}]}}}]}}}}}");
        ChatMessage message = answer.Events.Single().Message;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(new[] { message.Id, message.UserId, message.Author }, Is.EqualTo(new[] { "m1", "UCa", "Ann" }));
            Assert.That(TextCleaner.Tidy(message.Text), Is.EqualTo("hi \U0001F600 :_cat:"));
            Assert.That(message.Emotes["\U0001F600"] + message.Emotes[":_cat:"], Is.EqualTo("bigcat"));
            Assert.That(message.IsModerator, Is.True);
            Assert.That(message.Platform, Is.EqualTo(ChatPlatform.YouTube));
        }
    }

    [Test]
    public void AnEmojiMadeOfParts_IsWrittenWithItsName()
    {
        YouTubeAnswer answer = Chat(@"{""addChatItemAction"":{""item"":{""liveChatTextMessageRenderer"":{""i" +
                                    @"d"":""m"",""message"":{""runs"":[
            {""emoji"":{""emojiId"":""\u2764\u200d\ud83d\udd25"",""shortcuts"":["":heart_on_fire:""],
                ""image"":{""thumbnails"":[{""url"":""u""}]}}}]}}}}}");
        Assert.That(answer.Events.Single().Message.Text, Is.EqualTo(":heart_on_fire:"));
    }

    [TestCase(@"{""customThumbnail"":{""thumbnails"":[{""url"":""u""}]},""tooltip"":""Member (1 year)""}", true)]
    [TestCase(@"{""icon"":{""iconType"":""VERIFIED""},""tooltip"":""Verified""}", false)]
    [TestCase(@"{""icon"":{""iconType"":""MODERATOR""}}", false)]
    public void AMessage_KnowsAMember(string badge, bool expected)
    {
        YouTubeAnswer answer = Chat(@"{""addChatItemAction"":{""item"":{""liveChatTextMessageRenderer"":{""id"":""m"",
            ""authorBadges"":[{""liveChatAuthorBadgeRenderer"":" + badge + "}]}}}}");
        Assert.That(answer.Events.Single().Message.IsSubscriber, Is.EqualTo(expected));
    }

    [Test]
    public void WhatAMemberWritesWithTheMembership_IsAMessage()
    {
        const string start = @"{""addChatItemAction"":{""item"":{""liveChatMembershipItemRenderer"":{""id"":""m"",";
        const string name = @"""authorName"":{""simpleText"":""@Ann""}";
        ChatMessage message = Chat(start + name + @",""message"":{""runs"":[{""text"":""a " +
                                   @"year!""}]}}}}}").Events.Single().Message;
        Assert.That(new[] { message.Author, message.Text }, Is.EqualTo(new[] { "Ann", "a year!" }));
        ChatMessage quiet = Chat(start + name + "}}}}").Events.Single().Message;
        Assert.That($"{quiet.Support} {quiet.SupportCount}", Is.EqualTo("Subscribed 0"), "new, and writes nothing");
    }

    [Test]
    public void AnotherLinkToAVideo_IsNotTheLiveStream()
    {
        Assert.That(YouTubePages.Live(Bytes(@"<a href=""https://www.youtube.com/watch?v=abc-DEF_123"">")).Video,
            Is.Empty);
    }

    [Test]
    public void TheFirstDataOfAPage_IsTheChat()
    {
        const string page = @"ytInitialData = {""contents"":{""liveChatRenderer"":{""continuations"":[" +
                            @"{""a"":{""continuation"":""ONE""}}]}}}; ytInitialData = {};";
        Assert.That(YouTubePages.Chat(Bytes(page)).Token, Is.EqualTo("ONE"));
    }

    [TestCase(1, true)]
    [TestCase(60, true)]
    [TestCase(61, false)]
    public void ANameOfAnyUsualLength_IsRead(int length, bool read)
    {
        string name = "@" + new string('a', length);
        string page = $@"""channelId"":""{ChannelId}"" ""browseId"":""{ChannelId}"",""canonicalBaseUrl"":""/{name}""";
        Assert.That(YouTubePages.Live(Bytes(page)).Handle, Is.EqualTo(read ? name : ""));
    }

    [TestCase(@"/@Name/streams"" ""x""", "")]
    [TestCase(@"/@Name"" ""x""", "@Name")]
    public void AName_EndsWhereTheAddressEnds(string address, string expected)
    {
        string page = $@"""channelId"":""{ChannelId}"" ""browseId"":""{ChannelId}"",""canonicalBaseUrl"":""{address}";
        Assert.That(YouTubePages.Live(Bytes(page)).Handle, Is.EqualTo(expected));
    }

    [Test]
    public void LivePage_TellsTheNameViewersTag()
    {
        string page = $@"""channelId"":""{ChannelId}"" ""browseId"":""UCother"",""canonicalBaseUrl"":""/@Other"" " +
                      $@"""browseId"":""{ChannelId}"",""canonicalBaseUrl"":""/@My.Name""";
        Assert.That(YouTubePages.Live(Bytes(page)).Handle, Is.EqualTo("@My.Name"));
        Assert.That(YouTubePages.Live(Bytes("nothing")).Handle, Is.Empty);
    }

    [Test]
    public void APaidMessage_ShowsTheAmount()
    {
        YouTubeAnswer answer = Chat(@"{""addChatItemAction"":{""item"":{""liveChatPaidMessageRenderer"":{""id"":""m"",
            ""purchaseAmountText"":{""simpleText"":""5,00 \u20ac""},
                ""message"":{""runs"":[{""text"":""thanks""}]}}}}}");
        ChatMessage message = answer.Events.Single().Message;
        Assert.That($"{message.Support} {message.SupportAmount}: {message.Text}", Is.EqualTo("Money 5,00 \u20ac: " +
            "thanks"));
    }

    [TestCase(@"""liveChatPaidStickerRenderer"":{""authorName"":{""simpleText"":""@Ann""},""purchaseAmountText"":{""s" +
              @"impleText"":""$2.00""}}",
        "Ann Money $2.00")]
    [TestCase(@"""liveChatMembershipItemRenderer"":{""authorName"":{""simpleText"":""@Ann""},
        ""headerPrimaryText"":{""runs"":[{""text"":""Member for ""},{""text"":""10""},
        {""text"":"" months""}]}}", "Ann Subscribed 10")]
    [TestCase(@"""liveChatSponsorshipsGiftPurchaseAnnouncementRenderer"":{""id"":""g"",""header"":{""liveChatSponsors" +
              @"hipsHeaderRenderer"":{
        ""authorName"":{""simpleText"":""@Ann""},""primaryText"":{""runs"":[{""text"":""Sent ""},{""text"":""20""},
        {""text"":"" ""},
        {""text"":""5 Lives""},{""text"":"" gift memberships""}]}}}}", "Ann Gifted 20")]
    [TestCase(@"""giftMessageViewModel"":{""text"":{""content"":""sent Treat""},""authorName"":{""content"":""@Ann " +
              @"""}}", "Ann Item sent Treat")]
    public void WhatAViewerDoesForTheStreamer_IsAMessage(string item, string expected)
    {
        ChatMessage message = Chat(@"{""addChatItemAction"":{""item"":{" + item + "}}}").Events.Single().Message;
        Assert.That($"{message.Author} {message.Support} {SupportText.Value(message)}", Is.EqualTo(expected));
        Assert.That(message.Text, Is.Empty);
    }

    private static YouTubeAnswer Banner(string runs)
    {
        return Chat(@"{""addBannerToLiveChatCommand"":{""bannerRenderer"":{""liveChatBannerRenderer"":{""actionI" +
                    @"d"":""b1"",""contents"":{
            ""liveChatBannerRedirectRenderer"":{""bannerMessage"":{""runs"":[" + runs + "]}}}}}}}");
    }

    [Test]
    public void ARaid_SaysWhoComes()
    {
        ChatMessage raid = Banner(@"{""text"":""@Ann""},{""text"":"" and their viewers just joined. Say hello!""}")
            .Events.Single().Message;
        Assert.That($"{raid.Author} {raid.Support} {raid.Id}", Is.EqualTo("Ann Raid raid b1@Ann"));
        Assert.That(Banner(@"{""text"":""People are going to watch something from " +
                           @"""},{""text"":""@Ann""}").Events, Is.Empty,
            "this channel sends its own viewers away");
    }

    [Test]
    public void EverybodyWhoGotAMembership_IsNotShown()
    {
        const string got = @"{""addChatItemAction"":{""item"":{""liveChatSponsorshipsGiftRedemptionAnnouncementRender" +
                           @"er"":{""id"":""r""}}}}";
        Assert.That(Chat(got).Events, Is.Empty);
    }

    [Test]
    public void Removals_AreFound_AndEverythingElseIsLeftOut()
    {
        YouTubeAnswer answer = Chat(@"{""removeChatItemAction"":{""targetItemId"":""m1""}},{""removeChatItemByAuthorA" +
                                    @"ction"":{""externalChannelId"":""UCa""}},
            {""addBannerToLiveChatCommand"":{}},
                {""addChatItemAction"":{""item"":{""liveChatPlaceholderItemRenderer"":{""id"":""p""}}}}");
        Assert.That(answer.Events.Select(e => $"{e.Kind} {e.Subject}"),
            Is.EqualTo(new[] { "MessageDeleted m1", "UserCleared UCa" }));
    }

    [TestCase(@"{""timedContinuationData"":{""timeoutMs"":2500,""continuation"":""T2""}}", "T2", 2.5d)]
    [TestCase(@"{""invalidationContinuationData"":{""timeoutMs"":""10000"",""continuation"":""T3""}}", "T3", 4d)]
    [TestCase(@"{""timedContinuationData"":{""timeoutMs"":0,""continuation"":""T4""}}", "T4", 1d)]
    [TestCase(@"{""reloadContinuationData"":{""continuation"":""T5""}}", "T5", 4d)]
    [TestCase("", "", 4d)]
    public void Next_SaysWhereTheChatGoesOn(string next, string token, double wait)
    {
        YouTubeAnswer answer = Chat("", next);
        Assert.That(answer.Token, Is.EqualTo(token));
        Assert.That(answer.WaitSeconds, Is.EqualTo(wait));
    }
}
