using System;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Wpf;
namespace FullBright;

public partial class Companion
{
    internal Action<int> Result;
    partial void PageFailed() => Result?.Invoke(3);
    partial void PageLoaded(WebView2 instance) => _ = VerifyPage(instance);
    bool recoveryTestStarted;

    async Task VerifyPage(WebView2 instance)
    {
        const string ready = "!!document.querySelector('#prompt-textarea,#mobile-composer-prompt')";
        for (int i = 0; i < 30; i++)
        {
            await Task.Delay(500);
            if (exiting || instance != web) return;
            try
            {
                if (await instance.CoreWebView2.ExecuteScriptAsync(ready) != "true") continue;
                if (recoveryTestStarted) { Result?.Invoke(0); return; }
                int check = await VerifyControls();
                if (check != 0) { Result?.Invoke(check); return; }
                recoveryTestStarted = true;
                Dismiss();
                RecoverBrowser(instance);
                return;
            }
            catch (Exception) { break; }
        }
        Result?.Invoke(4);
    }

    async Task<int> VerifyControls()
    {
        try
        {
            if (!warmed || IsVisible) return 31;
            // The test profile has no user activity. Exercise suspension even
            // when a welcome dialog would normally keep the page awake.
            if (!await web.CoreWebView2.TrySuspendAsync()) return 39;
            MemoryTarget(false);
            if (web.CoreWebView2.IsSuspended) return 34;
            Show();
            TogglePin(null, null); if (!Topmost) return 6;
            TogglePin(null, null); if (Topmost) return 7;
            ToggleTheme(null, null); if (!state.Light) return 8;
            ToggleTheme(null, null);
            var browser = web.CoreWebView2;
            Dismiss(); if (IsVisible) return 9;
            Show();
            if (!IsVisible || web.CoreWebView2 != browser) return 10;
            var options = new SettingsWindow(Preferences.Defaults, state, library, key => key != "Alt+Z");
            if (!options.VerifyEditor()) return 26;
            options.Close();
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            foreach (var size in WindowSize.Options)
            {
                state.ChangePreset(size.Preset);
                ApplyWindowSize(center: true);
                var area = System.Windows.Forms.Screen.FromHandle(hwnd).WorkingArea;
                if (!GetWindowRect(hwnd, out var bounds) ||
                    bounds.Right - bounds.Left != DisplayPlacement.Pixels(size.Width, Scale(hwnd), area.Width) ||
                    bounds.Bottom - bounds.Top != DisplayPlacement.Pixels(size.Height, Scale(hwnd), area.Height)) return 43;
            }
            state.ChangePreset(WindowPreset.Medium);
            ApplyWindowSize();
            Console.WriteLine("All three window sizes and reset passed");
            await System.Threading.Tasks.Task.Delay(350);
            const string text = "document.querySelector('#prompt-textarea,#mobile-composer-prompt')";
            await browser.ExecuteScriptAsync(text + ".blur()");
            var focus = await browser.ExecuteScriptAsync(FocusScript);
            if (focus == "\"protected\"")
            {
                // A fresh profile can show a welcome dialog. Confirm the guard,
                // then exercise focus in a separate document without that dialog.
                if (await browser.ExecuteScriptAsync("!!document.querySelector('[aria-modal=true],dialog[open]')") != "true") return 37;
                var fixtureScript = """
                    (() => {
                      const frame = document.createElement('iframe');
                      document.body.append(frame);
                      try {
                        const doc = frame.contentDocument;
                        const field = doc.createElement('textarea');
                        field.id = 'prompt-textarea';
                        field.value = 'draft';
                        doc.body.append(field);
                        const ok = (function(document){return SCRIPT;})(doc);
                        return ok === true && doc.activeElement.value === 'draft';
                      } finally { frame.remove(); }
                    })()
                    """.Replace("SCRIPT", FocusScript);
                if (await browser.ExecuteScriptAsync(fixtureScript) != "true") return 38;
            }
            else if (focus != "true" || await browser.ExecuteScriptAsync(text + ".contains(document.activeElement)") != "true") return 35;
            if (await browser.ExecuteScriptAsync(ComposerScript(new Draft("wrong page"), "https://chatgpt.com/c/other-page")) != "false") return 40;
            var sample = Prepare(new Draft("sample selection"), library.Prompts[0]);
            if (!await InsertDraft(sample, pasteGeneration)) return 13;
            await System.Threading.Tasks.Task.Delay(200);
            if (await browser.ExecuteScriptAsync("(()=>{const e=" + text + ";const t=e.value||e.innerText;return t.includes('professionally')&&t.includes('sample selection')})()") != "true") return 14;
            if (await browser.ExecuteScriptAsync(EmptyHome) != "false") return 36;
            if (!await InsertDraft(new Draft("second line"), pasteGeneration)) return 27;
            if (await browser.ExecuteScriptAsync("(()=>{const e=" + text + ";const t=e.value||e.innerText;return t.includes('sample selection')&&t.includes('second line')})()") != "true") return 28;
            if (await InsertDraft(new Draft("cancelled"), pasteGeneration - 1)) return 29;
            Width = 1080;
            await System.Threading.Tasks.Task.Delay(1100);
            var wide = new Draft("Wide window test");
            if (!await InsertDraft(wide, pasteGeneration)) return 24;
            await System.Threading.Tasks.Task.Delay(300);
            if (await browser.ExecuteScriptAsync("[...document.querySelectorAll('#prompt-textarea,#mobile-composer-prompt')].some(e=>(e.value||e.innerText||'').includes('Wide window test'))") != "true") return 25;
            // Use the real window and browser without taking foreground focus.
            Dismiss();
            var timer = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++)
            {
                if (OpenForUse) HideAnimated(); else Reveal();
                if (OpenForUse != (i % 2 == 0) || web.CoreWebView2 != browser) return 41;
                if (i % 20 == 19) await Task.Delay(1);
            }
            Console.WriteLine($"1000 visibility transitions passed in {timer.ElapsedMilliseconds} ms");
            Show();
            if (await browser.ExecuteScriptAsync("[...document.querySelectorAll('#prompt-textarea,#mobile-composer-prompt')].some(e=>(e.value||e.innerText||'').includes('Wide window test'))") != "true") return 42;
            using var bitmap = new System.Drawing.Bitmap(4, 4);
            bitmap.SetPixel(1, 2, System.Drawing.Color.Magenta);
            using var png = new System.IO.MemoryStream();
            bitmap.Save(png, System.Drawing.Imaging.ImageFormat.Png);
            var clipboard = new System.Windows.Forms.DataObject();
            clipboard.SetText("Text alternative");
            clipboard.SetData("PNG", false, png);
            var image = DraftCapture.ReadPng(clipboard);
            if (image == null) return 33;
            using var decoded = new System.Drawing.Bitmap(new System.IO.MemoryStream(image.Png));
            if (decoded.GetPixel(1, 2).ToArgb() != System.Drawing.Color.Magenta.ToArgb()) return 32;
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
