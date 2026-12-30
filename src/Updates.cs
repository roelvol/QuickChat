using System;
using System.IO;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
namespace FullBright;

internal sealed record Release(Version Version, string Url, string Hash, long Size);

internal static class Updates
{
    internal const string Tags = "https://github.com/roelvol/QuickChat/releases";
    const string Api = "https://api.github.com/repos/roelvol/QuickChat/releases/latest";
    const string Asset = "QuickChat.exe";
    const int MaxSize = 64 * 1024 * 1024;
    static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(45), MaxResponseContentBufferSize = MaxSize };
    static readonly string Installed = Path.Combine(Preferences.Folder, Asset);
    static readonly string Worker = Path.Combine(Preferences.Folder, "QuickChat.update.exe");
    internal static readonly Version Current = typeof(Updates).Assembly.GetName().Version;
    internal static bool IsInstalled => string.Equals(Environment.ProcessPath, Installed, StringComparison.OrdinalIgnoreCase);
    static Updates() => Client.DefaultRequestHeaders.UserAgent.ParseAdd("FullBright-QuickChat/" + Current);

    internal static bool Due(DateTime last, DateTime now) => last > now || now - last >= TimeSpan.FromDays(1);

    internal static Release Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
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
    internal static async Task<Release> Check()
    {
        using var response = await Client.GetAsync(Api);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return Parse(await response.Content.ReadAsStringAsync());
    }
    internal static bool Matches(Release release, byte[] data) =>
        data.LongLength == release.Size && Convert.ToHexString(SHA256.HashData(data)).Equals(release.Hash, StringComparison.OrdinalIgnoreCase);

    internal static async Task Stage(Release release)
    {
        if (!IsInstalled || release.Version <= Current) throw new InvalidOperationException();
        var data = await Client.GetByteArrayAsync(release.Url);
        if (!Matches(release, data)) throw new InvalidDataException();
        var temp = Worker + ".part";
        await File.WriteAllBytesAsync(temp, data);
        File.Move(temp, Worker, true);
        if (!Matches(release, await File.ReadAllBytesAsync(Worker))) throw new InvalidDataException();
        var version = FileVersionInfo.GetVersionInfo(Worker);
        if (version.ProductName != "FullBright Quick Chat" ||
            new Version(version.FileMajorPart, version.FileMinorPart, version.FileBuildPart) != release.Version) throw new InvalidDataException();
    }

    internal static void Restart()
    {
        var info = new ProcessStartInfo(Worker) { UseShellExecute = false, CreateNoWindow = true };
        info.ArgumentList.Add("--finish-update");
        info.ArgumentList.Add(Environment.ProcessId.ToString());
        using var child = Process.Start(info) ?? throw new InvalidOperationException();
    }

    internal static void Replace(string verified, string target)
    {
        var temp = target + ".installing";
        File.Copy(verified, temp, true);
        File.Replace(temp, target, Path.Combine(Path.GetDirectoryName(target), "QuickChat.previous.exe"));
    }

    internal static int Finish(string pid)
    {
        if (!string.Equals(Environment.ProcessPath, Worker, StringComparison.OrdinalIgnoreCase) || !int.TryParse(pid, out int id)) return 2;
        try
        {
            try
            {
                using var parent = Process.GetProcessById(id);
                if (!parent.WaitForExit(20000)) return 3;
            }
            catch (ArgumentException) {/* Already exited. */}
            Replace(Worker, Installed);
            using var next = Process.Start(new ProcessStartInfo(Installed, "--tray") { UseShellExecute = false });
            if (next != null && !next.WaitForExit(3000)) return 0;
            throw new InvalidOperationException("Startup failed");
        }
        catch (Exception e)
        {
            Preferences.Log("Update " + e.GetType().Name);
            System.Windows.Forms.MessageBox.Show("Quick Chat could not finish updating. If necessary, restore QuickChat.previous.exe in the installation folder.", "Quick Chat");
            return 1;
        }
    }
}
