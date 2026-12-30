using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace FullBright;

public partial class Companion
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle, out int pid);
    internal int Session { get; private set; }
    readonly System.Windows.Threading.DispatcherTimer idleTimer = new() { Interval = TimeSpan.FromSeconds(12) };
    bool warmed;
    bool restoring;
    bool firstNavigation = true;

    // Create the WebView host without activating the window or flashing a taskbar button.
    internal void Warm()
    {
        if (IsVisible || warmed || web != null) return;
        warmed = true;
        ShowActivated = false;
        ShowInTaskbar = false;
        Opacity = 0;
        warming = true;
        // Keep the native browser child outside the desktop even if it ignores WPF opacity.
        SourceInitialized += ParkWindow;
        Show();
        SourceInitialized -= ParkWindow;
    }
    double savedLeft, savedTop;
    void ParkWindow(object sender, EventArgs args)
    {
        savedLeft = Left; savedTop = Top;
        Left = SystemParameters.VirtualScreenLeft - Width - 256;
    }
    bool warming;
    internal bool OpenForUse => IsVisible && !warming;
    void FinishWarm()
    {
        if (!warming) return;
        warming = false;
        Hide();
        Left = savedLeft; Top = savedTop;
        if (!probe) { Opacity = 1; ShowActivated = true; ShowInTaskbar = true; }
        IdleSoon();
    }

    internal static bool ShouldHide(bool enabled, bool pinned, bool visible, bool ownWindow) =>
        enabled && !pinned && visible && !ownWindow;

    async void LostActivation(object sender, EventArgs args)
    {
        if (probe || warming || exiting || !IsVisible || !state.AutoHide || Topmost) return;
        int original = Session;
        await Task.Delay(150);
        if (exiting || IsActive || Session != original || Hiding) return;
        var target = GetForegroundWindow();
        if (target == IntPtr.Zero) return;
        if (GetWindowThreadProcessId(target, out int pid) == 0) return;
        if (ShouldHide(state.AutoHide, Topmost, IsVisible, pid == Environment.ProcessId)) HideAnimated();
    }

    void MemoryTarget(bool idle)
    {
        try
        {
            if (web?.CoreWebView2 is not { } core) return;
            if (!idle && core.IsSuspended) core.Resume();
            var target = idle ? CoreWebView2MemoryUsageTargetLevel.Low : CoreWebView2MemoryUsageTargetLevel.Normal;
            if (core.MemoryUsageTargetLevel != target) core.MemoryUsageTargetLevel = target;
        }
        catch (Exception e) { Preferences.Log("WebView memory target " + e.GetType().Name); }
    }
    void IdleSoon()
    {
        ++Session;
        if (!probe) idleTimer.Start();
    }
    // Only suspend an empty home page. Never pause active conversations.
    const string EmptyHome = """
        (() => {
          if (location.origin !== 'https://chatgpt.com' || location.pathname !== '/' || [...new URLSearchParams(location.search).keys()].some(key => key !== "model")) return false;
          const el = document.querySelector('#prompt-textarea,#mobile-composer-prompt');
          return !!el && !(el.value || el.innerText || '').trim() &&
            !document.querySelector('article, audio, video, [data-message-author-role], [data-testid="stop-button"], [aria-modal=true], form img, form [role=progressbar]');
        })()
        """;

    async Task SuspendHome()
    {
        int session = Session;
        var view = web;
        try
        {
            if (view?.CoreWebView2 is not { } core || !BrowserPolicy.IsChat(view.Source) || core.IsDocumentPlayingAudio) return;
            if (await core.ExecuteScriptAsync(EmptyHome) != "true") return;
            if (exiting || view != web || IsVisible || session != Session || core.IsDocumentPlayingAudio) return;
            if (await core.TrySuspendAsync() && !exiting && view == web && IsVisible) core.Resume();
        }
        catch (Exception ex) { Preferences.Log("Idle WebView " + ex.GetType().Name); }
    }
    async void OnIdle(object sender, EventArgs args)
    {
        idleTimer.Stop();
        if (exiting || IsVisible) return;
        MemoryTarget(true);
        await SuspendHome();
    }

    internal void TrackLocation(Uri uri)
    {
        if (probe || !BrowserPolicy.IsChat(uri)) return;
        var path = state.Restore ? ChatLocation.PathFor(uri) : null;
        // Ignore temporary chats and sign-in redirects during restoration.
        if (path == null && state.Restore && (warming || restoring || uri.AbsolutePath != "/" || uri.Query.Length != 0)) return;
        if (state.LastPath == path) return;
        state.LastPath = path;
        state.Write();
    }
}
