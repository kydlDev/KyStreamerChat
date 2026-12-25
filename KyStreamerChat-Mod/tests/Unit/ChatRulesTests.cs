// ChatRulesTests.cs - unit tests of the layouts, the fading and the place of the chat box.

using KyStreamerChat.Features.ChatBox.Domain;

namespace KyStreamerChat.Tests.Unit;

/// <summary>Unit tests of the layouts, the fading and the place of the chat box.</summary>
[TestFixture]
internal class ChatRulesTests
{
    private static readonly BoxRect Game = new(100f, 50f, 400f, 200f);
    private static readonly BoxRect Screen = new(0f, 0f, 1920f, 1080f);

    [Test]
    public void Rows_DecideTheHeight_WhenThePlayerChoseThem()
    {
        Assert.That(BoxRules.Place(Game, Screen, true, new BoxWishes { RowsHeight = 90f }).Height, Is.EqualTo(90f));
        Assert.That(BoxRules.Place(Game, Screen, true, new BoxWishes()).Height, Is.EqualTo(Game.Height));
        BoxWishes longMessage = new() { RowsHeight = 90f, LeastHeight = 240f };
        Assert.That(BoxRules.Place(Game, Screen, true, longMessage).Height, Is.EqualTo(240f), "shown whole");
        Assert.That(BoxRules.Place(Game, Screen, true, new BoxWishes { RowsHeight = 5000f }).Height, Is.EqualTo(
            Screen.Height));
    }

    [TestCase(false, false, true)]
    [TestCase(true, false, false)]
    [TestCase(false, true, false)]
    [TestCase(true, true, false)]
    public void InPlace_TheGameChatComesFirst(bool gameOpen, bool typing, bool stream)
    {
        LayoutPlan plan = LayoutRules.Plan(ChatLayout.InPlaceOfGameChat, ChatView.AllChats, gameOpen, typing);
        Assert.That(plan.ToString(),
            Is.EqualTo($"stream={stream}, gameHidden=False, above=False, gameLines=False"));
    }

    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void Above_BothAreShown(bool gameOpen, bool typing)
    {
        LayoutPlan plan = LayoutRules.Plan(ChatLayout.AboveGameChat, ChatView.GameChatOnly, gameOpen, typing);
        Assert.That(plan.ToString(), Is.EqualTo("stream=True, gameHidden=False, above=True, gameLines=False"));
    }

    [TestCase(ChatView.AllChats, true, true, true)]
    [TestCase(ChatView.StreamerChatOnly, true, true, false)]
    [TestCase(ChatView.GameChatOnly, false, false, false)]
    public void Tabs_ShowWhatThePlayerChose(ChatView view, bool stream, bool gameHidden, bool gameLines)
    {
        LayoutPlan plan = LayoutRules.Plan(ChatLayout.Tabs, view, true, false);
        Assert.That(plan.ToString(),
            Is.EqualTo($"stream={stream}, gameHidden={gameHidden}, above=False, gameLines={gameLines}"));
    }

    [Test]
    public void Tabs_TypingAlwaysOpensTheGameChat([Values] ChatView view)
    {
        LayoutPlan plan = LayoutRules.Plan(ChatLayout.Tabs, view, true, true);
        Assert.That(plan.ShowStream || plan.HideGameChat, Is.False);
    }

    [TestCase(FadeDelay.AlwaysVisible, 100000d, 1f)]
    [TestCase(FadeDelay.AlwaysVisible, double.PositiveInfinity, 1f)]
    [TestCase(FadeDelay.After15Seconds, 0d, 1f)]
    [TestCase(FadeDelay.After15Seconds, 15d, 1f)]
    [TestCase(FadeDelay.After15Seconds, 15.75d, 0.5f)]
    [TestCase(FadeDelay.After15Seconds, 16.5d, 0f)]
    [TestCase(FadeDelay.After30Seconds, 30.75d, 0.5f)]
    [TestCase(FadeDelay.After45Seconds, 45.75d, 0.5f)]
    [TestCase(FadeDelay.After60Seconds, 60.75d, 0.5f)]
    [TestCase(FadeDelay.After60Seconds, double.PositiveInfinity, 0f)]
    public void Fade_FollowsTheChosenTime(FadeDelay delay, double age, float expected)
    {
        Assert.That(FadeRules.Alpha(delay, age), Is.EqualTo(expected).Within(0.001f));
    }

    [Test]
    public void Place_IsTheGameChat_WithoutWishes()
    {
        Assert.That(BoxRules.Place(Game, Screen, false, new BoxWishes()).ToString(), Is.EqualTo(Game.ToString()));
    }

    [Test]
    public void Place_Above_StartsOverTheGameChat()
    {
        BoxRect box = BoxRules.Place(Game, Screen, true, new BoxWishes());
        Assert.That(box.ToString(), Is.EqualTo("x=100, y=258, width=400, height=200"));
    }

    [Test]
    public void Place_FollowsTheWishes()
    {
        BoxWishes wishes = new() { WidthPercent = 50, HeightPercent = 200, MoveRight = 30, MoveUp = -20 };
        Assert.That(BoxRules.Place(Game, Screen, false, wishes).ToString(),
            Is.EqualTo("x=130, y=30, width=200, height=400"));
    }

    [TestCase(5000, 5000, "x=1520, y=880, width=400, height=200")]
    [TestCase(-5000, -5000, "x=0, y=0, width=400, height=200")]
    public void Place_NeverLeavesTheScreen(int right, int up, string expected)
    {
        BoxWishes wishes = new() { MoveRight = right, MoveUp = up };
        Assert.That(BoxRules.Place(Game, Screen, false, wishes).ToString(), Is.EqualTo(expected));
    }

    [Test]
    public void Place_IsNeverBiggerThanTheScreen()
    {
        BoxWishes wishes = new() { WidthPercent = 900, HeightPercent = 900 };
        Assert.That(BoxRules.Place(Game, Screen, false, wishes).ToString(), Is.EqualTo(Screen.ToString()));
    }

    [Test]
    public void Place_KeepsItsSize_WhenTheScreenHasNone()
    {
        // Valheim's menu root is 0 x 0: the box was there, but nobody could see it (2026-12-24)
        BoxRect box = BoxRules.Place(Game, new BoxRect(0f, 0f, 0f, 0f), false, new BoxWishes());
        Assert.That(box.ToString(), Is.EqualTo(Game.ToString()));
    }

    [Test]
    public void Place_WorksOnAScreenMeasuredFromItsMiddle()
    {
        BoxRect screen = new(-960f, -540f, 1920f, 1080f);
        BoxRect box = BoxRules.Place(new BoxRect(500f, -500f, 400f, 200f), screen, false,
            new BoxWishes { MoveRight = 900 });
        Assert.That(box.ToString(), Is.EqualTo("x=560, y=-500, width=400, height=200"));
    }
}
