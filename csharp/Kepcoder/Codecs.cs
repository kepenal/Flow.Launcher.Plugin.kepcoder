using System.Globalization;
using System.Net;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace Kepcoder;

public sealed record Codec(string Name, string Label, string[] Aliases, Func<string, string> Encoder, Func<string, byte[]> Decoder)
{
    public string Encode(string text) => Guard(() => Encoder(text));

    public byte[] Decode(string value) => Guard(() => Decoder(value));

    private static T Guard<T>(Func<T> action)
    {
        try { return action(); }
        catch (Exception e) when (e is ArgumentException or OverflowException or KeyNotFoundException)
        {
            throw new FormatException(e.Message, e);
        }
    }
}

public static class Codecs
{
    private const string Base58Alphabet = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private const string Base85Alphabet =
        "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz!#$%&()*+-;<=>?@^_`{|}~";
    private const int MaxNumberLength = 100;

    private static readonly Dictionary<char, string> Morse = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,?'!/()&:;=+-_\"$@"
        .Zip((".- -... -.-. -.. . ..-. --. .... .. .--- -.- .-.. -- -. --- .--. --.- .-. ... - ..- ...- .-- -..- -.-- --.. " +
              "----- .---- ..--- ...-- ....- ..... -.... --... ---.. ----. " +
              ".-.-.- --..-- ..--.. .----. -.-.-- -..-. -.--. -.--.- .-... ---... -.-.-. -...- .-.-. -....- ..--.- " +
              ".-..-. ...-..- .--.-.").Split(' '))
        .ToDictionary(p => p.First, p => p.Second);

    private static readonly Dictionary<string, char> MorseReverse = Morse.ToDictionary(p => p.Value, p => p.Key);

    private static readonly UTF8Encoding Strict = new(false, true);

    private static byte[] Raw(string text) => Encoding.UTF8.GetBytes(text);

    private static string Match(string pattern, string value) =>
        Regex.IsMatch(value, @"\A(?:" + pattern + @")\z") ? value : throw new FormatException("unexpected characters");

    private static string Compact(string value) => Regex.Replace(value, @"\s+", "");

    private static string[] Tokens(string value) =>
        Regex.Split(value, @"[\s,]+").Where(t => t.Length > 0).ToArray();

    private static string Join(string separator, IEnumerable<string> parts) => string.Join(separator, parts);

    private static string Base64Encode(string text) => Convert.ToBase64String(Raw(text));

    private static byte[] Base64Decode(string value)
    {
        var body = Match("[A-Za-z0-9+/]+={0,2}", Compact(value)).TrimEnd('=');
        return Convert.FromBase64String(body + new string('=', (4 - body.Length % 4) % 4));
    }

    private static string Base64UrlEncode(string text) => Base64Encode(text).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value) =>
        Base64Decode(Match("[A-Za-z0-9_-]+={0,2}", Compact(value)).Replace('-', '+').Replace('_', '/'));

    private static string Base32Encode(string text)
    {
        var result = new StringBuilder();
        int buffer = 0, bits = 0;
        foreach (var b in Raw(text))
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5) result.Append(Base32Alphabet[(buffer >> (bits -= 5)) & 31]);
            buffer &= (1 << bits) - 1;
        }
        if (bits > 0) result.Append(Base32Alphabet[(buffer << (5 - bits)) & 31]);
        while (result.Length % 8 != 0) result.Append('=');
        return result.ToString();
    }

    private static byte[] Base32Decode(string value)
    {
        var body = Match("[A-Z2-7]+={0,6}", Compact(value).ToUpperInvariant()).TrimEnd('=');
        if (body.Length % 8 is 1 or 3 or 6) throw new FormatException("incorrect length");
        var result = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var c in body)
        {
            buffer = (buffer << 5) | Base32Alphabet.IndexOf(c);
            bits += 5;
            if (bits >= 8) result.Add((byte)(buffer >> (bits -= 8)));
            buffer &= (1 << bits) - 1;
        }
        return result.ToArray();
    }

    private static string Base58Encode(string text)
    {
        var data = Raw(text);
        var number = new BigInteger(data, isUnsigned: true, isBigEndian: true);
        var digits = new StringBuilder();
        while (number > 0)
        {
            number = BigInteger.DivRem(number, 58, out var remainder);
            digits.Insert(0, Base58Alphabet[(int)remainder]);
        }
        return new string(Base58Alphabet[0], data.TakeWhile(b => b == 0).Count()) + digits;
    }

    private static byte[] Base58Decode(string value)
    {
        value = value.Trim();
        BigInteger number = 0;
        foreach (var c in value)
        {
            var digit = Base58Alphabet.IndexOf(c);
            if (digit < 0) throw new FormatException("not a base58 character");
            number = number * 58 + digit;
        }
        var zeros = value.TakeWhile(c => c == Base58Alphabet[0]).Count();
        var body = number.IsZero ? Array.Empty<byte>() : number.ToByteArray(isUnsigned: true, isBigEndian: true);
        return new byte[zeros].Concat(body).ToArray();
    }

    private static string Encode85(string text, Func<uint, string?> group, Func<int, char> digit)
    {
        var data = Raw(text);
        var result = new StringBuilder();
        for (var start = 0; start < data.Length; start += 4)
        {
            var length = Math.Min(4, data.Length - start);
            uint word = 0;
            for (var i = 0; i < 4; i++) word = (word << 8) | (i < length ? data[start + i] : (uint)0);
            if (length == 4 && group(word) is { } shortcut)
            {
                result.Append(shortcut);
                continue;
            }
            var chars = new char[5];
            for (var i = 4; i >= 0; i--, word /= 85) chars[i] = digit((int)(word % 85));
            result.Append(chars, 0, length + 1);
        }
        return result.ToString();
    }

    private static void Flush85(List<int> digits, List<byte> result)
    {
        ulong word = 0;
        foreach (var d in digits) word = word * 85 + (ulong)d;
        if (word > uint.MaxValue) throw new FormatException("base85 overflow");
        for (var shift = 24; shift >= 0; shift -= 8) result.Add((byte)(word >> shift));
        digits.Clear();
    }

    private static byte[] Decode85(IEnumerable<char> input, Func<char, int> digit, bool zeroShortcut)
    {
        var result = new List<byte>();
        var group = new List<int>(5);
        foreach (var c in input)
        {
            if (zeroShortcut && c == 'z')
            {
                if (group.Count > 0) throw new FormatException("z inside a group");
                result.AddRange(new byte[4]);
                continue;
            }
            var d = digit(c);
            if (d is < 0 or > 84) throw new FormatException("not a base85 character");
            group.Add(d);
            if (group.Count == 5) Flush85(group, result);
        }
        if (group.Count > 0)
        {
            var missing = 5 - group.Count;
            while (group.Count < 5) group.Add(84);
            Flush85(group, result);
            result.RemoveRange(result.Count - missing, missing);
        }
        return result.ToArray();
    }

    private static string Base85Encode(string text) => Encode85(text, _ => null, d => Base85Alphabet[d]);

    private static byte[] Base85Decode(string value) => Decode85(value.Trim(), c => Base85Alphabet.IndexOf(c), false);

    private static string Ascii85Encode(string text) => Encode85(text, w => w == 0 ? "z" : null, d => (char)('!' + d));

    private static byte[] Ascii85Decode(string value)
    {
        value = value.Trim();
        if (value.StartsWith("<~", StringComparison.Ordinal))
        {
            if (!value.EndsWith("~>", StringComparison.Ordinal) || value.Length < 4) throw new FormatException("missing ~>");
            value = value[2..^2];
        }
        return Decode85(value.Where(c => c is not (' ' or '\t' or '\n' or '\r' or '\v')), c => c - '!', true);
    }

    private static byte[] HexDecode(string value)
    {
        var body = Regex.Replace(value, @"0[xX]|\\[xX]|[\s:,-]", "");
        return Convert.FromHexString(Match("(?:[0-9a-fA-F]{2})+", body));
    }

    private static string Hex(byte[] data) => Convert.ToHexString(data).ToLowerInvariant();

    private static byte[] BinaryDecode(string value)
    {
        var body = Match("(?:[01]{8})+", Compact(value));
        return Enumerable.Range(0, body.Length / 8).Select(i => Convert.ToByte(body.Substring(i * 8, 8), 2)).ToArray();
    }

    private static byte[] DecimalDecode(string value)
    {
        var numbers = Tokens(value).Select(t => int.Parse(Match("[0-9]{1,7}", t), CultureInfo.InvariantCulture)).ToArray();
        if (numbers.Length == 0) throw new FormatException("no numbers");
        if (numbers.Max() <= 255) return numbers.Select(n => (byte)n).ToArray();
        return Raw(string.Concat(numbers.Select(CodePoint)));
    }

    private static string CodePoint(int number) =>
        Rune.IsValid(number) ? new Rune(number).ToString() : throw new FormatException("not a code point");

    private static byte[] OctalDecode(string value)
    {
        var numbers = Tokens(value).Select(t => Convert.ToInt32(Match("[0-7]{1,3}", t), 8)).ToArray();
        if (numbers.Length == 0 || numbers.Max() > 255) throw new FormatException("not bytes");
        return numbers.Select(n => (byte)n).ToArray();
    }

    private static byte[] Utf8Decode(string value) =>
        Convert.FromHexString(Match(@"(?:\\x[0-9a-fA-F]{2})+", Compact(value)).Replace(@"\x", ""));

    private static string Utf16Encode(string text) => string.Concat(text.Select(c => $"\\u{(int)c:x4}"));

    private static byte[] Utf16Decode(string value)
    {
        const string pattern = @"\\u([0-9a-fA-F]{4})";
        if (!Regex.IsMatch(value, pattern)) throw new FormatException(@"no \u escapes");
        return Strict.GetBytes(Regex.Replace(value, pattern, m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString()));
    }

    private static byte[] UnicodeDecode(string value)
    {
        var tokens = Tokens(value);
        if (tokens.Length == 0) throw new FormatException("no code points");
        return Raw(string.Concat(tokens.Select(t => CodePoint(Convert.ToInt32(Match(@"[Uu]\+[0-9a-fA-F]{1,6}", t)[2..], 16)))));
    }

    private static byte[] UrlDecode(string value)
    {
        if (!Regex.IsMatch(value, "%[0-9a-fA-F]{2}")) throw new FormatException("no percent escapes");
        var data = Raw(value);
        var result = new List<byte>(data.Length);
        for (var i = 0; i < data.Length; i++)
        {
            if (data[i] == '%' && i + 2 < data.Length && char.IsAsciiHexDigit((char)data[i + 1]) && char.IsAsciiHexDigit((char)data[i + 2]))
            {
                result.Add(Convert.ToByte(new string(new[] { (char)data[i + 1], (char)data[i + 2] }), 16));
                i += 2;
            }
            else result.Add(data[i]);
        }
        return result.ToArray();
    }

    private static string HtmlEncode(string text) =>
        text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#x27;");

    private static byte[] HtmlDecode(string value)
    {
        var text = WebUtility.HtmlDecode(value);
        return text != value ? Raw(text) : throw new FormatException("no entities");
    }

    private static string MorseEncode(string text)
    {
        var words = text.ToUpperInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return Join(" / ", words.Select(word => Join(" ", word.Select(c => Morse[c]))));
    }

    private static byte[] MorseDecode(string value)
    {
        var words = Match(@"[.\-/\s]+", value.Trim()).Split('/')
            .Select(word => word.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Where(codes => codes.Length > 0)
            .Select(codes => string.Concat(codes.Select(code => MorseReverse[code])));
        var text = Join(" ", words);
        return text.Length > 0 ? Raw(text) : throw new FormatException("no letters");
    }

    private static string Rot13(string text) => string.Concat(text.Select(c =>
        c is >= 'a' and <= 'z' ? (char)('a' + (c - 'a' + 13) % 26) :
        c is >= 'A' and <= 'Z' ? (char)('A' + (c - 'A' + 13) % 26) : c));

    private static string Rot47(string text) =>
        string.Concat(text.Select(c => c is >= '!' and <= '~' ? (char)(33 + (c - 33 + 47) % 94) : c));

    private static string Reverse(string text) => string.Concat(text.EnumerateRunes().Reverse().Select(r => r.ToString()));

    private static Codec Make(string name, string label, string aliases, Func<string, string> encode, Func<string, byte[]> decode) =>
        new(name, label, aliases.Split(' ', StringSplitOptions.RemoveEmptyEntries), encode, decode);

    private static Codec TextCodec(string name, string label, string aliases, Func<string, string> transform) =>
        Make(name, label, aliases, transform, value => Raw(transform(value)));

    public static readonly IReadOnlyList<Codec> All = new[]
    {
        Make("base64", "Base64", "b64 space64", Base64Encode, Base64Decode),
        Make("base64url", "Base64 URL", "b64url", Base64UrlEncode, Base64UrlDecode),
        Make("hex", "Hex", "base16 b16 hexadecimal", t => Hex(Raw(t)), HexDecode),
        Make("base32", "Base32", "b32", Base32Encode, Base32Decode),
        Make("base58", "Base58", "b58", Base58Encode, Base58Decode),
        Make("base85", "Base85", "b85", Base85Encode, Base85Decode),
        Make("ascii85", "Ascii85", "a85", Ascii85Encode, Ascii85Decode),
        Make("binary", "Binary", "bin", t => Join(" ", Raw(t).Select(b => Convert.ToString(b, 2).PadLeft(8, '0'))), BinaryDecode),
        Make("decimal", "Decimal", "dec ascii", t => Join(" ", Raw(t).Select(b => b.ToString(CultureInfo.InvariantCulture))), DecimalDecode),
        Make("octal", "Octal", "oct", t => Join(" ", Raw(t).Select(b => Convert.ToString(b, 8))), OctalDecode),
        Make("utf8", "UTF-8", "odf8", t => string.Concat(Raw(t).Select(b => $"\\x{b:x2}")), Utf8Decode),
        Make("utf16", "UTF-16", "u16", Utf16Encode, Utf16Decode),
        Make("unicode", "Unicode", "codepoint", t => Join(" ", t.EnumerateRunes().Select(r => $"U+{r.Value:X4}")), UnicodeDecode),
        Make("url", "URL", "percent", Uri.EscapeDataString, UrlDecode),
        Make("html", "HTML", "entity", HtmlEncode, HtmlDecode),
        Make("morse", "Morse", "mors", MorseEncode, MorseDecode),
        TextCodec("rot13", "ROT13", "", Rot13),
        TextCodec("rot47", "ROT47", "", Rot47),
        TextCodec("reverse", "Reverse", "ters rev", Reverse),
    };

    public static string Normalize(string name) => name.ToLowerInvariant().Replace("-", "").Replace("_", "");

    private static readonly Dictionary<string, Codec> ByName = All
        .SelectMany(c => c.Aliases.Append(c.Name).Select(key => (Key: Normalize(key), Codec: c)))
        .ToDictionary(p => p.Key, p => p.Codec);

    public static Codec? Find(string token) => ByName.GetValueOrDefault(Normalize(token));

    public static bool IsCipher(Codec codec) => codec.Name is "rot13" or "rot47" or "reverse";

    private static readonly string[] AutoOrder =
    {
        "url", "html", "utf8", "utf16", "unicode", "morse", "binary", "decimal", "octal", "hex",
        "base32", "base64", "base64url", "base58", "base85", "ascii85", "rot13", "rot47", "reverse",
    };

    public static string? Readable(byte[] data)
    {
        string text;
        try { text = Strict.GetString(data); }
        catch (DecoderFallbackException) { return null; }
        return text.Length > 0 && text.EnumerateRunes().All(r => r.Value is '\r' or '\n' or '\t' || IsPrintable(r)) ? text : null;
    }

    public static bool IsPrintable(Rune rune) => rune.Value == ' ' || Rune.GetUnicodeCategory(rune) is not (
        UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse or
        UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator or
        UnicodeCategory.SpaceSeparator);

    private static bool Plausible(string name, string value) => name switch
    {
        "decimal" or "octal" => Tokens(value).Length > 1,
        "base32" or "base64" or "base64url" or "base58" or "base85" or "ascii85" => value.Length >= 4,
        "rot13" => value.Any(char.IsAsciiLetter),
        _ => true,
    };

    public static List<(Codec Codec, string Text)> DecodeAll(string value)
    {
        value = value.Trim();
        var results = new List<(Codec, string)>();
        var seen = new HashSet<string>(StringComparer.Ordinal) { value };
        foreach (var name in AutoOrder)
        {
            if (!Plausible(name, value)) continue;
            var codec = Find(name)!;
            string? text;
            try { text = Readable(codec.Decode(value)); }
            catch (FormatException) { continue; }
            if (text != null && seen.Add(text)) results.Add((codec, text));
        }
        return results;
    }

    private static string Radix(BigInteger number, int radix)
    {
        const string digits = "0123456789abcdefghijklmnopqrstuvwxyz";
        var result = new StringBuilder();
        do
        {
            number = BigInteger.DivRem(number, radix, out var remainder);
            result.Insert(0, digits[(int)remainder]);
        } while (number > 0);
        return result.ToString();
    }

    public static BigInteger? ParseNumber(string value)
    {
        value = value.Trim();
        if (value.Length > MaxNumberLength || !Regex.IsMatch(value, @"\A(?:0[xX][0-9a-fA-F]+|0[bB][01]+|0[oO][0-7]+|[0-9]+)\z"))
            return null;
        var radix = value.Length > 1 ? char.ToLowerInvariant(value[1]) switch { 'x' => 16, 'b' => 2, 'o' => 8, _ => 10 } : 10;
        BigInteger number = 0;
        foreach (var c in radix == 10 ? value : value[2..]) number = number * radix + Convert.ToInt32(c.ToString(), 16);
        return number;
    }

    public static string Hexadecimal(BigInteger number) => "0x" + Radix(number, 16).ToUpperInvariant();

    public static string OctalText(BigInteger number) => "0o" + Radix(number, 8);

    public static List<(string Label, string Text)> NumberBases(string value)
    {
        if (ParseNumber(value) is not { } number) return new();
        return new()
        {
            ("DEC", number.ToString(CultureInfo.InvariantCulture)), ("HEX", Hexadecimal(number)),
            ("BIN", "0b" + Radix(number, 2)), ("OCT", OctalText(number)), ("BASE36", Radix(number, 36)),
        };
    }
}
