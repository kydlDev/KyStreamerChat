// EmotePicture.cs - the picture of one emote: downloads it, reads it in the background, keeps its texture.

using System;
using System.Threading.Tasks;
using KydlCore.Common;
using KyStreamerChat.Core;
using KyStreamerChat.Core.Gif;
using KyStreamerChat.Features.Emotes.Domain;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace KyStreamerChat.Features.Emotes.Infrastructure;

/// <summary>
///     The picture of one emote: downloads it, reads an animation in the background, and keeps the texture. A picture
///     that cannot be loaded stays away for this game; its word is then shown as text.
/// </summary>
internal sealed class EmotePicture
{
    private const int TimeoutSeconds = 30;
    private const int MostPictures = 120;
    private readonly bool _animated;
    private bool _asPicture;
    private BackgroundWork<GifSheet> _reading;
    private UnityWebRequest _request;
    private GifSheet _sheet;

    /// <c>animated</c>: false shows only the first picture of an emote that moves.
    internal EmotePicture(EmotePlace place, string address, bool animated)
    {
        Address = address;
        Place = place;
        _animated = animated;
        _asPicture = address.EndsWith(".png", StringComparison.Ordinal);
        ModLog.Verbose($"EmotePicture: {place.Number} is {address}, animated={animated}");
    }

    /// An icon the mod drew itself: there at once.
    internal EmotePicture(EmotePlace place, ChatIcon icon)
    {
        Address = icon.ToString();
        Place = place;
        var texture = new Texture2D(IconArt.Side, IconArt.Side, TextureFormat.RGBA32, true);
        texture.SetPixelData(IconArt.Draw(icon), 0);
        texture.Apply(true, true); // with smaller copies: it is drawn much smaller than it is
        Take(texture, "");
        ModLog.Verbose($"EmotePicture: {place.Number} is the icon {icon}");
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
        // the address may come from the chat itself: only a web address is asked
        if (Uri.TryCreate(Address, UriKind.Absolute, out Uri web) && web.Scheme == Uri.UriSchemeHttps)
        {
            _request = _asPicture ? UnityWebRequestTexture.GetTexture(web, true) : UnityWebRequest.Get(web);
            _request.timeout = TimeoutSeconds;
            _request.SendWebRequest();
        }
        else
        {
            Take(null, "this is no web address");
        }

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
        else if (_reading != null && _reading.IsOver)
        {
            FinishReading();
        }
        else
        {
            // still on its way
        }

        if (RuleLog.IsOn() && ModLog.IsDue("EmotePicture.Tick", RuleLog.DetailSeconds))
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

        if (RuleLog.IsOn() && ModLog.IsDue("EmotePicture.PartAt", RuleLog.DetailSeconds))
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
        Object.Destroy(Texture);
        Texture = null;
        ModLog.Verbose($"EmotePicture.Destroy: {Address}, had a texture={had}");
        return had;
    }

    // the address does not always say what kind of file comes: first the bytes, and when it is no GIF, as a picture
    private void FinishDownload()
    {
        bool worked = _request.result == UnityWebRequest.Result.Success;
        string problem = $"{_request.responseCode} {_request.error}";
        byte[] file = worked && !_asPicture ? _request.downloadHandler.data : null;
        Texture2D texture = worked && _asPicture ? DownloadHandlerTexture.GetContent(_request) : null;
        _request.Dispose();
        _request = null;
        if (file != null && file.Length > 0 && file[0] == 'G')
        {
            int most = _animated ? MostPictures : 1;
            _reading = new BackgroundWork<GifSheet>(Task.Run(() => GifSheet.Of(GifReader.Read(file, most))));
        }
        else if (file != null)
        {
            _asPicture = true;
            Begin();
        }
        else
        {
            Take(texture, problem);
        }

        ModLog.Verbose($"EmotePicture.FinishDownload: {Address}, worked={worked}, moves={_reading != null}, " +
                       $"failed={Failed}");
    }

    private void FinishReading()
    {
        Texture2D texture = null;
        string problem = "";
        if (_reading.Problem == null)
        {
            _sheet = _reading.Answer;
            texture = new Texture2D(_sheet.Width, _sheet.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(_sheet.Pixels);
            texture.Apply(false, true);
            _sheet.Forget();
        }
        else
        {
            problem = $"{_reading.Problem.GetType().FullName}: {_reading.Problem.Message}";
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
