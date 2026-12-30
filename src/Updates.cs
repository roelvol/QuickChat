using System;
using System.IO;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
namespace FullBright;

internal static class Updates
{
    const string Api = "https://api.github.com/repos/roelvol/QuickChat/releases/latest";
    static readonly Lazy<HttpClient> Network = new(() =>
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(45), MaxResponseContentBufferSize = Release.MaxSize };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("FullBright-QuickChat/" + Current);
        return client;
    });
    static readonly string Installed = Path.Combine(Preferences.Folder, Release.Asset);
    static readonly string Worker = Path.Combine(Preferences.Folder, "QuickChat.update.exe");
    internal static readonly Version Current = typeof(Updates).Assembly.GetName().Version;
    internal static bool IsInstalled => string.Equals(Environment.ProcessPath, Installed, StringComparison.OrdinalIgnoreCase);

    internal static bool Due(DateTime last, DateTime now) => last > now || now - last >= TimeSpan.FromDays(1);

    internal static async Task<Release> Check()
    {
        using var response = await Network.Value.GetAsync(Api);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return Release.Parse(await response.Content.ReadAsStringAsync());
    }
    internal static async Task Install(Release release)
    {
        if (!IsInstalled || release.Version <= Current) throw new InvalidOperationException();
        var data = await Network.Value.GetByteArrayAsync(release.Url);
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

    static string EventName(Guid id) => @"Local\FullBright.QuickChat.Ready." + id.ToString("N");

    internal static void SignalReady(Guid id)
    {
        if (!EventWaitHandle.TryOpenExisting(EventName(id), out var ready)) return;
        using (ready) ready.Set();
    }

    // Only the child created by this worker can be stopped on a startup timeout.
    static bool StartCandidate(string path)
    {
        var id = Guid.NewGuid();
        using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, EventName(id));
        var info = new ProcessStartInfo(path) { UseShellExecute = false };
        info.ArgumentList.Add("--tray");
        info.ArgumentList.Add("--ready");
        info.ArgumentList.Add(id.ToString("N"));
        using var child = Process.Start(info) ?? throw new InvalidOperationException();
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < TimeSpan.FromSeconds(20))
        {
            if (ready.WaitOne(100)) return !child.WaitForExit(3000);
            if (child.HasExited) return false;
        }
        if (!child.HasExited)
        {
            child.Kill();
            if (!child.WaitForExit(5000)) throw new TimeoutException();
        }
        return false;
    }

    internal static bool ApplyUpdate(string worker, string installed, Func<string, bool> start)
    {
        Replace(worker, installed);
        try
        {
            if (start(installed)) return true;
        }
        catch (Exception e) when (e is IOException or System.ComponentModel.Win32Exception or InvalidOperationException or UnauthorizedAccessException) { /* Launch failed. Restore below. */ }

        // Restore only the executable. Never replace settings or browser storage.
        var backup = Path.Combine(Path.GetDirectoryName(installed), "QuickChat.previous.exe");
        File.Replace(backup, installed, null);
        return false;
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
            if (ApplyUpdate(Worker, Installed, StartCandidate)) return 0;
            using var previous = Process.Start(new ProcessStartInfo(Installed, "--tray") { UseShellExecute = false });
            if (previous == null || previous.WaitForExit(2000)) throw new InvalidOperationException("Restart failed");
            Preferences.Log("Restored previous version after startup failure");
            System.Windows.Forms.MessageBox.Show("The update could not start. Quick Chat restored and restarted the previous version.", "Quick Chat");
            return 4;
        }
        catch (Exception e)
        {
            Preferences.Log("Update " + e.GetType().Name);
            System.Windows.Forms.MessageBox.Show("Quick Chat could not finish updating. If necessary, restore QuickChat.previous.exe in the installation folder.", "Quick Chat");
            return 1;
        }
    }
}
