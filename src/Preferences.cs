using System;
using System.IO;
using System.Windows.Forms;
using System.Reflection;
[assembly: AssemblyVersion("0.3.0.0")]
[assembly: AssemblyProduct("FullBright Quick Chat")]
static class Preferences {
    internal static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FullBright","QuickChat");
    internal static readonly string FileName=Path.Combine(Folder,"settings.ini");
    internal static readonly string LogName=Path.Combine(Folder,"QuickChat.log");
    internal static readonly string[] Choices={"Off","Alt+Space","Alt+Enter","Ctrl+Alt+Q","Ctrl+Alt+Space","Ctrl+Shift+Space","Alt+Q"};
    internal static bool Valid(string a,string b) {
        return a!=b && Array.IndexOf(Choices,a)>=0 && Array.IndexOf(Choices,b)>=0;
    }
    internal static void Log(string message) {
        try {
            Directory.CreateDirectory(Folder);
            if(File.Exists(LogName)&&new FileInfo(LogName).Length>262144) {
                File.Copy(LogName,LogName+".old",true);
                File.Delete(LogName);
            }
            File.AppendAllText(LogName,DateTime.UtcNow.ToString("o")+" "+message+Environment.NewLine);
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }
    internal static void Save(string a,string b) {
        if(!Valid(a,b)) throw new ArgumentException();
        Directory.CreateDirectory(Folder);
        string tmp=FileName+".tmp";
        File.WriteAllLines(tmp,new[]{"Primary="+a,"Secondary="+b});
        if(File.Exists(FileName)) File.Replace(tmp,FileName,null);
        else File.Move(tmp,FileName);
    }
    internal static string[] Load() {
        string a="Alt+Space", b="Alt+Enter";
        try {
            if(!File.Exists(FileName)) Save(a,b);
            foreach(string line in File.ReadAllLines(FileName)) {
                if(line.StartsWith("Primary=")) a=line.Substring(8).Trim();
                if(line.StartsWith("Secondary=")) b=line.Substring(10).Trim();
            }
            if(Valid(a,b)) return new[]{a,b};
        } catch(Exception e) {Log(e.GetType().Name);}
        Log("Invalid settings. Using defaults.");
        return new[]{"Alt+Space","Alt+Enter"};
    }
    internal static uint Key(string name) {
        switch(name.Substring(name.LastIndexOf('+')+1)) {
            case "Enter":return 13;
            case "Space":return 32;
            case "Q":return 81;
            default:throw new ArgumentException();
        }
    }
    internal static uint Mods(string name) {
        return 0x4000u | (name.Contains("Ctrl+")?2u:0u) | (name.Contains("Alt+")?1u:0u) | (name.Contains("Shift+")?4u:0u);
    }
}
partial class QuickChat {
    string[] shortcuts;
    readonly bool[] active=new bool[2];
    void ReleaseKeys() {
        for(int i=0;i<2;i++) {
            if(active[i]) UnregisterHotKey(Handle,i+1);
            active[i]=false;
        }
    }
    bool Bind(string[] requested) {
        ReleaseKeys();
        shortcuts=requested;
        string label="Quick Chat 0.3";
        bool ok=true;
        for(int i=0;i<2;i++) {
            string key=requested[i];
            if(key=="Off") continue;
            active[i]=RegisterHotKey(Handle,i+1,Preferences.Mods(key),Preferences.Key(key));
            if(active[i]) label+="  "+key;
            else {ok=false; Preferences.Log("Unavailable shortcut "+key);}
        }
        tray.Text=label;
        return ok;
    }
    Form editor;
    void EditSettings() {
        if(editor!=null) {editor.Activate();return;}
        using(var f=new Form()) {
            editor=f;
            f.Text="Quick Chat | Keyboard shortcuts";
            f.StartPosition=FormStartPosition.CenterScreen;
            f.FormBorderStyle=FormBorderStyle.FixedDialog;
            f.MaximizeBox=f.MinimizeBox=false;
            f.ClientSize=new System.Drawing.Size(390,190);
            f.Font=System.Drawing.SystemFonts.MessageBoxFont;
            f.Controls.Add(new Label{Left=18,Top=15,Width=360,Height=38,Text="These shortcuts show or hide your chat across Windows. Choose Off to free one shortcut."});
            var boxes=new ComboBox[2];
            for(int i=0;i<2;i++) {
                f.Controls.Add(new Label{Left=18,Top=61+i*36,Width=110,Text=i==0?"Primary":"Secondary"});
                boxes[i]=new ComboBox{Left=135,Top=57+i*36,Width=235,DropDownStyle=ComboBoxStyle.DropDownList};
                boxes[i].Items.AddRange(Preferences.Choices);
                boxes[i].SelectedItem=shortcuts[i];
                f.Controls.Add(boxes[i]);
            }
            var cancel=new Button{Text="Cancel",Left=198,Top=144,Width=80,Height=30,DialogResult=DialogResult.Cancel};
            var save=new Button{Text="Save",Left=288,Top=144,Width=82,Height=30};
            f.Controls.Add(cancel);f.Controls.Add(save);f.CancelButton=cancel;f.AcceptButton=save;
            save.Click+=delegate {
                string a=boxes[0].Text,b=boxes[1].Text;
                if(!Preferences.Valid(a,b)) {MessageBox.Show(f,"Choose two different options.");return;}
                var old=shortcuts;
                if(!Bind(new[]{a,b})) {Bind(old);MessageBox.Show(f,"A shortcut is already taken. Try another combination.");return;}
                try {Preferences.Save(a,b);f.Close();}
                catch(Exception e) {Bind(old);Preferences.Log(e.GetType().Name);MessageBox.Show(f,"Could not save your settings.");}
            };
            try {f.ShowDialog();} finally {editor=null;}
        }
    }
}
