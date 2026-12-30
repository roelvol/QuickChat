using System;
using System.IO;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
namespace FullBright;

internal static class Updates
{
    const string Api = "https://api.github.com/repos/roelvol/QuickChat/releases/latest";
    static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(45), MaxResponseContentBufferSize = Release.MaxSize };
    static readonly string Installed = Path.Combine(Preferences.Folder, Release.Asset);
    static readonly string Worker = Path.Combine(Preferences.Folder, "QuickChat.update.exe");
    internal static readonly Version Current = typeof(Updates).Assembly.GetName().Version;
    internal static bool IsInstalled => string.Equals(Environment.ProcessPath, Installed, StringComparison.OrdinalIgnoreCase);
    static Updates() => Client.DefaultRequestHeaders.UserAgent.ParseAdd("FullBright-QuickChat/" + Current);

    internal static bool Due(DateTime last, DateTime now) => last > now || now - last >= TimeSpan.FromDays(1);

    internal static async Task<Release> Check()
    {
        using var response = await Client.GetAsync(Api);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return Release.Parse(await response.Content.ReadAsStringAsync());
    }
    internal static async Task Install(Release release)
    {
        if (!IsInstalled || release.Version <= Current) throw new InvalidOperationException();
        var data = await Client.GetByteArrayAsync(release.Url);
        if (!release.Matches(new MemoryStream(data, writable: false))) throw new InvalidDataException();

        string temp = Path.Combine(Preferences.Folder, Path.GetRandomFileName());
        var staged = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            await using (staged) await staged.WriteAsync(data);
            File.Move(temp, Worker, true);
        }
        catch { File.Delete(temp); throw; }

        // Hold the checked file open without write or delete sharing through process creation.
        using var locked = File.Open(Worker, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (!release.Matches(locked)) throw new InvalidDataException();
        var version = FileVersionInfo.GetVersionInfo(Worker);
        if (version.ProductName != "FullBright Quick Chat" ||
            new Version(version.FileMajorPart, version.FileMinorPart, version.FileBuildPart) != release.Version) throw new InvalidDataException();

        var info = new ProcessStartInfo(Worker) { UseShellExecute = false, CreateNoWindow = true };
        info.ArgumentList.Add("--finish-update");
        info.ArgumentList.Add(Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        using var child = Process.Start(info) ?? throw new InvalidOperationException();
    }

    internal static void Replace(string verified, string target)
    {
        string directory = Path.GetDirectoryName(target);
        string temp = Path.Combine(directory, Path.GetRandomFileName());
        using var source = File.OpenRead(verified);
        var staged = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        try
        {
            using (staged)
            {
                source.CopyTo(staged);
                source.Position = staged.Position = 0;
                if (!SHA256.HashData(source).AsSpan().SequenceEqual(SHA256.HashData(staged)))
                    throw new InvalidDataException();
            }
            File.Replace(temp, target, Path.Combine(directory, "QuickChat.previous.exe"));
        }
        catch { File.Delete(temp); throw; }
    }

    internal static int Finish(string pid)
    {
        if (!string.Equals(Environment.ProcessPath, Worker, StringComparison.OrdinalIgnoreCase) || !int.TryParse(pid, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int id)) return 2;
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
