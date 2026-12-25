// JsonReader.cs - reads the JSON answers of the chat and emote services.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace KyStreamerChat.Core.Json;

/// <summary>
///     Reads the JSON answers of the chat and emote services. An answer can be megabytes long, so call it on a
///     background task. A broken answer is a <see cref="FormatException" />.
/// </summary>
internal sealed class JsonReader
{
    internal const int MostDepth = 64;
    private const int UnicodeDigits = 4;
    private const char ObjectStart = '{', ObjectEnd = '}';

    private static readonly Dictionary<char, char> Escapes = new()
    {
        { 'n', '\n' }, { 'r', '\r' }, { 't', '\t' }, { 'b', '\b' }, { 'f', '\f' }, { '"', '"' }, { '\\', '\\' },
        { '/', '/' }
    };

    private readonly StringBuilder _part = new();
    private readonly string _text;
    private int _at;
    private int _depth;

    private JsonReader(string text)
    {
        _text = text ?? "";
        RuleLog.Verbose($"JsonReader: length={_text.Length}");
    }

    /// The answer of a web address.
    internal static JsonValue Read(byte[] answer)
    {
        JsonValue value = Read(Encoding.UTF8.GetString(answer));
        RuleLog.Verbose($"JsonReader.Read: bytes={answer.Length}, members={value.Members?.Count ?? 0}");
        return value;
    }

    /// The one value that starts at <c>from</c>; what follows it is left alone (a value inside a web page).
    internal static JsonValue ReadPart(string text, int from)
    {
        var reader = new JsonReader(text) { _at = from };
        JsonValue value = reader.ReadValue();
        RuleLog.Verbose($"JsonReader.ReadPart: from {from} to {reader._at}, members={value.Members?.Count ?? 0}");
        return value;
    }

    internal static JsonValue Read(string text)
    {
        var reader = new JsonReader(text);
        JsonValue value = reader.ReadValue();
        reader.SkipSpace();
        if (reader._at < reader._text.Length)
        {
            throw reader.Broken("text after the end");
        }

        RuleLog.Verbose($"JsonReader.Read: returns members={value.Members?.Count ?? 0}, items={value.Items.Count}");
        return value;
    }

    private JsonValue ReadValue()
    {
        SkipSpace();
        if (++_depth > MostDepth)
        {
            throw Broken("too many levels");
        }

        JsonValue value = Peek() switch
        {
            ObjectStart => ReadObject(),
            '[' => ReadList(),
            '"' => new JsonValue { Text = ReadText() },
            _ => ReadWord()
        };
        _depth--;
        if (RuleLog.Due("JsonReader.ReadValue", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JsonReader.ReadValue", RuleLog.DetailSeconds, $"JsonReader.ReadValue: until {_at}");
        }

        return value;
    }

    private JsonValue ReadObject()
    {
        var members = new Dictionary<string, JsonValue>();
        _at++;
        SkipSpace();
        while (Peek() != ObjectEnd)
        {
            string name = ReadText();
            Expect(':');
            members[name] = ReadValue();
            NextOrEnd(ObjectEnd);
        }

        _at++;
        if (RuleLog.Due("JsonReader.ReadObject", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JsonReader.ReadObject", RuleLog.DetailSeconds, $"JsonReader.ReadObject: {members.Count}");
        }

        return new JsonValue { Members = members };
    }

    private JsonValue ReadList()
    {
        var items = new List<JsonValue>();
        _at++;
        SkipSpace();
        while (Peek() != ']')
        {
            items.Add(ReadValue());
            NextOrEnd(']');
        }

        _at++;
        if (RuleLog.Due("JsonReader.ReadList", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JsonReader.ReadList", RuleLog.DetailSeconds, $"JsonReader.ReadList: {items.Count}");
        }

        return new JsonValue { Items = items };
    }

    // number, true, false or null: everything up to the next separator
    private JsonValue ReadWord()
    {
        int start = _at;
        while (_at < _text.Length && (char.IsLetterOrDigit(_text[_at]) || "+-.".IndexOf(_text[_at]) >= 0))
        {
            _at++;
        }

        string word = _text.Substring(start, _at - start);
        bool number = double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
        if (!number && word != "true" && word != "false" && word != "null")
        {
            throw Broken("no value");
        }

        if (RuleLog.Due("JsonReader.ReadWord", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JsonReader.ReadWord", RuleLog.DetailSeconds, $"JsonReader.ReadWord: {word}");
        }

        return word == "null" ? JsonValue.None : new JsonValue { Text = word };
    }

    private string ReadText()
    {
        Expect('"');
        _part.Length = 0;
        while (Peek() != '"')
        {
            char c = _text[_at++];
            _part.Append(c == '\\' ? ReadEscape() : c);
        }

        _at++;
        if (RuleLog.Due("JsonReader.ReadText", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JsonReader.ReadText", RuleLog.DetailSeconds, $"JsonReader.ReadText: length={_part.Length}");
        }

        return _part.ToString();
    }

    private char ReadEscape()
    {
        char kind = Peek();
        _at++;
        if (!Escapes.TryGetValue(kind, out char c) && kind != 'u')
        {
            throw Broken("unknown escape");
        }

        c = kind == 'u' ? ReadUnicode() : c;
        if (RuleLog.Due("JsonReader.ReadEscape", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JsonReader.ReadEscape", RuleLog.DetailSeconds, $"JsonReader.ReadEscape: {kind}");
        }

        return c;
    }

    private char ReadUnicode()
    {
        string digits = _at + UnicodeDigits <= _text.Length ? _text.Substring(_at, UnicodeDigits) : "";
        if (!ushort.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort code))
        {
            throw Broken("no character code");
        }

        _at += UnicodeDigits;
        if (RuleLog.Due("JsonReader.ReadUnicode", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JsonReader.ReadUnicode", RuleLog.DetailSeconds, $"JsonReader.ReadUnicode: {digits}");
        }

        return (char)code;
    }

    // after a member or an entry: a comma and one more, or the end
    private void NextOrEnd(char end)
    {
        SkipSpace();
        bool more = Peek() == ',';
        if (more)
        {
            _at++;
            SkipSpace();
        }

        if (more == (Peek() == end))
        {
            throw Broken("a comma or the end is missing");
        }

        if (RuleLog.Due("JsonReader.NextOrEnd", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JsonReader.NextOrEnd", RuleLog.DetailSeconds, $"JsonReader.NextOrEnd: more={more}");
        }
    }

    private void Expect(char wanted)
    {
        SkipSpace();
        if (Peek() != wanted)
        {
            throw Broken($"'{wanted}' is missing");
        }

        _at++;
        if (RuleLog.Due("JsonReader.Expect", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JsonReader.Expect", RuleLog.DetailSeconds, $"JsonReader.Expect: {wanted} at {_at}");
        }
    }

    private char Peek()
    {
        if (_at >= _text.Length)
        {
            throw Broken("it ends too early");
        }

        if (RuleLog.Due("JsonReader.Peek", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JsonReader.Peek", RuleLog.DetailSeconds, $"JsonReader.Peek: {_text[_at]} at {_at}");
        }

        return _text[_at];
    }

    private void SkipSpace()
    {
        while (_at < _text.Length && " \t\r\n".IndexOf(_text[_at]) >= 0)
        {
            _at++;
        }

        if (RuleLog.Due("JsonReader.SkipSpace", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JsonReader.SkipSpace", RuleLog.DetailSeconds, $"JsonReader.SkipSpace: at {_at}");
        }
    }

    private FormatException Broken(string why)
    {
        string text = $"broken JSON at {_at} of {_text.Length}: {why}";
        RuleLog.Verbose($"JsonReader.Broken: {text}");
        return new FormatException(text);
    }
}
