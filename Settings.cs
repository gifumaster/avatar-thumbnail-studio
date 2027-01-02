using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

class Options {
    public string Exe="",Exports=Path.Combine(Studio.Root,"exports"),Prompt=Studio.Resource("prompt.txt"),Ratio="4:3";

    public string HistoryFolder=Path.Combine(Studio.Root,"projects");
    public bool AutoUpdate;
    public int Minutes=10;
}

partial class Studio {
    public static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AvatarThumbnailStudio");
    static string SettingsFile {get{return Path.Combine(Root,"settings.json");}}
    string Projects {get{return opt.HistoryFolder;}}
    static string HistoryPath(string input){
        string raw=(input??"").Trim().Trim('"').Replace('/','\\');
        if(raw.Length<4||!Char.IsLetter(raw[0])||raw[1]!=':'||raw[2]!='\\')
            throw new Exception("履歴の保存先にドライブ名を含む専用フォルダを指定してください。");
        string path=Path.GetFullPath(raw).TrimEnd('\\');
        if(path.Length<4||File.Exists(path))throw new Exception("履歴用のフォルダを指定してください。");
        return path;
    }
    void BrowseProjects(){
        using(var dlg=new System.Windows.Forms.FolderBrowserDialog()){
            dlg.Description="生成履歴を保存する専用フォルダを選択してください";
            dlg.SelectedPath=Box("ProjectsPath").Text;
            if(dlg.ShowDialog()==System.Windows.Forms.DialogResult.OK)Box("ProjectsPath").Text=dlg.SelectedPath;
        }
    }
    void ApplyOptions(){
        var next=Form();
        next.HistoryFolder=HistoryPath(Box("ProjectsPath").Text);
        bool changed=!String.Equals(Projects,next.HistoryFolder,StringComparison.OrdinalIgnoreCase);
        Directory.CreateDirectory(next.HistoryFolder);
        string probe=Path.Combine(next.HistoryFolder,".write-test-"+Guid.NewGuid().ToString("N"));
        using(new FileStream(probe,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.DeleteOnClose)){}
        Write(SettingsFile,next);
        opt=next;
        if(changed){
            historyRows.Clear();
            lock(historyCache)historyCache.Clear();
            if(current!=null)ResetResult();
            Check("Consent").IsChecked=false;
        }
        Menu("Ratio").SelectedItem=opt.Ratio;Show("Editor");
        Report(changed?"履歴の保存先を変更しました。既存の履歴は元の場所に残ります。":"設定を保存しました");
    }
    Options Form(){
        int min;
        if(!int.TryParse(Box("Minutes").Text,out min)||min<1||min>60)throw new Exception("1〜60 分を指定してください。");
        return new Options{AutoUpdate=Check("AutoUpdate").IsChecked==true,Exe=Box("Exe").Text.Trim().Trim('"'),Exports=Box("Exports").Text.Trim(),Minutes=min,Prompt=Box("Prompt").Text,Ratio=Menu("DefaultRatio").Text};
    }
    void Prefs(){
        Check("AutoUpdate").IsChecked=opt.AutoUpdate;
        Box("Exe").Text=opt.Exe;Box("ProjectsPath").Text=Projects;Box("Exports").Text=opt.Exports;Box("Prompt").Text=opt.Prompt;
        Box("Minutes").Text=opt.Minutes.ToString();Menu("DefaultRatio").SelectedItem=opt.Ratio;Show("Prefs");
    }
}
