using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace Kepcoder;

public sealed record Options(string Language = "en", string Keyword = "kc", bool Uppercase = false,
    bool ShowHashes = true, bool ShowCiphers = true);

public enum SectionKind { Prose, Value, Bits }

public sealed record Section(string Label, string Value, SectionKind Kind = SectionKind.Value, bool Copyable = false);

public sealed record Row(string Title, string SubTitle, string? Copy, string? NextQuery, IReadOnlyList<Section> Panel);

public static class Engine
{
    private const int TitleLimit = 300;
    private const int MaxSuggestions = 3;
    private const string KeywordMark = "\u0001";

    private static readonly string[] MainCommands = { "encode", "decode", "verify", "help" };

    private static readonly Dictionary<string, string> Commands = new()
    {
        ["encode"] = "encode", ["enc"] = "encode", ["e"] = "encode",
        ["decode"] = "decode", ["dec"] = "decode", ["d"] = "decode",
        ["verify"] = "verify", ["v"] = "verify",
        ["help"] = "help", ["h"] = "help", ["?"] = "help",
    };

    public static string SearchText(string raw, string keyword)
    {
        if (keyword is "" or "*") return raw;
        var text = raw.TrimStart();
        if (!text.StartsWith(keyword, StringComparison.OrdinalIgnoreCase)) return raw;
        text = text[keyword.Length..];
        return text.Length > 0 && char.IsWhiteSpace(text[0]) ? text[1..] : text;
    }

    public static List<Row> Query(string search, Options options) => new Run(options).Query(Sanitize(search));

    private static string Sanitize(string text) => Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(text));

    private static (string Word, string Tail) Split(string text)
    {
        var match = Regex.Match(text, @"\A\s*(\S*)(?:\s(.*))?\z", RegexOptions.Singleline);
        return (match.Groups[1].Value, match.Groups[2].Value);
    }

    private static string OneLine(string text)
    {
        text = text.Replace("\r\n", "\n").Replace("\n", "⏎").Replace("\r", "⏎").Replace("\t", "⇥");
        var result = new StringBuilder();
        var count = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            if (count++ == TitleLimit) return result.Append('…').ToString();
            result.Append(Codecs.IsPrintable(rune) ? rune.ToString() : "·");
        }
        return result.ToString();
    }

    private sealed class Run
    {
        private readonly Options _options;
        private readonly string _language;
        private readonly string _prefix;

        public Run(Options options)
        {
            _options = options;
            _language = options.Language == "tr" ? "tr" : "en";
            _prefix = options.Keyword is "" or "*" ? "" : options.Keyword + " ";
        }

        private string T(string key, params (string, string)[] values) => Texts.Ui(_language, key, values);

        private string Cased(string value, bool uppercase) => uppercase ? value.ToUpperInvariant() : value;

        private Section Prose(string text) => new("", text.Replace(KeywordMark, _prefix), SectionKind.Prose);

        private Section[] CommandPanel(string name) => new[] { Prose(Texts.Command(_language, name)) };

        private Section[] TypePanel(string name)
        {
            if (name == "jwt") return CommandPanel("jwt");
            var (value, text) = _language == "tr" ? ("<değer>", "<metin>") : ("<value>", "<text>");
            if (Codecs.Find(name) is { } codec)
                return new[]
                {
                    Prose($"{codec.Label}\n{Texts.Note(_language, codec.Name)}"),
                    Prose($"{KeywordMark}encode {codec.Name} {text}\n{KeywordMark}decode {codec.Name} {value}"),
                };
            var hash = Hashes.Find(name)!;
            return new[]
            {
                Prose($"{hash.Label}\n{Texts.Note(_language, hash.Name)}\n{Texts.OneWay(_language)}"),
                Prose($"{KeywordMark}encode {hash.Name} {text}\n{KeywordMark}verify {hash.Name} <hash> {text}"),
            };
        }

        private Section[] ResultPanel(string name, string label, string value)
        {
            var kind = name == "binary" && Regex.IsMatch(value, @"\A[01 ]+\z") ? SectionKind.Bits : SectionKind.Value;
            return new[] { new Section(label, value, kind, true) }.Concat(TypePanel(name)).ToArray();
        }

        private Section[] NumberPanel(BigInteger number)
        {
            var turkish = _language == "tr";
            var decimalText = number.ToString(CultureInfo.InvariantCulture);
            var grouped = number.ToString("N0", CultureInfo.InvariantCulture);
            if (turkish) grouped = grouped.Replace(',', '.');
            var bytes = number.IsZero ? new byte[1] : number.ToByteArray(isUnsigned: true, isBigEndian: true);
            return new[]
            {
                new Section(turkish ? "Ondalık (Decimal)" : "Decimal", decimalText, Copyable: true),
                new Section(turkish ? "Biçimli" : "Formatted", grouped, Copyable: true),
                new Section("Hex", Codecs.Hexadecimal(number), Copyable: true),
                new Section("Binary", string.Join(" ", bytes.Select(b => Convert.ToString(b, 2).PadLeft(8, '0'))), SectionKind.Bits, true),
                new Section("Octal", Codecs.OctalText(number), Copyable: true),
            };
        }

        private static Row Info(string title, string subTitle, Section[] panel) => new(OneLine(title), OneLine(subTitle), null, null, panel);

        private Row CopyRow(string value, string label, Section[] panel) =>
            new(OneLine(value), OneLine($"{label} • {T("copy")}"), value, null, panel);

        private Row QueryRow(string title, string subTitle, string search, Section[] panel) =>
            new(OneLine(title), OneLine(subTitle), null, _prefix + search, panel);

        private Row CommandRow(string name, Section[] panel) => QueryRow(T(name), T(name + "_sub"), name + " ", panel);

        private List<Row> HelpRows(string term)
        {
            var entries = new List<(string[] Keys, string[] Aliases, Row Row)>();
            foreach (var name in MainCommands.Take(3))
                entries.Add((new[] { name }, Array.Empty<string>(), CommandRow(name, CommandPanel(name))));
            foreach (var c in Codecs.All)
                entries.Add((new[] { c.Name, c.Label }, c.Aliases,
                    QueryRow(c.Label, Texts.Note(_language, c.Name), $"encode {c.Name} ", TypePanel(c.Name))));
            foreach (var h in Hashes.All)
                entries.Add((new[] { h.Name, h.Label }, Array.Empty<string>(),
                    QueryRow(h.Label, Texts.Note(_language, h.Name), $"verify {h.Name} ", TypePanel(h.Name))));
            entries.Add((new[] { "jwt" }, Array.Empty<string>(), QueryRow("JWT", T("jwt_hint"), "decode jwt ", CommandPanel("jwt"))));
            term = Codecs.Normalize(term.Trim());
            var found = entries.Where(e => e.Keys.Any(k => Codecs.Normalize(k).StartsWith(term, StringComparison.Ordinal))
                                           || e.Aliases.Any(a => Codecs.Normalize(a) == term))
                .Select(e => e.Row).ToList();
            return found.Count > 0 ? found : entries.Select(e => e.Row).ToList();
        }

        private IEnumerable<Row> Suggestions(string command, string typed)
        {
            var name = Codecs.Normalize(typed);
            if (name.Length < 2 || typed.Any(char.IsWhiteSpace)) return Enumerable.Empty<Row>();
            if (Codecs.Find(typed) != null || Hashes.Find(typed) != null || name is "hash" or "num" or "all" or "jwt")
                return Enumerable.Empty<Row>();
            var names = Codecs.All.Select(c => c.Name).Concat(Hashes.All.Select(h => h.Name));
            if (command == "decode") names = names.Append("jwt");
            return names.Where(n => Codecs.Normalize(n).StartsWith(name, StringComparison.Ordinal)).Take(MaxSuggestions)
                .Select(n => QueryRow(n, T("suggest", ("command", command), ("name", n)), $"{command} {n} ", TypePanel(n)));
        }

        private List<Row> Need(string command, string? kind = null)
        {
            var names = (command == "verify" ? Enumerable.Empty<string>() : Codecs.All.Select(c => c.Name))
                .Concat(Hashes.All.Select(h => h.Name));
            if (command == "encode") names = names.Concat(new[] { "hash", "num", "all" });
            else if (command == "decode") names = names.Append("jwt");
            var panel = kind != null ? TypePanel(kind) : CommandPanel(command);
            return new() { Info(T("need_" + command), T("formats", ("names", string.Join(" ", names))), panel) };
        }

        private List<Row> CodecRows(Codec codec, string text)
        {
            string value;
            try { value = codec.Encode(text); }
            catch (FormatException) { return new() { Info(T("cannot_encode", ("label", codec.Label)), "", TypePanel(codec.Name)) }; }
            value = Cased(value, _options.Uppercase && codec.Name == "hex");
            return new() { CopyRow(value, codec.Label, ResultPanel(codec.Name, codec.Label, value)) };
        }

        private List<Row> HashRows(IEnumerable<Hash> algorithms, string text) => algorithms.Select(h =>
        {
            var value = Cased(h.Digest(text), _options.Uppercase);
            return CopyRow(value, h.Label, ResultPanel(h.Name, h.Label, value));
        }).ToList();

        private List<Row> NumberRows(string text)
        {
            if (Codecs.ParseNumber(text) is not { } number) return new();
            var panel = NumberPanel(number);
            return Codecs.NumberBases(text).Select(b => CopyRow(b.Text, T("number", ("base", b.Label)), panel)).ToList();
        }

        private List<Row> Encode(string rest)
        {
            var (word, text) = Split(rest);
            var kind = Codecs.Normalize(word);
            var codec = Codecs.Find(word);
            var hash = Hashes.Find(word);
            if (codec == null && hash == null && kind is not ("hash" or "num" or "all")) (kind, text) = ("all", rest);
            if (text.Length == 0) return Need("encode", codec?.Name ?? hash?.Name);
            if (codec != null) return CodecRows(codec, text);
            if (hash != null) return HashRows(new[] { hash }, text);
            if (kind == "hash") return HashRows(Hashes.All, text);
            if (kind == "num")
            {
                var numbers = NumberRows(text);
                return numbers.Count > 0 ? numbers : new() { Info(T("not_number"), "", CommandPanel("encode")) };
            }
            var rows = NumberRows(text);
            foreach (var each in Codecs.All)
            {
                try { each.Encode(text); }
                catch (FormatException) { continue; }
                rows.AddRange(CodecRows(each, text));
            }
            if (_options.ShowHashes) rows.AddRange(HashRows(Hashes.All, text));
            return rows;
        }

        private Row Guess(string value, Hash? hash = null)
        {
            var names = hash != null ? new List<Hash> { hash } : Hashes.Candidates(value);
            var search = hash != null ? $"verify {hash.Name} {value} " : $"verify {value} ";
            return QueryRow(T("guess", ("names", string.Join(", ", names.Select(h => h.Label)))), T("guess_sub"), search,
                new[] { new Section("Hash", value, Copyable: true) }.Concat(CommandPanel("verify")).ToArray());
        }

        private List<Row> Verification(string value, string text, Hash? hash = null)
        {
            var possible = Hashes.Candidates(value);
            if (hash != null) possible = possible.Where(h => h.Name == hash.Name).ToList();
            if (possible.Count == 0)
            {
                var message = hash != null ? T("not_hash_kind", ("label", hash.Label), ("value", value)) : T("not_hash", ("value", value));
                return new() { Info(message, "", CommandPanel("verify")) };
            }
            if (text.Length == 0) return new() { Guess(value, hash) };

            var turkish = _language == "tr";
            Section[] Panel(string status, string types) => new[]
            {
                new Section(turkish ? "Sonuç" : "Result", status),
                new Section(turkish ? "Aday metin" : "Candidate text", text, Copyable: true),
                new Section("Hash", value, Copyable: true),
                new Section(turkish ? "Tür" : "Type", types),
            };

            var matched = Hashes.Verify(value, text, possible);
            if (matched.Count > 0)
                return matched.Select(h => Info(T("match", ("label", h.Label)), T("match_sub", ("text", text)),
                    Panel(T("match", ("label", h.Label)), h.Label))).ToList();
            var names = string.Join(", ", possible.Select(h => h.Label));
            return new() { Info(T("mismatch"), T("mismatch_sub", ("names", names), ("text", text)), Panel(T("mismatch"), names)) };
        }

        private List<Row> Token(string token, string secret)
        {
            Jwt.TryDecode(token, out var header, out var payload);
            var parts = new[] { (Element: payload, Label: T("jwt_payload")), (Element: header, Label: T("jwt_header")) };
            var panel = parts.Select(p => new Section(p.Label, Sanitize(Jwt.Format(p.Element, true)), Copyable: true)).ToArray();
            var rows = new List<Row>();
            if (secret.Length > 0)
            {
                var algorithm = Jwt.Algorithm(header);
                var valid = Jwt.Verify(token, secret);
                var title = valid == null ? T("jwt_unsupported", ("alg", algorithm)) : T(valid.Value ? "jwt_ok" : "jwt_bad", ("alg", algorithm));
                var subTitle = valid == null ? T("jwt_unsupported_sub") : "";
                rows.Add(Info(title, subTitle, new[] { new Section("JWT", title) }.Concat(panel).ToArray()));
            }
            foreach (var part in parts)
            {
                var pretty = Sanitize(Jwt.Format(part.Element, true));
                var row = CopyRow(Sanitize(Jwt.Format(part.Element, false)), part.Label,
                    new[] { new Section(part.Label, pretty, Copyable: true) }.Concat(CommandPanel("jwt")).ToArray());
                rows.Add(row with { Copy = pretty });
            }
            if (secret.Length == 0) rows.Add(Info(T("jwt_hint"), "", CommandPanel("jwt")));
            return rows;
        }

        private static bool IsJwt(string value) => Jwt.TryDecode(value, out _, out _);

        private List<Row> Reading(Codec codec, string value)
        {
            byte[] data;
            try { data = codec.Decode(value); }
            catch (FormatException) { return new() { Info(T("cannot_decode", ("label", codec.Label)), "", TypePanel(codec.Name)) }; }
            string text, label = codec.Label;
            try { text = new UTF8Encoding(false, true).GetString(data); }
            catch (DecoderFallbackException)
            {
                text = Cased(Convert.ToHexString(data).ToLowerInvariant(), _options.Uppercase);
                label = $"{codec.Label} ({T("not_text")})";
            }
            return new() { CopyRow(text, label, ResultPanel(codec.Name, label, text)) };
        }

        private List<Row> Readings(string value, bool ciphers = true, bool notice = true)
        {
            var rows = new List<Row>();
            var understood = false;
            foreach (var (codec, text) in Codecs.DecodeAll(value))
            {
                var cipher = Codecs.IsCipher(codec);
                if (!ciphers && cipher) continue;
                rows.Add(CopyRow(text, codec.Label, ResultPanel(codec.Name, codec.Label, text)));
                understood |= !cipher;
            }
            if (notice && !understood) rows.Insert(0, Info(T("nothing"), T("nothing_sub"), CommandPanel("decode")));
            return rows;
        }

        private List<Row> Decode(string rest)
        {
            var (word, tail) = Split(rest);
            if (Codecs.Normalize(word) == "jwt")
            {
                var (token, secret) = Split(tail);
                if (token.Length == 0) return Need("decode");
                return IsJwt(token) ? Token(token, secret) : new() { Info(T("cannot_decode", ("label", "JWT")), "", CommandPanel("jwt")) };
            }
            if (Codecs.Find(word) is { } codec)
                return tail.Trim().Length > 0 ? Reading(codec, tail) : Need("decode", codec.Name);
            if (Hashes.Find(word) is { } hash)
            {
                var (digest, text) = Split(tail);
                return digest.Length > 0 ? Verification(digest, text, hash) : Need("verify", hash.Name);
            }
            if (Codecs.Normalize(word) == "all")
            {
                rest = tail;
                (word, tail) = Split(rest);
            }
            var value = rest.Trim();
            if (value.Length == 0) return Need("decode");
            if (IsJwt(word)) return Token(word, tail);
            if (Hashes.Candidates(value).Count > 0)
                return Readings(value, ciphers: false, notice: false).Prepend(Guess(value)).ToList();
            if (Hashes.Candidates(word).Count > 0 && tail.Length > 0)
            {
                var rows = Verification(word, tail);
                if (Regex.IsMatch(value, @"\A[0-9a-fA-F\s]+\z")) rows.AddRange(Readings(value, ciphers: false, notice: false));
                return rows;
            }
            return Readings(value, ciphers: _options.ShowCiphers);
        }

        private List<Row> Verify(string rest)
        {
            var (word, tail) = Split(rest);
            if (Codecs.Normalize(word) == "jwt") (word, tail) = Split(tail);
            if (IsJwt(word)) return Token(word, tail);
            var hash = Hashes.Find(word);
            if (hash != null) (word, tail) = Split(tail);
            return word.Length == 0 ? Need("verify", hash?.Name) : Verification(word, tail, hash);
        }

        public List<Row> Query(string search)
        {
            var (word, rest) = Split(search);
            var command = Commands.GetValueOrDefault(word.ToLowerInvariant());
            var overview = CommandPanel("home");
            if (word.Length == 0) return MainCommands.Select(n => CommandRow(n, overview)).ToList();
            switch (command)
            {
                case "help": return HelpRows(rest);
                case "encode": return Suggestions(command, rest).Concat(Encode(rest)).ToList();
                case "decode": return Suggestions(command, rest).Concat(Decode(rest)).ToList();
                case "verify": return Verify(rest);
            }
            var rows = MainCommands.Where(n => rest.Length == 0 && n.StartsWith(word.ToLowerInvariant(), StringComparison.Ordinal))
                .Select(n => CommandRow(n, overview)).ToList();
            rows.AddRange(NumberRows(search));
            rows.AddRange(new[] { "encode", "decode" }.Select(n =>
                QueryRow(T("do_" + n, ("text", search)), T(n + "_sub"), $"{n} {search}", overview)));
            return rows;
        }
    }
}
