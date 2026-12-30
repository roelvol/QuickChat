using System;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace FullBright;

public partial class Companion
{
    const string FocusScript = """
        (() => {
          if (location.origin !== 'https://chatgpt.com') return false;
          const el = document.querySelector('#prompt-textarea,#mobile-composer-prompt');
          if (!el || !el.getClientRects().length || el.disabled || el.readOnly ||
              !(el.isContentEditable || el.tagName === 'TEXTAREA')) return false;
          const active = document.activeElement;
          if (el.contains(active)) return true;
          const modal = document.querySelector('[aria-modal=true],dialog[open]');
          if ((modal?.getClientRects().length && !modal.contains(el)) ||
              active?.matches('input,textarea,[contenteditable=true]')) return 'protected';
          el.focus({preventScroll:true});
          return el.contains(document.activeElement);
        })()
        """;

    int focusRequest;
    async void FocusComposer()
    {
        int request = ++focusRequest;
        int session = Session;
        try
        {
            for (int i = 0; i < 24; i++)
            {
                if (exiting || !OpenForUse || !IsActive || Hiding || request != focusRequest || session != Session) return;
                if (web?.CoreWebView2 is not { } core || !BrowserPolicy.IsChat(web.Source)) return;
                if (await core.ExecuteScriptAsync(FocusScript) != "false") return;
                await Task.Delay(100);
            }
        }
        catch (Exception ex) { Preferences.Log("Composer focus " + ex.GetType().Name); }
    }

    int pasteGeneration;
    void CancelPaste()
    {
        pasteGeneration++;
        Caption.Text = "Quick Chat";
    }
    internal void RunCommand(Command command)
    {
        if (command == Command.Pin) TogglePin(null, null);
        if (command == Command.NewChat) NewChat(null, null);
    }
    internal static Draft Prepare(Draft draft, SavedPrompt prompt)
    {
        if (prompt == null) return draft;
        return draft with { Text = prompt.Render(draft.Text) };
    }
    internal async void Paste(Draft draft, SavedPrompt prompt = null)
    {
        int request = ++pasteGeneration;
        Caption.Text = "Quick Chat";
        bool done = false;
        try
        {
            done = await InsertDraft(Prepare(draft, prompt), request);
        }
        catch (Exception ex) { Preferences.Log("Paste failed " + ex.GetType().Name); }
        if (request != pasteGeneration || exiting) return;
        if (!done || draft.NeedsInput)
        {
            Caption.Text = done ? "Paste here · Ctrl+V" : draft.Png == null ? "Check chat · Ctrl+V" : "Check attachment";
            await Task.Delay(4000);
            if (request == pasteGeneration && !exiting) Caption.Text = "Quick Chat";
        }
    }
    async Task<bool> InsertDraft(Draft draft, int request)
    {
        Uri destination = web?.Source;
        if (destination?.AbsoluteUri == "about:blank") destination = null;
        // Wait only for readiness. Never replay a paste that may already have reached the page.
        const string ready = """
            (() => {
              const el=document.querySelector('#prompt-textarea,#mobile-composer-prompt');
              return !!el && el.getClientRects().length>0 && !el.disabled && !el.readOnly;
            })()
            """;
        for (int i = 0; i < 80; i++)
        {
            if (request != pasteGeneration || exiting || !IsVisible || Hiding) return false;
            var core = web?.CoreWebView2;
            if (destination == null && web?.Source is { } source && source.AbsoluteUri != "about:blank")
                destination = source;
            if (destination != null && !BrowserPolicy.SamePage(destination, web?.Source)) return false;
            if (core != null && BrowserPolicy.IsChat(web.Source) && await core.ExecuteScriptAsync(ready) == "true")
            {
                if (request != pasteGeneration || exiting || Hiding || !IsVisible || core != web?.CoreWebView2 || !BrowserPolicy.SamePage(destination, web.Source)) return false;
                if (!probe) web.Focus();
                return await core.ExecuteScriptAsync(ComposerScript(draft, destination.AbsoluteUri)) == "true";
            }
            await Task.Delay(150);
        }
        return false;
    }
    internal static string ComposerScript(Draft draft, string destination = null)
    {
        string expected = JsonSerializer.Serialize(destination);
        string payload = JsonSerializer.Serialize(new { text = draft.Text, png = draft.Png });
        return $$$"""
        (() => {
          const expected = {{{expected}}};
          if(location.origin !== 'https://chatgpt.com' || (expected && location.href !== expected)) return false;
          const el=document.querySelector('#prompt-textarea,#mobile-composer-prompt');
          if(!el || !(el.isContentEditable || el.tagName==='TEXTAREA'))return false;
          const {text,png}={{{payload}}};
          el.focus();
          if(text){
            if(el.isContentEditable){
              const range=document.createRange();
              range.selectNodeContents(el);
              range.collapse(false);
              const selection=window.getSelection();
              selection.removeAllRanges();
              selection.addRange(range);
              const prefix=el.innerText.trim()?'\n\n':'';
              if(!document.execCommand('insertText',false,prefix+text))return false;
            } else {
              if(el.readOnly||el.disabled)return false;
              const next=el.value+(el.value.trim()?'\n\n':'')+text;
              Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype,'value').set.call(el,next);
              el.dispatchEvent(new InputEvent('input',{bubbles:true,inputType:'insertText',data:text}));
              if(el.value!==next)return false;
              el.setSelectionRange(next.length,next.length);
            }
          }
          if(png){
            const bytes=Uint8Array.from(atob(png),c=>c.charCodeAt(0));
            const data=new DataTransfer();
            data.items.add(new File([bytes],'quickchat.png',{type:'image/png'}));
            const event=new ClipboardEvent('paste',{clipboardData:data,bubbles:true,cancelable:true});
            el.dispatchEvent(event);
            return event.defaultPrevented;
          }
          return true;
        })()
        """;
    }
}
