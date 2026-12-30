using System;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;

namespace FullBright;

public partial class Companion
{
    internal void SetLibrary(Workflows next)
    {
        library = next;
        ApplyStyle();
    }
    void ApplyAccent()
    {
        var colors = library.Accent switch
        {
            "Blue" => ("#8BCCFF", "#EAF4FF", "#13283D"),
            "Lavender" => ("#CAB5FF", "#F2EDFF", "#282039"),
            "Peach" => ("#FFB68C", "#FFF0E8", "#39241E"),
            _ => ("#67F1BC", "#EBF4F1", "#162324")
        };
        static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
        Header.Background = Brush(state.Light ? colors.Item2 : colors.Item3);
        Badge.Fill = state.Light ? Brush(colors.Item3) : Brush(colors.Item1);
        if (Topmost) Pin.Background = new SolidColorBrush(Brush(colors.Item1).Color) { Opacity = state.Light ? .58 : .24 };
    }
    void SelectionMenu(object sender, CoreWebView2ContextMenuRequestedEventArgs args)
    {
        if (sender is not CoreWebView2 core || core != web?.CoreWebView2 || !BrowserPolicy.IsChat(web.Source) || !args.ContextMenuTarget.HasSelection) return;
        var page = web.Source;
        int session = Session;
        var selection = args.ContextMenuTarget.SelectionText;
        if (string.IsNullOrWhiteSpace(selection) || selection.Length > Draft.Limit) return;
        var env = core.Environment;
        var group = env.CreateContextMenuItem("Quick Chat", null, CoreWebView2ContextMenuItemKind.Submenu);
        void Add(string name, SavedPrompt prompt)
        {
            var action = env.CreateContextMenuItem(name.Replace("&", "&&"), null, CoreWebView2ContextMenuItemKind.Command);
            action.CustomItemSelected += (_, _) => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (!exiting && OpenForUse && !Hiding && session == Session && core == web?.CoreWebView2 && BrowserPolicy.SamePage(page, web.Source)) Paste(new Draft(selection), prompt);
            }));
            group.Children.Add(action);
        }
        Add("Paste selection", null);
        Add("Summarise", new("Summarise", "Summarise this in concise bullet points."));
        Add("Explain", new("Explain", "Explain this in plain language."));
        foreach (var prompt in library.Prompts) Add(prompt.Name, prompt);
        args.MenuItems.Insert(0, group);
    }
}
