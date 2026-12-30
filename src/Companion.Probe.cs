using System;
namespace FullBright;

public partial class Companion
{
    async System.Threading.Tasks.Task<int> VerifyControls()
    {
        try
        {
            TogglePin(null, null); if (!Topmost) return 6;
            TogglePin(null, null); if (Topmost) return 7;
            ToggleTheme(null, null); if (!state.Light) return 8;
            ToggleTheme(null, null);
            var browser = web.CoreWebView2;
            Dismiss(); if (IsVisible) return 9;
            Show();
            if (!IsVisible || web.CoreWebView2 != browser) return 10;
            var options = new SettingsWindow(Preferences.Defaults, new bool[12], state, library);
            if (!options.VerifyEditor()) return 26;
            options.Close();
            Review(new Draft("sample selection"), library.Prompts[0]);
            if (review.Input.Text.Replace("\r", "") != library.Prompts[0].Render("sample selection")) return 27;
            CloseReview();
            Review(new Draft("", NeedsInput: true), library.Prompts[1]);
            await System.Threading.Tasks.Task.Delay(100);
            if (review.Add.IsVisible || !review.ManualText.IsVisible) return 28;
            review.ManualText.Text = "Manual text";
            review.ContinuePrompt.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            if (!review.Input.Text.Contains("Manual text") || !review.Input.Text.Contains("reply")) return 29;
            CloseReview();
            var sample = new Draft("Quick Chat test draft");
            Review(sample);
            if (review == null || web.IsVisible) return 12;
            if (!IsChat(web.Source)) return 20;
            if (await browser.ExecuteScriptAsync("location.origin === 'https://chatgpt.com'") != "true") return 21;
            await System.Threading.Tasks.Task.Delay(350);
            if (!await InsertDraft(sample)) return 13;
            CloseReview();
            if (await browser.ExecuteScriptAsync("[...document.querySelectorAll('#prompt-textarea,#mobile-composer-prompt')].some(e=>(e.value||e.innerText||'').includes('Quick Chat test draft'))") != "true") return 14;
            Width = 1080;
            await System.Threading.Tasks.Task.Delay(1100);
            var wide = new Draft("Wide window test");
            Review(wide);
            if (!await InsertDraft(wide)) return 24;
            CloseReview();
            await System.Threading.Tasks.Task.Delay(300);
            if (await browser.ExecuteScriptAsync("[...document.querySelectorAll('#prompt-textarea,#mobile-composer-prompt')].some(e=>(e.value||e.innerText||'').includes('Wide window test'))") != "true") return 25;
            using var bitmap = new System.Drawing.Bitmap(4, 4);
            var image = Draft.FromImage(bitmap);
            Review(image);
            if (review == null) return 15;
            CloseReview();
            // Exercise paste handling on an isolated local receiver. Never upload a probe file.
            string fixture = """
                (function(){
                  const receiver=document.createElement('textarea');
                  let received=false;
                  receiver.onpaste=e=>{
                    const file=e.clipboardData.files[0];
                    received=file?.name==='quickchat.png' && file.type==='image/png';
                    e.preventDefault();
                  };
                  const documentProxy={querySelector:()=>receiver};
                  return (function(document){return SCRIPT;})(documentProxy) && received;
                })()
                """.Replace("SCRIPT", ComposerScript(image));
            return await browser.ExecuteScriptAsync(fixture) == "true" ? 0 : 16;
        }
        catch (Exception) { return 11; }
    }

}
