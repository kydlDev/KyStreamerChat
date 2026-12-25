// WebAsk.cs - asks a web address once and reads the answer in the background.

using System;
using System.Text;
using System.Threading.Tasks;
using KydlCore.Common;
using KyStreamerChat.Core;
using UnityEngine.Networking;

namespace KyStreamerChat.Integrations.Network;

/// <summary>
///     Asks a web address once and reads the answer in the background, so a big answer never holds up the game. Every
///     request says honestly which program it comes from.
/// </summary>
/// <typeparam name="T">What the answer is read into.</typeparam>
internal sealed class WebAsk<T> where T : class
{
    internal const long NotFound = 404;
    private const int TimeoutSeconds = 30;
    private readonly string _address;
    private readonly Func<byte[], T> _read;
    private BackgroundWork<T> _reading;
    private UnityWebRequest _request;

    /// <c>read</c> runs in the background.
    internal WebAsk(WebQuestion question, Func<byte[], T> read)
    {
        _address = question.Address;
        _read = read;
        _request = question.Body == null ? UnityWebRequest.Get(new Uri(_address)) : Post(_address, question.Body);
        _request.timeout = TimeoutSeconds;
        _request.SetRequestHeader("User-Agent", question.Agent);
        _request.SetRequestHeader("Accept-Language", "en");
        if (question.Cookie != null)
        {
            _request.SetRequestHeader("Cookie", question.Cookie);
        }

        _request.SendWebRequest();
        ModLog.Verbose($"WebAsk: {_address}, sends={question.Body?.Length ?? 0} characters");
    }

    /// The answer; null until it is there, and when it failed.
    internal T Answer { get; private set; }

    /// Why there is no answer; empty when it worked.
    internal string Problem { get; private set; } = "";

    internal long Status { get; private set; }

    /// Every frame. Returns whether it is over, with an Answer or a Problem.
    internal bool Tick()
    {
        if (_request != null && _request.isDone)
        {
            FinishDownload();
        }
        else if (_reading != null && _reading.IsOver)
        {
            FinishReading();
        }
        else
        {
            // still on its way
        }

        bool over = _request == null && _reading == null;
        if (RuleLog.IsOn() && ModLog.IsDue("WebAsk.Tick", RuleLog.DetailSeconds))
        {
            ModLog.Every("WebAsk.Tick", RuleLog.DetailSeconds, $"WebAsk.Tick: {_address}, over={over}");
        }

        return over;
    }

    /// Nobody needs the answer any more. Returns whether it was still on its way.
    internal bool Stop()
    {
        bool running = _request != null || _reading != null;
        _request?.Abort();
        _request?.Dispose();
        _request = null;
        _reading = null;
        ModLog.Verbose($"WebAsk.Stop: {_address}, was running={running}");
        return running;
    }

    private static UnityWebRequest Post(string address, string body)
    {
        var request = new UnityWebRequest(new Uri(address), UnityWebRequest.kHttpVerbPOST)
        {
            uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)) { contentType = "application/json" },
            downloadHandler = new DownloadHandlerBuffer()
        };
        ModLog.Verbose($"WebAsk.Post: {address}, length={body.Length}");
        return request;
    }

    private void FinishDownload()
    {
        Status = _request.responseCode;
        if (_request.result == UnityWebRequest.Result.Success)
        {
            byte[] answer = _request.downloadHandler.data ?? Array.Empty<byte>();
            _reading = new BackgroundWork<T>(Task.Run(() => _read(answer)));
        }
        else
        {
            Problem = $"{Status} {_request.error}";
        }

        _request.Dispose();
        _request = null;
        ModLog.Verbose($"WebAsk.FinishDownload: {_address}, status={Status}, problem='{Problem}'");
    }

    private void FinishReading()
    {
        if (_reading.Problem == null)
        {
            Answer = _reading.Answer;
        }
        else
        {
            Problem = $"{_reading.Problem.GetType().FullName}: {_reading.Problem.Message}";
        }

        _reading = null;
        ModLog.Verbose($"WebAsk.FinishReading: {_address}, answer={Answer != null}, problem='{Problem}'");
    }
}
