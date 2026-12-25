// RowMeter.cs - how high the rows of the chat box are.

using KydlCore.Common;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace KyStreamerChat.Features.ChatBox.Infrastructure;

/// <summary>
///     How high the rows of the chat box are, so the box ends on a whole row. Rows are counted from the newest one, at
///     the lower edge.
/// </summary>
internal sealed class RowMeter
{
    private const float Edge = 2f;
    private const float HundredthsOfText = 100f;
    private const char NewLine = '\n';
    private readonly TextMeshProUGUI _text;

    internal RowMeter(TextMeshProUGUI text)
    {
        _text = text;
        ModLog.Verbose($"RowMeter: of {text.name}");
    }

    /// How many rows a height has room for; the last one may be cut.
    internal int Fit(float height)
    {
        int rows = Mathf.CeilToInt(height / OneRow());
        if (RuleLog.IsOn() && ModLog.IsDue("RowMeter.Fit", RuleLog.DetailSeconds))
        {
            ModLog.Every("RowMeter.Fit", RuleLog.DetailSeconds, $"RowMeter.Fit: {rows} rows in {height:0}");
        }

        return rows;
    }

    /// The rows of the newest message: a long one takes several.
    internal int Newest()
    {
        TMP_TextInfo info = _text.textInfo;
        int first = info.characterCount - 1;
        while (first > 0 && info.characterInfo[first - 1].character != NewLine)
        {
            first--;
        }

        int rows = first < 0 ? 0 : info.lineCount - info.characterInfo[first].lineNumber;
        ModLog.Verbose($"RowMeter.Newest: {rows} of {info.lineCount}");
        return rows;
    }

    /// The height that shows the newest rows and nothing of the one above; empty rows count with the height of the
    /// font.
    internal float Height(int rows)
    {
        TMP_TextInfo info = _text.textInfo;
        float size = _text.fontSize;
        float row = OneRow();
        int written = info.characterCount > 0 ? Mathf.Min(rows, info.lineCount) : 0;
        float height = (rows - written) * row + PanelParts.Padding + Edge;
        if (written > 0)
        {
            height += info.lineInfo[info.lineCount - written].baseline + NameLayer.Above * size -
                      info.lineInfo[info.lineCount - 1].descender;
        }

        if (RuleLog.IsOn() && ModLog.IsDue("RowMeter.Height", RuleLog.DetailSeconds))
        {
            ModLog.Every("RowMeter.Height", RuleLog.DetailSeconds,
                $"RowMeter.Height: rows={rows}, written={written}, one row={row:0.0}, all={height:0}");
        }

        return height;
    }

    /// A height the player chose in percent rarely fits the rows: the one that would be cut in half is left out.
    internal float Whole(float height)
    {
        int lines = _text.textInfo.characterCount > 0 ? _text.textInfo.lineCount : 0;
        int rows = 0;
        while (rows < lines && Height(rows + 1) <= height)
        {
            rows++;
        }

        bool cut = rows > 0 && rows < lines;
        if (RuleLog.IsOn() && ModLog.IsDue("RowMeter.Whole", RuleLog.DetailSeconds))
        {
            ModLog.Every("RowMeter.Whole", RuleLog.DetailSeconds,
                $"RowMeter.Whole: {rows} of {lines} rows in {height:0}");
        }

        return cut ? Height(rows) : height;
    }

    private float OneRow()
    {
        FaceInfo face = _text.font.faceInfo;
        float height = face.lineHeight / face.pointSize * face.scale + _text.lineSpacing / HundredthsOfText;
        if (RuleLog.IsOn() && ModLog.IsDue("RowMeter.OneRow", RuleLog.DetailSeconds))
        {
            ModLog.Every("RowMeter.OneRow", RuleLog.DetailSeconds,
                $"RowMeter.OneRow: {height:0.00} times the text size {_text.fontSize}");
        }

        return _text.fontSize * height;
    }
}
