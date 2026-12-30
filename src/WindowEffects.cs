using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Diagnostics;
using Forms = System.Windows.Forms;

namespace FullBright;

public partial class Companion
{
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd, int index, int value);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint color, byte alpha, uint flags);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
    readonly DispatcherTimer fadeTimer = new() { Interval = TimeSpan.FromMilliseconds(15) };
    EventHandler frame;
    internal bool Hiding { get; private set; }
    double opacityLevel = 1;
    bool CanAnimate => state.Animate && !probe && SystemParameters.ClientAreaAnimation;

    [StructLayout(LayoutKind.Sequential)]
    struct Bounds { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out Bounds bounds);

    internal static int Fit(int origin, int extent, int size, int? position) =>
        origin + Math.Clamp(position - origin ?? (extent - size) / 2, 0, Math.Max(0, extent - size));

    void EnsureVisible(bool center = false)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (WindowState != WindowState.Normal || !GetWindowRect(hwnd, out var rect)) return;
        var area = Forms.Screen.FromHandle(hwnd).WorkingArea;
        int width = Math.Min(rect.Right - rect.Left, area.Width);
        int height = Math.Min(rect.Bottom - rect.Top, area.Height);
        int x = Fit(area.Left, area.Width, width, center ? null : rect.Left);
        int y = Fit(area.Top, area.Height, height, center ? null : rect.Top);
        if (x != rect.Left || y != rect.Top || x + width != rect.Right || y + height != rect.Bottom)
            SetWindowPos(hwnd, IntPtr.Zero, x, y, width, height, 0x14);
    }

    bool MoveToPointer()
    {
        var target = Forms.Screen.FromPoint(Forms.Cursor.Position);
        var hwnd = new WindowInteropHelper(this).Handle;
        if (target.DeviceName == Forms.Screen.FromHandle(hwnd).DeviceName) return false;
        var area = target.WorkingArea;
        var dpi = HwndSource.FromHwnd(hwnd).CompositionTarget.TransformToDevice;
        int x = area.Left + Math.Max(0, (area.Width - (int)(ActualWidth * dpi.M11)) / 2);
        int y = area.Top + Math.Max(0, (area.Height - (int)(ActualHeight * dpi.M22)) / 2);
        // Measure again in native pixels after Windows applies the target DPI.
        return SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, 0x15);
    }
    void Alpha(double amount)
    {
        opacityLevel = amount;
        if (probe) return;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;
        const int ExtendedStyle = -20, Layered = 0x80000;
        int flags = GetWindowLong(hwnd, ExtendedStyle);
        if ((flags & Layered) == 0) SetWindowLong(hwnd, ExtendedStyle, flags | Layered);
        SetLayeredWindowAttributes(hwnd, 0, (byte)Math.Clamp(Math.Round(amount * 255), 1, 255), 2);
    }
    void StopFade()
    {
        fadeTimer.Stop();
        if (frame != null) fadeTimer.Tick -= frame;
        frame = null;
        Hiding = false;
    }
    internal void RefreshAppearance() { StopFade(); Alpha(Math.Clamp(state.Opacity, 60, 100) / 100d); }
    internal void HideAnimated() => Fade(true);
    void Fade(bool hide)
    {
        StopFade();
        if (!CanAnimate)
        {
            if (hide) Dismiss(); else RefreshAppearance();
            return;
        }
        Hiding = hide;
        var clock = Stopwatch.StartNew();
        var start = opacityLevel;
        var target = hide ? 0 : Math.Clamp(state.Opacity, 60, 100) / 100d;
        frame = (_, _) =>
        {
            double progress = Math.Min(clock.Elapsed.TotalMilliseconds / 90, 1);
            double remaining = 1 - progress;
            Alpha(target + (start - target) * remaining * remaining);
            if (progress < 1) return;
            StopFade();
            if (hide) Dismiss();
        };
        fadeTimer.Tick += frame;
        fadeTimer.Start();
    }
}
