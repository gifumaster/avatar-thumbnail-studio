using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

partial class Studio {
    bool Manual {get{return Menu("Mode").SelectedIndex==1;}}
    string autoNotice;
    Entry copied;
    bool CanCopy {get{return Manual&&source!=null&&job==null&&Check("Consent").IsChecked==true;}}
    void SetupManual(){
        autoNotice=C<TextBlock>("Notice").Text;
        string modeFile=Path.Combine(Root,"mode.txt");
        var mode=Menu("Mode");
        mode.ItemsSource=new[]{"自動生成（Codex CLI）","手動生成（ChatGPT）"};
        mode.SelectedIndex=File.Exists(modeFile)&&File.ReadAllText(modeFile).Trim()=="auto"&&File.Exists(opt.Exe)?0:1;
        mode.SelectionChanged+=(o,e)=>{
            Check("Consent").IsChecked=false;
            copied=null;
            Refresh();
            Report(Manual?"手動生成 ・ このアプリから画像や指示を送信しません。":"自動生成 ・ 生成ボタンで Codex CLI に送信します。");
            Safe(()=>File.WriteAllText(modeFile,Manual?"manual":"auto"));
        };
        Check("Consent").Unchecked+=(o,e)=>copied=null;
        Click("Browser",()=>{
            if(Manual)Process.Start(new ProcessStartInfo("https://chatgpt.com/"){UseShellExecute=true});
        });
        Click("CopySource",()=>CopyReference(false,Clipboard.SetImage));
        Click("CopyFace",()=>CopyReference(true,Clipboard.SetImage));
        Click("CopyLayout",()=>CopyLayout(Clipboard.SetImage));
        Click("Import",()=>{
            if(!CanCopy)return;
            var dialog=new OpenFileDialog{Title="ChatGPT から保存した画像を取り込む",Filter="画像|*.png;*.jpg;*.jpeg"};
            if(dialog.ShowDialog(window)==true)ImportResult(dialog.FileName);
        });
        C<Grid>("ResultArea").Drop+=(o,e)=>Safe(()=>{
            if(!Manual)return;
            var files=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(files!=null&&files.Length==1)ImportResult(files[0]);
            else Report("生成結果を1枚だけドロップしてください。");
        });
    }
    void RefreshMode(bool idle,bool edit){
        var auto=Manual?Visibility.Collapsed:Visibility.Visible;
        Menu("Mode").IsEnabled=idle&&edit&&!readingQuota;
        foreach(string n in new[]{"Quota","RefreshQuota","CliConfig","CliCheck"})
            C<FrameworkElement>(n).Visibility=auto;
        C<StackPanel>("ManualTools").Visibility=Manual&&edit?Visibility.Visible:Visibility.Collapsed;
        Btn("Cancel").Visibility=Manual&&idle?Visibility.Collapsed:Visibility.Visible;
                C<Grid>("ResultArea").AllowDrop=idle&&Manual;
        ContextMenuService.SetIsEnabled(C<Grid>("ResultArea"),idle&&Manual);C<Grid>("ResultArea").ToolTip=Manual?"生成結果を貼り付け（Ctrl+V または右クリック）":null;
        C<TextBlock>("Empty").Text=Manual?"生成結果の PNG / JPEG をここにドロップ":"生成後にここで比較できます";
        if(autoNotice!=null)C<TextBlock>("Notice").Text=Manual?
            "規約確認後、指示文と画像を1つずつ ChatGPT に貼り付け、ご自身で送信してください。自動送信はありません。規約が不明な場合は送信を控えてください。":autoNotice;
        if(!Manual)return;
        C<TextBlock>("Usage").Text="手動生成 ・ 使用量取得不可";
        Btn("Go").Content="指示文をコピー";
        Btn("CopySource").IsEnabled=Btn("Import").IsEnabled=CanCopy;
        Btn("CopyFace").IsEnabled=CanCopy&&face!=null;
        Btn("CopyLayout").Visibility=layoutImage==null?Visibility.Collapsed:Visibility.Visible;
        Btn("CopyLayout").IsEnabled=CanCopy&&layoutImage!=null;
        Btn("CopyLayout").Content=face==null?"② 構図をコピー":"③ 構図をコピー";
        Btn("CopyFace").Visibility=face==null?Visibility.Collapsed:Visibility.Visible;
        Btn("Browser").IsEnabled=idle;
        if(face!=null&&Check("LockFace").IsChecked!=true)C<TextBlock>("FaceHint").Text="2枚目として貼り付けてください";
    }
    void CopyInstructions(Entry entry,Action<string> put){
        if(!CanCopy)return;
        put(entry.Prompt);
        copied=entry;
        Report("指示文をコピーしました。ChatGPT に貼り付けてから、画像を順にコピーしてください。");
    }
    void CopyReference(bool closeup,Action<BitmapSource> put){
        if(!CanCopy||(closeup&&face==null))return;
        put(ForUpload(closeup?face:source,closeup?FaceUploadLimit:MainUploadLimit));
        Report((closeup?"顔アップ":"メイン画像")+"をコピーしました。ChatGPT に貼り付けてください。");
    }
    void CopyLayout(Action<BitmapSource> put){
        if(!CanCopy||layoutImage==null)return;
        put(ForUpload(layoutImage,LayoutUploadLimit));
        Report("構図画像をコピーしました。最後の参照画像として貼り付けてください。");
    }
    void ImportResult(string file,BitmapSource pasted=null){
        if(!CanCopy){Report("参照画像を選び、規約を確認してから取り込んでください。");return;}
        var entry=copied==null?CaptureEntry():json.Deserialize<Entry>(json.Serialize(copied));
        entry.Tags=CleanTags(Box("OutfitTags").Text,null);
        bool snapshot=copied!=null;
        var main=source;
        var portrait=face;var layout=layoutImage;
        string dir=Path.Combine(Projects,Guid.NewGuid().ToString("N"));
        Run(async ct=>{
            Report("生成結果をPCに取り込み中…");
            var image=await Task.Run(()=>{
                var imported=pasted??Load(file);
                ct.ThrowIfCancellationRequested();
                string staging=Directory.CreateDirectory(Path.Combine(Projects,"import-"+Guid.NewGuid().ToString("N"))).FullName;
                try{
                    Save(main,Path.Combine(staging,"source.png"));
                    ct.ThrowIfCancellationRequested();
                    if(layout!=null)Save(layout,Path.Combine(staging,"layout.png"));
                    if(portrait!=null)Save(portrait,Path.Combine(staging,"face.png"));
                    Save(imported,Path.Combine(staging,"result.png"));
                    entry.Date=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    Write(Path.Combine(staging,"metadata.json"),entry);
                    ct.ThrowIfCancellationRequested();
                    Directory.Move(staging,dir);
                }finally{
                    if(Directory.Exists(staging)){
                        foreach(var n in new[]{"source.png","face.png","layout.png","result.png","metadata.json"})File.Delete(Path.Combine(staging,n));
                        Directory.Delete(staging);
                    }
                }
                return imported;
            });
            current=entry;result=image;project=dir;
            Box("OutfitTags").Text=entry.Tags;
            Check("Crop").IsChecked=false;C<Slider>("Position").Value=.5;Preview();
            Report((snapshot?"指示文コピー時":"現在")+"の設定で履歴に保存しました。");
        });
    }
#if STUDIO_TEST
    void TestManual(string[] args){
        Show("Editor");opt.Exe="";
        Menu("Mode").SelectedIndex=1;
        Open(args[1]);SetFace(args[2]);Menu("Purpose").SelectedIndex=1;
        Menu("Scope").SelectedIndex=1;Menu("Expression").SelectedItem="決意";Box("Extra").Text="テスト用";
        SetLayoutReference(args[1]);
        Check("StrictLayoutFace").IsChecked=true;
        Check("FillLayoutFace").IsChecked=true;
        CopyLayout(x=>{throw new Exception("layout consent");});
        CopyReference(false,x=>{throw new Exception("consent bypass");});
        if(Btn("Go").IsEnabled||Btn("Import").IsEnabled||Btn("RefreshQuota").IsVisible)throw new Exception("manual gate");
        Check("Consent").IsChecked=true;
        string text=null;
        CopyInstructions(CaptureEntry(),s=>text=s);
        if(text==null||text.Contains("$imagegen")||text.Contains("transparent_background")||text.Contains("shell")||
            !text.Contains("顔＋髪型")||!text.Contains("決意")||!text.Contains("テスト用")||!text.Contains("2枚目"))throw new Exception("manual prompt");
        if(!text.Contains(StrictLayoutFaceInstruction)||!text.Contains("3枚目は構図専用")||text.Contains("一人だけ")||text.Contains("キャラクター単体")||text.Contains("バストアップで描く"))throw new Exception("three references");
        if(!text.Contains(FillLayoutFaceInstruction)||text.Contains("1体なら1体"))throw new Exception("manual layout face fill");
        int count=0;
        CopyReference(false,x=>count++);CopyReference(true,x=>count++);
        CopyLayout(x=>count++);if(count!=3)throw new Exception("clipboard");
        Box("Extra").Text="別の指示";
        PasteImage("ResultArea",new DataObject(DataFormats.FileDrop,new[]{args[2]}));
        var wait=new System.Windows.Threading.DispatcherFrame();
        var poll=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
        poll.Tick+=(o,e)=>{if(job==null){poll.Stop();wait.Continue=false;}};poll.Start();
        System.Windows.Threading.Dispatcher.PushFrame(wait);
        if(current==null||current.Prompt!=text||current.Usage!=null||current.Extra!="テスト用"||!Btn("Save").IsEnabled)throw new Exception("import "+C<TextBlock>("Status").Text+" "+(current==null)+" "+Btn("Save").IsEnabled+" "+(current==null?"":current.Extra));
        Btn("Accept").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check("StrictLayoutFace").IsChecked=false;
        Check("FillLayoutFace").IsChecked=false;
        History();C<ListBox>("List").SelectedIndex=0;Restore();
        if(!FillLayoutFace||!current.FillLayoutFace)throw new Exception("layout face fill history");
        if(!StrictLayoutFace||!current.StrictLayoutFace||layoutImage==null||!File.Exists(Path.Combine(project,"layout.png"))||!current.Accepted||!Manual||current.Engine!="ChatGPT / 手動"||face==null||copied!=null)throw new Exception("manual history");
        Menu("Ratio").SelectedItem="1:1";Check("Crop").IsChecked=true;Preview();
        var output=(BitmapSource)C<Image>("Result").Source;
        Save(output,Path.Combine(Root,"manual.png"));
        if(output.PixelWidth!=output.PixelHeight)throw new Exception("manual crop");
        window.UpdateLayout();
        var shot=new RenderTargetBitmap(744,525,57.6,57.6,System.Windows.Media.PixelFormats.Pbgra32);
        shot.Render(window);Save(shot,Path.Combine(Root,"manual-screen.png"));
        Menu("Mode").SelectedIndex=0;
        if(Manual||!CaptureEntry().Prompt.Contains("$imagegen")||Btn("Go").IsEnabled)throw new Exception("auto switch");
    }
#endif
}




