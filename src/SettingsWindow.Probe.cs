namespace FullBright;

internal partial class SettingsWindow
{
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
