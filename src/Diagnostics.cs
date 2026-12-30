using System;
using System.IO;
using System.Windows.Forms;
using FullBright;
internal static class Diagnostics
{
    internal static int Check()
    {
        var defaults = Workflows.BuiltIn(Preferences.Defaults);
        var example = new SettingsBackup(1, Preferences.Defaults, defaults, 85, true, false, true, false);
        static bool Rejects(SettingsBackup data)
        {
            try { data.Checked(); return false; } catch (InvalidDataException) { return true; }
        }
        bool[] tests ={
            !Preferences.Valid("Off","Off"),!Preferences.Valid("Alt+Enter","Alt+Enter"),
            Preferences.Valid("Alt+Space","Alt+Enter"),Preferences.Valid("Ctrl+Alt+Q","Off"),
            !Preferences.Valid("Unknown","Alt+Enter"),Preferences.Mods("Alt+Enter")==16385,
            Preferences.Mods("Ctrl+Shift+Space")==16390,Preferences.Key("Alt+Enter")==13,
            Preferences.Key("Alt+Space")==32,QuickChat.MatchesTitle("ChatGPT"),
            !QuickChat.MatchesTitle("ChatGPT - Microsoft Edge"),!QuickChat.MatchesTitle("Other ChatGPT window"),
            Companion.Allowed(new Uri("https://chatgpt.com/")),Companion.Allowed(new Uri("https://auth.openai.com/")),
            !Companion.Allowed(new Uri("https://chatgpt.com.example.org/")),!Companion.Allowed(new Uri("file:///C:/")),
            !Companion.Allowed(new Uri("http://chatgpt.com/")),!Companion.Allowed(new Uri("https://user@chatgpt.com/")),
            Preferences.Valid(Preferences.Defaults),Preferences.Parse(["Primary=Ctrl+Alt+Q","Secondary=Alt+Enter"])[2]=="Off",
            Preferences.Key("Ctrl+Alt+P")==80,Preferences.Mods("Ctrl+Alt+V")==16387,
            !Companion.IsChat(new Uri("https://auth.openai.com/")),Companion.IsChat(new Uri("https://chatgpt.com/c/abc")),
            Draft.ValidDimensions(3840,2160),!Draft.ValidDimensions(int.MaxValue,2),
            RegionPicker.Between(new(-2,8),new(-8,1))==new System.Drawing.Rectangle(-8,1,6,7),
            Companion.Prepare(new Draft("Sample"),defaults.Prompts[2]).Text.EndsWith("Sample"),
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
            Updates.Latest("[{\"name\":\"v0.9\"},{\"name\":\"v0.10\"},{\"name\":\"v2-beta\"}]")==new Version(0,10)
        };
        return Array.IndexOf(tests, false) + 1;
    }
    internal static int Probe()
    {
        Application.EnableVisualStyles();
        int result = 5;
        string folder = Path.Combine(Path.GetTempPath(), "QuickChatTest-" + Guid.NewGuid().ToString("N"));
        var panel = new Companion(new Placement(), () => { }, () => { }, folder);
        panel.ShowInTaskbar = false;
        panel.ShowActivated = false;
        panel.Opacity = 0;
        using var timeout = new Timer { Interval = 40000 };
        timeout.Tick += delegate { Application.ExitThread(); };
        panel.Result = code => { result = code; Application.ExitThread(); };
        timeout.Start();
        panel.Show();
        Application.Run();
        panel.Shutdown();
        try { if (Directory.Exists(folder)) Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        return result;
    }
}
