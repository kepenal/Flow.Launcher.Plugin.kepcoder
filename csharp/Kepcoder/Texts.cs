namespace Kepcoder;

internal static class Texts
{
    private static readonly Dictionary<string, string> UiEn = new()
    {
        ["copy"] = "Enter: copy",
        ["encode"] = "encode <text>",
        ["encode_sub"] = "All encodings and hashes • one type: encode base64 <text>",
        ["decode"] = "decode <value>",
        ["decode_sub"] = "Every likely reading • one type: decode hex <value>",
        ["verify"] = "verify <hash> <candidate text>",
        ["verify_sub"] = "Check MD5, SHA and more • one algorithm: verify sha256 <hash> <text>",
        ["help"] = "help",
        ["help_sub"] = "Every type explained • F1: guide panel",
        ["suggest"] = "Enter: {command} {name}",
        ["do_encode"] = "Encode: {text}",
        ["do_decode"] = "Decode: {text}",
        ["need_encode"] = "Type the text to encode",
        ["need_decode"] = "Type the value to decode",
        ["need_verify"] = "Type the hash, then the candidate text",
        ["formats"] = "Types: {names}",
        ["cannot_encode"] = "{label} cannot encode this text",
        ["cannot_decode"] = "This value cannot be decoded as {label}",
        ["not_text"] = "not text, bytes shown as hex",
        ["nothing"] = "No readable result",
        ["nothing_sub"] = "Check the value or name the type: decode <type> <value>",
        ["guess"] = "Likely a hash: {names} (cannot be reversed)",
        ["guess_sub"] = "Enter: verify it, then type a candidate text",
        ["not_hash"] = "Not a hash: {value}",
        ["not_hash_kind"] = "Not a {label} hash: {value}",
        ["match"] = "✅ Match: {label}",
        ["match_sub"] = "Candidate text: {text}",
        ["mismatch"] = "❌ No match",
        ["mismatch_sub"] = "Tried: {names} • candidate text: {text}",
        ["number"] = "Number • {base}",
        ["not_number"] = "Type an integer (255, 0xFF, 0b1010, 0o17)",
        ["jwt_ok"] = "✅ JWT signature is valid ({alg})",
        ["jwt_bad"] = "❌ JWT signature is invalid ({alg})",
        ["jwt_unsupported"] = "⚠ A {alg} signature cannot be checked with a secret",
        ["jwt_unsupported_sub"] = "Supported: HS256, HS384, HS512",
        ["jwt_header"] = "JWT header",
        ["jwt_payload"] = "JWT payload",
        ["jwt_hint"] = "To check the signature: decode <jwt> <secret>",
    };

    private static readonly Dictionary<string, string> CommandEn = new()
    {
        ["home"] = "HOW TO USE\n\n\u0001encode <text>\n    all encodings and hashes\n\u0001decode <value>\n    what could this be?\n\u0001verify <hash> <text>\n    do they match?\n\u0001help\n    every type explained\n\nEnter copies a result.",
        ["encode"] = "ENCODE\n\n\u0001encode <text>\n\u0001encode <type> <text>\n\nTypes: base64 base64url hex base32 base58 base85 ascii85 binary decimal octal utf8 utf16 unicode url html morse rot13 rot47 reverse\nHashes: md5 sha1 sha256 sha512 ...\nAlso: hash, num, all",
        ["decode"] = "DECODE\n\n\u0001decode <value>\n    every readable result, likeliest first\n\u0001decode <type> <value>\n    one type, e.g. base64 or hex\n\u0001decode <jwt> [secret]\n    read and check a token\n\nA hash cannot be decoded, only verified.",
        ["verify"] = "VERIFY A HASH\n\n1. Paste the hash\n2. Add a space\n3. Type the candidate text\n\n\u0001verify <hash> <text>\n\u0001verify sha256 <hash> <text>\n\nTypes: md5 sha1 sha224 sha256 sha384 sha512 sha3-256 sha3-512 blake2b blake2s crc32 adler32",
        ["jwt"] = "JWT\n\n\u0001decode <token>\n    shows header and payload\n\u0001decode <token> <secret>\n    checks the signature\n\nOnly HS256, HS384 and HS512 can be checked with a secret.",
        ["help"] = "HELP\n\nPick a row to start that command.\n\nFilter the list:\n\u0001help base\n\u0001help sha",
    };

    private static readonly Dictionary<string, string> NoteEn = new()
    {
        ["base64"] = "Binary data as 64 text characters; common in APIs and e-mail.",
        ["base64url"] = "Base64 that is safe in links and tokens.",
        ["hex"] = "Two hexadecimal digits per byte.",
        ["base32"] = "Letters and 2-7; used by 2FA secrets.",
        ["base58"] = "No look-alike characters; used by Bitcoin.",
        ["base85"] = "Denser than Base64; used by git patches.",
        ["ascii85"] = "Adobe's Base85; found in PDF files.",
        ["binary"] = "Each byte as 8 bits.",
        ["decimal"] = "Each UTF-8 byte as a number.",
        ["octal"] = "Each byte in base 8.",
        ["utf8"] = "The UTF-8 bytes as \\x escapes.",
        ["utf16"] = "UTF-16 code units as \\u escapes.",
        ["unicode"] = "Code points such as U+0041.",
        ["url"] = "Percent escapes used in web addresses.",
        ["html"] = "Entities such as &lt;.",
        ["morse"] = "Dots and dashes; words split by /.",
        ["rot13"] = "Shifts letters by 13. Not encryption.",
        ["rot47"] = "Shifts printable ASCII by 47. Not encryption.",
        ["reverse"] = "The text backwards.",
        ["md5"] = "128-bit hash. Broken: not for security.",
        ["sha1"] = "160-bit hash. Broken: not for security.",
        ["sha256"] = "256-bit SHA-2; the usual choice.",
        ["sha512"] = "512-bit SHA-2.",
        ["sha224"] = "224-bit SHA-2.",
        ["sha384"] = "384-bit SHA-2.",
        ["sha3-256"] = "256-bit SHA-3.",
        ["sha3-512"] = "512-bit SHA-3.",
        ["blake2b"] = "Fast 512-bit hash.",
        ["blake2s"] = "Fast 256-bit hash.",
        ["crc32"] = "Checksum against accidents, not attackers.",
        ["adler32"] = "Checksum used by zlib.",
    };

    private static readonly Dictionary<string, string> UiTr = new()
    {
        ["copy"] = "Enter: kopyala",
        ["encode"] = "encode <metin>",
        ["encode_sub"] = "Tüm kodlamalar ve hash'ler • tek tür için: encode base64 <metin>",
        ["decode"] = "decode <değer>",
        ["decode_sub"] = "Olası tüm çözümler • tek tür için: decode hex <değer>",
        ["verify"] = "verify <hash> <aday metin>",
        ["verify_sub"] = "MD5, SHA vb. doğrulama • tek algoritma için: verify sha256 <hash> <metin>",
        ["help"] = "help",
        ["help_sub"] = "Tüm türlerin açıklaması • F1: rehber paneli",
        ["suggest"] = "Enter: {command} {name}",
        ["do_encode"] = "Kodla: {text}",
        ["do_decode"] = "Çöz: {text}",
        ["need_encode"] = "Kodlanacak metni yaz",
        ["need_decode"] = "Çözülecek değeri yaz",
        ["need_verify"] = "Hash'i, ardından aday metni yaz",
        ["formats"] = "Türler: {names}",
        ["cannot_encode"] = "{label} bu metni kodlayamıyor",
        ["cannot_decode"] = "Bu değer {label} olarak çözülemedi",
        ["not_text"] = "metin değil, baytlar hex olarak gösteriliyor",
        ["nothing"] = "Okunabilir bir çözüm bulunamadı",
        ["nothing_sub"] = "Değeri kontrol et ya da türü belirt: decode <tür> <değer>",
        ["guess"] = "Muhtemel hash: {names} (geri çözülemez)",
        ["guess_sub"] = "Enter: doğrulamaya geç, aday metni yaz",
        ["not_hash"] = "Bu bir hash değil: {value}",
        ["not_hash_kind"] = "Bu bir {label} hash'i değil: {value}",
        ["match"] = "✅ Eşleşti: {label}",
        ["match_sub"] = "Aday metin: {text}",
        ["mismatch"] = "❌ Eşleşmedi",
        ["mismatch_sub"] = "Denenen: {names} • aday metin: {text}",
        ["number"] = "Sayı • {base}",
        ["not_number"] = "Tam sayı yaz (255, 0xFF, 0b1010, 0o17)",
        ["jwt_ok"] = "✅ JWT imzası doğru ({alg})",
        ["jwt_bad"] = "❌ JWT imzası yanlış ({alg})",
        ["jwt_unsupported"] = "⚠ {alg} imzası gizli anahtarla doğrulanamaz",
        ["jwt_unsupported_sub"] = "Desteklenen: HS256, HS384, HS512",
        ["jwt_header"] = "JWT header",
        ["jwt_payload"] = "JWT payload",
        ["jwt_hint"] = "İmzayı doğrulamak için: decode <jwt> <anahtar>",
    };

    private static readonly Dictionary<string, string> CommandTr = new()
    {
        ["home"] = "NASIL KULLANILIR\n\n\u0001encode <metin>\n    Kodla: tüm türler ve hash'ler\n\u0001decode <değer>\n    Çöz: bu ne olabilir?\n\u0001verify <hash> <metin>\n    Doğrula: eşleşiyor mu?\n\u0001help\n    tüm türlerin açıklaması\n\nEnter sonucu kopyalar.",
        ["encode"] = "KODLA\n\n\u0001encode <metin>\n\u0001encode <tür> <metin>\n\nTürler: base64 base64url hex base32 base58 base85 ascii85 binary decimal octal utf8 utf16 unicode url html morse rot13 rot47 reverse\nHash: md5 sha1 sha256 sha512 ...\nAyrıca: hash, num, all",
        ["decode"] = "ÇÖZ\n\n\u0001decode <değer>\n    okunabilir tüm sonuçlar, en olası üstte\n\u0001decode <tür> <değer>\n    tek tür, örn. base64 veya hex\n\u0001decode <jwt> [anahtar]\n    token oku ve doğrula\n\nHash çözülemez, sadece doğrulanır.",
        ["verify"] = "HASH DOĞRULA\n\n1. Hash'i yapıştır\n2. Boşluk bırak\n3. Aday metni yaz\n\n\u0001verify <hash> <metin>\n\u0001verify sha256 <hash> <metin>\n\nTürler: md5 sha1 sha224 sha256 sha384 sha512 sha3-256 sha3-512 blake2b blake2s crc32 adler32",
        ["jwt"] = "JWT\n\n\u0001decode <token>\n    header ve payload\n\u0001decode <token> <anahtar>\n    imzayı doğrular\n\nGizli anahtarla yalnızca HS256, HS384, HS512 doğrulanır.",
        ["help"] = "YARDIM\n\nBir satır seçip o komuta başla.\n\nListeyi süz:\n\u0001help base\n\u0001help sha",
    };

    private static readonly Dictionary<string, string> NoteTr = new()
    {
        ["base64"] = "Veriyi 64 karakterle yazar; API ve e-postada yaygın.",
        ["base64url"] = "Link ve token içinde güvenli Base64.",
        ["hex"] = "Her bayt iki onaltılık basamak.",
        ["base32"] = "Harfler ve 2-7; 2FA anahtarlarında kullanılır.",
        ["base58"] = "Karışan karakter yok; Bitcoin kullanır.",
        ["base85"] = "Base64'ten sık; git yamalarında kullanılır.",
        ["ascii85"] = "Adobe'nin Base85'i; PDF içinde görülür.",
        ["binary"] = "Her bayt 8 bit.",
        ["decimal"] = "Her UTF-8 baytı bir sayı.",
        ["octal"] = "Her bayt sekizlik tabanda.",
        ["utf8"] = "UTF-8 baytları \\x biçiminde.",
        ["utf16"] = "UTF-16 birimleri \\u biçiminde.",
        ["unicode"] = "U+0041 gibi kod noktaları.",
        ["url"] = "Web adreslerindeki % kaçışları.",
        ["html"] = "&lt; gibi HTML varlıkları.",
        ["morse"] = "Nokta ve çizgi; kelimeler / ile ayrılır.",
        ["rot13"] = "Harfleri 13 kaydırır. Şifreleme değildir.",
        ["rot47"] = "ASCII karakterleri 47 kaydırır. Şifreleme değildir.",
        ["reverse"] = "Metnin tersten yazılışı.",
        ["md5"] = "128 bit hash. Kırıldı: güvenlik için kullanma.",
        ["sha1"] = "160 bit hash. Kırıldı: güvenlik için kullanma.",
        ["sha256"] = "256 bit SHA-2; genel tercih.",
        ["sha512"] = "512 bit SHA-2.",
        ["sha224"] = "224 bit SHA-2.",
        ["sha384"] = "384 bit SHA-2.",
        ["sha3-256"] = "256 bit SHA-3.",
        ["sha3-512"] = "512 bit SHA-3.",
        ["blake2b"] = "Hızlı 512 bit hash.",
        ["blake2s"] = "Hızlı 256 bit hash.",
        ["crc32"] = "Kaza hatalarını yakalayan sağlama; güvenlik sağlamaz.",
        ["adler32"] = "zlib'in kullandığı sağlama.",
    };

    public static string Ui(string language, string key) => (language == "tr" ? UiTr : UiEn)[key];

    public static string Ui(string language, string key, params (string Name, string Value)[] values) =>
        System.Text.RegularExpressions.Regex.Replace(Ui(language, key), @"\{(\w+)\}",
            match => values.FirstOrDefault(v => v.Name == match.Groups[1].Value).Value ?? match.Value);

    public static string Command(string language, string name) => (language == "tr" ? CommandTr : CommandEn)[name];

    public static string Note(string language, string name) => (language == "tr" ? NoteTr : NoteEn)[name];

    public static string OneWay(string language) => language == "tr" ? "Geri çözülemez, sadece doğrulanır." : "It cannot be reversed, only verified.";
}
