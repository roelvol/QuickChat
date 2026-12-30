using System;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace FullBright;

public partial class Companion
{
    DraftReview review;
    internal void RunCommand(Command command)
    {
        if (command == Command.Pin) TogglePin(null, null);
        if (command == Command.NewChat && review == null) NewChat(null, null);
    }
    internal void Review(Draft draft, SavedPrompt prompt = null)
    {
        if (review != null)
        {
            if (!review.IsEnabled || MessageBox.Show(this, "Replace your current preview?", "Quick Chat", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            CloseReview();
        }
        review = new DraftReview(draft, InsertDraft, CloseReview, library, prompt);
        if (web != null) web.Visibility = Visibility.Hidden;
        Body.Children.Add(review);
        review.Focus();
    }
    void CloseReview()
    {
        if (review == null) return;
        Body.Children.Remove(review);
        review = null;
        if (web != null && web.Visibility != Visibility.Collapsed)
        {
            web.Visibility = Visibility.Visible;
            web.Focus();
        }
    }
    internal static bool IsChat(Uri uri) => uri != null && Allowed(uri) && uri.IdnHost == "chatgpt.com";
    async Task<bool> InsertDraft(Draft draft)
    {
        var core = web?.CoreWebView2;
        if (core == null || !IsChat(web.Source) || exiting || !IsVisible) return false;
        // Never send keys or submit. Check the live origin again after crossing the browser boundary.
        return await core.ExecuteScriptAsync(ComposerScript(draft)) == "true";
    }
    internal static string ComposerScript(Draft draft)
    {
        string payload = JsonSerializer.Serialize(new { text = draft.Text, png = draft.Png });
        return $$$"""
        (() => {
          if(location.origin !== 'https://chatgpt.com') return false;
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
