using System.Globalization;
using System.Text;

namespace AdvancedInstallerMcp.Dialogs;

// The words of a ScrollableText control, whose Text is rich text ("{\rtf1 ...}"). Paragraphs and line breaks are
// kept, fonts, colours and pictures are dropped: enough to show what the box says, not how it is formatted.
internal static class RtfText
{
    // Groups that hold no visible text.
    private static readonly HashSet<string> SkippedGroups = new(StringComparer.Ordinal)
    {
        "fonttbl", "colortbl", "stylesheet", "info", "pict", "header", "footer", "generator", "object",
    };

    static RtfText() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static string Plain(string text)
    {
        if (!text.StartsWith(@"{\rtf", StringComparison.Ordinal))
        {
            return text;
        }

        var reader = new Reader(text);
        return reader.Read();
    }

    private sealed class Reader(string text)
    {
        private readonly StringBuilder _plain = new();
        private Encoding _ansi = Encoding.Latin1; // until \ansicpg says which code page the \'hh bytes are in
        private int _position;
        private int _depth;
        private int _skipFrom = int.MaxValue; // the depth of the group being skipped

        public string Read()
        {
            while (_position < text.Length)
            {
                var c = text[_position++];
                switch (c)
                {
                    case '{':
                        _depth++;
                        break;
                    case '}':
                        if (_depth == _skipFrom)
                        {
                            _skipFrom = int.MaxValue;
                        }

                        _depth--;
                        break;
                    case '\r' or '\n':
                        break;
                    case '\\' when _position < text.Length:
                        ControlSequence();
                        break;
                    default:
                        Append(c);
                        break;
                }
            }

            return _plain.ToString().Trim();
        }

        private void Append(char c)
        {
            if (_depth < _skipFrom)
            {
                _plain.Append(c);
            }
        }

        private void SkipGroup() => _skipFrom = Math.Min(_skipFrom, _depth);

        // What follows a backslash.
        private void ControlSequence()
        {
            var c = text[_position];
            if (c is '\\' or '{' or '}')
            {
                Append(c);
                _position++;
            }
            else if (c == '*')
            {
                SkipGroup(); // {\*\destination ...}: an optional group a reader may ignore
                _position++;
            }
            else if (c == '\'')
            {
                if (TryReadHexByte(out var code))
                {
                    Append(_ansi.GetString([code])[0]);
                }
            }
            else if (char.IsAsciiLetter(c))
            {
                ControlWord();
            }
            else
            {
                _position++; // a control symbol such as \~ or \-
            }
        }

        // 'hh at the current position. Moves past it.
        private bool TryReadHexByte(out byte code)
        {
            var parsed = byte.TryParse(text.AsSpan(_position + 1, Math.Min(2, text.Length - _position - 1)),
                NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code);
            _position = Math.Min(text.Length, _position + 3);
            return parsed;
        }

        private void ControlWord()
        {
            var start = _position;
            while (_position < text.Length && char.IsAsciiLetter(text[_position]))
            {
                _position++;
            }

            var word = text[start.._position];
            var numberStart = _position;
            if (_position < text.Length && (text[_position] == '-' || char.IsAsciiDigit(text[_position])))
            {
                _position++;
                while (_position < text.Length && char.IsAsciiDigit(text[_position]))
                {
                    _position++;
                }
            }

            var hasNumber = int.TryParse(text.AsSpan(numberStart, _position - numberStart), NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out var number);
            if (_position < text.Length && text[_position] == ' ')
            {
                _position++; // the space that ends a control word is not text
            }

            switch (word)
            {
                case "par" or "line":
                    Append('\n');
                    break;
                case "tab":
                    Append('\t');
                    break;
                case "ansicpg" when hasNumber:
                    try
                    {
                        _ansi = Encoding.GetEncoding(number);
                    }
                    catch (Exception e) when (e is ArgumentException or NotSupportedException)
                    {
                        // An unknown code page: keep the default.
                    }

                    break;
                case "u" when hasNumber:
                    Append((char)(number < 0 ? number + 65536 : number));
                    SkipUnicodeFallback();
                    break;
                default:
                    if (SkippedGroups.Contains(word))
                    {
                        SkipGroup();
                    }

                    break;
            }
        }

        // After a Unicode character comes one replacement for readers without Unicode: a character or a 'hh byte.
        private void SkipUnicodeFallback()
        {
            if (_position >= text.Length)
            {
                return;
            }

            if (text[_position] == '\\' && _position + 1 < text.Length && text[_position + 1] == '\'')
            {
                _position++;
                TryReadHexByte(out _);
            }
            else if (text[_position] is not ('\\' or '{' or '}'))
            {
                _position++;
            }
        }
    }
}
