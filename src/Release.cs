using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace FullBright;

internal sealed record Release(Version Version, string Url, string Hash, long Size)
{
    internal const string Tags = "https://github.com/roelvol/QuickChat/releases";
    internal const string Asset = "QuickChat.exe";
    internal const int MaxSize = 64 * 1024 * 1024;

    internal static Release Parse(string json)
    {
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 32, AllowDuplicateProperties = false });
        var root = doc.RootElement;
        var tag = root.GetProperty("tag_name").GetString();
        if (root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean() ||
           tag == null || !Regex.IsMatch(tag, @"\Av\d+\.\d+\.\d+\z") || !Version.TryParse(tag[1..], out var version)) return null;
        string expected = $"{Tags}/download/{tag}/{Asset}";
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            if (asset.GetProperty("name").GetString() != Asset || asset.GetProperty("browser_download_url").GetString() != expected) continue;
            var size = asset.GetProperty("size").GetInt64();
            if (size <= 0 || size > MaxSize || !asset.TryGetProperty("digest", out var field)) return null;
            var digest = field.GetString();
            if (digest == null || !Regex.IsMatch(digest, @"\Asha256:[0-9a-fA-F]{64}\z")) return null;
            return new Release(version, expected, digest[7..], size);
        }
        return null;
    }

    internal bool Matches(Stream stream) => stream.Length == Size &&
        Convert.ToHexString(SHA256.HashData(stream)).Equals(Hash, StringComparison.OrdinalIgnoreCase);
}
