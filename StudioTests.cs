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

partial class Studio {
    void WaitForHistory(){
        var frame=new System.Windows.Threading.DispatcherFrame();
        var limit=DateTime.UtcNow.AddSeconds(20);
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(10)};
        timer.Tick+=(o,e)=>{if(soloScan==null||DateTime.UtcNow>limit){timer.Stop();frame.Continue=false;}};
        timer.Start();System.Windows.Threading.Dispatcher.PushFrame(frame);
        if(soloScan!=null)throw new Exception("history timeout");
    }
#if STUDIO_TEST
    void RetentionTests(){
        string prior=Root;
        Root=Path.Combine(Path.GetTempPath(),"R"+Guid.NewGuid().ToString("N").Substring(0,12));
        try{
            string app=Path.Combine(Root,"i"),file="s.exe";
            string exe=Path.Combine(app,file),live=Path.Combine(app,"LayoutPresets");
            Directory.CreateDirectory(live);
            File.Copy(Assembly.GetExecutingAssembly().Location,exe);
            var preset=Directory.GetFiles(PresetImages,"*.png").OrderBy(p=>p.Length).First();
            string name=Path.GetFileName(preset);
            File.Copy(preset,Path.Combine(live,name));
            File.WriteAllText(Path.Combine(live,"new.jpg"),"added");
            EnsureCustom();
            File.WriteAllText(Path.Combine(CustomPresets,name),"existing");
            Func<string,string> generation=content=>{
                string path=Path.Combine(app,"Studio-backup-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path.Combine(path,"LayoutPresets"));
                File.Copy(exe,Path.Combine(path,file));
                File.WriteAllText(Path.Combine(path,"LayoutPresets",name),content);
                return path;
            };
            string first=generation("edit one"),second=generation("edit two"),keep=generation("recent");
            if(!MigrateLayouts(exe,null)||!Directory.Exists(first)||!File.Exists(Path.Combine(live,name))||
                File.Exists(Path.Combine(live,"new.jpg"))||File.ReadAllText(Path.Combine(CustomPresets,"new.jpg"))!="added")
                throw new Exception("migration");
            if(!MigrateLayouts(exe,keep)||Directory.Exists(first)||Directory.Exists(second)||
                Directory.GetDirectories(app,"Studio-backup-*").Length!=1||!File.Exists(Path.Combine(keep,file)))
                throw new Exception("retention");
            var values=Directory.GetFiles(CustomPresets).Select(File.ReadAllText).ToArray();
            if(values.Length!=5||File.ReadAllText(Path.Combine(CustomPresets,name))!="existing"||
                new[]{"edit one","edit two","recent","added"}.Except(values).Any())throw new Exception("custom conflict");
            string locked=generation("locked"),image=Path.Combine(locked,"LayoutPresets",name);
            using(File.Open(image,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
                if(MigrateLayouts(exe,keep)||!File.Exists(image)||!File.Exists(Path.Combine(locked,file)))
                    throw new Exception("unsafe retirement");
            }
            if(!MigrateLayouts(exe,keep)||Directory.Exists(locked)||!Directory.GetFiles(CustomPresets).Select(File.ReadAllText).Contains("locked"))
                throw new Exception("retry retirement");
            string foreign=generation("nested");
            Directory.CreateDirectory(Path.Combine(foreign,"LayoutPresets","sub"));
            if(MigrateLayouts(exe,keep)||!File.Exists(Path.Combine(foreign,file)))throw new Exception("unexpected folder");
        }finally{Root=prior;}
    }
    void UpdateTests(){
        var v=ReleaseVersion("v1000.0.0");
        string hash;
        using(var key=new System.Security.Cryptography.RSACryptoServiceProvider(2048,new System.Security.Cryptography.CspParameters(24))){
            key.PersistKeyInCsp=false;
            string pub=key.ToXmlString(false);
            string prefix="AvatarThumbnailStudio|v1000.0.0|win-x64|AvatarThumbnailStudio-v1000.0.0-win-x64.zip|42|"+new string('A',64)+"|";
            foreach(string date in new[]{"2099-01-01","2000-01-01"}){
                var data=System.Text.Encoding.ASCII.GetBytes(prefix+date);
                var sig=key.SignData(data,"SHA256");
                if(date.StartsWith("2099")){
                    if(ValidateManifest(data,sig,v,out hash,pub,Resource("RecoveryKey.xml"))!=42)throw new Exception("size");
                    if(ValidateManifest(data,sig,v,out hash,Resource("UpdateKey.xml"),pub)!=42)throw new Exception("recovery");
                    try{ValidateManifest(data,sig,v,out hash,Resource("UpdateKey.xml"),Resource("RecoveryKey.xml"));throw new Exception("foreign key");}
                    catch(InvalidDataException){}catch(System.Security.Cryptography.CryptographicException){}
                    data[0]^=1;
                }
                try{ValidateManifest(data,sig,v,out hash,pub,Resource("RecoveryKey.xml"));throw new Exception("invalid update accepted");}
                catch(InvalidDataException){}
            }
        }
        string folder=Path.Combine(Root,"staged"),exe=Path.Combine(Root,"old.exe");
        Directory.CreateDirectory(Path.Combine(folder,"LayoutPresets"));
        Directory.CreateDirectory(Path.Combine(Root,"LayoutPresets"));
        File.WriteAllText(Path.Combine(Root,"LayoutPresets","old.txt"),"test");
        File.WriteAllText(exe,"old");
        try{InstallPackage(exe,folder);throw new Exception("missing exe");}catch(FileNotFoundException){}
        if(File.ReadAllText(exe)!="old"||!File.Exists(Path.Combine(Root,"LayoutPresets","old.txt")))throw new Exception("rollback");
        File.WriteAllText(Path.Combine(folder,"AvatarThumbnailStudio.exe"),"new");
        var backup=InstallPackage(exe,folder);
        if(File.ReadAllText(exe)!="new"||File.ReadAllText(Path.Combine(backup,"old.exe"))!="old")throw new Exception("backup");
    }
    void Test(string[] args,string inbox){
        UpdateTests();
        RetentionTests();
        if(args.Contains("--pair-test")){new System.Windows.Interop.WindowInteropHelper(window).EnsureHandle();OpenPair();return;}
        if(!Manual||window.Icon==null)throw new Exception("first start");
        Menu("Mode").SelectedIndex=0;window.Show();window.UpdateLayout();
        SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext(window.Dispatcher));
        var frame=new System.Windows.Threading.DispatcherFrame();
        var ready=new TaskCompletionSource<bool>();
        Run(async ct=>{await ready.Task;});
        if(!C<ProgressBar>("Activity").IsIndeterminate||!Btn("Cancel").IsEnabled)throw new Exception("progress start");
        string initial=C<TextBlock>("Elapsed").Text;
        var stop=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1900)};
        stop.Tick+=(o,e)=>{stop.Stop();ready.SetResult(true);window.Dispatcher.BeginInvoke(new Action(()=>frame.Continue=false),System.Windows.Threading.DispatcherPriority.Background);};stop.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
        if(job!=null||C<ProgressBar>("Activity").IsIndeterminate||C<TextBlock>("Elapsed").Text==initial)throw new Exception("progress end "+(job!=null)+" "+C<ProgressBar>("Activity").IsIndeterminate+" "+initial+" "+C<TextBlock>("Elapsed").Text+" "+C<TextBlock>("Status").Text);
        if(args.Length==4&&args[3]=="--quota"){
            UpdateQuota();
            var wait=new System.Windows.Threading.DispatcherFrame();
            var poll=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
            poll.Tick+=(o,e)=>{if(!readingQuota){poll.Stop();wait.Continue=false;}};poll.Start();
            System.Windows.Threading.Dispatcher.PushFrame(wait);
            var value=C<TextBlock>("Quota").Text;
            Console.WriteLine(value);
            if(!value.Contains("%"))throw new Exception("quota");
        }
        var testSource=new WriteableBitmap(7680,4320,96,96,System.Windows.Media.PixelFormats.Gray8,null);
        testSource.Freeze();
        if(UploadCopy(testSource,Path.Combine(Root,"large.png"),MainUploadLimit)!="3072 × 1728"||
           UploadCopy(testSource,Path.Combine(Root,"portrait.png"),FaceUploadLimit)!="1536 × 864"||
           UploadCopy(testSource,Path.Combine(Root,"layout-test.png"),LayoutUploadLimit)!="1024 × 576"||
           ForUpload(Load(args[1]),LayoutUploadLimit).PixelWidth!=512||
           testSource.PixelWidth!=7680)throw new Exception("resize");
        var missing=new Codex.Events{Id=Guid.NewGuid().ToString(),Done=true};
        missing.Read(@"{""type"":""item.completed"",""item"":{""type"":""agent_message"",""phase"":""final_answer"",""text"":""test reason""}}",Report);
        try{missing.Resolve(Root);throw new Exception("missing image accepted");}
        catch(GenerationError err){if(!err.Detail.Contains("test reason"))throw;}
        var ev=new Codex.Events();
        ev.Read(@"{""type"":""turn.completed"",""usage"":{""input_tokens"":50166,""cached_input_tokens"":31800,""cache_write_input_tokens"":0,""output_tokens"":498,""reasoning_output_tokens"":9}}",Report);
        if(!ev.Done||ev.Usage==null||ev.Usage.input_tokens+ev.Usage.output_tokens!=50664||ev.Usage.cached_input_tokens!=31800)throw new Exception("usage");
        if(TokenCount.Parse("{}")!=null)throw new Exception("missing usage");
        for(int i=0;i<10;i++){
            Menu("Pose").SelectedIndex=i;
            string text=Compose("カスタム","4:3","",i);
            if(!text.Contains(directions[i])||!text.Contains("三面図"))throw new Exception("Pose");
        }
        Menu("Pose").SelectedIndex=0;
        for(int i=0;i<purposes.Length;i++){
            Menu("Purpose").SelectedIndex=i;
            if(!Compose("","4:3","",0).Contains(purposes[i])||IsTransparent!=(i==1||i==2))throw new Exception("purpose");
        }
        Menu("Purpose").SelectedIndex=1;
        for(int i=0;i<battleMoves.Length;i++){
            Menu("Pose").SelectedIndex=i;
            string p=Compose("","4:3","",i);
            if(!p.Contains(battleMoves[i])||!p.Contains("バストアップで描く")||p.Contains("似合う背景を生成")||!p.Contains("transparent_background"))throw new Exception("battle");
        }
        Menu("Angle").SelectedItem="真横から";
        foreach(int attack in new[]{1,3}){
            string side=Compose("","1:1","",attack);
            if(side.Contains("上半身をひねり")||side.Contains("片拳をカメラに向けて")||!side.Contains("鼻先と胸")||!side.Contains("攻撃対象"))throw new Exception("side attack");
        }
        Menu("Gaze").SelectedIndex=1;
        if(Compose("","1:1","",1).Contains("攻撃対象"))throw new Exception("gaze");
        Menu("Purpose").SelectedIndex=0;
        if(Compose("","1:1","",2).Contains("鼻先と胸"))throw new Exception("turn");
        RestoreShot(null);Menu("Purpose").SelectedIndex=1;
        Menu("StyleList").SelectedIndex=0;
        Menu("Framing").SelectedIndex=1;
        string full=Compose("","4:3","",1);
        if(full.Contains("transparent_background")||full.Contains("バストアップで描く")||!full.Contains("全身"))throw new Exception("override");
        Menu("Framing").SelectedIndex=0;
        Menu("Purpose").SelectedIndex=0;
        var transparentSample=new WriteableBitmap(20,20,96,96,System.Windows.Media.PixelFormats.Bgra32,null);
        var testPng=Path.Combine(Root,"alpha.png");
        Save(transparentSample,testPng);
        var pngData=new DataObject();
        pngData.SetData("PNG",new MemoryStream(File.ReadAllBytes(testPng)));
        if(!HasTransparency(ReadImageData(pngData)))throw new Exception("clipboard transparency");
        var bitmapData=new DataObject();
        bitmapData.SetImage(Load(args[1]));
        PasteImage("DropArea",bitmapData);
        if(source==null||source.PixelWidth!=512||bridgeSheet)throw new Exception("paste source");
        var fileData=new DataObject(DataFormats.FileDrop,new[]{args[2]});
        PasteImage("FaceArea",fileData);
        if(face==null)throw new Exception("paste face");
        Check("LockFace").IsChecked=true;
        PasteImage("FaceArea",pngData);
        if(face.PixelWidth!=512)throw new Exception("paste lock");
        Check("LockFace").IsChecked=false;Check("Consent").IsChecked=true;
        PasteImage("LayoutArea",pngData);
        if(layoutImage==null||layoutImage.PixelWidth!=20||Check("Consent").IsChecked==true)throw new Exception("paste layout");
        var pixelsLR=new byte[]{0,0,255,255,255,0,0,255};
        SetLayoutReference(null,BitmapSource.Create(2,1,96,96,System.Windows.Media.PixelFormats.Bgra32,null,pixelsLR,8));
        var afterFlip=new byte[8];
        foreach(int red in new[]{0,255}){
            Btn("FlipLayout").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            layoutImage.CopyPixels(afterFlip,8,0);
            if(afterFlip[2]!=red||afterFlip[6]!=255-red||face.PixelWidth!=512)throw new Exception("flip layout");
        }
        Menu("StyleList").SelectedItem="白背景＋足元の影";
        if(SoloArt!=OriginalArt||ArtTiles().Length!=ArtNames.Length)throw new Exception("art defaults");
        foreach(var artName in ArtNames){
            SoloArt=artName;
            var sample=CaptureEntry();
            if(sample.Art!=artName||!sample.Prompt.Contains(ArtDirection(artName))||sample.Prompt.Contains("元の3Dアバターらしい質感")!=(artName==OriginalArt))throw new Exception("art prompt "+artName);
            var savedArt=Snapshot();SoloArt=null;ApplyPreferences(savedArt);
            if(SoloArt!=artName)throw new Exception("art restore");
        }
        SoloArt=null;
        var white=CaptureEntry();
        if(white.Transparent||!white.Prompt.Contains("#FFFFFF")||!white.Prompt.Contains("接地部分")||white.Prompt.Contains("似合う背景を生成")||white.Prompt.Contains("transparent_background"))throw new Exception("white shadow");
        Menu("StyleList").SelectedItem="白背景＋シルエット影";
        var silhouette=CaptureEntry();
        if(silhouette.Transparent||!silhouette.Prompt.Contains("#D9D9D9")||!silhouette.Prompt.Contains("右下")||silhouette.Prompt.Contains("接地部分")||silhouette.Prompt.Contains("似合う背景を生成")||silhouette.Prompt.Contains("transparent_background"))throw new Exception("silhouette shadow");
        Menu("StyleList").SelectedItem="緑一色";
        var green=CaptureEntry();
        if(green.Transparent||!green.Prompt.Contains("#00FF00")||green.Prompt.Contains("似合う背景を生成")||green.Prompt.Contains("transparent_background"))throw new Exception("green");
        Menu("StyleList").SelectedItem="透過";
        if(!CaptureEntry().Transparent||CaptureEntry().Prompt.Contains("#00FF00"))throw new Exception("alpha");
        RestoreBackground("カスタム",false);
        if(Menu("StyleList").SelectedIndex!=0)throw new Exception("legacy style");
        PasteImage("DropArea",new DataObject(DataFormats.Text,"test"));
        if(layoutImage==null)throw new Exception("paste text");
        PasteImage("DropArea",bitmapData);
        if(face!=null||layoutImage!=null)throw new Exception("paste reset");
        if(!HasTransparency(Load(testPng))||HasTransparency(Load(args[1])))throw new Exception("png alpha");
        if(!ShotInstructions().Contains("90%・寄り"))throw new Exception("shot defaults");
        Menu("Purpose").SelectedItem="一枚絵イラスト";
        Menu("Framing").SelectedIndex=1;
        Menu("Coverage").SelectedIndex=0;
        string illustration=Compose("","4:3","",0);
        if(!illustration.Contains("70%・ゆったり")||!illustration.Contains("頭頂から靴底")||illustration.Contains("実際に撮影したような"))throw new Exception("illustration");
        string originalPrompt=opt.Prompt;
        opt.Prompt+="\n- 写真撮影のような魅力的なカメラアングルと構図にする。\n- 3Dアバターを実際に撮影したような魅力的な画像を目指す。\n- 横長4:3を基本とする。\n- 背景に夕陽を入れる。";
        Menu("Purpose").SelectedIndex=0;
        Menu("Coverage").SelectedIndex=3;
        Menu("Angle").SelectedItem="斜め45度";
        Menu("Expression").SelectedItem="クールな表情";
        Menu("Gaze").SelectedItem="カメラから少し外す";
        Menu("Proportion").SelectedItem="約7頭身・小顔";
        Menu("Purpose").SelectedIndex=0;
        var oldPreset=Snapshot("旧版");
        oldPreset.Shot["Composition"]="対角線構図";
        RestoreShot(null);ApplyPreferences(oldPreset);
        string fullPrompt=Compose("AIにおまかせ","1:1","",0);
        if(SelectedShot().ContainsKey("Composition")||fullPrompt.Contains("対角線")||fullPrompt.Contains("後ろ脚")||
            !fullPrompt.Contains("98%・画面いっぱい")||!fullPrompt.Contains("合計約2%")||!fullPrompt.Contains(directions[0])||
            !fullPrompt.Contains("背景に夕陽")||fullPrompt.Contains("写真撮影のような"))throw new Exception("legacy preset coverage");
        opt.Prompt=originalPrompt;
        RestoreShot(null);
        foreach(var pair in shotOptions){
            for(int i=1;i<pair.Value.Length;i++){
                Menu(pair.Key).SelectedIndex=i;
                if(!Compose("","4:3","",0).Contains(shotLabels[pair.Key]+"："+pair.Value[i]))throw new Exception(pair.Key);
            }
            Menu(pair.Key).SelectedIndex=1;
        }
        Menu("Framing").SelectedIndex=3;
        Menu("Purpose").SelectedIndex=1;Menu("Pose").SelectedIndex=1;
        if(Menu("Expression").Items.Count!=37||(string)Menu("Expression").Items[36]!="狡猾な笑み")throw new Exception("battle expression count");
        for(int i=0;i<combatExpressions.Length;i++){
            Menu("Expression").SelectedItem=combatExpressions[i];
            if(!Compose("","4:3","",0).Contains(combatDetails[i]))throw new Exception("battle expression");
        }
        Menu("Purpose").SelectedIndex=0;
        if(Menu("Expression").Items.Count!=11||Menu("Expression").SelectedIndex!=0)throw new Exception("regular expression");
        Menu("Expression").SelectedIndex=10;
        if(!CaptureEntry().Prompt.Contains("表情：狡猾な笑み"))throw new Exception("last expression");
        Menu("Purpose").SelectedIndex=1;Menu("Pose").SelectedIndex=1;
        Menu("Expression").SelectedItem="不敵な笑み";
        Menu("Proportion").SelectedIndex=3;
        Menu("Coverage").SelectedIndex=3;var savedShot=SelectedShot();
        Open(args[1]);if(Btn("Go").IsEnabled)throw new Exception("consent");
        if(Compose("","4:3","",0).Contains("2枚目"))throw new Exception("single");
        Check("Consent").IsChecked=true;SetLayoutReference(args[2]);
        string layoutPrompt=CaptureEntry().Prompt;
        var fill=Check("FillLayoutFace");
        if(fill.Visibility!=Visibility.Visible||fill.IsChecked==true||layoutPrompt.Contains(FillLayoutFaceInstruction))
            throw new Exception("layout face fill default");
        fill.IsChecked=true;
        var filled=CaptureEntry();
        if(!filled.FillLayoutFace||!filled.Prompt.Contains(FillLayoutFaceInstruction)||filled.Prompt.Contains("1体なら1体")||
           filled.Prompt.Contains("構図画像だけを基準"))throw new Exception("layout face fill prompt");
        var fillPreset=json.Deserialize<Preferences>(json.Serialize(Snapshot("Fill")));
        fill.IsChecked=false;ApplyPreferences(fillPreset);
        if(!FillLayoutFace)throw new Exception("layout face fill preset");
        fill.IsChecked=false;
        if(CaptureEntry().Prompt!=layoutPrompt)throw new Exception("layout face fill off");
        if(Check("StrictLayoutFace").Visibility!=Visibility.Visible||Check("StrictLayoutFace").IsChecked==true||
            layoutPrompt.Contains(StrictLayoutFaceInstruction))throw new Exception("strict face default");
        Check("StrictLayoutFace").IsChecked=true;
        var strictEntry=CaptureEntry();
        if(!strictEntry.StrictLayoutFace||!strictEntry.Prompt.Contains(StrictLayoutFaceInstruction))throw new Exception("strict layout face prompt");
        var strictPreset=json.Deserialize<Preferences>(json.Serialize(Snapshot("Strict face")));
        Check("StrictLayoutFace").IsChecked=false;ApplyPreferences(strictPreset);
        if(!StrictLayoutFace)throw new Exception("strict layout face preset restore");
        Check("StrictLayoutFace").IsChecked=false;
        if(CaptureEntry().Prompt!=layoutPrompt)throw new Exception("strict layout face off");
        if(Check("Consent").IsChecked==true||Menu("Pose").IsEnabled||!layoutPrompt.Contains("2枚目は構図専用")||
            !layoutPrompt.Contains("同一人物を左右")||!layoutPrompt.Contains("不敵な笑み")||
            layoutPrompt.Contains("一人のキャラクター")||layoutPrompt.Contains("参照画像は1枚")||
            layoutPrompt.Contains("画面占有率：")||layoutPrompt.Contains("ポーズ：")||layoutPrompt.Contains("カメラアングル：")||
            layoutPrompt.Contains("撮影範囲："))throw new Exception("layout reference");
        SetLayoutReference(null);
        if(!Menu("Pose").IsEnabled||!CaptureEntry().Prompt.Contains("98%"))throw new Exception("restore controls");
        fill.IsChecked=true;
        if(fill.Visibility!=Visibility.Collapsed||CaptureEntry().FillLayoutFace||CaptureEntry().Prompt.Contains(FillLayoutFaceInstruction))
            throw new Exception("fill without layout");
        fill.IsChecked=false;
        Check("StrictLayoutFace").IsChecked=true;
        if(Check("StrictLayoutFace").Visibility!=Visibility.Collapsed||CaptureEntry().StrictLayoutFace||CaptureEntry().Prompt.Contains(StrictLayoutFaceInstruction))throw new Exception("strict without layout");
        Check("StrictLayoutFace").IsChecked=false;
        SetLayoutReference(args[2]);Open(args[1]);
        if(layoutImage!=null)throw new Exception("layout leaked to new avatar");
        Check("Consent").IsChecked=true;SetFace(args[2]);
        if(Btn("Go").IsEnabled||face==null||!Compose("","4:3","",0).Contains("2枚目の顔に差し替え"))throw new Exception("add face");
        for(int i=0;i<3;i++){
            Check("Consent").IsChecked=true;Menu("Scope").SelectedIndex=i;
            if(i>0&&Btn("Go").IsEnabled)throw new Exception("scope consent");
            if(!CaptureEntry().Prompt.Contains(scopeInstructions[i])||CaptureEntry().FaceScope!=scopes[i])throw new Exception("scope prompt");
        }
        Menu("Scope").SelectedIndex=1;
        string seven=Compose("","4:3","",0);
        if(!seven.Contains("約7頭身")||!seven.Contains("胴をコンパクト")||seven.Contains("体型を維持")||seven.Contains("髪型・体型・衣装"))throw new Exception("proportion");
        Check("LockFace").IsChecked=true;
        var originalFace=face;
        Check("Consent").IsChecked=true;Open(args[1]);SetFace(args[1]);
        if(Scope!=1||Btn("Go").IsEnabled||face!=originalFace||Btn("ClearFace").IsEnabled)throw new Exception("lock");
        result=Load(args[2]);Preview();Refresh();Report("生成結果の表示テスト ・ 自作の図形サンプル");window.UpdateLayout();
        Box("OutfitTags").Text="Street, Jacket, Wide_Pants, Boots, Black";window.UpdateLayout();
        var shot=new RenderTargetBitmap(1240,875,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        shot.Render(window);Save(shot,Path.Combine(Root,"screen.png"));
        if(!Box("Avatar").IsReadOnly||Btn("AnalyzeTags").IsEnabled)throw new Exception("compact UI");
        var checkAt=Btn("TagActions").TranslatePoint(new Point(),window);
        var tagAt=Btn("AnalyzeTags").TranslatePoint(new Point(0,Btn("AnalyzeTags").ActualHeight),window);
        if(Math.Abs(checkAt.X-tagAt.X)>190||Math.Abs(checkAt.Y-tagAt.Y)>40)throw new Exception("tag button spacing");
        if(C<WrapPanel>("TagChips").Children.Count!=5)throw new Exception("chips");
        Btn("EditTags").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));window.UpdateLayout();
        if(!Box("OutfitTags").IsVisible)throw new Exception("tag edit");
        Btn("TagActions").Focus();window.UpdateLayout();
        if(!Btn("EditTags").IsVisible)throw new Exception("tag display");
        var oldWidth=window.Width;var oldHeight=window.Height;
        window.Width=window.MinWidth;window.Height=window.MinHeight;window.UpdateLayout();
        var small=new RenderTargetBitmap(980,690,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        small.Render(window);Save(small,Path.Combine(Root,"small.png"));
        if(C<Grid>("ResultArea").ActualHeight<130||Btn("Go").ActualWidth<180||Btn("Go").TranslatePoint(new Point(Btn("Go").ActualWidth,0),window).X>window.ActualWidth-20)throw new Exception("small window");
        window.Width=oldWidth;window.Height=oldHeight;Box("OutfitTags").Clear();window.UpdateLayout();
        Btn("TagActions").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
        Check("Consent").IsChecked=true;if(!Btn("Go").IsEnabled||!Btn("AnalyzeTags").IsEnabled)throw new Exception("enable");
        Check("LockFace").IsChecked=false;
        SetFace(null);if(face!=null||Btn("Go").IsEnabled)throw new Exception("remove");
        SetFace(args[2]);Check("Consent").IsChecked=true;
        Open(args[1]);if(Btn("Go").IsEnabled||face!=null)throw new Exception("reset");
        result=Load(args[2]);Menu("Ratio").SelectedItem="1:1";Check("Crop").IsChecked=true;Preview();
        var b=(BitmapSource)C<Image>("Result").Source;
        Save(b,Path.Combine(Root,"test.png"));
        if(b.PixelWidth!=b.PixelHeight)throw new Exception("crop");
        var clipboardData=ImageClipboardData(b);
        var copiedImage=ReadImageData(clipboardData);
        if(!clipboardData.GetDataPresent(DataFormats.Bitmap)||!clipboardData.GetDataPresent("PNG",false)||
            copiedImage.PixelWidth!=b.PixelWidth||copiedImage.PixelHeight!=b.PixelHeight)
            throw new Exception("copy cropped result");
        if(Check("Crop").Visibility!=Visibility.Visible||C<Slider>("Position").Visibility!=Visibility.Visible)throw new Exception("crop mismatch");
        var original=result;
        foreach(string ratio in Menu("Ratio").Items){
            var dimensions=ratio.Split(':').Select(int.Parse).ToArray();
            result=new CroppedBitmap(original,new Int32Rect(0,0,dimensions[0]*16,dimensions[1]*16));
            Menu("Ratio").SelectedItem=ratio=="1:1"?"4:3":"1:1";
            Menu("Ratio").SelectedItem=ratio;
            if(Check("Crop").Visibility!=Visibility.Collapsed||C<Slider>("Position").Visibility!=Visibility.Collapsed||
                C<Image>("Result").Source!=result)throw new Exception("matched ratio "+ratio);
            result=new CroppedBitmap(original,new Int32Rect(0,0,dimensions[0]*16+1,dimensions[1]*16));
            Preview();
            if(Check("Crop").Visibility!=Visibility.Visible)throw new Exception("one pixel mismatch "+ratio);
        }
        result=null;Preview();
        if(Check("Crop").Visibility!=Visibility.Collapsed||C<Slider>("Position").Visibility!=Visibility.Collapsed)throw new Exception("empty crop");
        result=original;Menu("Ratio").SelectedItem="1:1";Preview();
        Prefs();string previous=Projects;
        if(Check("AutoUpdate").IsChecked!=false||json.Deserialize<Options>("{}").AutoUpdate)throw new Exception("update default");
        Check("AutoUpdate").IsChecked=true;
        Box("ProjectsPath").Text=Path.Combine(Root,"別の 履歴");
        ApplyOptions();
        if(!json.Deserialize<Options>(File.ReadAllText(SettingsFile)).AutoUpdate)throw new Exception("update save");
        Prefs();if(Check("AutoUpdate").IsChecked!=true)throw new Exception("update restore");
        Check("AutoUpdate").IsChecked=false;ApplyOptions();
        if(json.Deserialize<Options>(File.ReadAllText(SettingsFile)).AutoUpdate)throw new Exception("update off");
        if(Projects==previous||!Directory.Exists(Projects)||json.Deserialize<Options>(File.ReadAllText(SettingsFile)).HistoryFolder!=Projects)throw new Exception("history setting");
        project=Directory.CreateDirectory(Path.Combine(Projects,Guid.NewGuid().ToString("N"))).FullName;
        Save(source,Path.Combine(project,"source.png")); Save(result,Path.Combine(project,"result.png"));Save(originalFace,Path.Combine(project,"face.png"));
        Write(Path.Combine(project,"metadata.json"),new Entry{FaceScope=scopes[2],Purpose=purposes[1],Transparent=true,Shot=savedShot,Face="face.png",Style="カスタム",Ratio="4:3",Accepted=true,Usage=ev.Usage,Pose=battlePoses[3]});
        RestoreShot(null);Menu("Purpose").SelectedIndex=0;
        // A simulated long operation must allow browsing without replacing the current work.
        Show("Editor");
        var busyReady=new TaskCompletionSource<bool>();
        var busySource=source;var busyResult=result;var busyProject=project;var busyCurrent=current;
        var originalMetadata=File.ReadAllText(Path.Combine(project,"metadata.json"));
        Run(async ct=>{await busyReady.Task;});
        if(!Btn("History").IsEnabled||!Btn("ViewMain").IsEnabled||!Btn("ShowLog").IsEnabled||
            Btn("Pick").IsEnabled||Btn("PickLayout").IsEnabled||Menu("Purpose").IsEnabled||Menu("Pose").IsEnabled||
            Menu("Mode").IsEnabled||Btn("Go").IsEnabled||Btn("UnityReturn").IsEnabled||Check("Consent").IsEnabled||
            !Box("Extra").IsReadOnly||!Box("OutfitTags").IsReadOnly||C<Grid>("DropArea").AllowDrop)
            throw new Exception("busy editor controls");
        ShowLog();Report("busy test log");window.UpdateLayout();
        if(logWindow==null||!(logWindow.Content is TextBox)||!((TextBox)logWindow.Content).IsReadOnly||
            !((TextBox)logWindow.Content).Text.Contains("busy test log"))throw new Exception("busy log");
        logWindow.Close();
        Btn("History").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));WaitForHistory();
        var busyRows=C<ListBox>("List");busyRows.SelectedIndex=0;
        if(!busyRows.IsEnabled||!Box("Search").IsEnabled||!Btn("CloseList").IsEnabled||!Check("Gallery").IsEnabled||
            Btn("Restore").IsEnabled||Btn("StarRecord").IsEnabled||Btn("DeleteRecord").IsEnabled||
            C<TextBlock>("HistoryReadOnly").Visibility!=Visibility.Visible)throw new Exception("busy history controls");
        var beforeOpen=openHistoryPath;string busyViewed=null;openHistoryPath=path=>busyViewed=path;
        var busyRow=(ListBoxItem)busyRows.SelectedItem;
        OpenHistoryRow(busyRow);
        if(busyViewed!=Path.Combine((string)busyRow.Tag,"result.png"))throw new Exception("busy history image");
        openHistoryPath=beforeOpen;
        Restore();Btn("StarRecord").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        DeleteSelected(q=>{throw new Exception("busy delete confirmation");},d=>{throw new Exception("busy delete");});
        if(source!=busySource||result!=busyResult||project!=busyProject||current!=busyCurrent||
            File.ReadAllText(Path.Combine(project,"metadata.json"))!=originalMetadata)throw new Exception("busy history changed work");
        Box("Search").Text="no-such-avatar";
        if(busyRows.Items.Count!=0)throw new Exception("busy history search");
        Box("Search").Clear();busyRows.SelectedIndex=0;
        Btn("CloseList").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!C<Grid>("Editor").IsVisible||Btn("Go").IsEnabled)throw new Exception("busy history return");
        Btn("History").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));WaitForHistory();busyRows.SelectedIndex=0;
        busyReady.SetResult(true);
        var busyWait=new System.Windows.Threading.DispatcherFrame();
        var busyPoll=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
        busyPoll.Tick+=(o,e)=>{if(job==null){busyPoll.Stop();busyWait.Continue=false;}};
        busyPoll.Start();System.Windows.Threading.Dispatcher.PushFrame(busyWait);
        if(!Btn("Restore").IsEnabled||!Btn("StarRecord").IsEnabled||!Btn("DeleteRecord").IsEnabled||
            C<TextBlock>("HistoryReadOnly").Visibility!=Visibility.Collapsed)throw new Exception("busy history unlock");
        History();
        var rows=C<ListBox>("List");
        Box("Search").Text="no-such-avatar";
        if(rows.Items.Count!=0)throw new Exception("search");
        Box("Search").Text="カスタム";
        Check("Stars").IsChecked=true;
        if(rows.Items.Count!=1)throw new Exception("filter");
        rows.SelectedIndex=0;
        window.UpdateLayout();
        var waitFrame=new System.Windows.Threading.DispatcherFrame();
        var waitTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};
        waitTimer.Tick+=(o,e)=>{waitTimer.Stop();waitFrame.Continue=false;};
        waitTimer.Start();System.Windows.Threading.Dispatcher.PushFrame(waitFrame);
        var row=(ListBoxItem)rows.SelectedItem;
        if(row.ToolTip!=null)throw new Exception("history tooltip");
        var originalOpen=openHistoryPath;
        string openedDir=null;
        openHistoryPath=folderPath=>openedDir=folderPath;
        string otherDir=Directory.CreateDirectory(Path.Combine(Root,"other history")).FullName;
        string otherFile=Path.Combine(otherDir,"result.png");
        Save(new CroppedBitmap(Load(args[2]),new Int32Rect(0,0,93,71)),otherFile);
        var other=new ListBoxItem{Tag=otherDir,ContextMenu=row.ContextMenu};
        row.ContextMenu.PlacementTarget=other;
        ((MenuItem)row.ContextMenu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        if(openedDir!=otherFile||rows.SelectedItem!=row)throw new Exception("history image target");
        var previousWriter=writeClipboard;
        BitmapSource historyCopy=null;
        writeClipboard=data=>historyCopy=ReadImageData(data);
        var copyAction=(MenuItem)row.ContextMenu.Items[1];
        copyAction.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        if(historyCopy==null||historyCopy.PixelWidth!=93||historyCopy.PixelHeight!=71||rows.SelectedItem!=row)throw new Exception("history copy target");
        File.Delete(otherFile);
        historyCopy=null;
        copyAction.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        if(historyCopy!=null)throw new Exception("missing history copy");
        writeClipboard=previousWriter;
        openedDir=null;
        ((MenuItem)row.ContextMenu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        if(openedDir!=null)throw new Exception("missing result");
        ((MenuItem)row.ContextMenu.Items[2]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        if(openedDir!=otherDir||rows.SelectedItem!=row)throw new Exception("history context target");
        row.ContextMenu.ClearValue(ContextMenu.PlacementTargetProperty);
        openHistoryPath=originalOpen;
        if(((Image)row.Template.FindName("PreviewImage",row)).Source==null)throw new Exception("preview");
        var recordShot=new RenderTargetBitmap(696,525,57.6,57.6,System.Windows.Media.PixelFormats.Pbgra32);
        recordShot.Render(window);Save(recordShot,Path.Combine(Root,"records.png"));
        Check("Gallery").IsChecked=true;window.UpdateLayout();
        if(((StackPanel)row.Template.FindName("Details",row)).Visibility!=Visibility.Collapsed||rows.SelectedItem!=row)throw new Exception("gallery switch");
        Check("Gallery").IsChecked=false;window.UpdateLayout();
        Btn("StarRecord").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(rows.Items.Count!=0)throw new Exception("unstar");
        Btn("ClearSearch").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        rows.SelectedIndex=0;
        Btn("StarRecord").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        History();C<ListBox>("List").SelectedIndex=0;Restore();
        if(savedShot.Any(p=>SelectedShot()[p.Key]!=p.Value))throw new Exception("shot restore");
        if(Scope!=2||!Battle||IsTransparent!=true||face==null||Menu("Pose").SelectedIndex!=3||current.Usage.output_tokens!=498||!current.Accepted||Btn("Go").IsEnabled||result==null)throw new Exception("history");
        Box("Extra").Text="test";
        SavePreset("Profile");
        Write(LastSettings,Snapshot());
        Menu("Purpose").SelectedIndex=0;
        ApplyPreferences(json.Deserialize<Preferences>(File.ReadAllText(LastSettings)));
        if(!Battle||Menu("Pose").SelectedIndex!=3||Check("Consent").IsChecked==true||File.ReadAllText(LastSettings).Contains("test"))throw new Exception("last settings");
        Box("Extra").Clear();
        ApplyPreferences(json.Deserialize<Preferences>(File.ReadAllText(Path.Combine(PresetFolder,"preset-Profile.json"))));
        if(Box("Extra").Text!="test")throw new Exception("preset");
        Box("Extra").Clear();
        string metadata=Path.Combine(project,"metadata.json");
        var png=File.ReadAllBytes(Path.Combine(project,"result.png"));
        Box("OutfitTags").Text="Street, Cool";
        SaveHistoryTags();
        var retagged=json.Deserialize<Entry>(File.ReadAllText(metadata));
        if(retagged.Tags!="Street, Cool"||retagged.Usage.output_tokens!=498||!retagged.Accepted||
            !png.SequenceEqual(File.ReadAllBytes(Path.Combine(project,"result.png"))))throw new Exception("tag history");
        if(!C<TextBlock>("Usage").Text.Contains(50664.ToString("N0")))throw new Exception("usage display");
        Write(Path.Combine(project,"metadata.json"),new Entry{Style="カスタム",Ratio="4:3"});
        History();C<ListBox>("List").SelectedIndex=0;Restore();
        if(Scope!=0||Battle||IsTransparent==true||!ShotInstructions().Contains("90%・寄り")||face!=null||Menu("Pose").SelectedIndex!=0||!C<TextBlock>("Usage").Text.Contains("記録なし"))throw new Exception("legacy");
        History();C<ListBox>("List").SelectedIndex=0;
        string originalDir=project;
        DeleteSelected(q=>false,d=>{throw new Exception("cancel ignored");});
        if(!Directory.Exists(originalDir))throw new Exception("cancel delete");
        string extra=Path.Combine(originalDir,"unrelated.png");
        File.WriteAllText(extra,"test");
        bool rejected=false;
        try{DeleteSelected(q=>true,d=>{throw new Exception("unsafe");});}
        catch(Exception error){rejected=error.Message.Contains("履歴以外");}
        if(!rejected)throw new Exception("unexpected files");
        File.Move(extra,Path.Combine(Root,"other.png"));
        DeleteSelected(q=>true,d=>Directory.Move(d,Path.Combine(Root,"mockRecycle")));
        if(C<ListBox>("List").Items.Count!=0||project!=null||result!=null||!File.Exists(Path.Combine(Root,"mockRecycle","metadata.json")))throw new Exception("delete");
        TestManual(args);
        TestRepair();
        string id=Guid.NewGuid().ToString("N");
        string dir=Directory.CreateDirectory(Path.Combine(Root,"Bridge",id)).FullName;
        Write(Path.Combine(dir,"request.json"),new {avatar="試験"});
        foreach(string file in new[]{"source.png","face.png"})File.Copy(args[1],Path.Combine(dir,file));
        ConnectUnity(id);
        if(CanClean(new DirectoryInfo(dir),DateTime.UtcNow.AddDays(1)))throw new Exception("active cleanup");
        var old=Directory.CreateDirectory(Path.Combine(BridgeFolder,Guid.NewGuid().ToString("N")));
        foreach(string file in new[]{"source.png","request.json"})File.Copy(Path.Combine(dir,file),Path.Combine(old.FullName,file));
        if(!CanClean(new DirectoryInfo(old.FullName),DateTime.UtcNow.AddDays(1))||CanClean(new DirectoryInfo(old.FullName),DateTime.UtcNow.AddDays(-7)))throw new Exception("age");
        File.WriteAllText(Path.Combine(old.FullName,"unrelated.txt"),"test");
        if(CanClean(new DirectoryInfo(old.FullName),DateTime.UtcNow.AddDays(1)))throw new Exception("foreign file");
        window.Dispatcher.BeginInvoke(new Action(()=>{foreach(Window w in window.OwnedWindows.Cast<Window>().ToArray())w.Close();}));
        ManageSessions();
        Box("OutfitTags").Text="Street, Cool";
        SendUnity(true);
        if(File.Exists(Path.Combine(dir,"result.png"))||!File.ReadAllText(Path.Combine(dir,"ready.txt")).StartsWith("tags-")||
           File.ReadAllText(Path.Combine(dir,"tags.txt"))!="Street, Cool")throw new Exception("tags only");
        if(source==null||face==null||Box("Avatar").Text!="試験"||Check("Consent").IsChecked==true)throw new Exception("bridge input");
        Menu("Scope").SelectedIndex=2;
        StoreReference("試験A");
        SetFace(args[2]);
        Menu("Scope").SelectedIndex=0;
        StoreReference("試験B");
        Btn("OpenFaces").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));window.UpdateLayout();
        if(!C<ListBox>("SavedReferences").IsVisible)throw new Exception("library hidden");
        var gallery=new RenderTargetBitmap(1240,875,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        gallery.Render(window);Save(gallery,Path.Combine(Root,"faces.png"));
        ReloadLibrary();
        if(C<ListBox>("SavedReferences").Items.Count!=2||SelectedReference.Thumb==null)throw new Exception("face library");
        Check("Consent").IsChecked=true;
        UseSavedReference();
        if(!C<Grid>("Editor").IsVisible||Scope!=2||Check("Consent").IsChecked==true||face.PixelWidth!=source.PixelWidth)throw new Exception("saved face");
        C<ListBox>("SavedReferences").SelectedIndex=1;
        UseSavedReference();
        if(Scope!=0||face.PixelWidth!=512)throw new Exception("face B");
        File.Delete(SelectedReference.FilePath);
        ReloadLibrary();
        if(C<ListBox>("SavedReferences").Items.Count!=1||face==null)throw new Exception("remove saved face");
        var keptFace=face;
        SetLayoutReference(args[2]);
        Btn("OpenLayouts").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
        var samples=C<ListBox>("SavedReferences");
        if(!standardLayouts||samples.Items.Count<39||samples.Items.Cast<SavedReference>().Any(i=>i.Thumb==null)||Btn("DeleteReference").IsVisible)throw new Exception("standard layout list");
        var presetShot=new RenderTargetBitmap(744,525,57.6,57.6,System.Windows.Media.PixelFormats.Pbgra32);
        presetShot.Render(window);Save(presetShot,Path.Combine(Root,"presets.png"));
        var namesInOrder=samples.Items.Cast<SavedReference>().Select(i=>i.Name).ToArray();
        var pairs=namesInOrder.Where(s=>s.Contains("二面")).OrderBy(s=>s).ToArray();
        if(pairs.Length<8||!namesInOrder.Skip(namesInOrder.Length-pairs.Length).SequenceEqual(pairs))throw new Exception("paired layouts last");
        var countBefore=samples.Items.Count;
        Btn("MaleLayouts").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(samples.Items.Count<12||samples.Items.Cast<SavedReference>().Any(i=>!i.Name.StartsWith("M")))throw new Exception("male layouts");
        Btn("FemaleLayouts").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(samples.Items.Count<39||samples.Items.Cast<SavedReference>().Any(i=>i.Name.StartsWith("M")))throw new Exception("female layouts");
        Btn("AllLayouts").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(samples.Items.Count!=countBefore)throw new Exception("restore layouts");
        File.Copy(args[2],Path.Combine(PresetImages,"sample.png"));
        Btn("ReloadLayouts").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(samples.Items.Count!=countBefore||!File.Exists(Path.Combine(CustomPresets,"sample.png")))throw new Exception("reload layout");
        var expectedPreset=Load(SelectedReference.FilePath);
        Btn("UseReference").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(layoutImage==null||layoutImage.PixelWidth!=expectedPreset.PixelWidth||layoutImage.PixelHeight!=expectedPreset.PixelHeight||face!=keptFace)throw new Exception("preset apply");
        OpenLibrary(true);
        Btn("PersonalLayouts").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!layoutLibrary||SelectedReference==null||SelectedReference.Name!="sample"||!Btn("SaveReference").IsEnabled)throw new Exception("layout library isolation");
        StoreReference("試験A");
        StoreReference("試験B");
        string layoutPath=SelectedReference.FilePath;
        if(Path.GetDirectoryName(layoutPath)!=CustomPresets)throw new Exception("custom storage");
        Btn("CloseLibrary").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        SetLayoutReference(null);
        Check("LockFace").IsChecked=true;
        Check("Consent").IsChecked=true;
        OpenLibrary(true);SwitchLayouts(false);window.UpdateLayout();
        if(!Btn("UseReference").IsEnabled||Btn("SaveReference").IsEnabled||SelectedReference.Thumb==null)throw new Exception("layout selection");
        Btn("UseReference").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(layoutImage==null||face!=keptFace||Check("Consent").IsChecked==true)throw new Exception("layout apply");
        File.Delete(layoutPath);
        var originalLayout=layoutImage;
        OpenLibrary(true);
        Btn("CreateSketch").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        SetSketchImage(false,Load(args[2]));
        if(Btn("RunSketch").IsEnabled||!C<DockPanel>("Sketch").IsVisible)throw new Exception("sketch consent");
        Check("SketchConsent").IsChecked=true;
        Menu("SketchBody").SelectedIndex=2;
        if(!Btn("RunSketch").IsEnabled||!SketchPrompt(2).Contains("男性型"))throw new Exception("sketch body");
        SetSketchImage(true,Load(args[2]));
        Box("SketchName").Text="テスト素体";
        Btn("SaveSketch").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(standardLayouts||SelectedReference.Name!="テスト素体"||layoutImage!=originalLayout||!File.Exists(SelectedReference.FilePath))throw new Exception("sketch save");
        File.Delete(SelectedReference.FilePath);OpenLibrary(false);
        if(C<ListBox>("SavedReferences").Items.Count!=1||Btn("UseReference").IsEnabled)throw new Exception("face isolation");
        Show("Editor");Check("LockFace").IsChecked=false;SetLayoutReference(null);
        C<Image>("Result").Source=Load(args[2]);
        string suggested=SuggestedTags("TAGS: Gothic, gothic, Lolita, Street, Dress, unknown, Black, White",ReadTags());
        if(suggested!="Gothic, Dress, Black")throw new Exception("tag filter "+suggested);
        string initialDictionary=File.ReadAllText(DictionaryFile());
        var oldGroups=ReadTags();
        oldGroups.First(g=>g.category=="ボトムス").tags=new[]{"Skirt","Pants","Shorts","Jeans","Hakama","Leggings"};
        Write(DictionaryFile(),oldGroups);
        var upgraded=ReadTags();
        if(Directory.GetFiles(Root,"tags.json.*.bak").Length!=1||!TagPrompt(upgraded).Contains("太もも丈"))throw new Exception("bottom upgrade");
        foreach(var item in LengthTags){
            if(SuggestedTags("TAGS: "+item.Value+", "+item.Key.ToLowerInvariant(),upgraded)!=item.Key)throw new Exception("length "+item.Key);
        }
        if(SuggestedTags("TAGS: Shorts, Short Pants, Pants",upgraded)!="ShortPants"||
           SuggestedTags("TAGS: mini_skirt, LongSkirt",upgraded)!="MiniSkirt")throw new Exception("length aliases");
        File.WriteAllText(DictionaryFile(),initialDictionary.Replace("Gothic","Example Style"));
        if(SuggestedTags("TAGS: Gothic, Example Style",ReadTags())!="Example Style")throw new Exception("dictionary reload");
        File.WriteAllText(DictionaryFile(),initialDictionary);
        if(SuggestedTags("TAGS: Winter, Ribbon, School, Gothic, Cute, Cool, Uniform, Blazer, Shirt, Skirt, Jeans, Black",ReadTags())!="School, Uniform, Blazer, Skirt, Black, Ribbon")throw new Exception("tag limit");
        if(SuggestedTags("TAGS: Cute, Cool, Street, Hoodie, Black, Pants, Chain",ReadTags())!="Street, Hoodie, Pants, Black, Chain")throw new Exception("five tags");
        if(SuggestedTags("TAGS: Cute, Kimono, Red",ReadTags())!="Kimono, Red")throw new Exception("short tags");
        Write(DictionaryFile(),new[]{
            new TagGroup{category="雰囲気",max=2,tags=new[]{"Cool"}},
            new TagGroup{category="衣装",max=2,tags=new[]{"Uniform","Shirt","Custom Outfit"}},
            new TagGroup{category="ボトムス",max=2,tags=new[]{"Pants","Shorts"}}
        });
        var migrated=ReadTags();
        if(SuggestedTags("TAGS: Cool, Custom Outfit, Shirt, Pants, Shorts",migrated)!="Custom Outfit, Shirt, Pants"||
           !File.ReadAllText(DictionaryFile()).Contains("トップス")||Directory.GetFiles(Root,"tags.json.*.bak").Length!=2)
            throw new Exception("dictionary migration");
        File.WriteAllText(DictionaryFile(),initialDictionary);
        Box("OutfitTags").Text="TAGS: "+suggested;
        ReturnToUnity();
        if(File.ReadAllText(Path.Combine(dir,"tags.txt"))!=suggested)throw new Exception("tag transfer");
        if(Load(Path.Combine(dir,"result.png")).PixelWidth!=512)throw new Exception("bridge output");
        var beforeTags=File.ReadAllBytes(Path.Combine(dir,"result.png"));
        SendUnity(true);
        if(!beforeTags.SequenceEqual(File.ReadAllBytes(Path.Combine(dir,"result.png"))))throw new Exception("image replaced");
        string first=pendingReceipt;
        File.WriteAllText(Path.Combine(dir,"received.txt"),first);
        CheckReceipt();
        if(pendingReceipt!=null)throw new Exception("receipt");
        Box("OutfitTags").Text="Pink";
        C<Image>("Result").Source=new CroppedBitmap(Load(args[2]),new Int32Rect(0,0,128,128));
        ReturnToUnity();
        CheckReceipt();
        if(pendingReceipt==null||pendingReceipt==first||File.ReadAllText(Path.Combine(dir,"tags.txt"))!="Pink"||
           Load(Path.Combine(dir,"result.png")).PixelWidth!=128||Btn("UnityReturn").Visibility!=Visibility.Visible)throw new Exception("resend");
        File.Delete(Path.Combine(dir,"studio.ok"));
        ForwardUnity(inbox,id);
        ReceiveUnity(inbox);
        if(!File.Exists(Path.Combine(dir,"studio.ok"))||Box("OutfitTags").Text!="Pink")throw new Exception("reconnect");
        string next=Guid.NewGuid().ToString("N");
        string second=Directory.CreateDirectory(Path.Combine(Root,"Bridge",next)).FullName;
        Write(Path.Combine(second,"request.json"),new {avatar="再撮影"});
        string sheetPath=Path.Combine(second,"source.png");
        Save(new CroppedBitmap(Load(args[1]),new Int32Rect(0,100,510,170)),sheetPath);
        var child=new System.Diagnostics.ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--unity "+next){UseShellExecute=false};
        child.EnvironmentVariables["STUDIO_TEST_ROOT"]=Root;
        using(var process=System.Diagnostics.Process.Start(child)){
            if(!process.WaitForExit(8000)){process.Kill();throw new Exception("second window");}
            if(process.ExitCode!=0)throw new Exception("forward");
        }
        ReceiveUnity(inbox);
        window.UpdateLayout();
        if(!C<Grid>("Views").IsVisible||!CaptureEntry().BridgeSheet)throw new Exception("bridge preview");
        var split=new RenderTargetBitmap(1240,875,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        split.Render(window);Save(split,Path.Combine(Root,"split.png"));
        Btn("ViewLeft").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(((CroppedBitmap)C<Image>("PhotoMain").Source).SourceRect.X!=170||source.PixelWidth!=510)throw new Exception("side");
        Btn("ViewRight").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(C<TextBlock>("LabelMain").Text!="背面"||((CroppedBitmap)C<Image>("PhotoMain").Source).SourceRect.X!=340)throw new Exception("back");
        Open(sheetPath);
        if(bridgeSheet||C<Image>("SourceImage").Source!=source||C<Grid>("Views").IsVisible)throw new Exception("manual sheet");
        if(unityDir!=second||face!=null||Box("Avatar").Text!="再撮影"||window.Title.Contains("試験"))throw new Exception("reuse");
        TestLargeHistory();
        window.Close();
        Console.WriteLine("PASS "+Root+" END");
    }
    void TestLargeHistory(){
        opt.HistoryFolder=Directory.CreateDirectory(Path.Combine(Root,"many")).FullName;
        string changed=null;
        for(int i=0;i<1000;i++){
            var dir=Directory.CreateDirectory(Path.Combine(Projects,Guid.NewGuid().ToString("N"))).FullName;
            File.WriteAllText(Path.Combine(dir,"metadata.json"),json.Serialize(new Entry{Avatar="Sample"+i,Accepted=i%10==0}));
            if(i==1)changed=dir;
        }
        var list=C<ListBox>("List");
        Check("Stars").IsChecked=false;
        Box("Search").Clear();
        Check("Gallery").IsChecked=true;
        OpenRecords();
        Show("Editor");
        OpenRecords();
        Box("Search").Text="Sample99";
        WaitForHistory();
        if(list.Items.Count!=11)throw new Exception("progressive search "+list.Items.Count);
        Box("Search").Clear();window.UpdateLayout();
        if(list.Items.Count!=1000)throw new Exception("large history");
        window.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        int loaded=list.Items.Cast<ListBoxItem>().Count(x=>x.IsLoaded);
        if(loaded==0||loaded>100)throw new Exception("gallery realization "+loaded);
        var last=(ListBoxItem)list.Items[999];
        list.ScrollIntoView(last);window.UpdateLayout();
        window.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        if(!last.IsLoaded)throw new Exception("gallery scroll "+list.Items.IndexOf(list.Items.Cast<ListBoxItem>().First(x=>x.IsLoaded)));
        Check("Stars").IsChecked=true;window.UpdateLayout();
        if(list.Items.Count!=100)throw new Exception("large stars");
        var unchanged=historyCache[(string)((ListBoxItem)list.Items[0]).Tag];
        var previous=historyCache[changed];
        File.WriteAllText(Path.Combine(changed,"metadata.json"),json.Serialize(new Entry{Avatar="Updated item",Accepted=true}));
        OpenRecords();WaitForHistory();
        if(list.Items.Count!=101||historyCache[changed]==previous||!historyCache.ContainsValue(unchanged))throw new Exception("history cache refresh");
        string file=Path.Combine(Root,"thumb-test.png");
        Save(result??source,file);
        ReadThumb(file);
        if(!File.Exists(ThumbPath(file)))throw new Exception("thumb cache");
        File.WriteAllText(ThumbPath(file),"invalid");
        File.SetLastWriteTimeUtc(ThumbPath(file),File.GetLastWriteTimeUtc(file));
        if(ReadThumb(file).PixelWidth!=224)throw new Exception("thumb recovery");
        Console.WriteLine("1000 records, loaded tiles "+loaded);
    }
    void TestRepair(){
        var prior=project;
        var old=RepairPixels(result);
        int w=result.PixelWidth,h=result.PixelHeight;
        var test=new RepairDialog(this,prior,current);
        var view=test.dialog;
        view.Show();view.UpdateLayout();
        var ink=(System.Windows.Controls.InkCanvas)view.FindName("Paint");
        if(((Button)view.FindName("Generate")).IsEnabled)throw new Exception("repair consent");
        bool emptyRejected=false;
        try{RepairMask(ink.Strokes,w,h);}catch(Exception ex){emptyRejected=ex.Message.Contains("ブラシ");}
        if(!emptyRejected)throw new Exception("empty repair");
        var pts=new System.Windows.Input.StylusPointCollection();
        pts.Add(new System.Windows.Input.StylusPoint(50,50));
        pts.Add(new System.Windows.Input.StylusPoint(120,50));
        ink.Strokes.Add(new System.Windows.Ink.Stroke(pts,ink.DefaultDrawingAttributes));
        var mask=RepairMask(ink.Strokes,w,h);
        foreach(string key in new[]{"Clear","Undo","Erase","Brush","Compare","Compare"})
            ((Button)view.FindName(key)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(ink.Strokes.Count!=1||!ink.IsVisible)throw new Exception("mask undo");
        var patch=BitmapSource.Create(w,h,96,96,System.Windows.Media.PixelFormats.Bgra32,null,new byte[w*h*4],w*4);
        var snap=new RenderTargetBitmap(742,546,67.2,67.2,System.Windows.Media.PixelFormats.Pbgra32);
        snap.Render(view);Save(snap,Path.Combine(Root,"repair-screen.png"));
        ((ComboBox)view.FindName("Kind")).SelectedIndex=2;
        test.Review(patch,mask);
        view.UpdateLayout();
        var right=(Image)view.FindName("Photo");
        var divider=(Slider)view.FindName("Divider");
        var keep=(CheckBox)view.FindName("KeepOutside");
        if(right.Source!=patch||right.Clip.Bounds.Left!=w/2||keep.IsChecked==true)throw new Exception("initial split");
        var comparison=new RenderTargetBitmap(848,624,76.8,76.8,System.Windows.Media.PixelFormats.Pbgra32);
        comparison.Render(view);Save(comparison,Path.Combine(Root,"compare-screen.png"));
        foreach(string name in new[]{"Before","After","Split"}){
            ((Button)view.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(divider.Value!=(name=="Before"?1:name=="After"?0:.5))throw new Exception("comparison mode");
        }
        divider.Value=.25;
        keep.IsChecked=true;
        if(right.Source==patch||right.Clip.Bounds.Left!=w/4)throw new Exception("compare composite");
        ((Button)view.FindName("Save")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var pixels=RepairPixels(Load(Path.Combine(project,"result.png")));
        if(project==prior||current.Accepted||current.Repair==null||!current.Prompt.Contains("3枚目")||face==null||layoutImage==null||
           !old.SequenceEqual(RepairPixels(Load(Path.Combine(prior,"result.png"))))||pixels[(50*w+75)*4+3]!=0)
            throw new Exception("repair commit");
        byte[] values=new byte[w*h];mask.CopyPixels(values,w,0);
        for(int i=0;i<pixels.Length;i++)if(values[i/4]==0&&pixels[i]!=old[i])throw new Exception("outside repair");
        Menu("Mode").SelectedIndex=1;
        var repeat=new RepairDialog(this,project,current);
        var manual=repeat.dialog;
        manual.Show();manual.UpdateLayout();
        var consent=(CheckBox)manual.FindName("Consent");
        consent.IsChecked=true;
        if(!((Button)manual.FindName("Paste")).IsVisible||((Button)manual.FindName("Generate")).IsVisible)
            throw new Exception("manual repair");
        ((ComboBox)manual.FindName("Kind")).SelectedIndex=4;
        if(consent.IsChecked==true||((Button)manual.FindName("Reference")).IsEnabled)
            throw new Exception("reference consent");
        consent.IsChecked=true;
        var firstRepair=project;
        repeat.Review(patch,mask);
        ((Button)manual.FindName("Save")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(project==firstRepair||current.Accepted||!RepairPixels(patch).SequenceEqual(RepairPixels(Load(Path.Combine(project,"result.png")))))
            throw new Exception("full repair output");
        Menu("Mode").SelectedIndex=0;
    }
#endif
}
