using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

partial class QuickChat
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    Action pendingRelease;
    bool PanelShown => panel is { OpenForUse: true, Hiding: false } && panel.WindowState != System.Windows.WindowState.Minimized;
    static bool ChordDown() => GetAsyncKeyState(0x20) < 0 && GetAsyncKeyState(0x12) < 0;
    internal static bool HideOnRelease(bool startedVisible, long milliseconds) =>
        startedVisible ? milliseconds < 350 : milliseconds >= 350;

    // Observe just the registered chord and only until either key is released.
    async void AltSpace()
    {
        if (busy || editor != null) return;
        pendingRelease?.Invoke();
        if (!state.Peek || state.Edge) { Toggle(); return; }

        // MOD_NOREPEAT means another notification is a fresh press, even
        // when the release fell between two samples of the keyboard.
        bool visible = PanelShown;
        bool held = ChordDown();
        var clock = Stopwatch.StartNew();
        if (!visible) ShowPanel();
        var current = panel;
        if (current == null || state.Edge) return;
        int session = current.Session;
        void Finish()
        {
            pendingRelease = null;
            if (IsDisposed || current != panel || session != current.Session || !PanelShown) return;
            if (HideOnRelease(visible, held ? clock.ElapsedMilliseconds : 0)) current.HideAnimated();
        }
        Action release = Finish;
        pendingRelease = release;
        while (held && ChordDown())
        {
            await Task.Delay(15);
            if (release != pendingRelease) return;
            if (IsDisposed || session != current.Session || current.Hiding) break;
        }
        release();
    }
    void WarmOnStart()
    {
        if (!state.Preload || state.Edge || panel != null || IsDisposed) return;
        try { EnsurePanel(); panel.Warm(); }
        catch (Exception ex) { Preferences.Log("Preload " + ex.GetType().Name); }
    }
}
