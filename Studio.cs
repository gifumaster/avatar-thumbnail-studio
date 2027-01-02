using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using System.Reflection;

[assembly: AssemblyTitle("Avatar Thumbnail Studio")]
[assembly: AssemblyProduct("Avatar Thumbnail Studio")]
[assembly: AssemblyDescription("アバター画像の生成・管理ツール")]
[assembly: AssemblyVersion("3.16.0.0")]
[assembly: AssemblyFileVersion("3.16.0.0")]


partial class Studio {
    static JavaScriptSerializer json=new JavaScriptSerializer();
    public static string Resource(string name){using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name)))return r.ReadToEnd();}
    static void Write(string file,object value){
        string tmp=file+Guid.NewGuid().ToString("N");
        File.WriteAllText(tmp,json.Serialize(value));
        if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
    }
    Window window=(Window)XamlReader.Parse(Resource("Studio.xaml"));
    Options opt=new Options();
    Entry current;
    string project;
    BitmapSource source,face,result;
    CancellationTokenSource job;
    T C<T>(string name){return (T)window.FindName(name);}
    TextBox Box(string n){return C<TextBox>(n);}
    ComboBox Menu(string n){return C<ComboBox>(n);}
    CheckBox Check(string n){return C<CheckBox>(n);}
    Button Btn(string n){return C<Button>(n);}
    void Click(string name,Action a){Btn(name).Click+=(o,e)=>Safe(a);}
    void Safe(Action a){try{a();}catch(Exception e){Report(e.Message);}}
    void Report(string s){
        C<TextBlock>("Status").Text=s;
        Box("Log").AppendText(DateTime.Now.ToString("T")+"  "+s+Environment.NewLine);
        Box("Log").ScrollToEnd();
    }
    Window logWindow;
    void ShowLog(){
        if(logWindow!=null){logWindow.Activate();return;}
        var log=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,AcceptsReturn=true,Margin=new Thickness(12),
            Background=window.Background,Foreground=window.Foreground};
        log.SetBinding(TextBox.TextProperty,new System.Windows.Data.Binding("Text"){Source=Box("Log"),Mode=System.Windows.Data.BindingMode.OneWay});
        logWindow=new Window{Owner=window,Title="生成ログ（今回の起動中）",Content=log,
            Width=680,Height=420,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Background=window.Background,Foreground=window.Foreground};
        logWindow.Closed+=(o,e)=>logWindow=null;
        logWindow.Show();
    }
    void Show(string panel){
        if(panel!="Records"&&soloScan!=null)soloScan.Cancel();
        foreach(string n in new[]{"Editor","Prefs","Records","ReferenceLibrary","Sketch"})C<FrameworkElement>(n).Visibility=n==panel?Visibility.Visible:Visibility.Collapsed;
        Refresh();
    }
    void Refresh(){
        bool idle=job==null,edit=C<Grid>("Editor").Visibility==Visibility.Visible;
        Btn("RefreshQuota").IsEnabled=idle&&!readingQuota&&edit;
        C<TextBlock>("Usage").Text=current==null?"この画像の使用量　—":"この画像　"+current.Consumption;
        // Keep the editor and its scroll viewers readable; lock only state-changing controls.
        foreach(string name in new[]{"Pick","AvatarLibrary","OpenFaces","OpenLayouts","Scope","TagActions","EditTags",
            "Consent","ChooseArt","Purpose","StyleList","Ratio","Expression","Gaze","Proportion","StrictLayoutFace","FillLayoutFace",
            "Position"})
            C<Control>(name).IsEnabled=idle;
        Box("Extra").IsReadOnly=Box("OutfitTags").IsReadOnly=!idle;
        foreach(string area in new[]{"DropArea","FaceArea","LayoutArea"}){
            var panel=C<FrameworkElement>(area);
            panel.AllowDrop=idle;
            ContextMenuService.SetIsEnabled(panel,idle);
        }
        C<StackPanel>("Prefs").IsEnabled=idle;
        Btn("Settings").IsEnabled=idle&&edit&&!readingQuota;
        Btn("Presets").IsEnabled=idle&&edit;
        Btn("History").IsEnabled=edit||C<DockPanel>("Records").Visibility==Visibility.Visible;
        RefreshHistoryActions();
        Btn("Cancel").IsEnabled=!idle;
        Btn("Go").IsEnabled=idle&&source!=null&&Check("Consent").IsChecked==true;
        Btn("AnalyzeTags").IsEnabled=Btn("Go").IsEnabled;
        Btn("AnalyzeTags").Content=Manual?"タグ判定指示をコピー":"タグ再判定";
        Btn("SaveTags").IsEnabled=idle&&current!=null&&project!=null;
        Btn("SendTags").IsEnabled=idle&&source!=null;
        UpdateLibraryButtons();
        bool locked=face!=null&&Check("LockFace").IsChecked==true;
        Check("LockFace").IsEnabled=idle&&face!=null;
        Btn("ClearFace").IsEnabled=idle&&!locked;
        Btn("PickFace").IsEnabled=idle&&source!=null&&!locked;
        Btn("PickFace").Content=face==null?"＋ 顔を追加":"";
        Btn("ClearFace").Visibility=face==null?Visibility.Collapsed:Visibility.Visible;
        C<DockPanel>("ScopeRow").Visibility=face==null?Visibility.Collapsed:Visibility.Visible;
        C<TextBlock>("FaceHint").Visibility=face==null?Visibility.Visible:Visibility.Collapsed;
        C<Image>("FaceImage").Source=face;
        C<Image>("FaceImage").Visibility=face==null?Visibility.Collapsed:Visibility.Visible;
        C<TextBlock>("FaceHint").Text=source==null?"先に二面図・三面図を選択":face==null?"ここに顔画像をドロップできます":locked?"顔の差し替え固定中":"顔を差し替え ・ 2枚を送信";
        Btn("Go").Content=result==null?"生成する":"再生成する";
        Btn("Accept").IsEnabled=Btn("UnityReturn").IsEnabled=Btn("Save").IsEnabled=Btn("CopyResult").IsEnabled=Btn("Repair").IsEnabled=idle&&edit&&result!=null;
        Btn("Accept").Content=current!=null&&current.Accepted?"★ 採用済み":"☆ 採用";
        Check("Crop").IsEnabled=idle&&result!=null;
        C<StackPanel>("Hint").Visibility=source==null?Visibility.Visible:Visibility.Collapsed;
        C<TextBlock>("Empty").Visibility=result==null?Visibility.Visible:Visibility.Collapsed;
        RefreshLayoutReference();RefreshMode(idle,edit);RefreshSketch();
    }
    void UpdateChips(){
        var panel=C<WrapPanel>("TagChips");
        panel.Children.Clear();
        foreach(var value in Box("OutfitTags").Text.Split(',').Select(t=>t.Trim()).Where(t=>t.Length>0).Take(9)){
            panel.Children.Add(new Border{
                Background=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(36,68,66)),
                CornerRadius=new CornerRadius(12),Padding=new Thickness(9,3,9,3),Margin=new Thickness(2),
                Child=new TextBlock{Text=value,MaxWidth=200,TextTrimming=TextTrimming.CharacterEllipsis}
            });
        }
        if(panel.Children.Count==0)panel.Children.Add(new TextBlock{Text="＋ タグを入力",Margin=new Thickness(6)});
    }
    void SetupTagEditor(){
        var field=Box("OutfitTags");
        var edit=Btn("EditTags");
        Click("EditTags",()=>{
            field.Visibility=Visibility.Visible;
            edit.Visibility=Visibility.Collapsed;
            field.Focus();field.SelectAll();
        });
        field.TextChanged+=(o,e)=>UpdateChips();
        field.LostKeyboardFocus+=(o,e)=>{
            field.Visibility=Visibility.Collapsed;
            edit.Visibility=Visibility.Visible;
        };
        field.KeyDown+=(o,e)=>{
            if(e.Key!=System.Windows.Input.Key.Enter)return;
            e.Handled=true;
            Btn("TagActions").Focus();
        };
        UpdateChips();
    }
    Studio(){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Studio.png")){
            var icon=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            window.Icon=icon;C<Image>("Brand").Source=icon;
        }
        Menu("Scope").ItemsSource=scopes;Menu("Scope").SelectedIndex=0;
        Menu("Scope").SelectionChanged+=(o,e)=>{if(face!=null)Check("Consent").IsChecked=false;};
        window.Width=Math.Min(window.Width,SystemParameters.WorkArea.Width);window.Height=Math.Min(window.Height,SystemParameters.WorkArea.Height);
        Directory.CreateDirectory(Root);
        if(File.Exists(SettingsFile)){
            try{
                var loaded=json.Deserialize<Options>(File.ReadAllText(SettingsFile));
                if(loaded==null||loaded.Prompt==null)throw new ArgumentException();
                opt=loaded;
            }catch(ArgumentException){Report("設定の形式が不正です。初期値で起動しました。設定を保存する前に settings.json をご確認ください。");}
            catch(InvalidOperationException){Report("設定を読み込めません。初期値で起動しました。");}
        }
        if(String.IsNullOrWhiteSpace(opt.HistoryFolder))opt.HistoryFolder=Path.Combine(Root,"projects");
        if(Projects==Path.Combine(Root,"projects"))Directory.CreateDirectory(Projects);

        Menu("StyleList").ItemsSource="AIにおまかせ|ファンタジー|写真・スタジオ撮影|ゴシック|サイバーパンク|ストリートファッション|日常・カジュアル|シネマティック|白背景＋足元の影|白背景＋シルエット影|緑一色|透過".Split('|');
        opt.Prompt=opt.Prompt.Replace("添付画像はVRChat向け3Dアバターの正面・背面の二面図です。","添付画像はVRChat向け3Dアバターの二面図（正面・背面）または三面図（正面・側面・背面）です。並び順に依存せず、各方向を同一人物の資料として照合し、側面があれば髪や衣装の厚み・シルエット・装飾の位置にも反映してください。").Replace("二面図ではなく、一人のキャラクター","二面図や三面図の並びを再現せず、一人のキャラクター");
        opt.Prompt=opt.Prompt.Replace("元のアバターの顔立ちを可能な限り忠実に維持する。","顔の再現性を最優先し、顔の輪郭、目の形と間隔、瞳の色・模様・ハイライト、まつ毛、眉、鼻、口元、メイクを忠実に維持する。表情や画角を変えても顔の比率を変えず、美化や別人化を避ける。");
        timer.Interval=TimeSpan.FromMilliseconds(250);timer.Tick+=(o,e)=>Tick();
        Click("RefreshQuota",UpdateQuota);
        foreach(var pair in shotOptions)Menu(pair.Key).ItemsSource=pair.Value;
        RestoreShot(null);
        SoloArt=OriginalArt;
        Click("ChooseArt",()=>SoloArt=ChooseArt(window,SoloArt));
        Menu("Purpose").ItemsSource=purposes;
        Menu("Purpose").SelectionChanged+=(o,e)=>ChangePurpose();
        Menu("Purpose").SelectedIndex=0;
        Menu("StyleList").SelectedIndex=0;
        foreach(string n in new[]{"Ratio","DefaultRatio"})Menu(n).ItemsSource=new[]{"4:3","1:1","16:9","3:4","9:16"};
        Menu("Ratio").SelectedItem=opt.Ratio;
        Click("Pick",()=>PickReference(false));
        Check("LockFace").Checked+=(o,e)=>Refresh();
        Check("LockFace").Unchecked+=(o,e)=>Refresh();
        SetupSketch();SetupLayoutReference();SetupImagePaste();Click("PickFace",()=>PickReference(true));
        Click("ClearFace",()=>{SetFace(null);Report("顔アップを解除しました");});
        C<Border>("FaceArea").Drop+=(o,e)=>Safe(()=>{
            var files=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(files!=null&&files.Length==1)SetFace(files[0]);else Report("顔アップを1枚だけ選んでください。");
        });
        C<Grid>("DropArea").Drop+=(o,e)=>Safe(()=>{
            var a=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(a!=null&&a.Length==1)Open(a[0]);else Report("画像を1枚だけ選んでください。");
        });
        Check("Consent").Checked+=(o,e)=>Refresh();Check("Consent").Unchecked+=(o,e)=>Refresh();
        Check("Crop").Checked+=(o,e)=>Preview();Check("Crop").Unchecked+=(o,e)=>Preview();
        C<Slider>("Position").ValueChanged+=(o,e)=>Preview();
        Menu("Ratio").SelectionChanged+=(o,e)=>Preview();
        Click("Go",Generate);Click("Cancel",()=>job.Cancel());
        C<ListBox>("List").SelectionChanged+=(o,e)=>RefreshHistoryActions();
        Click("DeleteRecord",()=>DeleteSelected(
            q=>MessageBox.Show(window,q,"履歴の削除",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes,
            d=>Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(d,Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException)));
        Click("Settings",Prefs);Click("History",OpenRecords);Click("Restore",Restore);
        Click("ShowLog",ShowLog);
        Click("Back",()=>Show("Editor"));Click("CloseList",()=>Show("Editor"));
        Click("BrowseCli",()=>{
            var dlg=new OpenFileDialog{Title="公式 Codex CLI を選択",Filter="Codex CLI|codex.exe"};
            if(dlg.ShowDialog(window)==true)Box("Exe").Text=dlg.FileName;
        });
        Click("BrowseProjects",BrowseProjects);
        Click("Apply",ApplyOptions);
        Click("CheckUpdate",()=>CheckUpdate(true));
        Click("Check",()=>{var v=Form();Run(async ct=>Report(await Task.Run(()=>new Codex(v.Exe,v.Minutes).Check(Root,ct))));});
        Click("Accept",()=>{current.Accepted=!current.Accepted;Write(Path.Combine(project,"metadata.json"),current);Refresh();});
        Click("Repair",()=>OpenRepair(project,current));
        Click("CopyResult",()=>{
            CopyImage((BitmapSource)C<Image>("Result").Source);
        });
        Click("Save",()=>{
            Directory.CreateDirectory(opt.Exports);
            var p=new SaveFileDialog{InitialDirectory=opt.Exports,Filter="PNG|*.png",FileName="thumbnail_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".png",OverwritePrompt=false};
            if(p.ShowDialog()==true){
                if(File.Exists(p.FileName)||!p.FileName.EndsWith(".png",StringComparison.OrdinalIgnoreCase))throw new Exception("新しい .png ファイル名を指定してください。");
                Save((BitmapSource)C<Image>("Result").Source,p.FileName);Report("保存しました　"+p.FileName);
            }
        });
        DataObject.AddPastingHandler(Box("OutfitTags"),(sender,e)=>{
            string text=e.DataObject.GetData(DataFormats.UnicodeText) as string;
            if(job!=null){e.CancelCommand();return;}
            if(text==null||!System.Text.RegularExpressions.Regex.IsMatch(text,@"(?im)^[ \t*`]*TAGS[ \t]*[:：]"))return;
            e.CancelCommand();
            Safe(()=>{
                string filtered=SuggestedTags(text,ReadTags());
                if(filtered.Length==0){Report("辞書に一致する衣装タグがありません。");return;}
                Box("OutfitTags").Text=filtered;
            });
        });
        var copyTags=new MenuItem{Header="タグをコピー"};
        var editTags=new MenuItem{Header="辞書を編集…"};
        var actions=new ContextMenu{PlacementTarget=Btn("TagActions"),Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
        actions.Items.Add(copyTags);
        actions.Items.Add(editTags);
        Click("TagActions",()=>{
            copyTags.IsEnabled=!String.IsNullOrWhiteSpace(Box("OutfitTags").Text);
            actions.IsOpen=true;
        });
        editTags.Click+=(sender,e)=>Safe(()=>{
            if(job!=null)return;
            try{ReadTags();}catch(Exception ex){Report(ex.Message);}
            System.Diagnostics.Process.Start("notepad.exe","\""+DictionaryFile()+"\"");
        });
        Click("AnalyzeTags",AnalyzeOutfit);
        Click("SaveTags",SaveHistoryTags);
        copyTags.Click+=(sender,e)=>Safe(()=>{Clipboard.SetText(CurrentTags());Report("衣装タグをコピーしました。");});
        Click("SendTags",()=>SendUnity(true));
        Click("UnityReturn",ReturnToUnity);
        SetupManual();
        Click("Pair",OpenPair);
        SetupTagEditor();
        SetupLibraries();
        SetupAvatarLibrary();
        Click("ViewLeft",()=>SwapView("Left"));
        Click("ViewRight",()=>SwapView("Right"));
        Click("ViewMain",ZoomView);
        SetupHistory();
        SetupPreferences();
        window.Closing+=(o,e)=>{if(job!=null){e.Cancel=true;job.Cancel();Report("停止後にもう一度閉じてください。");}};
        Refresh();
    }
    [STAThread] static int Main(string[] args){
#if STUDIO_TEST
        bool test=args.Length>0&&args[0]=="--test";
#else
        bool test=false;
#endif
        try{
            if(test)Root=Path.Combine(Path.GetTempPath(),"Studio "+Guid.NewGuid());
#if STUDIO_TEST
            if(!test && Environment.GetEnvironmentVariable("STUDIO_TEST_ROOT")!=null)
                Root=Environment.GetEnvironmentVariable("STUDIO_TEST_ROOT");
#endif
            string channel="AvatarStudio_"+System.Diagnostics.Process.GetCurrentProcess().SessionId+"_"+Assembly.GetExecutingAssembly().Location.ToUpperInvariant().GetHashCode().ToString("X8");
            string inbox=Path.Combine(Root,"Bridge",channel);
            bool primary;
            using(var owner=new Mutex(false,args.Contains("--check-history")?null:channel,out primary)){
            bool fromUnity=args.Length==2&&args[0]=="--unity";
            if(!primary&&fromUnity){ForwardUnity(inbox,args[1]);return 0;}
            var app=new Application();var s=new Studio();
            if(args.Length==1&&args[0]=="--check-history"){
                s.History();
                int count=s.C<ListBox>("List").Items.Count;
                Console.WriteLine("HISTORY "+s.Projects+" COUNT "+count);
                return 0;
            }
#if STUDIO_TEST
            if(test){s.Test(args,inbox);return 0;}
#endif
            if(primary&&!MigrateLayouts(Assembly.GetExecutingAssembly().Location,null))
                s.Report("一部の構図を移行できませんでした。元のフォルダーを確認してください。");
            if(fromUnity)s.ConnectUnity(args[1]);
            if(primary)s.ListenUnity(inbox);
            if(primary && s.opt.AutoUpdate)s.window.ContentRendered+=(o,e)=>s.CheckUpdate(false);
            return app.Run(s.window);
            }
        }catch(Exception e){if(test||args.Contains("--check-history"))Console.Error.WriteLine(e);else MessageBox.Show(e.Message);return 1;}
    }
}
