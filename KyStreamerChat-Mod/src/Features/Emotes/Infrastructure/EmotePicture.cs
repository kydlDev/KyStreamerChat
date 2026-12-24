// EmotePicture.cs - the picture of one emote: downloads it, reads it in the background, keeps its texture.

using System;
using System.Threading.Tasks;
using KydlCore.Common;
using KyStreamerChat.Core.Gif;
using KyStreamerChat.Features.Emotes.Domain;
using UnityEngine;
using UnityEngine.Networking;

namespace KyStreamerChat.Features.Emotes.Infrastructure;

/// <summary>
///     The picture of one emote: downloads it, reads an animation in the background, and keeps the texture. A picture
///     that cannot be loaded stays away for this game; its word is then shown as text.
/// </summary>
internal sealed class EmotePicture
{
    private const int TimeoutSeconds = 30;
    private const int MostPictures = 120;
    private readonly bool _moves;
    private Task<GifSheet> _reading;
    private UnityWebRequest _request;
    private GifSheet _sheet;

    internal EmotePicture(int number, string address, bool onTop)
    {
        Address = address;
        _moves = address.EndsWith(".gif", StringComparison.Ordinal);
        Place = new EmotePlace { Number = number, OnTop = onTop };
        ModLog.Verbose($"EmotePicture: {number} is {address}");
    }

    internal string Address { get; }
    internal EmotePlace Place { get; }
    internal Texture2D Texture { get; private set; }
    internal bool Ready => Texture != null;
    internal bool Failed { get; private set; }
    internal bool Loading => _request != null || _reading != null;

    /// The build of the text that last used it: the oldest ones leave first.
    internal int UsedIn { get; set; }

    internal bool Begin()
    {
        _request = _moves ? UnityWebRequest.Get(Address) : UnityWebRequestTexture.GetTexture(Address, true);
        _request.timeout = TimeoutSeconds;
        _request.SendWebRequest();
        ModLog.Verbose($"EmotePicture.Begin: {Address}");
        return Loading;
    }

    /// Every frame while it loads. Returns whether the picture is there now.
    internal bool Tick()
    {
        if (_request != null && _request.isDone)
        {
            FinishDownload();
        }
        else if (_reading != null && _reading.IsCompleted)
        {
            FinishReading();
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("EmotePicture.Tick", RuleLog.DetailSeconds, $"EmotePicture.Tick: {Address}, ready={Ready}");
        }

        return Ready;
    }

    /// The part of the texture that is seen at this time.
    internal Rect PartAt(double seconds)
    {
        var part = new Rect(0f, 0f, 1f, 1f);
        if (_sheet != null)
        {
            int picture = _sheet.PictureAt(seconds);
            part = new Rect(_sheet.LeftOf(picture) / (float)_sheet.Width,
                _sheet.BottomOf(picture) / (float)_sheet.Height, 1f / _sheet.Columns, 1f / _sheet.Rows);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("EmotePicture.PartAt", RuleLog.DetailSeconds, $"EmotePicture.PartAt: {Address} shows {part}");
        }

        return part;
    }

    internal bool Destroy()
    {
        bool had = Ready;
        _request?.Abort();
        _request?.Dispose();
        _request = null;
        _reading = null;
        UnityEngine.Object.Destroy(Texture);
        Texture = null;
        ModLog.Verbose($"EmotePicture.Destroy: {Address}, had a texture={had}");
        return had;
    }

    private void FinishDownload()
    {
        bool worked = _request.result == UnityWebRequest.Result.Success;
        string problem = $"{_request.responseCode} {_request.error}";
        if (worked && _moves)
        {
            byte[] file = _request.downloadHandler.data;
            _reading = Task.Run(() => GifSheet.Of(GifReader.Read(file, MostPictures)));
        }
        else
        {
            Take(worked ? DownloadHandlerTexture.GetContent(_request) : null, problem);
        }

        _request.Dispose();
        _request = null;
        ModLog.Verbose($"EmotePicture.FinishDownload: {Address}, worked={worked}, moves={_moves}, failed={Failed}");
    }

    private void FinishReading()
    {
        Texture2D texture = null;
        string problem = "";
        if (_reading.Status == TaskStatus.RanToCompletion)
        {
            _sheet = _reading.Result;
            texture = new Texture2D(_sheet.Width, _sheet.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(_sheet.Pixels);
            texture.Apply(false, true);
        }
        else
        {
            Exception reason = _reading.Exception?.GetBaseException();
            problem = $"{reason?.GetType().FullName}: {reason?.Message}";
        }

        _reading = null;
        Take(texture, problem);
        ModLog.Verbose($"EmotePicture.FinishReading: {Address}, pictures={_sheet?.Count ?? 0}, failed={Failed}");
    }

    private void Take(Texture2D texture, string problem)
    {
        Failed = texture == null;
        Texture = texture;
        if (texture != null)
        {
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.name = Address;
            Place.Shape = _sheet == null
                ? texture.width / (float)texture.height
                : _sheet.PictureWidth / (float)_sheet.PictureHeight;
        }

        ModLog.Verbose($"EmotePicture.Take: {Address}, shape={Place.Shape:0.00}, problem='{problem}'");
    }
}
