using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using FullBright;

partial class QuickChat
{
    string[] shortcuts;
    readonly bool[] active = new bool[Preferences.Defaults.Length];
    void ReleaseKeys()
    {
        for (int i = 0; i < active.Length; i++)
        {
            if (active[i]) UnregisterHotKey(Handle, i + 1);
            active[i] = false;
        }
    }
    string[] Bind(string[] requested)
    {
        ReleaseKeys();
        shortcuts = requested;
        var failed = new List<string>();
        for (int i = 0; i < active.Length; i++)
        {
            string key = requested[i];
            if (key == "Off") continue;
            active[i] = RegisterHotKey(Handle, i + 1, Preferences.Mods(key), Preferences.Key(key));
            if (!active[i]) { failed.Add(key); Preferences.Log("Unavailable shortcut " + key); }
        }
        tray.Text = "Quick Chat 0.5  " + string.Join("  ", requested.Take(2).Where((key, i) => active[i]));
        return failed.ToArray();
    }
    SettingsWindow editor;
    void EditSettings()
    {
        if (editor != null) { editor.Activate(); return; }
        editor = new SettingsWindow(shortcuts, active, state);
        editor.Apply = (keys, opacity, animations, follow, start) =>
        {
            var previous = shortcuts;
            var failed = Bind(keys);
            if (failed.Length > 0) { Bind(previous); return "Already in use: " + string.Join(", ", failed); }
            try
            {
                Preferences.Save(keys);
                LoginShortcut.Set(start);
                state.Opacity = opacity;
                state.Animate = animations;
                state.FollowMouse = follow;
                state.Write();
                panel?.RefreshAppearance();
                return null;
            }
            catch (Exception ex)
            {
                Bind(previous);
                try { Preferences.Save(previous); } catch (Exception failure) { Preferences.Log(failure.GetType().Name); }
                Preferences.Log("Save settings " + ex.GetType().Name);
                return "Could not save your settings. Check the installed shortcut and try again.";
            }
        };
        try { editor.ShowDialog(); } finally { editor = null; }
    }
}

internal static class LoginShortcut
{
    static string Link => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "FullBright Quick Chat.lnk");
    internal static bool Enabled => System.IO.File.Exists(Link);
    internal static void Set(bool enabled)
    {
        if (enabled == Enabled) return;
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
        dynamic shortcut = shell.CreateShortcut(Link);
        if (enabled)
        {
            shortcut.TargetPath = Environment.ProcessPath;
            shortcut.Arguments = "--tray";
            shortcut.WorkingDirectory = AppContext.BaseDirectory;
            shortcut.Save();
        }
        else if (string.Equals(shortcut.TargetPath, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
        {
            System.IO.File.Delete(Link);
        }
        else throw new InvalidOperationException();
    }
}
