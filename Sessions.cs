using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

partial class Studio {
    string BridgeFolder {get{return Path.Combine(Root,"Bridge");}}
    static readonly string[] SessionFiles={"source.png","face.png","request.json","studio.ok","result.png","tags.txt","ready.txt","transfer.lock","received.txt"};
    static bool Link(string path){return (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0;}
    bool CanClean(DirectoryInfo d,DateTime before){
        Guid key;
        if(!d.Exists||d.Parent==null||!String.Equals(d.Parent.FullName,Path.GetFullPath(BridgeFolder),StringComparison.OrdinalIgnoreCase)
            ||!Guid.TryParseExact(d.Name,"N",out key)||String.Equals(d.FullName,unityDir,StringComparison.OrdinalIgnoreCase)
            ||Link(Root)||Link(BridgeFolder)||Link(d.FullName)||d.LastWriteTimeUtc>=before)return false;
        if(!File.Exists(Path.Combine(d.FullName,"request.json"))||!File.Exists(Path.Combine(d.FullName,"source.png")))return false;
        foreach(var file in d.GetFileSystemInfos()){
            if(!(file is FileInfo)||Link(file.FullName)||file.LastWriteTimeUtc>=before)return false;
            if(!SessionFiles.Contains(file.Name)&&!System.Text.RegularExpressions.Regex.IsMatch(file.Name,@"^sdk-[0-9a-f]{32}\.png$"))return false;
        }
        return true;
    }
    void ManageSessions(){
        var dialog=new Window{Owner=window,Title="撮影データの管理",Width=620,Height=485,MinHeight=350,MinWidth=500,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=window.Background,Foreground=window.Foreground,Resources=window.Resources};
        var body=new DockPanel{Margin=new Thickness(18)};
        dialog.Content=body;
        var summary=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)};
        var age=new ComboBox{ItemsSource=new[]{"7日以上前","30日以上前","90日以上前"},SelectedIndex=1,Width=130};
        var all=new Button{Content="すべて選択",Margin=new Thickness(8,0,0,0)};
        var clean=new Button{Content="選択した撮影をごみ箱へ",Margin=new Thickness(0,10,0,0)};
        var list=new ListBox{SelectionMode=SelectionMode.Multiple,Background=window.Background,Foreground=window.Foreground};
        var bar=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,10)};
        bar.Children.Add(age);bar.Children.Add(all);
        foreach(FrameworkElement el in new FrameworkElement[]{summary,bar,clean,list}){
            DockPanel.SetDock(el,el==clean?Dock.Bottom:Dock.Top);body.Children.Add(el);
        }
        Func<DateTime> cutoff=()=>DateTime.UtcNow.AddDays(-new[]{7,30,90}[age.SelectedIndex]);
        Action scan=()=>{
            list.Items.Clear();clean.IsEnabled=false;
            long total=0;
            if(Directory.Exists(BridgeFolder)&&!Link(Root)&&!Link(BridgeFolder)){
                foreach(var d in new DirectoryInfo(BridgeFolder).GetDirectories().OrderBy(x=>x.LastWriteTimeUtc)){
                    Guid id;
                    if(!Guid.TryParseExact(d.Name,"N",out id)||Link(d.FullName))continue;
                    long bytes=d.GetFiles().Where(f=>!Link(f.FullName)).Sum(f=>f.Length);
                    total+=bytes;
                    if(!CanClean(d,cutoff()))continue;
                    string label=d.Name;
                    try{label=json.Deserialize<UnityRequest>(File.ReadAllText(Path.Combine(d.FullName,"request.json"))).avatar;}catch(Exception){continue;}
                    list.Items.Add(new ListBoxItem{Content=String.Format("{0:yyyy/MM/dd HH:mm}   {1:F1} MB    {2}",d.LastWriteTime,bytes/1048576d,label),Tag=d.FullName,ToolTip=d.FullName,Padding=new Thickness(6)});
                }
            }
            summary.Text=String.Format("撮影フォルダー合計 {0:F1} MB　整理候補 {1} 件\n生成履歴・保存した顔・Studio で現在開いている撮影は対象外です。Unity や SDK で使用中の撮影は残してください。",total/1048576d,list.Items.Count);
        };
        age.SelectionChanged+=(o,e)=>Safe(scan);
        all.Click+=(o,e)=>list.SelectAll();
        list.SelectionChanged+=(o,e)=>clean.IsEnabled=list.SelectedItems.Count>0;
        clean.Click+=(o,e)=>{
            var selection=list.SelectedItems.Cast<ListBoxItem>().Select(row=>(string)row.Tag).ToArray();
            if(MessageBox.Show(dialog,selection.Length+" 件の撮影データ（三面図・顔・返却画像・SDK用コピーを含む）をごみ箱に移しますか？","撮影データの整理",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            try{
                foreach(string dir in selection){
                    if(!CanClean(new DirectoryInfo(dir),cutoff()))continue;
                    Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(dir,Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
                }
            }catch(Exception ex){MessageBox.Show(dialog,ex.Message);}
            Safe(scan);
        };
        scan();dialog.ShowDialog();
    }
}
