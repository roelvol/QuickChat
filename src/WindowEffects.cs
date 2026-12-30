using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Diagnostics;
using Forms = System.Windows.Forms;

namespace FullBright;

// Offsets are relative to the work area, in device-independent units.
internal sealed record DisplayPlacement(double X, double Y, double Width, double Height)
{
    internal DisplayPlacement Resized(WindowSize size) =>
        new(X + (Width - size.Width) / 2, Y + (Height - size.Height) / 2, size.Width, size.Height);

    internal static int Pixels(double value, double scale, int limit) =>
        (int)Math.Clamp(Math.Round(value * scale), 0, limit);

    internal System.Drawing.Rectangle FitTo(System.Drawing.Rectangle area, double scale)
    {
        int width = Pixels(Width, scale, area.Width);
        int height = Pixels(Height, scale, area.Height);
        return new(area.Left + Pixels(X, scale, area.Width - width),
                   area.Top + Pixels(Y, scale, area.Height - height), width, height);
    }
}

public partial class Companion
{
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll", SetLastError = true)] static extern int SetWindowLong(IntPtr hwnd, int index, int value);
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

    internal void ApplyWindowSize(bool center = false)
    {
        if (warming || exiting) return;
        if (center) WindowState = WindowState.Normal;
        if (WindowState != WindowState.Normal) return;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var current)) return;
        var area = Forms.Screen.FromHandle(hwnd).WorkingArea;
        double scale = Scale(hwnd);
        var size = state.DefaultSize;
        int width = DisplayPlacement.Pixels(size.Width, scale, area.Width);
        int height = DisplayPlacement.Pixels(size.Height, scale, area.Height);
        int x = Fit(area.Left, area.Width, width, center ? null : (current.Left + current.Right - width) / 2);
        int y = Fit(area.Top, area.Height, height, center ? null : (current.Top + current.Bottom - height) / 2);
        if (SetWindowPos(hwnd, IntPtr.Zero, x, y, width, height, 0x14) && IsVisible) Remember();
    }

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

    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
    static double Scale(IntPtr hwnd) => Math.Max(1, GetDpiForWindow(hwnd) / 96d);

    void RememberDisplay()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (!GetWindowRect(hwnd, out var r)) return;
        var screen = Forms.Screen.FromHandle(hwnd);
        var area = screen.WorkingArea;
        double scale = Scale(hwnd);
        state.Displays ??= new();
        state.Displays[screen.DeviceName] = new((r.Left - area.Left) / scale, (r.Top - area.Top) / scale,
            (r.Right - r.Left) / scale, (r.Bottom - r.Top) / scale);
    }

    void RestoreDisplay(bool moved)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var screen = Forms.Screen.FromHandle(hwnd);
        if (state.Displays?.TryGetValue(screen.DeviceName, out var saved) == true &&
            saved is { Width: > 0, Height: > 0 })
        {
            var r = saved.FitTo(screen.WorkingArea, Scale(hwnd));
            if (GetWindowRect(hwnd, out var old) && (old.Left != r.X || old.Top != r.Y || old.Right != r.Right || old.Bottom != r.Bottom))
                SetWindowPos(hwnd, IntPtr.Zero, r.X, r.Y, r.Width, r.Height, 0x14);
        }
        else EnsureVisible(moved);
    }

    internal void DisplayChanged()
    {
        if (OpenForUse && !exiting) EnsureVisible();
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
        if ((flags & Layered) == 0 && SetWindowLong(hwnd, ExtendedStyle, flags | Layered) == 0 &&
            Marshal.GetLastPInvokeError() != 0) return;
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
        // A reversal should finish in proportion to the remaining distance.
        double duration = (hide ? 75 : 90) * Math.Clamp(Math.Abs(target - start) / (hide ? 1 : .65), .35, 1);
        frame = (_, _) =>
        {
            double progress = Math.Min(clock.Elapsed.TotalMilliseconds / duration, 1);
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
