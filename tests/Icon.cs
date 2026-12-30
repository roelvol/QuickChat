using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FullBright;

internal static class AppArtwork
{
    // Match the bolt in the native title bar. Store one ICO frame per common DPI.
    internal static void Save(string directory)
    {
        int[] sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256];
        using var output = new BinaryWriter(File.Create(Path.Combine(directory, "QuickChat.ico")));
        output.Write((ushort)0);
        output.Write((ushort)1);
        output.Write((ushort)sizes.Length);
        int offset = 6 + 16 * sizes.Length;
        using var frames = new MemoryStream();
        foreach (int size in sizes)
        {
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                context.PushTransform(new ScaleTransform(size / 64d, size / 64d));
                var mint = new LinearGradientBrush(Color.FromRgb(139, 255, 215), Color.FromRgb(40, 215, 161), 65);
                var ink = new SolidColorBrush(Color.FromRgb(12, 44, 43));
                context.DrawRoundedRectangle(mint, null, new Rect(1, 1, 62, 62), 16, 16);
                context.DrawGeometry(ink, null, Geometry.Parse("M38,8 L15,36 H29 L25,56 L50,27 H35 Z"));
                context.Pop();
            }
            var image = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            image.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var png = new MemoryStream();
            encoder.Save(png);
            if (size == 256) File.WriteAllBytes(Path.Combine(directory, "icon.png"), png.ToArray());
            output.Write((byte)(size % 256));
            output.Write((byte)(size % 256));
            output.Write((ushort)0);
            output.Write((ushort)1);
            output.Write((ushort)32);
            output.Write((int)png.Length);
            output.Write(offset);
            offset += (int)png.Length;
            png.WriteTo(frames);
        }
        frames.WriteTo(output.BaseStream);
    }
}
