using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace FullBright;

internal partial class SettingsWindow
{
    internal static int CaptureExamples(string directory)
    {
        Directory.CreateDirectory(directory);
        AppArtwork.Save(directory);
        var keys = Preferences.Defaults;
        var defaults = Workflows.BuiltIn(keys);
        var example = new SettingsWindow(keys, Enumerable.Repeat(true, defaults.AllKeys(keys).Length).ToArray(), new Placement(), defaults);
        example.AppVersion.Text = "Quick Chat 1.0.0";
        example.Login.IsChecked = false;
        foreach (var (index, name) in new[] { (0, "shortcuts"), (2, "window") })
        {
            example.Pages.SelectedIndex = index;
            var content = (FrameworkElement)example.Content;
            var size = new Size(480, 478);
            content.Measure(size);
            content.Arrange(new Rect(size));
            content.UpdateLayout();
            var canvas = new DrawingVisual();
            using (var dc = canvas.RenderOpen())
            {
                dc.DrawRectangle(example.Background, null, new Rect(size));
                dc.DrawRectangle(new VisualBrush(content), null, new Rect(12, 12, 456, 454));
            }
            var image = new RenderTargetBitmap(960, 956, 192, 192, PixelFormats.Pbgra32);
            image.Render(canvas);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var file = File.Create(Path.Combine(directory, name + ".png"));
            encoder.Save(file);
        }
        example.Close();
        return 0;
    }

    internal bool VerifyEditor()
    {
        CreatePrompt(null, null);
        PromptName.Text = "My template";
        Instructions.Text = "Shorten {text}";
        BindingKey.SelectedItem = "Ctrl+Alt+Z";
        MoveUp(null, null);
        if (prompts[^2].Name != "My template") return false;
        MoveDown(null, null);
        var snapshot = SettingsBackup.Import(Collect().Export());
        if (snapshot.Library.Prompts[^1] != new SavedPrompt("My template", "Shorten {text}", "Ctrl+Alt+Z")) return false;
        Populate(snapshot);
        List.SelectedIndex = prompts.Count - 1;
        if (Instructions.Text != "Shorten {text}") return false;
        RemovePrompt(null, null);
        return Collect().Library.Prompts.Count == 5;
    }

}
