using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace FullBright;

internal partial class DraftReview : UserControl
{
    Draft draft;
    readonly SavedPrompt requested;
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
    string lastTemplate;
    internal void SetLibrary(Workflows library)
    {
        PromptPicker.ItemsSource = library.Prompts;
        PromptPicker.SelectedIndex = 0;
        UsePrompt.IsEnabled = library.Prompts.Count != 0;
    }
    void ApplyPrompt(object sender, RoutedEventArgs args)
    {
        if (PromptPicker.SelectedItem is SavedPrompt prompt) ReplaceDraft(prompt.Render(draft.Text));
    }
    void ReplaceDraft(string text)
    {
        if (Input.Text != lastTemplate && MessageBox.Show("Replace the edited draft with this action?", "Quick Chat", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        Input.Text = text;
        lastTemplate = Input.Text;
        Input.Focus();
    }
    internal DraftReview(Draft draft, Func<Draft, Task<bool>> insert, Action close, Workflows library, SavedPrompt prompt)
    {
        InitializeComponent();
        this.draft = draft; requested = prompt; this.insert = insert; this.close = close;
        Notice.Text = draft.Png == null ? "Edit locally. Adding puts the text in the composer for you to send." : "Adding uploads the image to ChatGPT. You still choose when to send the message.";
        if (draft.Png != null)
        {
            using var stream = new MemoryStream(draft.Png);
            var image = new BitmapImage();
            image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.StreamSource = stream; image.EndInit();
            image.Freeze(); Picture.Source = image;
        }
        else ImageFrame.Visibility = Visibility.Collapsed;
        SetLibrary(library);
        if (prompt != null) PromptPicker.SelectedItem = prompt;
        Input.Text = prompt?.Render(draft.Text) ?? draft.Text;
        lastTemplate = Input.Text;
        Input.ContextMenu = BuildContextMenu();
        if (draft.NeedsInput)
        {
            SetManual(true);
            Notice.Text = "The app didn’t provide selected text. Paste it below to continue.";
            ContinuePrompt.Content = prompt == null ? "Preview" : "Preview " + prompt.Name;
            Loaded += delegate { if (this.draft.NeedsInput) ManualText.Focus(); };
        }
        foreach (var task in Tasks)
        {
            var button = new Button { Content = task };
            button.Click += delegate
            {
                string prefix = Prompt(task, draft.Png != null);
                ReplaceDraft(prefix.Length == 0 ? draft.Text : prefix + (draft.Text.Length == 0 ? "" : "\n\n" + draft.Text));
            };
            Actions.Children.Add(button);
        }
    }
    void SetManual(bool manual)
    {
        SourcePanel.Visibility = manual ? Visibility.Visible : Visibility.Collapsed;
        Input.Visibility = Actions.Visibility = LibraryBar.Visibility = Add.Visibility = CopyButton.Visibility = manual ? Visibility.Collapsed : Visibility.Visible;
    }
    void PreviewManual(object sender, RoutedEventArgs args)
    {
        if (string.IsNullOrWhiteSpace(ManualText.Text)) { Error.Text = "Paste or type your source text first."; return; }
        draft = Draft.FromText(ManualText.Text);
        ManualText.Clear();
        SetManual(false);
        Error.Text = "";
        Notice.Text = "Review and edit your draft before adding it to ChatGPT.";
        Input.Text = requested?.Render(draft.Text) ?? draft.Text;
        lastTemplate = Input.Text;
        Input.Focus();
    }
    ContextMenu BuildContextMenu()
    {
        var menu = new ContextMenu();
        menu.Opened += delegate
        {
            menu.Items.Clear();
            foreach (var command in new[] { System.Windows.Input.ApplicationCommands.Cut, System.Windows.Input.ApplicationCommands.Copy, System.Windows.Input.ApplicationCommands.Paste })
                menu.Items.Add(new MenuItem { Header = command.Text, Command = command, CommandTarget = Input });
            if (Input.SelectionLength == 0) return;
            menu.Items.Add(new Separator());
            foreach (SavedPrompt action in PromptPicker.Items)
            {
                var item = new MenuItem { Header = action.Name };
                item.Click += delegate { Input.SelectedText = action.Render(Input.SelectedText); };
                menu.Items.Add(item);
            }
        };
        return menu;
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
