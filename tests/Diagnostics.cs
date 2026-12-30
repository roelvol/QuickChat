using System;
using System.IO;
using System.Windows.Forms;
using FullBright;
internal static class Diagnostics
{
    [STAThread]
    static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        if (args is ["--screenshots", var directory]) return SettingsWindow.CaptureExamples(directory);
        if (args is ["--probe"]) return Probe();
        if (args.Length != 0) return 2;
        return Check();
    }

    internal static int Check()
    {
        var defaults = Workflows.BuiltIn(Preferences.Defaults);
        var example = new SettingsBackup(1, Preferences.Defaults, defaults, 85, true, false, true, false);
        static bool Rejects(SettingsBackup data)
        {
            try { data.Checked(); return false; } catch (InvalidDataException) { return true; }
        }
        bool[] tests ={
            SettingsWindow.Chord(System.Windows.Input.Key.Q, System.Windows.Input.ModifierKeys.Alt)=="Alt+Q",
            SettingsWindow.Chord(System.Windows.Input.Key.Space, System.Windows.Input.ModifierKeys.Alt)=="Alt+Space",
            SettingsWindow.Chord(System.Windows.Input.Key.Enter, System.Windows.Input.ModifierKeys.Alt)==null,
            SettingsWindow.Chord(System.Windows.Input.Key.A, System.Windows.Input.ModifierKeys.None)==null,
            !Preferences.Valid("Off","Alt+Q"),!Preferences.Valid("Alt+Q","Alt+Q"),
            !Preferences.Valid("Alt+Space","Alt+Enter"),Preferences.Valid("Ctrl+Alt+Q","Off"),
            !Preferences.Valid("Unknown","Alt+Space"),Preferences.Mods("Alt+Space")==16385,
            Preferences.Mods("Ctrl+Shift+Space")==16390,Preferences.Key("Alt+X")==88,
            Preferences.Key("Alt+Space")==32,EdgeCompanion.MatchesTitle("ChatGPT"),
            !EdgeCompanion.MatchesTitle("ChatGPT - Microsoft Edge"),!EdgeCompanion.MatchesTitle("Other ChatGPT window"),
            BrowserPolicy.Allowed(new Uri("https://chatgpt.com/")),BrowserPolicy.Allowed(new Uri("https://auth.openai.com/")),
            !BrowserPolicy.Allowed(new Uri("https://chatgpt.com.example.org/")),!BrowserPolicy.Allowed(new Uri("file:///C:/")),
            !BrowserPolicy.Allowed(new Uri("http://chatgpt.com/")),!BrowserPolicy.Allowed(new Uri("https://user@chatgpt.com/")),
            Preferences.Valid(Preferences.Defaults),Preferences.Parse(["Primary=Ctrl+Alt+Q","Secondary=Alt+Enter"])[1]=="Off",
            new Workflows([new("Legacy", "Draft", "Alt+Space")]).MigrateShortcuts("Alt+Space").Prompts[0].Key=="Off",
            Preferences.Valid("Alt+Space","Alt+Q","Alt+X","Alt+V","Alt+N","Alt+P"),
            Preferences.Parse(["Primary=Off","Secondary=Alt+Enter"])[0]=="Alt+Space",
            Preferences.Parse(["Primary=Off","Secondary=Alt+Q"])[0]=="Alt+Q",
            SettingsBackup.Import(System.Text.Json.JsonSerializer.Serialize(example with
                { Keys = ["Alt+Space", "Alt+Enter", .. Preferences.Defaults[1..]] })).Export()==example.Export(),
            Preferences.Key("Ctrl+Alt+P")==80,Preferences.Mods("Ctrl+Alt+V")==16387,
            !BrowserPolicy.IsChat(new Uri("https://auth.openai.com/")),BrowserPolicy.IsChat(new Uri("https://chatgpt.com/c/abc")),
            Draft.ValidDimensions(3840,2160),!Draft.ValidDimensions(int.MaxValue,2),
            RegionPicker.Between(new(-2,8),new(-8,1))==new System.Drawing.Rectangle(-8,1,6,7),
            Companion.Prepare(new Draft("Sample"),defaults.Prompts[2]).Text.EndsWith("Sample", StringComparison.Ordinal),
            Companion.Prepare(new Draft("",NeedsInput:true),defaults.Prompts[0]).Text.Contains("professionally"),
            Companion.Prepare(new Draft("raw"),null).Text=="raw",
            !Companion.ComposerScript(new Draft("</script>")).Contains("</script>"),
            defaults.Prompts.Count==5,
            Preferences.Valid(defaults.AllKeys(Preferences.Defaults)),
            new SavedPrompt("A","Do {text}").Render("hello")=="Do hello",
            new SavedPrompt("A","Do").Render("hello")=="Do\n\nhello",
            new SavedPrompt("A","{text}").Render("{text}\n")=="{text}\n",
            Workflows.BuiltIn(["Ctrl+Alt+R"]).Prompts[0].Key=="Off",
            SettingsBackup.Import(example.Export()).Export()==example.Export(),
            Rejects(example with{Library=new([new("A","{text}{text}")])}),
            Rejects(example with{Library=new([new("A","Prompt","Invalid")])}),
            Rejects(example with{Schema=99}),Rejects(example with{Opacity=10}),
            Rejects(example with{Library=defaults with{Model="../other"}}),
            Rejects(example with{Library=new([new("A","Hello","Alt+Space")])}),
            Rejects(example with{Library=new([new("A","Hello"),new("a","Other")])}),
            Rejects(example with{Library=new([new("Name","")])}),
            (defaults with{Model="example-1"}).Home=="https://chatgpt.com/?model=example-1",
            QuickChat.HideOnRelease(false,350),!QuickChat.HideOnRelease(false,349),
            QuickChat.HideOnRelease(true,100),!QuickChat.HideOnRelease(true,500),
            Companion.ShouldHide(true,false,true,false),!Companion.ShouldHide(true,true,true,false),
            !Companion.ShouldHide(true,false,true,true),!Companion.ShouldHide(false,false,true,false),
            ChatLocation.PathFor(new Uri("https://chatgpt.com/c/12345678?source=example#part"))=="/c/12345678",
            ChatLocation.PathFor(new Uri("https://example.com/c/12345678"))==null,
            ChatLocation.PathFor(new Uri("https://chatgpt.com/c/12345678?temporary-chat=true"))==null,
            ChatLocation.PathFor(new Uri("https://chatgpt.com/g/g-example/c/12345678"))!=null,
            !ChatLocation.Valid("//example.com/c/12345678"),
            ChatLocation.Start(new Placement{LastPath="/c/12345678",Restore=false},"home")=="home",
            Companion.Fit(-1920,1920,800,null)==-1360,
            Companion.Fit(-1920,1920,800,400)==-800,
            Companion.Fit(40,1080,1200,0)==40,
            Companion.Fit(1200,1600,640,1290)==1290,
            Updates.Due(DateTime.UnixEpoch, DateTime.UnixEpoch.AddDays(1)),
            !Updates.Due(DateTime.UnixEpoch, DateTime.UnixEpoch.AddHours(23)),
            Updates.Due(DateTime.UnixEpoch.AddHours(1), DateTime.UnixEpoch),
            QuickChat.IsWake(0x0218,18), QuickChat.IsWake(0x0218,7),
            QuickChat.IsWake(0x02B1,8), !QuickChat.IsWake(0x02B1,7),
            QuickChat.IsWake(0x007E,32), !QuickChat.IsWake(0x0312,2),
            Companion.CanRecover(0,123), !Companion.CanRecover(1,60000), Companion.CanRecover(1,60001),
            new DisplayPlacement(20,40,400,500).FitTo(new(-1920,0,1920,1040),1.5)==new System.Drawing.Rectangle(-1890,60,600,750),
            new DisplayPlacement(900,800,550,600).FitTo(new(50,-800,1000,800),1)==new System.Drawing.Rectangle(500,-600,550,600),
            new DisplayPlacement(-20,0,1200,900).FitTo(new(0,30,800,700),2)==new System.Drawing.Rectangle(0,30,800,700),
            ReleaseChecks()
        };
        int failure = Array.IndexOf(tests, false) + 1;
        if (failure != 0) return failure;
        try { SecurityChecks.Run(); }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return 100;
        }
        return 0;
    }
    static bool ReleaseChecks()
    {
        byte[] bytes = [1, 2, 3];
        string hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        var json = System.Text.Json.JsonSerializer.Serialize(new
        {
            tag_name = "v1.0.0",
            draft = false,
            prerelease = false,
            assets = new[]{
            new{name="QuickChat.exe",browser_download_url=Release.Tags+"/download/v1.0.0/QuickChat.exe",size=3,digest="sha256:"+hash}
        }
        });
        var release = Release.Parse(json);
        if (release == null || !release.Matches(new MemoryStream(bytes)) || release.Matches(new MemoryStream([1, 2, 4])) ||
           Release.Parse(json.Replace("github.com", "example.org")) != null || Release.Parse(json.Replace("sha256:", "md5:")) != null ||
           Release.Parse(json.Replace("\"prerelease\":false", "\"prerelease\":true")) != null) return false;
        string folder = Directory.CreateTempSubdirectory("QuickChatReplace-").FullName;
        try
        {
            var old = Path.Combine(folder, "app");
            var newer = Path.Combine(folder, "next");
            File.WriteAllText(old, "old"); File.WriteAllText(newer, "new");
            if (Updates.ApplyUpdate(newer, old, _ => false) || File.ReadAllText(old) != "old") return false;
            if (Updates.ApplyUpdate(newer, old, _ => throw new IOException()) || File.ReadAllText(old) != "old") return false;
            if (!Updates.ApplyUpdate(newer, old, path => File.ReadAllText(path) == "new")) return false;
            return File.ReadAllText(old) == "new" && File.ReadAllText(Path.Combine(folder, "QuickChat.previous.exe")) == "old";
        }
        finally { Directory.Delete(folder, true); }
    }
    internal static int Probe()
    {
        Application.EnableVisualStyles();
        int result = 5;
        string folder = Path.Combine(Path.GetTempPath(), "QuickChatTest-" + Guid.NewGuid().ToString("N"));
        using var panel = new Companion(new Placement(), () => { }, () => { }, folder);
        panel.ShowInTaskbar = false;
        panel.ShowActivated = false;
        panel.Opacity = 0;
        using var timeout = new Timer { Interval = 90000 };
        timeout.Tick += delegate { Application.ExitThread(); };
        panel.Result = code => { result = code; Application.ExitThread(); };
        timeout.Start();
        panel.Warm();
        Application.Run();
        panel.Dispose();
        try { if (Directory.Exists(folder)) Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        return result;
    }
}
