using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FullBright;

partial class QuickChat
{
    string[] shortcuts;
    bool[] active = [];
    Workflows library;
    [DllImport("wtsapi32.dll")] static extern bool WTSRegisterSessionNotification(IntPtr hwnd, int flags);
    [DllImport("wtsapi32.dll")] static extern bool WTSUnRegisterSessionNotification(IntPtr hwnd);
    readonly Timer recovery = new();
    int retries;
    bool refreshKeys;

    internal static bool IsWake(int message, int reason) => message switch
    {
        0x007E => true, // WM_DISPLAYCHANGE
        0x0218 => reason is 7 or 18, // WM_POWERBROADCAST resume
        0x02B1 => reason == 8, // WTS_SESSION_UNLOCK
        _ => false
    };

    void ScheduleRecovery(bool refresh)
    {
        refreshKeys |= refresh;
        retries = 0;
        recovery.Stop();
        recovery.Interval = refresh ? 500 : 2000;
        recovery.Start();
    }

    void RecoverKeys(object sender, EventArgs args)
    {
        recovery.Stop();
        if (refreshKeys)
        {
            refreshKeys = false;
            panel?.DisplayChanged();
            ReleaseKeys();
        }
        if (RegisterMissing().Length == 0) return;
        if (++retries >= 4) { Preferences.Log("Some shortcuts still unavailable"); return; }
        recovery.Interval = 1000 << retries;
        recovery.Start();
    }

    void ReleaseKeys()
    {
        for (int i = 0; i < active.Length; i++)
        {
            if (active[i]) UnregisterHotKey(Handle, i + 1);
            active[i] = false;
        }
    }
    string[] Bind(string[] keys, Workflows workflows)
    {
        ReleaseKeys();
        shortcuts = keys;
        library = workflows;
        active = new bool[library.AllKeys(keys).Length];
        var failed = RegisterMissing();
        if (failed.Length > 0) ScheduleRecovery(false);
        return failed;
    }

    string[] RegisterMissing()
    {
        string[] requested = library.AllKeys(shortcuts);
        var failed = new List<string>();
        for (int i = 0; i < active.Length; i++)
        {
            string key = requested[i];
            if (active[i] || key == "Off") continue;
            active[i] = RegisterHotKey(Handle, i + 1, Preferences.Mods(key), Preferences.Key(key));
            if (!active[i]) { failed.Add(key); Preferences.Log("Unavailable shortcut " + key); }
        }
        tray.Text = "Quick Chat 0.8.0  " + string.Join("  ", requested.Take(2).Where((key, i) => active[i]));
        return failed.ToArray();
    }
    SettingsWindow editor;
    void EditSettings()
    {
        if (editor != null) { editor.Activate(); return; }
        editor = new SettingsWindow(shortcuts, active, state, library);
        editor.Apply = SaveSettings;
        try { editor.ShowDialog(); if (editor.RestartRequested) { upgrading = true; BeginInvoke(new Action(Application.ExitThread)); } } finally { editor = null; }
    }
    string SaveSettings(SettingsBackup next, bool start)
    {
        var previous = shortcuts;
        var oldLibrary = library;
        bool oldLogin = LoginShortcut.Enabled;
        string[] failed = Bind(next.Keys, next.Library);
        if (failed.Length > 0)
        {
            Bind(previous, oldLibrary);
            return "In use elsewhere: " + string.Join(", ", failed) + ". Choose Off or a different shortcut.";
        }
        try
        {
            LoginShortcut.Set(start);
            Preferences.Save(next.Keys);
            next.Library.Save(next.Keys);
        }
        catch (Exception ex)
        {
            Bind(previous, oldLibrary);
            try { LoginShortcut.Set(oldLogin); Preferences.Save(previous); oldLibrary.Save(previous); }
            catch (Exception failure) { Preferences.Log("Settings rollback " + failure.GetType().Name); }
            Preferences.Log("Save settings " + ex.GetType().Name);
            return "Could not save your settings. Check the installed shortcut and try again.";
        }
        state.Opacity = next.Opacity;
        state.Animate = next.Animate;
        state.FollowMouse = next.FollowMouse;
        state.Light = next.Light;
        state.Pinned = next.Pinned;
        state.AutoHide = next.AutoHide;
        state.Preload = next.Preload;
        state.Restore = next.Restore;
        state.Peek = next.Peek;
        state.CheckDaily = next.CheckDaily;
        ScheduleChecks();
        if (!state.Restore) state.LastPath = null;
        state.Write();
        panel?.SetLibrary(library);
        panel?.RefreshAppearance();
        return null;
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
