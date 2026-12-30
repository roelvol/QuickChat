using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Threading.Tasks;

partial class QuickChat
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    bool checkingRelease;
    internal static bool HideOnRelease(bool startedVisible, long milliseconds) =>
        startedVisible ? milliseconds < 350 : milliseconds >= 350;

    // Observe just the registered chord and only until either key is released.
    async void AltEnter()
    {
        if (checkingRelease || busy || editor != null) return;
        if (!state.Peek || state.Edge) { Toggle(); return; }
        checkingRelease = true;
        try
        {
            bool visible = panel != null && panel.OpenForUse && !panel.Hiding && panel.WindowState != System.Windows.WindowState.Minimized;
            var clock = Stopwatch.StartNew();
            if (!visible) ShowPanel();
            var current = panel;
            if (current == null) return;
            bool down = false;
            while ((GetAsyncKeyState(0x0D) & 0x8000) != 0 && (GetAsyncKeyState(0x12) & 0x8000) != 0)
            {
                down = true;
                await Task.Delay(20);
                if (IsDisposed || current != panel || !current.IsVisible || current.Hiding) return;
            }
            if (HideOnRelease(visible, down ? clock.ElapsedMilliseconds : 0) && current.IsVisible) current.HideAnimated();
        }
        finally { checkingRelease = false; }
    }
    void WarmOnStart()
    {
        if (!state.Preload || state.Edge || panel != null || IsDisposed) return;
        try { EnsurePanel(); panel.Warm(); }
        catch (Exception ex) { Preferences.Log("Preload " + ex.GetType().Name); }
    }
}
