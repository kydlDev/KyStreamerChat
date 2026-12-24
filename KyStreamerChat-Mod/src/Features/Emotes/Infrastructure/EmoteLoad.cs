// EmoteLoad.cs - downloads one emote list and reads it in the background.

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using KydlCore.Common;
using KyStreamerChat.Core;
using KyStreamerChat.Core.Json;
using KyStreamerChat.Features.Emotes.Domain;
using UnityEngine.Networking;

namespace KyStreamerChat.Features.Emotes.Infrastructure;

/// <summary>
///     Downloads one emote list and reads it in the background (a list can be megabytes long). When that fails it tries
///     again by itself, after a longer wait each time. A service that does not know the channel has no emotes for it.
/// </summary>
internal sealed class EmoteLoad
{
    private const int TimeoutSeconds = 30;
    private const long NotFound = 404;
    private readonly string _address;
    private readonly RetryDelay _retry = new();
    private Task<List<ChatEmote>> _reading;
    private UnityWebRequest _request;
    private double _startAt;

    internal EmoteLoad(EmoteService service, string twitchId)
    {
        Service = service;
        OfChannel = twitchId.Length > 0;
        _address = EmoteAddresses.List(service, twitchId);
        ModLog.Verbose($"EmoteLoad: {service}, channel={OfChannel}");
    }

    internal EmoteService Service { get; }
    internal bool OfChannel { get; }

    /// The list, once Tick said it is there.
    internal List<ChatEmote> Emotes { get; private set; } = new();

    /// Every frame. Returns whether the list is there.
    internal bool Tick(double now)
    {
        bool done = false;
        if (_reading != null)
        {
            done = FinishReading(now);
        }
        else if (_request != null)
        {
            done = FinishDownload(now);
        }
        else if (now >= _startAt)
        {
            _request = UnityWebRequest.Get(_address);
            _request.timeout = TimeoutSeconds;
            _request.SendWebRequest();
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every($"EmoteLoad.Tick {_address}", RuleLog.DetailSeconds, $"EmoteLoad.Tick: {_address}, " +
                $"done={done}");
        }

        return done;
    }

    /// Ends the download. Returns whether one was running.
    internal bool Stop()
    {
        bool running = _request != null;
        _request?.Abort();
        _request?.Dispose();
        _request = null;
        _reading = null;
        ModLog.Verbose($"EmoteLoad.Stop: {_address}, was running={running}");
        return running;
    }

    private bool FinishDownload(double now)
    {
        bool unknown = false;
        if (_request.isDone)
        {
            unknown = _request.responseCode == NotFound;
            byte[] answer = _request.result == UnityWebRequest.Result.Success ? _request.downloadHandler.data : null;
            string problem = $"{_request.responseCode} {_request.error}";
            Stop();
            if (answer != null)
            {
                _reading = Task.Run(() => ReadList(Service, answer));
            }
            else if (!unknown)
            {
                TryLater(now, problem);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("EmoteLoad.FinishDownload", RuleLog.DetailSeconds,
                $"EmoteLoad.FinishDownload: {_address}, reading={_reading != null}, unknown channel={unknown}");
        }

        return unknown;
    }

    private bool FinishReading(double now)
    {
        bool read = _reading.Status == TaskStatus.RanToCompletion;
        if (read)
        {
            Emotes = _reading.Result;
        }
        else if (_reading.IsCompleted)
        {
            Exception reason = _reading.Exception?.GetBaseException();
            TryLater(now, $"{reason?.GetType().FullName}: {reason?.Message}");
        }

        ModLog.Verbose($"EmoteLoad.FinishReading: {_address}, read={read}, emotes={Emotes.Count}");
        return read;
    }

    private void TryLater(double now, string problem)
    {
        double wait = _retry.Next();
        _startAt = now + wait;
        _reading = null;
        ModLog.State($"emote list {Service}", "loading", "failed", $"{problem}, next try in {wait:0} s");
    }

    // runs in the background
    private static List<ChatEmote> ReadList(EmoteService service, byte[] answer)
    {
        JsonValue list = JsonReader.Read(Encoding.UTF8.GetString(answer));
        List<ChatEmote> emotes = service switch
        {
            EmoteService.Bttv => EmoteLists.Bttv(list),
            EmoteService.SevenTv => EmoteLists.SevenTv(list),
            _ => EmoteLists.Ffz(list)
        };
        RuleLog.Verbose($"EmoteLoad.ReadList: {service}, bytes={answer.Length}, returns {emotes.Count}");
        return emotes;
    }
}
