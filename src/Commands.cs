using System;
using System.Windows.Forms;
using FullBright;

partial class QuickChat
{
    bool busy;
    async System.Threading.Tasks.Task<Draft> CaptureWithoutPanel()
    {
        bool wasVisible = panel?.OpenForUse == true;
        if (wasVisible) panel.Dismiss();
        Draft result = null;
        try
        {
            result = await DraftCapture.Region();
            return result;
        }
        finally
        {
            if (result == null && wasVisible && !IsDisposed) panel.Reveal();
        }
    }

    static async System.Threading.Tasks.Task<Draft> SelectionOrFocus()
    {
        try { return await DraftCapture.Selection(); }
        catch (Exception e) when (e is TimeoutException or NotSupportedException or System.Windows.Automation.ElementNotAvailableException or System.Runtime.InteropServices.COMException)
        {
            return new Draft("", NeedsInput: true);
        }
    }

    async void DispatchCommand(Command command, SavedPrompt prompt = null)
    {
        if (busy || editor != null) return;
        if (command is Command.Primary or Command.Secondary) { Toggle(); return; }
        busy = true;
        try
        {
            if (command is Command.Pin or Command.NewChat)
            {
                Choose(false);
                if (panel?.IsVisible == true) panel.RunCommand(command);
                return;
            }
            Draft draft = command switch
            {
                Command.Selection => await SelectionOrFocus(),
                Command.Clipboard => DraftCapture.FromClipboard(),
                Command.Region => await CaptureWithoutPanel(),
                _ => null
            };
            if (draft == null || IsDisposed) return;
            Choose(false);
            if (panel?.IsVisible == true) panel.Paste(draft, prompt);
        }
        catch (Exception ex)
        {
            Preferences.Log("Capture failed " + ex.GetType().Name);
            string hint = command == Command.Selection ? "This app may not expose selected text. Try copying it and using Ctrl+Alt+V." : "Try a smaller image or copy the text again.";
            if (ex is CaptureException) hint = ex.Message;
            tray.ShowBalloonTip(4500, "Quick Chat", hint, ToolTipIcon.Info);
        }
        finally { busy = false; }
    }
}
