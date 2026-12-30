using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace FullBright;

internal partial class DraftReview : UserControl
{
    readonly Draft draft;
    readonly Action close;
    readonly Func<Draft, Task<bool>> insert;
    static readonly string[] Tasks = ["Original", "Rewrite", "Summarise", "Translate", "Explain"];
    internal static string Prompt(string task, bool image) => task switch
    {
        "Rewrite" => "Rewrite " + (image ? "the text in this image" : "this") + " clearly, preserving the meaning.",
        "Summarise" => "Summarise " + (image ? "this image" : "this text") + " in concise bullet points.",
        "Translate" => "Translate " + (image ? "the text in this image" : "this text") + " into English.",
        "Explain" => "Explain " + (image ? "this image" : "this text") + " in plain language.",
        _ => ""
    };
    internal DraftReview(Draft draft, Func<Draft, Task<bool>> insert, Action close)
    {
        InitializeComponent();
        this.draft = draft; this.insert = insert; this.close = close;
        Notice.Text = draft.Png == null ? "Edit locally. Adding puts the text in the composer for you to send." : "Adding uploads the image to ChatGPT. You still choose when to send the message.";
        if (draft.Png != null)
        {
            using var stream = new MemoryStream(draft.Png);
            var image = new BitmapImage();
            image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.StreamSource = stream; image.EndInit();
            image.Freeze(); Picture.Source = image;
        }
        else ImageFrame.Visibility = Visibility.Collapsed;
        Input.Text = draft.Text;
        string lastTemplate = draft.Text;
        foreach (var task in Tasks)
        {
            var button = new Button { Content = task };
            button.Click += delegate
            {
                if (Input.Text != lastTemplate && MessageBox.Show("Replace the edited draft with this action?", "Quick Chat", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
                string prefix = Prompt(task, draft.Png != null);
                Input.Text = prefix.Length == 0 ? draft.Text : prefix + (draft.Text.Length == 0 ? "" : "\n\n" + draft.Text);
                lastTemplate = Input.Text;
                Input.Focus();
            };
            Actions.Children.Add(button);
        }
    }
    void CopyDraft(object sender, RoutedEventArgs e)
    {
        try
        {
            if (draft.Png != null) Clipboard.SetImage((BitmapSource)Picture.Source);
            else Clipboard.SetText(Input.Text);
            Error.Text = draft.Png == null ? "Copied text." : "Copied image.";
        }
        catch (Exception) { Error.Text = "Clipboard busy. Try again."; }
    }
    void Cancel(object sender, RoutedEventArgs e) => close();
    async void Insert(object sender, RoutedEventArgs e)
    {
        if (draft.Png == null && string.IsNullOrWhiteSpace(Input.Text)) { Error.Text = "Enter some text first."; return; }
        IsEnabled = false;
        try
        {
            if (await insert(draft with { Text = Input.Text })) { close(); return; }
            Error.Text = "Could not confirm the entire draft. Check your chat before retrying. You can also copy and paste manually.";
        }
        catch (Exception) { Error.Text = "Could not confirm insertion. Check your chat before trying again."; }
        finally { IsEnabled = true; }
    }
}
