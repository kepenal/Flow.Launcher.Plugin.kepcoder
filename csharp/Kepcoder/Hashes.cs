using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Digests;

namespace Kepcoder;

public sealed record Hash(string Name, string Label, Func<byte[], byte[]> Function)
{
    public string Digest(string text) => Convert.ToHexString(Function(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    public int Length { get; } = Function(Array.Empty<byte>()).Length * 2;
}

public static class Hashes
{
    private static Func<byte[], byte[]> Bouncy(Func<IDigest> create) => data =>
    {
        var digest = create();
        digest.BlockUpdate(data, 0, data.Length);
        var result = new byte[digest.GetDigestSize()];
        digest.DoFinal(result, 0);
        return result;
    };

    private static byte[] BigEndian(uint value) =>
        new[] { (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value };

    private static byte[] Crc32(byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in data)
        {
            crc ^= b;
            for (var i = 0; i < 8; i++) crc = (crc >> 1) ^ (0xEDB88320u & (uint)-(int)(crc & 1));
        }
        return BigEndian(~crc);
    }

    private static byte[] Adler32(byte[] data)
    {
        uint a = 1, b = 0;
        foreach (var value in data)
        {
            a = (a + value) % 65521;
            b = (b + a) % 65521;
        }
        return BigEndian((b << 16) | a);
    }

    public static readonly IReadOnlyList<Hash> All = new Hash[]
    {
        new("md5", "MD5", MD5.HashData),
        new("sha1", "SHA-1", SHA1.HashData),
        new("sha256", "SHA-256", SHA256.HashData),
        new("sha512", "SHA-512", SHA512.HashData),
        new("sha224", "SHA-224", Bouncy(() => new Sha224Digest())),
        new("sha384", "SHA-384", SHA384.HashData),
        new("sha3-256", "SHA3-256", Bouncy(() => new Sha3Digest(256))),
        new("sha3-512", "SHA3-512", Bouncy(() => new Sha3Digest(512))),
        new("blake2b", "BLAKE2b", Bouncy(() => new Blake2bDigest(512))),
        new("blake2s", "BLAKE2s", Bouncy(() => new Blake2sDigest(256))),
        new("crc32", "CRC32", Crc32),
        new("adler32", "Adler-32", Adler32),
    };

    private static readonly Dictionary<string, Hash> ByName = All.ToDictionary(h => Codecs.Normalize(h.Name));

    public static Hash? Find(string token) => ByName.GetValueOrDefault(Codecs.Normalize(token));

    public static List<Hash> Candidates(string value) =>
        Regex.IsMatch(value, @"\A[0-9a-fA-F]+\z") ? All.Where(h => h.Length == value.Length).ToList() : new();

    public static List<Hash> Verify(string value, string text, IEnumerable<Hash> algorithms) =>
        algorithms.Where(h => h.Digest(text) == value.ToLowerInvariant()).ToList();
}

public static class Jwt
{
    private static byte[] Unbase64(string part)
    {
        part = part.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(part + new string('=', (4 - part.Length % 4) % 4));
    }

    public static bool TryDecode(string token, out JsonElement header, out JsonElement payload)
    {
        header = payload = default;
        if (!Regex.IsMatch(token, @"\A[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]*\z")) return false;
        var parts = token.Split('.');
        try
        {
            var utf8 = new UTF8Encoding(false, true);
            header = JsonDocument.Parse(utf8.GetString(Unbase64(parts[0]))).RootElement;
            payload = JsonDocument.Parse(utf8.GetString(Unbase64(parts[1]))).RootElement;
        }
        catch (Exception e) when (e is FormatException or JsonException or ArgumentException)
        {
            return false;
        }
        return header.ValueKind == JsonValueKind.Object && payload.ValueKind == JsonValueKind.Object
               && header.TryGetProperty("alg", out _);
    }

    public static string Algorithm(JsonElement header) => header.GetProperty("alg").ToString();

    public static bool? Verify(string token, string secret)
    {
        if (!TryDecode(token, out var header, out _)) return false;
        Func<byte[], byte[], byte[]>? hmac = Algorithm(header) switch
        {
            "HS256" => HMACSHA256.HashData,
            "HS384" => HMACSHA384.HashData,
            "HS512" => HMACSHA512.HashData,
            _ => null,
        };
        if (hmac == null) return null;
        var split = token.LastIndexOf('.');
        var expected = Convert.ToBase64String(hmac(Encoding.UTF8.GetBytes(secret), Encoding.ASCII.GetBytes(token[..split])))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(token[(split + 1)..]));
    }

    public static string Format(JsonElement element, bool indented, int depth = 0)
    {
        var options = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        string Quote(string text) => "\"" + Escape(text) + "\"";
        string Wrap(char open, char close, List<string> items)
        {
            if (items.Count == 0) return $"{open}{close}";
            if (!indented) return open + string.Join(", ", items) + close;
            var pad = "\n" + new string(' ', (depth + 1) * 2);
            return open + pad + string.Join("," + pad, items) + "\n" + new string(' ', depth * 2) + close;
        }

        return element.ValueKind switch
        {
            JsonValueKind.Object => Wrap('{', '}', element.EnumerateObject()
                .Select(p => Quote(p.Name) + ": " + Format(p.Value, indented, depth + 1)).ToList()),
            JsonValueKind.Array => Wrap('[', ']', element.EnumerateArray().Select(v => Format(v, indented, depth + 1)).ToList()),
            JsonValueKind.String => Quote(SafeString(element)),
            _ => element.GetRawText(),
        };
    }

    private static string SafeString(JsonElement element)
    {
        try { return element.GetString()!; }
        catch (InvalidOperationException) { return "�"; }
    }

    private static string Escape(string text)
    {
        var result = new StringBuilder();
        foreach (var c in text)
            result.Append(c switch
            {
                '"' => "\\\"", '\\' => "\\\\", '\n' => "\\n", '\r' => "\\r", '\t' => "\\t", '\b' => "\\b", '\f' => "\\f",
                < ' ' => $"\\u{(int)c:x4}",
                _ => c.ToString(),
            });
        return result.ToString();
    }
}
