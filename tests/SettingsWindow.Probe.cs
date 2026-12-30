using System;
using System.IO;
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
        var example = new SettingsWindow(keys, new Placement(), defaults, _ => true);
        example.AppVersion.Text = "Quick Chat 1.1.0";
        example.Login.IsChecked = false;
        foreach (bool light in new[] { false, true })
        foreach (var (index, name) in new[] { (0, "shortcuts"), (1, "prompts"), (2, "window"), (3, "updates") })
        {
            example.Light.IsChecked = light;
            example.Pages.SelectedIndex = index;
            var content = (FrameworkElement)example.Content;
            var size = new Size(714, 590);
            content.Width = size.Width;
            content.Height = size.Height;
            content.Measure(size);
            content.Arrange(new Rect(size));
            content.UpdateLayout();
            var image = new RenderTargetBitmap(714, 590, 96, 96, PixelFormats.Pbgra32);
            image.Render(content);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var file = File.Create(Path.Combine(directory, name + (light ? "-light.png" : ".png")));
            encoder.Save(file);
        }
        example.Close();
        return 0;
    }

    internal bool VerifyEditor()
    {
        Assign(selectors[1], "Alt+Space");
        if (!Error.Text.Contains("assigned twice")) return false;
        Assign(selectors[1], "Alt+Z");
        if (!Error.Text.Contains("another app")) return false;
        Assign(selectors[1], "Alt+X");
        if (Error.Text.Length != 0 || Collect().Keys[1] != "Alt+X") return false;
        Assign(selectors[1], Preferences.Defaults[1]);
        if (SizeChoice.Items.Count != 3 || Collect().Preset != WindowPreset.Medium) return false;
        foreach (var size in WindowSize.Options)
        {
            SizeChoice.SelectedValue = size.Preset;
            var saved = SettingsBackup.Import(Collect().Export());
            Populate(saved);
            if (Collect().Preset != size.Preset) return false;
        }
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
