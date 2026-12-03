# kepcoder

**English** | [Türkçe](README.tr.md)

A [Flow Launcher](https://www.flowlauncher.com/) plugin that encodes, decodes, hashes and verifies text. Keyword: `kc`. Everything is computed on your machine.

## Usage

| You type | You get |
|---|---|
| `kc encode hello` | every encoding and hash |
| `kc encode base64 hello` | one type only |
| `kc encode hash hello` | hashes only |
| `kc encode 255` | number bases too (hex, binary, octal, base36) |
| `kc encode all url is here` | use `all` when the text starts with a type name |
| `kc decode aGVsbG8=` | every readable decoding, most likely first |
| `kc decode hex 68 69` | hex only |
| `kc decode <hash>` | which hash it could be |
| `kc verify <hash> <candidate>` | match or no match |
| `kc verify sha256 <hash> <candidate>` | one algorithm only |
| `kc decode <jwt>` | header and payload |
| `kc decode <jwt> <secret>` | signature check (HS256/384/512) |
| `kc help` | every command and type explained |

Short forms: `e` = encode, `d` = decode, `v` = verify, `h` = help. Enter copies a result.

## Side panel

Press **F1** to open the panel, or enable "Always Preview" in Flow's settings. It shows the full value with a copy link, explains the selected type, and lays numbers out as decimal, formatted, hex, a binary bit grid and octal.

## Types

**Reversible:** `base64` (`b64`), `base64url`, `hex` (`base16`), `base32`, `base58`, `base85`, `ascii85`, `binary`, `decimal`, `octal`, `utf8`, `utf16`, `unicode`, `url`, `html`, `morse`, `rot13`, `rot47`, `reverse`

**One-way (verify only):** `md5`, `sha1`, `sha224`, `sha256`, `sha384`, `sha512`, `sha3-256`, `sha3-512`, `blake2b`, `blake2s`, `crc32`, `adler32`

## Settings

Flow Launcher → Settings → Plugins → kepcoder:

- Language: English (default), Türkçe or Auto
- Show hashes in the encode list
- Show ROT13, ROT47 and reverse when decoding
- Uppercase hex and hashes

The keyword is changed with Flow's own "Action keyword" button on the same page.

## Good to know

- A hash cannot be reversed; the plugin hashes your candidate text and compares.
- MD5, SHA-1, CRC32 and Adler-32 are not suitable for security.
- Morse covers the English alphabet, digits and basic punctuation, and decodes to upper case.
- `decimal` means UTF-8 byte values (`ş` → `197 159`).
- Secrets you type may remain in Flow Launcher's query history and logs.

## Install

In Flow Launcher, type:

```
pm install https://github.com/kepenal/Flow.Launcher.Plugin.kepcoder/releases/latest/download/Flow.Launcher.Plugin.kepcoder.zip
```

Or download the zip from [Releases](https://github.com/kepenal/Flow.Launcher.Plugin.kepcoder/releases) and unpack it into `%APPDATA%\FlowLauncher\Plugins\kepcoder`.

## Build from source

Requires the .NET 9 SDK. Built and tested for Flow Launcher 2.1.4.

```powershell
dotnet test csharp/Kepcoder.Tests
```

```powershell
dotnet build csharp/Kepcoder -c Release
```

Close Flow Launcher, copy the contents of `csharp/Kepcoder/bin/Release/net9.0-windows10.0.19041.0` to `%APPDATA%\FlowLauncher\Plugins\kepcoder`, then start it again.
