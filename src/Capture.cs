using System;
using System.Drawing;
using System.Buffers.Binary;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;

internal sealed class CaptureException(string message) : Exception(message) { }

internal sealed record Draft(string Text, byte[] Png = null, bool NeedsInput = false)
{
    internal const int Limit = 100000;
    internal static Draft FromText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new CaptureException("No text found. Copy the text and use the clipboard shortcut.");
        if (text.Length > Limit) throw new CaptureException("Select fewer than 100,000 characters.");
        return new Draft(text);
    }
    internal static Draft FromImage(Image image)
    {
        if (image == null || !ValidDimensions(image.Width, image.Height)) throw new CaptureException("Choose a smaller image or region.");
        using var buffer = new MemoryStream();
        image.Save(buffer, ImageFormat.Png);
        if (buffer.Length > 8 * 1024 * 1024) throw new CaptureException("Select a smaller area. The image is over 8 MB.");
        return new Draft("", buffer.ToArray());
    }
    internal static bool ValidDimensions(int width, int height) => width > 0 && height > 0 && (long)width * height <= 16000000;
}

internal static class DraftCapture
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    internal static async Task<Draft> Selection()
    {
        var window = GetForegroundWindow();
        string text = await Task.Run(() =>
        {
            var element = AutomationElement.FocusedElement;
            // Browser text may belong to a containing document rather than the focused child.
            for (int depth = 0; depth < 6 && element != null; depth++)
            {
                if (element.Current.IsPassword || window != GetForegroundWindow()) return null;
                if (element.TryGetCurrentPattern(TextPattern.Pattern, out var value))
                {
                    var ranges = ((TextPattern)value).GetSelection();
                    var parts = new System.Collections.Generic.List<string>();
                    int remaining = Draft.Limit;
                    foreach (var range in ranges)
                    {
                        var part = range.GetText(remaining + 1);
                        if (string.IsNullOrEmpty(part)) continue;
                        remaining -= part.Length + (parts.Count == 0 ? 0 : 1);
                        if (remaining < 0) throw new CaptureException("Select fewer than 100,000 characters.");
                        parts.Add(part);
                    }
                    if (parts.Count > 0) return string.Join("\n", parts);
                }
                if (element.Current.ControlType == ControlType.Window || element.Current.ControlType == ControlType.Edit) break;
                var parent = TreeWalker.ControlViewWalker.GetParent(element);
                if (parent == null || parent.Current.ProcessId != element.Current.ProcessId) break;
                element = parent;
            }
            return null;
        }).WaitAsync(TimeSpan.FromSeconds(2));
        if (window != GetForegroundWindow()) return null;
        return string.IsNullOrWhiteSpace(text) ? new Draft("", NeedsInput: true) : Draft.FromText(text);
    }
    internal static Draft FromClipboard()
    {
        // Prefer a lossless PNG representation when an app advertises both PNG and text.
        if (Clipboard.GetDataObject() is ITypedDataObject data && ReadPng(data) is { } draft) return draft;
        if (Clipboard.ContainsImage())
        {
            using var image = Clipboard.GetImage();
            if (image != null) return Draft.FromImage(image);
        }
        if (Clipboard.ContainsText()) return Draft.FromText(Clipboard.GetText());
        throw new CaptureException("Copy text or an image first.");
    }
    internal static Draft ReadPng(ITypedDataObject data)
    {
        foreach (var type in new[] { "PNG", "image/png" })
        {
            if (data.TryGetData<MemoryStream>(type, false, out var stream)) return DecodePng(stream);
        }
        return null;
    }
    internal static bool ValidPngHeader(ReadOnlySpan<byte> header)
    {
        ReadOnlySpan<byte> prefix = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82];
        return header.Length >= 33 && header.StartsWith(prefix) &&
            Draft.ValidDimensions(BinaryPrimitives.ReadInt32BigEndian(header[16..]),
                                  BinaryPrimitives.ReadInt32BigEndian(header[20..]));
    }

    internal static Draft DecodePng(MemoryStream png)
    {
        if (png == null || png.Length > 8 * 1024 * 1024) throw new CaptureException("Choose an image below 8 MB.");
        var bytes = png.ToArray();
        if (!ValidPngHeader(bytes)) throw new CaptureException("Choose a valid, smaller PNG image.");
        using var copy = new MemoryStream(bytes, writable: false);
        using var decoded = Image.FromStream(copy, false, true);
        return Draft.FromImage(decoded);
    }

    internal static async Task<Draft> Region()
    {
        using var picker = new RegionPicker();
        if (picker.ShowDialog() != DialogResult.OK) return null;
        var rect = picker.Selection;
        if (!Draft.ValidDimensions(rect.Width, rect.Height)) throw new CaptureException("Select a smaller region.");
        await Task.Delay(100);
        using var bitmap = new Bitmap(rect.Width, rect.Height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(bitmap)) g.CopyFromScreen(rect.Location, Point.Empty, rect.Size);
        return Draft.FromImage(bitmap);
    }
}

internal sealed class RegionPicker : Form
{
    Point? origin;
    Rectangle area;
    internal Rectangle Selection { get; private set; }
    internal RegionPicker()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        TopMost = true;
        ShowInTaskbar = false;
        BackColor = Color.Black;
        Opacity = .38;
        DoubleBuffered = true;
        Cursor = Cursors.Cross;
        KeyPreview = true;
        Bounds = SystemInformation.VirtualScreen;
        Shown += delegate { Bounds = SystemInformation.VirtualScreen; Activate(); };
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel; };
        MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) { DialogResult = DialogResult.Cancel; return; }
            origin = e.Location; Capture = true;
        };
        MouseMove += (_, e) =>
        {
            if (origin is not Point p) return;
            area = Between(p, e.Location);
            Invalidate();
        };
        MouseUp += (_, e) =>
        {
            if (origin is not Point p) return;
            Capture = false;
            Selection = RectangleToScreen(Between(p, e.Location));
            DialogResult = Selection.Width > 2 && Selection.Height > 2 ? DialogResult.OK : DialogResult.Cancel;
        };
    }
    internal static Rectangle Between(Point a, Point b) => Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Color.Aquamarine, 4);
        if (origin.HasValue) e.Graphics.DrawRectangle(pen, area);
        foreach (var screen in Screen.AllScreens)
        {
            var bounds = RectangleToClient(screen.WorkingArea);
            TextRenderer.DrawText(e.Graphics, "Drag to capture   •   Esc to cancel", SystemFonts.MessageBoxFont,
                new Rectangle(bounds.Left, bounds.Top + 30, bounds.Width, 45), Color.White, TextFormatFlags.HorizontalCenter);
        }
    }
}
