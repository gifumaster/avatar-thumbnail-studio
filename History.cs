using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

class Entry {
    public Entry Copy(){return (Entry)MemberwiseClone();}
    public string Tags,Avatar,Art,Style,Ratio,Prompt,Extra,Engine,Date;
    public bool Accepted,BridgeSheet,StrictLayoutFace,FillLayoutFace;
    public string Pose,Purpose,Repair;
    public bool Transparent;
    public Dictionary<string,string> Shot;
    public TokenCount Usage;
    public string Consumption {get{return Engine=="ChatGPT / 手動"?"手動・使用量取得不可":Usage==null?"記録なし":Usage.ToString();}}
    public string Face,FaceScope,Layout;
    public string Source="source.png",Result="result.png";
    public string Heading {get{return (Accepted?"★  ":"")+(String.IsNullOrWhiteSpace(Avatar)?"名前なし":Avatar)+"    "+Date+(Repair==null?"":"　部分修正・"+Repair);}}
    public string Summary {get{return String.Join("   /   ",new[]{Purpose??"アバターサムネイル",Style,Pose,Ratio,Transparent&&Style!="透過"?"透過":null}.Where(s=>!String.IsNullOrEmpty(s)));}}
    public string Keywords {get{return Tags??"";}}
    public override string ToString(){return (Accepted?"★ ":"　 ")+Date+"    "+Avatar+"    "+Style+"    "+Ratio+"    "+(Purpose??"アバターサムネイル")+(Transparent&&Style!="透過"?"（透過指定）":"")+"    "+(Pose??"未指定")+"    "+Consumption;}
}

partial class Studio {
    readonly System.Collections.ObjectModel.ObservableCollection<ListBoxItem> historyRows=new System.Collections.ObjectModel.ObservableCollection<ListBoxItem>();
    void SetupHistory(){
        var list=C<ListBox>("List");
        list.ItemsSource=historyRows;
        var standard=list.ItemsPanel;
        Check("Gallery").Checked+=(o,e)=>list.ItemsPanel=GalleryPanel.Template();
        Check("Gallery").Unchecked+=(o,e)=>list.ItemsPanel=standard;
        Box("Search").TextChanged+=(o,e)=>FilterHistory();
        Check("Stars").Checked+=(o,e)=>FilterHistory();
        Check("Stars").Unchecked+=(o,e)=>FilterHistory();
        Click("ClearSearch",()=>{Box("Search").Clear();Check("Stars").IsChecked=false;});
        Click("StarRecord",()=>{
            if(job!=null)return;
            var row=C<ListBox>("List").SelectedItem as ListBoxItem;
            if(row==null)return;
            string dir=(string)row.Tag;
            var saved=(Entry)row.Content;
            string file=Path.Combine(dir,"metadata.json");
            var record=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
            record["Accepted"]=!saved.Accepted;
            Write(file,record);
            saved.Accepted=!saved.Accepted;
            if(project==dir&&current!=null)current.Accepted=saved.Accepted;
            row.Content=null;row.Content=saved;
            FilterHistory();
        });
    }
    void RefreshHistoryActions(){
        bool canEdit=job==null&&C<ListBox>("List").SelectedItem!=null;
        Btn("StarRecord").IsEnabled=Btn("Restore").IsEnabled=Btn("DeleteRecord").IsEnabled=canEdit;
        C<TextBlock>("HistoryReadOnly").Visibility=job!=null?Visibility.Visible:Visibility.Collapsed;
    }
    void OpenHistoryImage(ListBoxItem target){
        if(target==null)return;
        openHistoryPath(HistoryImagePath(target));
    }
    static string HistoryImagePath(ListBoxItem target){
        string file=Path.Combine((string)target.Tag,"result.png");
        if(!File.Exists(file))throw new IOException("この履歴の生成画像（result.png）が見つかりません。");
        return file;
    }
    void OpenHistoryRow(ListBoxItem row){
        if(job!=null){OpenHistoryImage(row);return;}
        Restore();
    }
    void FilterHistory(){
        var list=C<ListBox>("List");
        string[] words=Box("Search").Text.Split(new[]{' ','　',','},StringSplitOptions.RemoveEmptyEntries);
        bool stars=Check("Stars").IsChecked==true;
        list.Items.Filter=o=>{
            var entry=(Entry)((ListBoxItem)o).Content;
            if(entry==null||stars&&!entry.Accepted)return false;
            if(words.Length==0)return true;
            string value=entry.Heading+" "+entry.Summary+" "+entry.Keywords+" "+entry.Extra;
            return words.All(w=>value.IndexOf(w,StringComparison.OrdinalIgnoreCase)>=0);
        };
        UpdateHistoryCount();
    }
    string scanStatus="";
    void UpdateHistoryCount(){
        C<TextBlock>("Count").Text=C<ListBox>("List").Items.Count+" 件"+scanStatus;
    }
    static readonly System.Threading.SemaphoreSlim previewSlots=new System.Threading.SemaphoreSlim(4);
    static void LoadHistoryPreview(object sender,RoutedEventArgs e){
        var row=(ListBoxItem)sender;
        var image=row.Template.FindName("PreviewImage",row) as Image;
        LoadStudioThumbnail(row,image,Path.Combine((string)row.Tag,"result.png"));
    }
    static async void LoadStudioThumbnail(ListBoxItem row,Image image,string path){
        if(image==null||image.Source!=null)return;

        try{
            await previewSlots.WaitAsync();
            try{
            if(!row.IsLoaded||image.Source!=null)return;
            var thumb=await System.Threading.Tasks.Task.Run(()=>ReadThumb(path));
            if(row.IsLoaded)image.Source=thumb;
            }finally{previewSlots.Release();}
        }catch(Exception){image.ToolTip="プレビューを読み込めませんでした。";}
    }
    Action<string> openHistoryPath=path=>{
        using(System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path){UseShellExecute=true})){}
    };
    void History(){LoadRecords(true).GetAwaiter().GetResult();}
    async void OpenRecords(){
        try{await LoadRecords(false);}
        catch(Exception ex){scanStatus=" 読込失敗";UpdateHistoryCount();Report(ex.Message);}
    }
    async System.Threading.Tasks.Task LoadRecords(bool immediate){
        if(soloScan!=null)soloScan.Cancel();
        var scan=soloScan=new System.Threading.CancellationTokenSource();
        try{
            var list=C<ListBox>("List");historyRows.Clear();
            if(!Directory.Exists(Projects))throw new Exception("履歴の保存先に接続できません。設定で保存先を確認してください。");
            var menu=new ContextMenu();
            var imageItem=new MenuItem{Header="生成画像を開く"};
            imageItem.Click+=(o,e)=>Safe(()=>{
                OpenHistoryImage(menu.PlacementTarget as ListBoxItem);
            });
            menu.Items.Add(imageItem);
            var copyItem=new MenuItem{Header="画像をコピー"};
            copyItem.Click+=(o,e)=>Safe(()=>{
                var target=menu.PlacementTarget as ListBoxItem;
                if(target!=null)CopyImage(Load(HistoryImagePath(target)));
            });
            menu.Items.Add(copyItem);
            var browse=new MenuItem{Header="保存フォルダーを開く"};
            browse.Click+=(o,e)=>Safe(()=>{
                var target=menu.PlacementTarget as ListBoxItem;
                if(target==null)return;
                if(!Directory.Exists((string)target.Tag))throw new IOException("この履歴の保存フォルダーが見つかりません。");
                openHistoryPath((string)target.Tag);
            });
            menu.Items.Add(browse);
            var repair=new MenuItem{Header="部分修正…"};
            menu.Opened+=(o,e)=>repair.IsEnabled=job==null;
            repair.Click+=(o,e)=>Safe(()=>{
                var target=menu.PlacementTarget as ListBoxItem;
                if(target!=null)OpenRepair((string)target.Tag,(Entry)target.Content);
            });
            menu.Items.Add(repair);
            scanStatus=" 読込中";
            FilterHistory();
            Show("Records");
            if(job==null)Report("ダブルクリックで履歴を開く ・ 右クリックで画像のコピーや保存フォルダーの表示");
            await ReadHistory(list,Projects,null,scan.Token,immediate,(d,v)=>{
                    var row=new ListBoxItem{Content=v,Tag=d,ContextMenu=menu};
                    row.Loaded+=LoadHistoryPreview;
                    row.Unloaded+=(o,e)=>{var image=row.Template.FindName("PreviewImage",row) as Image;if(image!=null)image.Source=null;};
                    row.MouseDoubleClick+=(o,e)=>Safe(()=>OpenHistoryRow(row));
                    historyRows.Add(row);
            },(loading,errors)=>{
                scanStatus=(loading?" 読込中":"")+(errors>0?" 読込失敗 "+errors+" 件":"");
                UpdateHistoryCount();
            });
        }finally{
            if(soloScan==scan)soloScan=null;
            scan.Dispose();
        }
    }
    void DeleteSelected(Func<string,bool> confirm,Action<string> recycle){
        var list=C<ListBox>("List");
        var item=list.SelectedItem as ListBoxItem;
        if(item==null||job!=null)return;
        string dir=Path.GetFullPath((string)item.Tag);
        var record=(Entry)item.Content;
        Guid id;
        if(!String.Equals(Path.GetDirectoryName(dir),Path.GetFullPath(Projects),StringComparison.OrdinalIgnoreCase)
            ||!Guid.TryParseExact(Path.GetFileName(dir),"N",out id))
            throw new Exception("履歴フォルダを確認できません。");
        string question=record.Date+"　"+record.Avatar+(record.Accepted?"（★ 採用済み）":"")+
            "\nこの履歴1件をWindowsのごみ箱に移しますか？\n\n履歴内の参照画像・生成結果・設定が対象です。\n元ファイルと別途書き出したPNGは残ります。";
        if(!confirm(question))return;
        var expected=new[]{"source.png","face.png","layout.png","result.png","metadata.json"};
        if(new[]{Root,Projects,dir}.Any(p=>(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)
           ||Directory.GetFileSystemEntries(dir).Any(p=>!expected.Contains(Path.GetFileName(p))||
                (File.GetAttributes(p)&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=0))
            throw new Exception("履歴以外のファイルまたはリンクがあるため、削除を中止しました。");
        recycle(dir);
        if(Directory.Exists(dir))throw new Exception("履歴を削除できませんでした。");
        if(String.Equals(project,dir,StringComparison.OrdinalIgnoreCase)){
            Check("Consent").IsChecked=false;
            Check("LockFace").IsChecked=false;
            face=null;SetSource(null,false);
            Box("Avatar").Clear();Box("Extra").Clear();ResetResult();
        }
        ForgetRecord(dir);
        historyRows.Remove(item);
        FilterHistory();
        Report("履歴を1件削除しました。残り "+list.Items.Count+" 件");
    }
    void Restore(){
        if(job!=null)return;
        var item=C<ListBox>("List").SelectedItem as ListBoxItem;if(item==null)return;
        string dir=(string)item.Tag;
        RestoreRecord(dir,(Entry)item.Content);
    }
    void RestoreRecord(string dir,Entry saved){
        var img=Load(Path.Combine(dir,"result.png"));
        var restoredLayout=saved.Layout=="layout.png"?Load(Path.Combine(dir,"layout.png")):null;
        var restoredFace=saved.Face=="face.png"?Load(Path.Combine(dir,"face.png")):null;
        Check("LockFace").IsChecked=false;
        Open(Path.Combine(dir,"source.png"),saved.BridgeSheet);face=restoredFace;layoutImage=restoredLayout;
        Menu("Scope").SelectedIndex=face==null?0:Math.Max(0,Array.IndexOf(scopes,saved.FaceScope));
        project=dir;current=saved;result=img;
        Box("OutfitTags").Text=saved.Tags??"";
        Box("Avatar").Text=current.Avatar;Box("Extra").Text=current.Extra;
        SoloArt=current.Art;
        Menu("Purpose").SelectedIndex=Math.Max(0,Array.IndexOf(purposes,current.Purpose));
        RestoreShot(current.Shot);
        Check("StrictLayoutFace").IsChecked=current.StrictLayoutFace&&restoredLayout!=null;
        Check("FillLayoutFace").IsChecked=current.FillLayoutFace&&restoredLayout!=null;
        RestoreBackground(current.Style,current.Transparent);
        Menu("Pose").SelectedIndex=Math.Max(0,Array.IndexOf(Battle?battlePoses:poses,current.Pose));
        Menu("Ratio").SelectedItem=current.Ratio;
        Preview();Show("Editor");Report("履歴を開きました。再生成には現在の基本プロンプトを使用します。");
    }
}
