using System;
using System.IO;
using System.Text.Json;
using FullBright;

internal static class SecurityChecks
{
    internal static void Run()
    {
        VerifyPngBounds();
        VerifySettings();
        VerifyRouting();
    }

    static void Require(bool passed, [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(passed))] string test = "")
    {
        if (!passed) throw new InvalidOperationException(test);
    }

    static bool Rejected(Action operation)
    {
        try { operation(); return false; }
        catch (Exception e) when (e is InvalidDataException or JsonException or CaptureException) { return true; }
    }

    static void VerifyPngBounds()
    {
        byte[] header = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82, 0, 0, 0, 16, 0, 0, 0, 16, 8, 6, 0, 0, 0, 0, 0, 0, 0];
        Require(DraftCapture.ValidPngHeader(header));
        Require(!DraftCapture.ValidPngHeader(header.AsSpan(0, 24)));
        header[16] = 127;
        Require(!DraftCapture.ValidPngHeader(header));
        Require(Rejected(() => DraftCapture.DecodePng(new MemoryStream(header))));
        header[16] = 0;
        header[0] = 0;
        Require(!DraftCapture.ValidPngHeader(header));
    }

    static void VerifySettings()
    {
        Require(Rejected(() => Placement.Parse("""{"Width":-1}""")));
        Require(Rejected(() => Placement.Parse("""{"Displays":{"a":null}}""")));
        Require(Rejected(() => Placement.Parse("""{"X":1,"X":2}""")));
        Require(Rejected(() => Placement.Parse("""{"Y":1e300}""")));
        Require(Placement.Parse("""{"Restore":false,"LastPath":"/c/12345678"}""").LastPath == null);
        Require(Placement.Parse("""{"Opacity":5}""").Opacity == 60);
        var placement = Placement.Parse("""{"Displays":{"one":{"X":200,"Y":100,"Width":620,"Height":760}}}""");
        Require(placement.DefaultSize.Width == 680);
        placement.ChangePreset(WindowPreset.Large);
        Require(placement.Displays["one"] == new DisplayPlacement(110, 40, 800, 880));
        placement.ChangePreset(WindowPreset.Small);
        Require(placement.Width == 560 && placement.Height == 700);
        Require(Rejected(() => Placement.Parse("""{"Preset":42}""")));
        var backup = new SettingsBackup(1, Preferences.Defaults, Workflows.BuiltIn(Preferences.Defaults), 90, true, true, false, false);
        Require(Rejected(() => SettingsBackup.Import(backup.Export().Insert(1, "\"Schema\":1,"))));
        Require(Rejected(() => SettingsBackup.Import(backup.Export().Insert(1, "\"Unexpected\":true,"))));

        string folder = Directory.CreateTempSubdirectory("QuickChatSettings-").FullName;
        try
        {
            string path = Path.Combine(folder, "settings.json");
            SettingsFiles.Write(path, "old");
            SettingsFiles.Write(path, "updated");
            Require(Rejected(() => SettingsFiles.Read(path, 6)));
            using var locked = File.OpenRead(path);
            try { SettingsFiles.Write(path, "changed"); throw new InvalidOperationException("Write should have failed"); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            Require(SettingsFiles.Read(path, 7) == "updated");
            Require(Directory.GetFiles(folder).Length == 1);
        }
        finally { Directory.Delete(folder, true); }
    }

    static void VerifyRouting()
    {
        var chat = new Uri("https://chatgpt.com/c/12345678");
        Require(BrowserPolicy.SamePage(chat, chat));
        Require(!BrowserPolicy.SamePage(chat, new Uri("https://chatgpt.com/c/87654321")));
        Require(!BrowserPolicy.SamePage(chat, new Uri("https://chatgpt.com/c/12345678?temporary-chat=true")));
        Require(!BrowserPolicy.IsChat(new Uri("https://chatgpt.com:8443")));
        Require(!BrowserPolicy.IsChat(new Uri("https://auth.openai.com")));
        Require(!BrowserPolicy.IsChat(null));
        Require(QuickChat.MatchesChord("Alt+Space", (IntPtr)0x00200001));
        Require(!QuickChat.MatchesChord("Alt+Space", (IntPtr)0x000D0001));
        Require(!QuickChat.MatchesChord("Ctrl+Alt+V", IntPtr.Zero));
        Require(!QuickChat.MatchesChord("Off", IntPtr.Zero));
    }
}
