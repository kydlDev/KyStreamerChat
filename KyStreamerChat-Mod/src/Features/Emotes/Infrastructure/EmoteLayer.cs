// EmoteLayer.cs - draws the emotes over the room the text left for them.

using System.Collections.Generic;
using KydlCore.Common;
using KyStreamerChat.Features.Emotes.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KyStreamerChat.Features.Emotes.Infrastructure;

/// <summary>
///     Draws the emotes over the room the text left for them. The images are used again for the next text, and like the
///     text they can never be hit by the mouse.
/// </summary>
internal sealed class EmoteLayer
{
    // the middle of a small letter: where an emote looks centred on its line
    private const float MiddleOfLine = 0.35f;
    private readonly List<RawImage> _images = new();
    private readonly EmotePictures _pictures;
    private readonly List<EmotePicture> _shown = new();
    private readonly TextMeshProUGUI _text;

    internal EmoteLayer(TextMeshProUGUI text, EmotePictures pictures)
    {
        _text = text;
        _pictures = pictures;
        ModLog.Verbose($"EmoteLayer: over {text.name}, pictures ready={pictures.ReadyCount}");
    }

    internal int Count => _shown.Count;

    /// After the text changed or moved. <c>size</c>: the height of an emote in text sizes. Returns how many are shown.
    internal int Arrange(float size)
    {
        _shown.Clear();
        TMP_TextInfo info = _text.textInfo;
        for (int i = 0; i < info.linkCount; i++)
        {
            TMP_LinkInfo link = info.linkInfo[i];
            foreach (int number in EmoteText.Numbers(link.GetLinkID()))
            {
                EmotePicture picture = _pictures.Numbered(number);
                if (picture != null && picture.Ready && link.linkTextLength > 0)
                {
                    float height = picture.Place.Height > 0f ? picture.Place.Height : size;
                    Put(picture, info.characterInfo, link, height * _text.fontSize);
                }
            }
        }

        for (int i = 0; i < _images.Count; i++)
        {
            _images[i].enabled = i < _shown.Count;
        }

        ModLog.Verbose($"EmoteLayer.Arrange: links={info.linkCount}, shown={_shown.Count}, images={_images.Count}");
        return _shown.Count;
    }

    /// Every frame: shows the picture of an animation that belongs to this time.
    internal int Animate(double seconds)
    {
        for (int i = 0; i < _shown.Count; i++)
        {
            Rect part = _shown[i].PartAt(seconds);
            if (_images[i].uvRect != part)
            {
                _images[i].uvRect = part;
            }
        }

        if (RuleLog.IsOn() && ModLog.IsDue("EmoteLayer.Animate", RuleLog.DetailSeconds))
        {
            ModLog.Every("EmoteLayer.Animate", RuleLog.DetailSeconds, $"EmoteLayer.Animate: shown={_shown.Count}");
        }

        return _shown.Count;
    }

    private void Put(EmotePicture picture, TMP_CharacterInfo[] characters, TMP_LinkInfo link, float height)
    {
        TMP_CharacterInfo first = characters[link.linkTextfirstCharacterIndex];
        TMP_CharacterInfo last = characters[link.linkTextfirstCharacterIndex + link.linkTextLength - 1];
        float width = height * picture.Place.Shape;
        float middle = first.lineNumber == last.lineNumber
            ? (first.origin + last.xAdvance) / 2f
            : first.origin + width / 2f;
        RawImage image = Image(_shown.Count);
        image.texture = picture.Texture;
        image.rectTransform.sizeDelta = new Vector2(width, height);
        image.rectTransform.anchoredPosition =
            new Vector2(middle, first.baseLine + MiddleOfLine * _text.fontSize);
        _shown.Add(picture);
        if (RuleLog.IsOn() && ModLog.IsDue("EmoteLayer.Put", RuleLog.StatusSeconds))
        {
            ModLog.Every("EmoteLayer.Put", RuleLog.StatusSeconds,
                $"EmoteLayer.Put: {picture.Address} at {image.rectTransform.anchoredPosition}, {width:0} x {height:0}");
        }
    }

    private RawImage Image(int index)
    {
        if (index == _images.Count)
        {
            RawImage made = new GameObject("Emote", typeof(RectTransform)).AddComponent<RawImage>();
            made.raycastTarget = false;
            RectTransform place = made.rectTransform;
            place.SetParent(_text.rectTransform, false);
            place.anchorMin = _text.rectTransform.pivot; // the characters are measured from the pivot of the text
            place.anchorMax = _text.rectTransform.pivot;
            place.pivot = new Vector2(0.5f, 0.5f);
            _images.Add(made);
        }

        if (RuleLog.IsOn() && ModLog.IsDue("EmoteLayer.Image", RuleLog.StatusSeconds))
        {
            ModLog.Every("EmoteLayer.Image", RuleLog.StatusSeconds, $"EmoteLayer.Image: {index} of {_images.Count}");
        }

        return _images[index];
    }
}
