using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Reflection;
using Microsoft.Win32;

partial class Studio {
    BitmapSource[] pairRefs;
    int pairIndex;
    string pairNote="",pairFolder;
    BitmapSource pairOutput;
    static string[] PairNames(){
        return Assembly.GetExecutingAssembly().GetManifestResourceNames().Where(n=>n.StartsWith("P")&&n.EndsWith(".png")&&n.Length>3&&Char.IsDigit(n[1])).OrderBy(n=>n).ToArray();
    }
    static BitmapSource PairPose(string name){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){
            // Detach pixels from the UI-owned decoder before worker-thread scaling and encoding.
            var b=new WriteableBitmap(BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad));
            b.Freeze();return b;
        }
    }
    static BitmapSource MirrorPose(BitmapSource pose){
        var flip=new TransformedBitmap(pose,new System.Windows.Media.ScaleTransform(-1,1));
        var image=new WriteableBitmap(flip);image.Freeze();return image;
    }
    static string PairText(BitmapSource[] refs,BitmapSource pose,string note){
        int next=4;
        return "添付資料からVRChatアバター2人を同じ空間に描いた画像を1枚生成してください。自然な表情、統一した光源と白背景。文字やラベルは不要。\n"+
        "1枚目はA（青の役）、2枚目はB（赤の役）の外見資料。各画像が多面図でも各人を一度だけ描く。顔立ち、瞳、髪、耳、体格、衣装と配色、装飾、尻尾、爪は各自の資料に忠実に描き分け、相手の特徴を移さない。見えない部分は同じ人物のデザインから自然に補う。\n"+
        "3枚目は構図専用。青をA、赤をBに置き換え、識別色や補助線を転写しない。頭の位置と向き、身長差、手指の所属、接触位置、腕の前後関係、隠れる範囲、カメラ角度と画角を維持。重なりを避けるために離さない。耳や髪飾りの余白を確保。"+
        (pose.PixelHeight>pose.PixelWidth?"縦長2:3、足先まで全身。":"横長4:3。")+
        (refs[2]!=null?"\n"+next+++"枚目はAだけの顔資料。":"")+
        (refs[3]!=null?"\n"+next+"枚目はBだけの顔資料。":"")+
        (string.IsNullOrWhiteSpace(note)?"":"\n追加指示："+note);
    }
    static string[] ExportPair(string dir,BitmapSource[] refs,BitmapSource pose,string prompt){
        Directory.CreateDirectory(dir);
        var imgs=new[]{refs[0],refs[1],pose,refs[2],refs[3]};
        string[] labels={"A","B","pose","face-A","face-B"};
        var names=new System.Collections.Generic.List<string>();
        for(int i=0;i<imgs.Length;i++){
            if(imgs[i]==null)continue;
            string name=(names.Count+1)+"-"+labels[i]+".png";
            UploadCopy(imgs[i],Path.Combine(dir,name),i<2?MainUploadLimit:i==2?LayoutUploadLimit:FaceUploadLimit);
            names.Add(name);
        }
        File.WriteAllText(Path.Combine(dir,"prompt.txt"),prompt);
        return names.ToArray();
    }
    class PairState {
        public string Pose,Note,LastFolder;
        public bool ViewingResult,Mirror,BridgeSheet;
        public int FaceScope;
        public string Background,Height,Art;
        public string[] Choices,AvatarNames;
    }
    static string PairFile(string dir,int i){
        return Path.Combine(dir,new[]{"1-A.png","2-B.png","4-face-A.png",File.Exists(Path.Combine(dir,"4-face-B.png"))?"4-face-B.png":"5-face-B.png"}[i]);
    }
    static PairState ReadPair(string dir,out BitmapSource[] images){
        var meta=Path.Combine(dir,"pair.json");
        PairState state;
        if(File.Exists(meta))state=json.Deserialize<PairState>(File.ReadAllText(meta));
        else{
            var saved=File.ReadAllText(Path.Combine(dir,"prompt.txt"));
            int mark=saved.IndexOf("追加指示：",StringComparison.Ordinal);
            state=new PairState{Pose=Path.GetFileName(dir).Split('-')[2],Note=mark<0?"":saved.Substring(mark+5)};
        }
        images=new BitmapSource[4];
        for(int i=0;i<4;i++){
            var path=PairFile(dir,i);
            if(File.Exists(path))images[i]=Load(path);
        }
        return state;
    }
    static void SavePairDraft(string dir,PairState state,BitmapSource[] images){
        string staging=dir+"-"+Guid.NewGuid().ToString("N").Substring(0,10);
        Directory.CreateDirectory(staging);
        for(int i=0;i<4;i++)if(images[i]!=null)Save(images[i],PairFile(staging,i));
        File.WriteAllText(Path.Combine(staging,"pair.json"),json.Serialize(state));
        string old=staging+"-old";
        if(Directory.Exists(dir))Directory.Move(dir,old);
        try{Directory.Move(staging,dir);}
        catch{if(Directory.Exists(old))Directory.Move(old,dir);throw;}
        if(Directory.Exists(old)){
            foreach(string file in new[]{"1-A.png","2-B.png","4-face-A.png","5-face-B.png","pair.json"})File.Delete(Path.Combine(old,file));
            if(!Directory.EnumerateFileSystemEntries(old).Any())Directory.Delete(old);
        }
    }
    static Button PairMenu(string title,params Tuple<string,Action>[] items){
        var button=new Button{Content=title+" ▾",Margin=new Thickness(3),Padding=new Thickness(8,5,8,5)};
        var menu=new ContextMenu{PlacementTarget=button,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
        foreach(var item in items){
            var entry=new MenuItem{Header=item.Item1};
            entry.Click+=(s,e)=>{try{item.Item2();}catch(Exception ex){MessageBox.Show(Window.GetWindow(button),ex.Message);}};
            menu.Items.Add(entry);
        }
        button.Click+=(s,e)=>menu.IsOpen=true;
        return button;
    }
    static Tuple<string,Action> PairCommand(string label,Action work){return Tuple.Create(label,work);}
    static void StorePairSet(string dir,BitmapSource[] images,PairState state){
        if(Directory.Exists(dir))throw new Exception("登録済みの名前です。別の名前を指定してください。");
        SavePairDraft(dir,state,images);
    }
    static string PairSetPath(string folder,string label){
        label=label.Trim();
        if(label==""||label.Length>48||label.IndexOfAny(Path.GetInvalidFileNameChars())>=0||label.EndsWith("."))throw new Exception("名前は48文字以内で、ファイル名に使用できる文字を指定してください。");
        return Path.Combine(folder,"set_"+label);
    }
    static string AvatarLibraryFolder {get{return Path.Combine(Root,"PairAvatars");}}
    static void RegisterAvatar(string name,BitmapSource main,BitmapSource portrait,bool sheet,int scope){
        if(main==null)throw new Exception("外見資料を選んでください。");
        StorePairSet(PairSetPath(AvatarLibraryFolder,name),new[]{main,null,portrait,null},
            new PairState{BridgeSheet=sheet,FaceScope=portrait==null?0:scope});
    }
    void RestoreSoloAvatar(string dir){
        if(job!=null)return;
        BitmapSource[] images;
        var info=ReadPair(dir,out images);
        if(images[0]==null)throw new Exception("外見資料が見つかりません。");
        Check("Consent").IsChecked=false;
        Check("LockFace").IsChecked=false;
        var pose=layoutImage;
        SetSource(images[0],info.BridgeSheet);
        layoutImage=pose;
        face=images[2];
        Menu("Scope").SelectedIndex=face!=null&&info.FaceScope>=0&&info.FaceScope<scopes.Length?info.FaceScope:0;
        Box("Avatar").Text=Path.GetFileName(dir).Substring(4);
        ResetResult();
        Report("アバターを読み込みました。資料と送信先をご確認ください。");
    }
    void SetupAvatarLibrary(){
        C<ContentControl>("AvatarLibrary").Content=PairMenu("アバター",
            PairCommand("アバターを呼び出す",()=>{
                if(job!=null)return;
                string dir=PickPairSet(window,AvatarLibraryFolder,"アバターを選択",false);
                if(dir==null)return;
                if(unityDir!=null&&MessageBox.Show(window,"Unity の送信先は「"+unityAvatar+"」のままです。資料を切り替えますか？","アバター選択",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                RestoreSoloAvatar(dir);
            }),
            PairCommand("現在のアバターを登録",()=>{
                if(job!=null)return;
                if(source==null)throw new Exception("先に参照画像を選択してください。");
                string name=Microsoft.VisualBasic.Interaction.InputBox("参照画像と顔アップをソロ・ペア共通で保存します。","アバター名",Box("Avatar").Text);
                if(name=="")return;
                RegisterAvatar(name,source,face,bridgeSheet,Scope);
                Report("アバターを登録しました。ペアの「資料」からも選べます。");
            }));
    }
    static string PickPairSet(Window owner,string path,string title,bool faces){
        if(!Directory.Exists(path))throw new Exception("登録された資料がありません。");
        var list=new ListBox{Background=owner.Background,Foreground=owner.Foreground};
        var paths=faces?Directory.GetFiles(path,"?_*.png"):Directory.GetDirectories(path,"set_*");
        foreach(string file in paths.OrderBy(p=>p)){
            var image=faces?file:PairFile(file,0);
            if(!File.Exists(image))continue;
            var row=new ListBoxItem{Tag=file,Foreground=owner.Foreground};
            var box=new StackPanel{Orientation=Orientation.Horizontal};
            foreach(string photo in faces?new[]{image}:new[]{image,PairFile(file,1)}){
                if(!File.Exists(photo))continue;
                var thumb=new Image{Width=90,Height=86,Margin=new Thickness(4)};
                row.Loaded+=(o,e)=>LoadStudioThumbnail(row,thumb,photo);
                row.Unloaded+=(o,e)=>thumb.Source=null;
                box.Children.Add(thumb);
            }
            box.Children.Add(new TextBlock{Text=faces?Path.GetFileNameWithoutExtension(file).Substring(2):Path.GetFileName(file).Substring(4),Margin=new Thickness(12,0,0,0),VerticalAlignment=VerticalAlignment.Center});
            row.Content=box;list.Items.Add(row);
        }
        if(list.Items.Count==0)throw new Exception("登録された資料がありません。");
        var dlg=new Window{Owner=owner,Width=540,Height=480,Background=owner.Background,Title=title,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        dlg.Resources.MergedDictionaries.Add(owner.Resources);
        var panel=new DockPanel{Margin=new Thickness(10)};
        var use=new Button{Content="選択した資料を読み込む"};
        DockPanel.SetDock(use,Dock.Bottom);panel.Children.Add(use);panel.Children.Add(list);dlg.Content=panel;
        use.Click+=(o,e)=>dlg.DialogResult=true;
        list.MouseDoubleClick+=(o,e)=>dlg.DialogResult=true;
        list.SelectedIndex=0;
        return dlg.ShowDialog()==true&&list.SelectedItem!=null?(string)((ListBoxItem)list.SelectedItem).Tag:null;
    }
    static string SavePairRevision(string parent,BitmapSource output,string correction,bool manual=true,TokenCount usage=null){
        string code=Path.GetFileName(parent).Split('-')[2];
        string dest=Path.Combine(Path.GetDirectoryName(parent),DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+code+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
        string stage=dest+".writing";
        Directory.CreateDirectory(stage);
        foreach(string name in new[]{"1-A.png","2-B.png","3-pose.png","4-face-A.png","4-face-B.png","5-face-B.png","pair.json","prompt.txt"}){
            string path=Path.Combine(parent,name);
            if(File.Exists(path))File.Copy(path,Path.Combine(stage,name));
        }
        Save(output,Path.Combine(stage,"result.png"));
        var info=PairDetails(parent);
        info.Accepted=false;info.Usage=usage;info.Engine=manual?"ChatGPT / 手動":"Codex CLI";
        File.WriteAllText(Path.Combine(stage,"history.json"),json.Serialize(info));
        File.WriteAllText(Path.Combine(stage,"repair.txt"),correction);
        Directory.Move(stage,dest);
        return dest;
    }
    static BitmapSource[] PairCrops(BitmapSource image,int side,int x,int y){
        return new[]{new CroppedBitmap(image,new Int32Rect(x,y,side,side)),new CroppedBitmap(image,new Int32Rect(x+side,y,side,side))};
    }
    static void SplitPair(Window owner,BitmapSource image,string folder){
        int width=image.PixelWidth,h=image.PixelHeight,max=Math.Min(width/2,h);
        if(max<1)throw new Exception("画像の幅が足りません。");
        var dlg=new Window{Title="ペアアイコン   /   左右を正方形で切り出し",Owner=owner,Width=650,Height=570,Background=owner.Background,Foreground=owner.Foreground,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        dlg.Resources.MergedDictionaries.Add(owner.Resources);
        var panel=new StackPanel{Margin=new Thickness(16)};dlg.Content=panel;
        var views=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
        var left=new Image{Width=284,Height=284,Margin=new Thickness(4)};
        var right=new Image{Width=284,Height=284,Margin=new Thickness(4)};
        views.Children.Add(left);views.Children.Add(right);panel.Children.Add(views);
        Func<string,double,Slider> slider=(label,value)=>{
            panel.Children.Add(new TextBlock{Text=label});
            var s=new Slider{Maximum=1,Value=value,Margin=new Thickness(0,4,0,6)};
            panel.Children.Add(s);return s;
        };
        var size=slider("切り出しサイズ",1);
        var horizontal=slider("左右位置",0.5);
        var vertical=slider("上下位置",0.15);
        var save=new Button{Margin=new Thickness(2,8,2,0)};
        panel.Children.Add(save);
        Action update=()=>{
            int side=Math.Max(1,(int)(max*(0.4+0.6*size.Value)));
            var parts=PairCrops(image,side,(int)((width-2*side)*horizontal.Value),(int)((h-side)*vertical.Value));
            left.Source=parts[0];right.Source=parts[1];
            save.Content="左右のPNGを保存   "+side+" × "+side+" px";
        };
        foreach(var sliderItem in new[]{size,horizontal,vertical})sliderItem.ValueChanged+=(o,e)=>update();
        save.Click+=(o,e)=>{
            try{
                string dest=Directory.CreateDirectory(Path.Combine(folder,"icons-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"))).FullName;
                Save((BitmapSource)left.Source,Path.Combine(dest,"left.png"));
                Save((BitmapSource)right.Source,Path.Combine(dest,"right.png"));
                System.Diagnostics.Process.Start(dest);dlg.Close();
            }catch(Exception ex){MessageBox.Show(dlg,ex.Message);}
        };
        update();dlg.ShowDialog();
    }
    void OpenPair(){
        if(job!=null){Report("生成終了後にペアを開いてください。");return;}
        var avatarNames=new[]{pairRefs==null&&source!=null?Box("Avatar").Text:"",""};
        if(pairRefs==null)pairRefs=new[]{source,null,face,null};
        var names=PairNames();
        var poses=names.Select(PairPose).ToArray();
        var w=new Window{Title="ペア制作   /   Avatar Thumbnail Studio",Owner=window,Width=Math.Min(1130,SystemParameters.WorkArea.Width),Height=Math.Min(840,SystemParameters.WorkArea.Height),MinWidth=940,MinHeight=680,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=window.Background,Foreground=window.Foreground,FontFamily=window.FontFamily,FontSize=14};
        w.Resources.MergedDictionaries.Add(window.Resources);
        var root=new DockPanel{Margin=new Thickness(18)};
        w.Content=root;
        Action<UIElement,Dock> add=(v,d)=>{DockPanel.SetDock(v,d);root.Children.Add(v);};
        var status=new TextBlock{Text="画像枠をクリック・ドロップで追加。右クリックで貼り付け・クリア。",TextWrapping=TextWrapping.Wrap,MaxHeight=44};
        Action<Action> safe=f=>{try{f();}catch(Exception ex){status.Text=ex.Message;}};
        Func<string,Action,Button> button=(t,f)=>{
            var b=new Button{Content=t,Padding=new Thickness(10,7,10,7),Margin=new Thickness(3)};
            b.Click+=(o,e)=>safe(f);return b;
        };
        var head=new DockPanel();
        add(head,Dock.Top);
        var back=button("← ソロに戻る",w.Close);
        head.Children.Add(back);
        Action displayImported=null;
        var settings=new ComboBox[4];
        var choose=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};
        DockPanel.SetDock(choose,Dock.Right);head.Children.Add(choose);
        var history=new Button{Content="ペア履歴",Margin=new Thickness(3)};
        var keep=new CheckBox{Content="次回も資料を復元",Foreground=w.Foreground,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8),IsChecked=true};
        choose.Children.Add(button("結果を取り込む",()=>{
            if(pairFolder==null||!Directory.Exists(pairFolder))throw new Exception("先に添付一式を作成するか、対象のペア履歴を開いてください。");
            var dest=Path.Combine(pairFolder,"result.png");
            if(File.Exists(dest))throw new Exception("この履歴にはすでに結果があります。");
            var dlg=new OpenFileDialog{Title="結果を追加   /   "+Path.GetFileName(pairFolder),Filter="PNG / JPEG|*.png;*.jpg;*.jpeg"};
            if(dlg.ShowDialog(w)==true){
                var imported=Load(dlg.FileName);
                Save(imported,dest);pairOutput=imported;displayImported();status.Text="ペア履歴に結果を保存しました。";
            }
        }));
        choose.Children.Add(keep);choose.Children.Add(history);
        head.Children.Add(new TextBlock{Text="   ペア制作    /    "+(Manual?"手動生成":"Codex 自動生成"),FontSize=19});
        var bottom=new DockPanel();
        add(bottom,Dock.Bottom);
        var actions=new WrapPanel();
        DockPanel.SetDock(actions,Dock.Right);bottom.Children.Add(actions);bottom.Children.Add(status);
        var consent=new CheckBox{Content="二人の資料の利用許可を確認し、外部AIへの送信に同意します",Foreground=w.Foreground,Margin=new Thickness(4,10,0,10)};
        add(consent,Dock.Bottom);
        var note=new TextBox{Text=pairNote,MaxHeight=62,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        add(note,Dock.Bottom);
        var bar=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(3,2,0,4)};
        add(bar,Dock.Bottom);
        Func<string,string[],int,ComboBox> choiceBox=(label,items,width)=>{
            bar.Children.Add(new TextBlock{Text=label,Margin=new Thickness(6,0,6,0)});
            var combo=new ComboBox{ItemsSource=items,SelectedIndex=0,Width=width,Padding=new Thickness(4)};
            bar.Children.Add(combo);return combo;
        };
        bar.Children.Add(new TextBlock{Text="画風",VerticalAlignment=VerticalAlignment.Center});
        var art=new Button{Content=AnimeArt,Width=150,Padding=new Thickness(3,5,3,5),Margin=new Thickness(5,0,0,0),ToolTip="サンプルから選択"};
        art.Click+=(o,e)=>safe(()=>art.Content=ChooseArt(w,(string)art.Content));
        bar.Children.Add(art);
        var bg=choiceBox("背景",new[]{"白背景"}.Concat(Menu("StyleList").Items.Cast<string>()).ToArray(),166);
        var height=choiceBox("身長差",new[]{"構図優先","同じ身長","Aが少し高い","Bが少し高い","Aがかなり高い","Bがかなり高い"},134);
        var mirror=new CheckBox{Content="左右反転",Foreground=w.Foreground,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(12,0,4,0)};
        bar.Children.Add(mirror);
        bar.Children.Add(new TextBlock{Text="  ↓ 追加指示（任意）"});
        var flipped=new BitmapSource[names.Length];
        Func<BitmapSource> selectedPose=()=>mirror.IsChecked!=true?poses[pairIndex]:
            (flipped[pairIndex]??(flipped[pairIndex]=MirrorPose(poses[pairIndex])));
        var gallery=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=names.Length,Height=86};
        add(gallery,Dock.Bottom);
        var center=new DockPanel();
        var preview=new Image{Margin=new Thickness(8)};
        var title=new TextBlock{HorizontalAlignment=HorizontalAlignment.Center,FontSize=16};
        var controls=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center};
        DockPanel.SetDock(controls,Dock.Bottom);center.Children.Add(controls);
        DockPanel.SetDock(title,Dock.Top);center.Children.Add(title);
        center.Children.Add(preview);
        var pics=new Image[4];
        var slots=new Button[4];
        var captions=new TextBlock[4];
        var tiles=new Button[names.Length];
        Action refresh=()=>{
            for(int i=0;i<4;i++){
                pics[i].Source=pairRefs[i];
                bool empty=pairRefs[i]==null;
                captions[i].Text=i<2?(empty?"＋ 外見資料を追加":"外見資料"):(empty?"＋ 顔アップ（任意）":"顔アップ");
                if(i>=2)slots[i].Height=pairRefs[2]==null&&pairRefs[3]==null?36:74;
            }
            for(int i=0;i<tiles.Length;i++)tiles[i].Background=i==pairIndex?System.Windows.Media.Brushes.Teal:Btn("History").Background;
            preview.Source=selectedPose();
            title.Text=Path.GetFileNameWithoutExtension(names[pairIndex])+(poses[pairIndex].PixelHeight>poses[pairIndex].PixelWidth?"   ·   2:3":"   ·   4:3");
        };
        mirror.Checked+=(o,e)=>refresh();mirror.Unchecked+=(o,e)=>refresh();
        Action<int,BitmapSource> set=(i,img)=>{
            if(i<2){pairRefs[i+2]=null;avatarNames[i]="";}
            pairRefs[i]=img;consent.IsChecked=false;refresh();
        };
        Action<int,IDataObject> paste=(i,data)=>{
            var img=ReadImageData(data);
            if(img==null)throw new Exception("画像または PNG / JPEG ファイルを1枚コピーしてください。");
            set(i,img);
            status.Text=(i%2==0?"A":"B")+(i<2?" の外見資料":" の顔アップ")+"を設定しました。";
        };
        w.PreviewKeyDown+=(o,e)=>{
            if(e.Key!=Key.V||Keyboard.Modifiers!=ModifierKeys.Control||note.IsKeyboardFocusWithin)return;
            int i=Array.FindIndex(slots,b=>b.IsMouseOver);
            if(i<0)i=Array.FindIndex(slots,b=>b.IsKeyboardFocused);
            if(i<0||!slots[i].IsEnabled)return;
            e.Handled=true;safe(()=>paste(i,Clipboard.GetDataObject()));
        };
        for(int side=0;side<2;side++){
            var panel=new DockPanel{Width=218,Margin=new Thickness(0,10,0,6)};
            add(panel,side==0?Dock.Left:Dock.Right);
            var label=new TextBlock{Text=side==0?"A   青の役":"B   赤の役",FontSize=18,Foreground=side==0?System.Windows.Media.Brushes.LightSkyBlue:System.Windows.Media.Brushes.LightSalmon};
            var sideHeader=new DockPanel();
            int slot=side;
            string avatars=AvatarLibraryFolder;
            var library=PairMenu("資料",
                PairCommand("アバターを登録",()=>{
                    if(pairRefs[slot]==null)throw new Exception("外見資料を選んでください。");
                    var name=Microsoft.VisualBasic.Interaction.InputBox("外見と顔アップをまとめて登録","アバター名");
                    if(name=="")return;
                    RegisterAvatar(name,pairRefs[slot],pairRefs[slot+2],false,0);avatarNames[slot]=name.Trim();
                    status.Text="アバターを登録しました。";
                }),
                PairCommand("アバターを呼び出す",()=>{
                    string dir=PickPairSet(w,avatars,"アバターを選択",false);
                    if(dir==null)return;
                    BitmapSource[] images;ReadPair(dir,out images);set(slot,images[0]);set(slot+2,images[2]);avatarNames[slot]=Path.GetFileName(dir).Substring(4);
                }),
                PairCommand("ソロの顔ライブラリから選択",()=>{
                    var path=PickPairSet(w,Path.Combine(Root,"faces"),"顔アップを選択",true);
                    if(path!=null)set(slot+2,Load(path));
                }));
            DockPanel.SetDock(library,Dock.Right);sideHeader.Children.Add(library);sideHeader.Children.Add(label);
            DockPanel.SetDock(sideHeader,Dock.Top);panel.Children.Add(sideHeader);
            var options=new StackPanel{Orientation=Orientation.Horizontal};
            DockPanel.SetDock(options,Dock.Top);panel.Children.Add(options);
            for(int j=0;j<2;j++){
                var menu=new ComboBox{Width=106,Margin=new Thickness(1,3,1,3),FontSize=12,Padding=new Thickness(3),ToolTip=j==0?"表情":"視線"};
                menu.Items.Add(j==0?"表情・自動":"視線・自動");
                if(j==1)menu.Items.Add("相手を見る");
                foreach(var choice in shotOptions[j==0?"Expression":"Gaze"].Skip(1))menu.Items.Add(choice);
                menu.SelectedIndex=0;options.Children.Add(menu);settings[side*2+j]=menu;
            }
            for(int pass=1;pass>=0;pass--){
                int i=side+pass*2;
                var pick=button("",()=>{
                    var dlg=new OpenFileDialog{Filter="PNG / JPEG|*.png;*.jpg;*.jpeg"};
                    if(dlg.ShowDialog(w)==true)set(i,Load(dlg.FileName));
                });
                slots[i]=pick;
                string slotName=(side==0?"A":"B")+(pass==1?" の顔アップ":" の外見資料");
                System.Windows.Automation.AutomationProperties.SetName(pick,slotName);
                pick.ToolTip=slotName+"　クリックで選択／ドロップ／Ctrl+V で貼り付け\n右クリックで貼り付け・クリア";
                var menu=new ContextMenu();
                var insert=new MenuItem{Header="貼り付け",InputGestureText="Ctrl+V"};
                var clear=new MenuItem{Header=pass==1?"顔アップをクリア":"外見資料をクリア",InputGestureText="Del"};
                insert.Click+=(o,e)=>safe(()=>paste(i,Clipboard.GetDataObject()));
                Action remove=()=>{set(i,null);status.Text=slotName+"をクリアしました。";};
                clear.Click+=(o,e)=>remove();
                menu.Opened+=(o,e)=>{
                    clear.IsEnabled=pairRefs[i]!=null;
                    if(i<2)clear.Header=pairRefs[i+2]==null?"外見資料をクリア":"外見資料と顔アップをクリア";
                };
                menu.Items.Add(insert);menu.Items.Add(clear);pick.ContextMenu=menu;
                pick.PreviewKeyDown+=(o,e)=>{
                    if(e.Key==Key.Delete&&pairRefs[i]!=null&&Keyboard.Modifiers==ModifierKeys.None){remove();e.Handled=true;}
                };
                var stack=new DockPanel();
                var text=captions[i]=new TextBlock{HorizontalAlignment=HorizontalAlignment.Center};
                DockPanel.SetDock(text,Dock.Bottom);stack.Children.Add(text);
                pics[i]=new Image{MaxWidth=184,Margin=new Thickness(0,0,0,3)};
                stack.Children.Add(pics[i]);pick.Content=stack;
                pick.AllowDrop=true;
                pick.Drop+=(o,e)=>safe(()=>{
                    paste(i,e.Data);
                });
                if(pass==1){
                    pick.Padding=new Thickness(2);
                    text.FontSize=12;
                    pics[i].MaxWidth=108;
                    DockPanel.SetDock(pick,Dock.Bottom);
                    panel.Children.Add(pick);
                    continue;
                }
                panel.Children.Add(pick);
            }
        }
        add(center,Dock.Left);
        for(int k=0;k<names.Length;k++){
            int index=k;
            var tile=button("",()=>{pairIndex=index;refresh();});
            tile.Padding=new Thickness(4);
            tile.ToolTip=Path.GetFileNameWithoutExtension(names[k]);
            var box=new StackPanel();
            box.Children.Add(new Image{Source=poses[k],Height=50,MaxWidth=78});
            box.Children.Add(new TextBlock{Text=new[]{"背中合わせ","ピース","頭を撫でる","後ろから","肩を組む","ハグ","手つなぎ","腕組み","ハイタッチ","寄りかかる","走る","自撮り","振り返り"}[k],FontSize=11,HorizontalAlignment=HorizontalAlignment.Center});
            tile.Content=box;tiles[k]=tile;gallery.Children.Add(tile);
        }
        controls.Children.Add(button("ソロ資料 → A",()=>{
            if(source==null)throw new Exception("ソロの外見資料がありません。");
            set(0,source);set(2,face);avatarNames[0]=Box("Avatar").Text;
        }));
        controls.Children.Add(button("⇄ 役割交換",()=>{
            for(int j=0;j<2;j++){
                int old=settings[j].SelectedIndex;settings[j].SelectedIndex=settings[j+2].SelectedIndex;settings[j+2].SelectedIndex=old;
            }
            Array.Reverse(avatarNames);
            pairRefs=new[]{pairRefs[1],pairRefs[0],pairRefs[3],pairRefs[2]};refresh();
        }));
        controls.Children.Add(button("構図",refresh));
        Action showResult=()=>{
            if(pairOutput==null)throw new Exception("まだ生成結果がありません。");
            preview.Source=pairOutput;title.Text="直近の生成結果";
        };
        displayImported=showResult;
        Action<int> repairPair=slot=>{
            showResult();
            string parent=pairFolder;
            var dialog=new RepairDialog(this,parent,null,w,slot,(image,instructions,usage)=>{
                pairFolder=SavePairRevision(parent,image,instructions,Manual,usage);
                pairOutput=image;showResult();status.Text="修正結果を別のペア履歴に保存しました。";
            });
            dialog.dialog.ShowDialog();
        };
        controls.Children.Add(button("結果",showResult));
        controls.Children.Add(PairMenu("編集",
            PairCommand("A の資料で部分修正",()=>repairPair(0)),
            PairCommand("B の資料で部分修正",()=>repairPair(1)),
            PairCommand("ペアアイコンに分割",()=>{showResult();SplitPair(w,pairOutput,pairFolder);}),
            PairCommand("生成結果をコピー",()=>{showResult();CopyImage(pairOutput);})));
        Action openFolder=()=>{
            if(!Directory.Exists(pairFolder))throw new Exception("まだ出力がありません。");
            System.Diagnostics.Process.Start(pairFolder);
        };
        actions.Children.Add(button("保存先",openFolder));
        string archive=Path.Combine(Projects,"Pairs");
        string draft=Path.Combine(archive,"Draft");
        Func<PairState> capture=()=>new PairState{AvatarNames=(string[])avatarNames.Clone(),Art=(string)art.Content,Background=bg.Text,Height=height.Text,Mirror=mirror.IsChecked==true,Pose=names[pairIndex].Substring(0,3),Note=note.Text,Choices=settings.Select(c=>(string)c.SelectedItem).ToArray()};
        Action<string> restore=dir=>{
            BitmapSource[] images;
            var state=ReadPair(dir,out images);
            int idx=Array.FindIndex(names,n=>n.StartsWith(state.Pose+" "));
            if(idx<0)throw new Exception("構図が見つかりません。");
            string linked=dir==draft?null:dir;
            if(dir==draft&&System.Text.RegularExpressions.Regex.IsMatch(state.LastFolder??"",@"\A[0-9]{8}-[0-9]{6}-P[0-9]{2}-[a-f0-9]{6}\z")){
                string candidate=Path.Combine(archive,state.LastFolder);
                if(File.Exists(Path.Combine(candidate,"prompt.txt")))linked=candidate;
            }
            string resultFile=Path.Combine(linked??dir,"result.png");
            var output=File.Exists(resultFile)?Load(resultFile):null;
            avatarNames=state.AvatarNames!=null&&state.AvatarNames.Length==2?state.AvatarNames:new[]{"",""};
            pairRefs=images;pairIndex=idx;note.Text=state.Note??"";
            art.Content=ArtName(state.Art,AnimeArt);
            bg.SelectedIndex=Math.Max(0,bg.Items.IndexOf(state.Background));
            height.SelectedIndex=Math.Max(0,height.Items.IndexOf(state.Height));
            mirror.IsChecked=state.Mirror;
            pairOutput=output;pairFolder=linked;
            for(int i=0;i<4;i++){
                var choice=state.Choices!=null&&i<state.Choices.Length?state.Choices[i]:null;
                settings[i].SelectedIndex=Math.Max(0,settings[i].Items.IndexOf(choice));
            }
            consent.IsChecked=false;refresh();
            if(output!=null&&(dir!=draft||state.ViewingResult))showResult();
            status.Text=dir==draft?"前回の作業を復元しました。":"ペア履歴を復元しました。";
        };
        string favorites=Path.Combine(Root,"PairFavorites");
        choose.Children.Insert(0,PairMenu("登録",
            PairCommand("今の二人と構図を登録",()=>{
                if(pairRefs[0]==null||pairRefs[1]==null)throw new Exception("二人の外見資料を指定してください。");
                var name=Microsoft.VisualBasic.Interaction.InputBox("二人の資料・構図・設定をまとめて保存","ペア名");
                if(name=="")return;
                StorePairSet(PairSetPath(favorites,name),pairRefs,capture());
                status.Text="ペアを登録しました。";
            }),
            PairCommand("登録したペアを開く",()=>{
                string dir=PickPairSet(w,favorites,"登録したペア",false);
                if(dir==null)return;
                restore(dir);pairFolder=null;pairOutput=null;status.Text="登録したペアを開きました。";
            })));
        CancellationTokenSource running=null;
        Action<string> deleted=dir=>{
            if(String.Equals(pairFolder,dir,StringComparison.OrdinalIgnoreCase)){
                pairFolder=null;pairOutput=null;consent.IsChecked=false;refresh();
            }
            status.Text="ペア履歴を1件ごみ箱に移しました。";
        };
        history.Click+=(o,e)=>safe(()=>PairHistory(w,archive,names,running!=null,restore,repairPair,deleted));
        keep.IsChecked=!File.Exists(Path.Combine(archive,"no-restore"));
        if(File.Exists(Path.Combine(draft,"pair.json"))&&keep.IsChecked==true)safe(()=>restore(draft));
        Func<string> prompt=()=>{
            string t=PairText(pairRefs,selectedPose(),"");
            t+=ArtDirection((string)art.Content);
            if(bg.SelectedIndex>0)t=t.Replace("光源と白背景","光源")+(bg.Text=="透過"?
                "\n"+(Manual?"":"transparent_background を true にして、")+"背景は完全透明のアルファ付きPNG。市松模様や床、影を描かない。":BackgroundText(bg.Text));
            if(height.SelectedIndex>0)t=t.Replace("身長差、","")+"\n身長は"+height.Text+"。役割と接触位置を保ちながら姿勢を自然に調整。";
            if(!string.IsNullOrWhiteSpace(note.Text))t+="\n追加指示："+note.Text;
            for(int i=0;i<4;i++)if(settings[i].SelectedIndex>0)t+="\n"+(i<2?"A":"B")+(i%2==0?"の表情：":"の視線：")+settings[i].SelectedItem;
            return t;
        };
        Action<int> copyPairImage=i=>{
            if(consent.IsChecked!=true)throw new Exception("資料の利用許可と送信への同意を確認してください。");
            var img=i==4?selectedPose():pairRefs[i];
            if(img==null)throw new Exception("画像が未設定です。");
            CopyImage(ForUpload(img,i==4?LayoutUploadLimit:i<2?MainUploadLimit:FaceUploadLimit));
            status.Text="画像をコピーしました。";
        };
        actions.Children.Add(PairMenu("資料コピー",
            PairCommand("1   A の外見",()=>copyPairImage(0)),
            PairCommand("2   B の外見",()=>copyPairImage(1)),
            PairCommand("3   構図",()=>copyPairImage(4)),
            PairCommand("顔アップ A（任意）",()=>copyPairImage(2)),
            PairCommand("顔アップ B（任意）",()=>copyPairImage(3))));
        actions.Children.Add(button("指示文コピー",()=>{Clipboard.SetText(prompt());status.Text="指示文をコピーしました。";}));

        var go=new Button{Content=Manual?"添付一式を作成":"ペアを生成",Margin=new Thickness(3)};
        go.Style=(Style)w.FindResource("Accent");
        actions.Children.Add(go);
        var cancel=button("停止",()=>{if(running!=null)running.Cancel();});
        cancel.Visibility=Visibility.Collapsed;actions.Children.Add(cancel);
        w.Closing+=(o,e)=>{if(running!=null){running.Cancel();e.Cancel=true;}else{
                pairNote=note.Text;
                try{
                    if(!Directory.Exists(Projects))throw new Exception("履歴の保存先がありません。");
                    Directory.CreateDirectory(archive);
                    string flag=Path.Combine(archive,"no-restore");
                    if(keep.IsChecked==true){
                        var currentDraft=capture();
                        currentDraft.LastFolder=Path.GetFileName(pairFolder);
                        currentDraft.ViewingResult=pairOutput!=null&&preview.Source==pairOutput;
                        SavePairDraft(draft,currentDraft,pairRefs);
                        File.Delete(flag);
                    }else{
                        File.WriteAllText(flag,"");
                        if(Directory.Exists(draft))SavePairDraft(draft,new PairState{Pose="P01"},new BitmapSource[4]);
                        pairRefs=null;pairFolder=null;pairOutput=null;pairNote="";pairIndex=0;
                    }
                }catch(Exception ex){e.Cancel=MessageBox.Show(w,ex.Message+"\n作業を保存せずに閉じますか？","復元用データ",MessageBoxButton.YesNo)!=MessageBoxResult.Yes;}
            }};
        go.Click+=async(o,e)=>{
            if(pairRefs[0]==null||pairRefs[1]==null){status.Text="AとBの外見資料を選んでください。";return;}
            if(consent.IsChecked!=true){status.Text="資料の利用許可と送信への同意を確認してください。";return;}
            bool manual=Manual;
            if(!manual&&!File.Exists(opt.Exe)){status.Text="ソロ画面の設定でCodexを指定してください。";return;}
            var refs=(BitmapSource[])pairRefs.Clone();
            var pose=selectedPose();
            var state=capture();
            var text=prompt();
            var progress=new Progress<string>(s=>status.Text=s);
            running=new CancellationTokenSource();
            var ct=running.Token;
            foreach(UIElement el in root.Children)if(el!=bottom&&el!=head)el.IsEnabled=false;
            back.IsEnabled=false;foreach(UIElement el in choose.Children)el.IsEnabled=el==history;
            foreach(UIElement el in actions.Children)el.IsEnabled=el==cancel;
            cancel.Visibility=Visibility.Visible;
            try{
                status.Text="画像を準備中…";
                if(!Directory.Exists(Projects))throw new Exception("設定で履歴の保存先を確認してください。");
                string dir=Path.Combine(Projects,"Pairs",DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+names[pairIndex].Substring(0,3)+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
                var files=await Task.Run(()=>ExportPair(dir,refs,pose,text));
                File.WriteAllText(Path.Combine(dir,"pair.json"),json.Serialize(state));
                var info=new PairInfo{Name=string.Join(" × ",avatarNames.Where(n=>!string.IsNullOrWhiteSpace(n))),Engine=manual?"ChatGPT / 手動":"Codex CLI"};
                File.WriteAllText(Path.Combine(dir,"history.json"),json.Serialize(info));
                pairFolder=dir;pairOutput=null;refresh();
                ct.ThrowIfCancellationRequested();
                if(manual){
                    Clipboard.SetText(text);
                    openFolder();
                    status.Text="PNGを番号順に添付し、コピー済みの指示文を貼り付けてください。";
                }else{
                    var engine=new Codex(opt.Exe,opt.Minutes);
                    var img=await Task.Run(()=>{
                        var path=engine.Generate(dir,"組み込み画像生成ツールを使用して画像を生成してください。\n"+text,ct,((IProgress<string>)progress).Report,false,false,files);
                        ct.ThrowIfCancellationRequested();
                        var resultImage=Load(path);
                        Save(resultImage,Path.Combine(dir,"result.png"));return resultImage;
                    });
                    pairOutput=img;showResult();status.Text="生成結果を result.png に保存しました。";
                    info.Usage=engine.Usage;Write(Path.Combine(dir,"history.json"),info);
                }
            }catch(OperationCanceledException){status.Text="停止しました。";}
            catch(Exception ex){status.Text=ex.Message;status.ToolTip=ex.ToString();}
            finally{
                foreach(UIElement el in root.Children)el.IsEnabled=true;
                foreach(UIElement el in actions.Children)el.IsEnabled=true;
                back.IsEnabled=true;foreach(UIElement el in choose.Children)el.IsEnabled=true;
                cancel.Visibility=Visibility.Collapsed;running.Dispose();running=null;
            }
        };
        if(preview.Source==null)refresh();
#if STUDIO_TEST
        if(Environment.GetCommandLineArgs().Contains("--pair-test")){
            RegisterAvatar("共通",poses[0],poses[1],false,2);
            RegisterAvatar("顔なし",poses[2],null,false,0);
            Check("LockFace").IsChecked=true;
            RestoreSoloAvatar(PairSetPath(AvatarLibraryFolder,"共通"));
            if(face==null||Scope!=2||Check("LockFace").IsChecked==true||Box("Avatar").Text!="共通")throw new Exception("solo load");
            Check("Consent").IsChecked=true;
            RestoreSoloAvatar(PairSetPath(AvatarLibraryFolder,"顔なし"));
            if(face!=null||Check("Consent").IsChecked==true||Scope!=0)throw new Exception("stale face");
            if(names.Length!=13)throw new Exception("presets");
            w.Width=980;w.Height=690;
            set(0,poses[0]);set(1,poses[1]);set(3,poses[2]);
            tiles[6].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            ((Button)controls.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(!title.Text.Contains("2:3"))throw new Exception("portrait label");
            if(pairRefs[0]!=poses[1]||pairRefs[2]!=poses[2]||!prompt().Contains("4枚目はA")||!prompt().Contains("2:3"))throw new Exception("swap");
            set(3,poses[3]);
            settings[0].SelectedIndex=2;settings[3].SelectedIndex=1;
            bg.SelectedItem="緑一色";art.Content="セル塗り";height.SelectedIndex=2;mirror.IsChecked=true;
            if(!prompt().Contains("#00FF00")||!prompt().Contains("セル塗り")||!prompt().Contains("Aが少し高い")||selectedPose()==poses[pairIndex])throw new Exception("options");
            note.Text="テスト";
            SavePairDraft(draft,capture(),pairRefs);
            settings[0].SelectedIndex=0;note.Text="";pairIndex=0;
            mirror.IsChecked=false;bg.SelectedIndex=0;
            restore(draft);
            if(!prompt().Contains("#00FF00")||mirror.IsChecked!=true)throw new Exception("mirror restore");
            if(!prompt().Contains("Bの視線：相手を見る")||settings[0].SelectedIndex!=2||pairIndex!=6||note.Text!="テスト")throw new Exception("restore");
            var testPrompt=prompt();
            var output=Task.Run(()=>ExportPair(Path.Combine(Root,"pairtest"),pairRefs,poses[pairIndex],testPrompt)).GetAwaiter().GetResult();
            foreach(var layout in poses){
                pairIndex=Array.IndexOf(poses,layout);refresh();
                if(!title.Text.Contains(layout.PixelHeight>layout.PixelWidth?"2:3":"4:3"))throw new Exception("ratio label");
                var folder=Path.Combine(Root,Guid.NewGuid().ToString("N"));
                var inputs=new BitmapSource[]{pairRefs[0],pairRefs[1],null,null};
                var instructions=PairText(inputs,layout,"");
                var reverse=selectedPose();
                var files=Task.Run(()=>ExportPair(folder,inputs,reverse,instructions)).GetAwaiter().GetResult();
                var exported=Load(Path.Combine(folder,files[2]));
                if(files.Length!=3||files[2]!="3-pose.png"||Math.Max(exported.PixelWidth,exported.PixelHeight)>LayoutUploadLimit)throw new Exception("layout export");
            }
            pairIndex=6;
            var legacy=Path.Combine(archive,"20261230-120000-P07-abcdef");
            var older=new BitmapSource[]{poses[0],poses[1],null,poses[3]};
            ExportPair(legacy,older,poses[6],PairText(older,poses[6],"旧版"));
            Save(poses[1],Path.Combine(legacy,"result.png"));
            var originalDraft=capture();var originalInputs=pairRefs;
            restore(legacy);
            new System.Windows.Interop.WindowInteropHelper(w).EnsureHandle();
            PairHistory(w,archive,names,false,restore,repairPair,deleted);
            PairHistory(w,archive,names,true,restore,repairPair,deleted);
            var remembered=capture();remembered.LastFolder=Path.GetFileName(legacy);remembered.ViewingResult=true;
            SavePairDraft(draft,remembered,pairRefs);
            pairFolder=null;pairOutput=null;
            restore(draft);
            if(pairFolder!=legacy||preview.Source!=pairOutput)throw new Exception("result link");
            if(note.Text!="旧版"||pairOutput==null||pairRefs[3]==null||pairRefs[2]!=null||pairIndex!=6)throw new Exception("legacy");
            var editor=new RepairDialog(this,legacy,null,w,1,(img,txt,usage)=>{});
            ((ComboBox)editor.dialog.FindName("Kind")).SelectedIndex=2;
            if(!((TextBlock)editor.dialog.FindName("Files")).Text.Contains("顔アップ"))throw new Exception("B repair reference");
            editor.dialog.Close();
            var revision=SavePairRevision(legacy,pairOutput,"修正テスト");
            restore(revision);
            if(!File.Exists(Path.Combine(revision,"repair.txt"))||pairRefs[3]==null||pairOutput==null)throw new Exception("revision");
            var sample=Path.Combine(archive,"20261230-120001-P07-abcdea");
            Directory.CreateDirectory(sample);
            File.WriteAllText(Path.Combine(sample,"prompt.txt"),"test");
            var unknown=Path.Combine(sample,"private.txt");
            File.WriteAllText(unknown,"test");
            bool blocked=false;
            try{DeletePairRecord(archive,sample,d=>{throw new Exception("unexpected delete");});}catch(IOException){blocked=true;}
            if(!blocked)throw new Exception("foreign file");
            File.Move(unknown,Path.Combine(sample,"repair.txt"));
            var icons=Directory.CreateDirectory(Path.Combine(sample,"icons-20261230-120001-001")).FullName;
            Save(pairOutput,Path.Combine(icons,"left.png"));
            string bin=Path.Combine(Root,"mock-bin");
            DeletePairRecord(archive,sample,d=>Directory.Move(d,bin));
            if(!Directory.Exists(bin)||!Directory.Exists(legacy)||!Directory.Exists(draft))throw new Exception("delete isolation");
            var pairIcons=PairCrops(pairOutput,200,0,0);
            if(pairIcons[1].PixelWidth!=200)throw new Exception("icons");
            var savedSet=PairSetPath(Path.Combine(Root,"favorites"),"テスト");
            StorePairSet(savedSet,originalInputs,originalDraft);
            restore(savedSet);
            if(pairRefs[2]==null||!prompt().Contains("セル塗り"))throw new Exception("favorite");
            SavePairDraft(draft,originalDraft,originalInputs);
            restore(draft);
            ((Button)controls.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(settings[2].SelectedIndex!=2||settings[1].SelectedIndex!=1)throw new Exception("settings swap");
            if(output.Length!=5||output[4]!="5-face-B.png")throw new Exception("order");
            set(0,poses[4]);
            if(pairRefs[2]!=null||!prompt().Contains("4枚目はB"))throw new Exception("clear");
            var data=new DataObject(DataFormats.Bitmap,poses[1]);
            paste(2,data);
            if(pairRefs[2]==null||slots[2].Height!=74)throw new Exception("face paste");
            ((MenuItem)slots[2].ContextMenu.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            if(pairRefs[2]!=null||slots[2].Height!=slots[3].Height||pairRefs[0]==null)throw new Exception("face clear");
            set(3,null);
            if(slots[2].Height!=36||slots[3].Height!=36)throw new Exception("collapse");
            root.Measure(new Size(940,620));root.Arrange(new Rect(0,0,940,620));root.UpdateLayout();
            if(Environment.GetCommandLineArgs().Contains("--render-pair")){
                var bitmap=new RenderTargetBitmap(940,620,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                bitmap.Render(root);
                Save(bitmap,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"pair-check-"+names.Length+".png"));
            }
            if(preview.ActualHeight<160||pics[0].ActualHeight<54)throw new Exception("preview too small");
            return;
        }
#endif
        w.ShowDialog();
    }
}
