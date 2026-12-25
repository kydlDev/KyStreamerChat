// YouTubeFeature.cs - reads the YouTube live chat of the channel the player typed and hands it to the chat box.

using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KyStreamerChat.Configuration;
using KyStreamerChat.Core;
using KyStreamerChat.Features.ChatBox.Domain;
using KyStreamerChat.Features.ChatBox.Infrastructure;
using KyStreamerChat.Features.YouTube.Domain;
using KyStreamerChat.Integrations.Network;

namespace KyStreamerChat.Features.YouTube.Infrastructure;

/// <summary>
///     Reads the YouTube live chat in three steps: finds the live stream of the channel, opens its chat, then asks for
///     the next part every few seconds. While the channel is not live it looks again once a minute.
/// </summary>
internal sealed class YouTubeFeature : PlatformFeature, IFeature
{
    private const double SecondsUntilLive = 60d;
    private const int MostRemembered = 4000;

    // says "no" to YouTube's optional cookies, so the page comes without a question in front of it
    private const string NoCookies = "SOCS=CAI";

    // the chat page only answers when it is told a browser version it can work with; the mod's own name stays in it
    private static readonly string Agent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 " +
        "Safari/537.36 " +
        WebQuestion.OwnName;

    private readonly RetryDelay _retry = new();
    private readonly HashSet<string> _seen = new();
    private WebAsk<YouTubeAnswer> _ask;
    private double _askAt;
    private string _handle = "";
    private string _problem = "";
    private string _token = "";
    private string _version = "";
    private string _video = "";

    internal YouTubeFeature(ChatLog log, IClock clock) : base(ChatPlatform.YouTube, log, clock)
    {
        Instance = this;
        ModLog.Verbose($"YouTubeFeature: made, id={Id}");
    }

    internal static YouTubeFeature Instance { get; private set; }

    internal override ConnectionState State
    {
        get
        {
            ConnectionState waiting = _problem.Length > 0 ? ConnectionState.Failed : ConnectionState.Opening;
            ConnectionState unfinished = Channel.Length == 0 ? ConnectionState.Closed : waiting;
            return _token.Length > 0 ? ConnectionState.Open : unfinished;
        }
    }

    internal override string Problem => _problem;

    /// The player may have typed the channel's id, viewers tag the @name.
    protected override string TagName => _handle.Length > 0 ? _handle : Channel;

    protected override ConfigEntry<bool> Switch => ModSettings.EnableYouTube;
    protected override ConfigEntry<string> ChannelSetting => ModSettings.YouTubeChannel;

    /// Hands the events of an answer to the chat box; a message that came before is left out. Returns how many were
    /// new.
    internal int Take(YouTubeAnswer answer)
    {
        int taken = 0;
        foreach (ChatEvent happened in answer.Events)
        {
            if (happened.Kind != ChatEventKind.Message || _seen.Add(happened.Message.Id))
            {
                Apply(happened);
                taken++;
            }
        }

        if (_seen.Count > MostRemembered)
        {
            _seen.Clear();
        }

        ModLog.Verbose($"YouTubeFeature.Take: {taken} of {answer.Events.Count} are new");
        return taken;
    }

    /// <inheritdoc />
    protected override string NameOf(string typed)
    {
        string name = YouTubeChannel.Name(typed);
        ModLog.Verbose($"YouTubeFeature.NameOf: returns '{name}'");
        return name;
    }

    /// <inheritdoc />
    protected override void Work(double now)
    {
        if (_ask != null && _ask.Tick())
        {
            WebAsk<YouTubeAnswer> answered = _ask;
            _ask = null;
            Use(answered, now);
        }
        else if (_ask == null && now >= _askAt)
        {
            AskNext();
        }
        else
        {
            // still on its way, or it is not time yet
        }

        if (RuleLog.IsOn() && ModLog.IsDue("YouTubeFeature.Work", RuleLog.DetailSeconds))
        {
            ModLog.Every("YouTubeFeature.Work", RuleLog.DetailSeconds,
                $"YouTubeFeature.Work: state={State}, video={_video}, next in {_askAt - now:0.0} s");
        }
    }

    /// <inheritdoc />
    protected override void Disconnect()
    {
        bool had = _ask != null;
        _ask?.Stop();
        _ask = null;
        _askAt = 0d;
        _video = "";
        _token = "";
        _handle = "";
        _problem = "";
        _seen.Clear();
        _retry.Reset();
        ModLog.Verbose($"YouTubeFeature.Disconnect: a question was open={had}");
    }

    private void AskNext()
    {
        var question = new WebQuestion(YouTubeChannel.LiveAddress(Channel));
        Func<byte[], YouTubeAnswer> read = YouTubePages.Live;
        if (_token.Length > 0)
        {
            question = new WebQuestion(YouTubeChannel.ChatFeed) { Body = YouTubeChannel.Question(_token, _version) };
            read = YouTubeChat.Read;
        }
        else if (_video.Length > 0)
        {
            question = new WebQuestion(YouTubeChannel.ChatAddress(_video));
            read = YouTubePages.Chat;
        }
        else
        {
            ModLog.Verbose($"YouTubeFeature.AskNext: looks for the live stream of {Channel}");
        }

        question.Agent = Agent;
        question.Cookie = NoCookies;
        _ask = new WebAsk<YouTubeAnswer>(question, read);
        ModLog.Verbose($"YouTubeFeature.AskNext: {question.Address}");
    }

    private void Use(WebAsk<YouTubeAnswer> answered, double now)
    {
        YouTubeAnswer answer = answered.Answer;
        if (answer == null)
        {
            GiveUp(now, _retry.Next(), answered.Problem);
        }
        else if (_token.Length > 0)
        {
            Take(answer);
            GoOn(now, answer);
        }
        else if (_video.Length > 0)
        {
            _version = answer.Version;
            GoOn(now, answer);
        }
        else if (answer.Video.Length > 0)
        {
            _video = answer.Video;
            _handle = answer.Handle;
            Joined(answer.ChannelId);
        }
        else
        {
            GiveUp(now, SecondsUntilLive, StatusText.NotLive);
        }

        ModLog.Verbose($"YouTubeFeature.Use: video={_video}, goes on={_token.Length > 0}, problem='{_problem}'");
    }

    private void GoOn(double now, YouTubeAnswer answer)
    {
        if (answer.Token.Length > 0)
        {
            _token = answer.Token;
            _askAt = now + answer.WaitSeconds;
            _problem = "";
            _retry.Reset();
        }
        else
        {
            GiveUp(now, SecondsUntilLive, StatusText.NoChat);
        }

        ModLog.Verbose($"YouTubeFeature.GoOn: next in {_askAt - now:0.0} s, problem='{_problem}'");
    }

    private void GiveUp(double now, double wait, string problem)
    {
        _video = "";
        _token = "";
        _problem = problem;
        _askAt = now + wait;
        ModLog.State("youtube chat", "connecting", "waiting", $"{problem}, next try in {wait:0} s");
    }
}
