# kepcoder

[English](README.md) | **Türkçe**

Metni kodlayan, çözen, hash'leyen ve doğrulayan bir [Flow Launcher](https://www.flowlauncher.com/) eklentisi. Anahtar kelime: `kc`. Her şey bilgisayarında hesaplanır.

## Kullanım

| Yazdığın | Ne olur |
|---|---|
| `kc encode merhaba` | tüm kodlamalar ve hash'ler |
| `kc encode base64 merhaba` | sadece Base64 |
| `kc encode hash merhaba` | sadece hash'ler |
| `kc encode 255` | ek olarak sayı tabanları (hex, binary, octal, base36) |
| `kc encode all url nedir` | metin bir tür adıyla başlıyorsa `all` yaz |
| `kc decode bWVyaGFiYQ==` | okunabilir tüm çözümler, en olası üstte |
| `kc decode hex 6d 65 72` | sadece hex |
| `kc decode <hash>` | hangi hash olabileceğini söyler |
| `kc verify <hash> <aday metin>` | eşleşiyor mu? |
| `kc verify sha256 <hash> <aday metin>` | tek algoritmayla |
| `kc decode <jwt>` | header ve payload |
| `kc decode <jwt> <anahtar>` | imza doğrulama (HS256/384/512) |
| `kc help` | tüm komut ve türlerin açıklaması |

Kısaltmalar: `e` = encode, `d` = decode, `v` = verify, `h` = help. Enter sonucu kopyalar.

## Yan panel

Paneli **F1** ile aç ya da Flow ayarlarından "Always Preview" seçeneğini etkinleştir. Değerin tamamını kopyalama bağlantısıyla gösterir, seçili türü açıklar; sayıları decimal, biçimli, hex, binary bit tablosu ve octal olarak dizer.

## Türler

**İki yönlü:** `base64` (`b64`), `base64url`, `hex` (`base16`), `base32`, `base58`, `base85`, `ascii85`, `binary`, `decimal`, `octal`, `utf8`, `utf16`, `unicode`, `url`, `html`, `morse`, `rot13`, `rot47`, `reverse`

**Tek yönlü (sadece doğrulanır):** `md5`, `sha1`, `sha224`, `sha256`, `sha384`, `sha512`, `sha3-256`, `sha3-512`, `blake2b`, `blake2s`, `crc32`, `adler32`

## Ayarlar

Flow Launcher → Ayarlar → Plugins → kepcoder:

- Language: English (varsayılan), Türkçe veya Auto
- `encode` listesinde hash'leri göster
- `decode` sırasında ROT13, ROT47 ve ters çevirmeyi göster
- Hex ve hash büyük harf

Anahtar kelime aynı sayfadaki Flow'un "Action keyword" düğmesinden değiştirilir.

## Bilmen gerekenler

- Hash geri çözülemez; eklenti verdiğin aday metni hash'leyip karşılaştırır.
- MD5, SHA-1, CRC32 ve Adler-32 güvenlik için uygun değildir.
- Morse İngiliz alfabesini, rakamları ve temel noktalamayı destekler; çözüm büyük harf döner.
- `decimal`, UTF-8 bayt değerleridir (`ş` → `197 159`).
- Yazdığın gizli anahtarlar Flow Launcher'ın sorgu geçmişinde ve loglarında kalabilir.

## Kurulum

Flow Launcher'a şunu yaz:

```
pm install https://github.com/kepenal/Flow.Launcher.Plugin.kepcoder/releases/latest/download/Flow.Launcher.Plugin.kepcoder.zip
```

Ya da zip dosyasını [Releases](https://github.com/kepenal/Flow.Launcher.Plugin.kepcoder/releases) sayfasından indirip `%APPDATA%\FlowLauncher\Plugins\kepcoder` klasörüne çıkar.

## Kaynaktan derleme

.NET 9 SDK gerekir. Flow Launcher 2.1.4 için derlenip test edildi.

```powershell
dotnet test csharp/Kepcoder.Tests
```

```powershell
dotnet build csharp/Kepcoder -c Release
```

Flow Launcher'ı kapat, `csharp/Kepcoder/bin/Release/net9.0-windows10.0.19041.0` içeriğini `%APPDATA%\FlowLauncher\Plugins\kepcoder` klasörüne kopyala ve yeniden başlat.
