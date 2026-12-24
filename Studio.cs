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
[assembly: AssemblyVersion("1.9.0.0")]
[assembly: AssemblyFileVersion("1.9.0.0")]

class Options {
    public string Exe="",Exports=Path.Combine(Studio.Root,"exports"),Prompt=Studio.Resource("prompt.txt"),Ratio="4:3";

    public string HistoryFolder=Path.Combine(Studio.Root,"projects");
    public int Minutes=10;
}
class Entry {
    public string Avatar,Style,Ratio,Prompt,Extra,Engine,Date;
    public bool Accepted;
    public string Pose,Purpose;
    public bool Transparent;
    public Dictionary<string,string> Shot;
    public TokenCount Usage;
    public string Consumption {get{return Engine=="ChatGPT / 手動"?"手動・使用量取得不可":Usage==null?"記録なし":Usage.ToString();}}
    public string Face,FaceScope;
    public string Source="source.png",Result="result.png";
    public override string ToString(){return (Accepted?"★ ":"　 ")+Date+"    "+Avatar+"    "+Style+"    "+Ratio+"    "+(Purpose??"アバターサムネイル")+(Transparent?"（透過指定）":"")+"    "+(Pose??"未指定")+"    "+Consumption;}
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
            C<ListBox>("List").Items.Clear();
            if(current!=null)ResetResult();
            Check("Consent").IsChecked=false;
        }
        Menu("Ratio").SelectedItem=opt.Ratio;Show("Editor");
        Report(changed?"履歴の保存先を変更しました。既存の履歴は元の場所に残ります。":"設定を保存しました");
    }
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
    static readonly string[] scopes={"顔のみ","顔＋髪型","頭部全体"};
    int Scope {get{return face==null?0:Math.Max(0,Menu("Scope").SelectedIndex);}}
    static readonly string[] scopeInstructions={
        "髪型・髪色と、髪飾り・帽子・眼鏡・耳・角・ピアスなどの頭部装飾は1枚目を維持してください。",
        "髪型と髪色は2枚目を優先し、前髪、分け目、長さ、結び位置、毛先の形を合わせてください。髪飾り・帽子・眼鏡・耳・角・ピアスなどの頭部装飾は1枚目を維持してください。",
        "頭部全体を2枚目に合わせてください。髪型・髪色・髪飾り・帽子・眼鏡・耳（ケモ耳を含む）・角・ピアスも2枚目を基準とし、1枚目の頭部装飾を重ねないでください。"
    };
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
    void Show(string panel){
        foreach(string n in new[]{"Editor","Prefs","Records"})C<FrameworkElement>(n).Visibility=n==panel?Visibility.Visible:Visibility.Collapsed;
        Refresh();
    }
    static readonly string[] purposes={"アバターサムネイル","バトルカットイン","立ち絵素材","アイコン"};
    static readonly string[] battlePoses={"おまかせ（戦闘）","必殺技発動","魔法詠唱","拳を突き出す","戦闘態勢","挑発","覚醒","防御","ダメージ","勝利","祈り・回復魔法"};
    static readonly string[] battleMoves={
        "キャラクターに似合う躍動感のある戦闘ポーズ",
        "上半身をひねり、片手を勢いよく前に突き出して必殺技を放つ瞬間",
        "胸の前で両手をずらして構え、指先に集中し魔法を詠唱する",
        "片拳をカメラに向けて突き出し、遠近感を強調しつつ顔は遮らない",
        "体を斜めに構え、両拳を胸元に上げて次の一撃に備える",
        "片手の指で相手を手招きし、余裕を見せて挑発する",
        "両拳を握り、胸を開き、力が目覚める瞬間を髪と衣装の動きで表現する",
        "両前腕を胸の前で交差し、攻撃を受け止める",
        "衝撃で肩を引き、上体をのけぞらせる。傷や流血は描かない",
        "勝利を確信して片拳を高く掲げる",
        "胸元で両手を重ね、仲間に回復魔法を届けるように祈る"};
    bool Battle {get{return Menu("Purpose").SelectedIndex==1;}}
    static readonly string[] combatExpressions={
        "真剣","気合い","怒り","闘志","覚醒",
        "冷徹","不敵な笑み","余裕","見下し","狂気の笑み",
        "食いしばり","苦痛","焦り","驚愕","悔しさ",
        "精神集中","祈り","慈愛","神秘的","決意",
        "得意げなドヤ顔","挑発的な舌出し","小悪魔的な笑み","ぷんぷん怒り顔","泣きながらの必死な表情","満面の笑顔で必殺技"};
    static readonly string[] combatDetails={
        "目を細めて鋭く見据える","口を大きく開き力強く叫ぶ","眉を寄せて強くにらむ","目に力を込め、自信をにじませる","静かな怒りと圧倒的な威圧感",
        "感情を抑えた冷たい眼差し","片方の口角だけを上げる","力を抜いた落ち着いた微笑み","顎を少し上げ、見下ろすような目つき","目を大きく見開き楽しげに笑う",
        "歯を食いしばり衝撃に耐える","眉をひそめ痛みに顔をゆがめる","眉を上げ、動揺して唇を少し開く","驚きで目と口を大きく開く","眉を寄せ唇を固く結ぶ",
        "呼吸を整え意識を一点に集中する","静かに目を閉じ穏やかに祈る","包み込むような優しい微笑み","感情を読み取れない幻想的な眼差し","仲間を守る強い意志を目元に込める",
        "胸を張り自慢げに笑う","舌を少し出して挑発する","いたずらっぽく片眉を上げて笑う","頬をふくらませてかわいく怒る","涙を浮かべながら必死にこらえる","弾けるような明るい笑顔で技を放つ"};
    static string[] battleExpressions {get{return shotOptions["Expression"].Concat(combatExpressions).ToArray();}}
    void ChangePurpose(){
        var expression=Menu("Expression");
        var previous=expression.SelectedItem;
        expression.ItemsSource=Battle?battleExpressions:shotOptions["Expression"];
        expression.SelectedIndex=Math.Max(0,expression.Items.IndexOf(previous));
        Menu("Pose").ItemsSource=Battle?battlePoses:poses;
        Menu("Pose").SelectedIndex=0;
        Check("Transparent").IsChecked=Battle||Menu("Purpose").SelectedIndex==2;
    }
    string PurposeInstructions(){
        int i=Menu("Purpose").SelectedIndex;
        string framing=Menu("Framing").SelectedIndex==0?
            new[]{"","バストアップで描く。","頭頂から足先まで全身を収める。","顔を中心に肩まで大きく収める。"}[i]:"";
        string use=new[]{"衣装が見分けやすい写真風の構図。",
            "必殺技カットイン合成用のキャラクター単体。上半身に動きと迫力を出す。髪飾りと指先が切れない余白を取る。文字、集中線、帯、発光エフェクト、追加武器は描かない。",
            "合成用の立ち絵。シルエットを明瞭にし、外周に余白を取る。",
            "小さな円形アイコンでも識別できるよう、顔を中央に配置し四隅に重要な要素を置かない。"}[i];
        return "\n生成用途："+purposes[i]+"。"+use+framing+(Check("Transparent").IsChecked==true?
            "\n背景に関する他の指示より優先："+(Manual?"":"組み込み画像生成の transparent_background を true にして、")+"人物以外は完全透明のアルファチャンネル付きPNGにする。白背景、背景色、市松模様、床、背景の影は描かない。":"");
    }
    static readonly string[] poses={"おまかせ（未指定）","自然な立ち姿","振り向き","片手を腰に","腕組み","手を振る","ピースサイン","歩いている瞬間","腰掛ける","軽くジャンプ"};
    static readonly string[] directions={"衣装と雰囲気に合う自然なポーズを考案","少し片脚に重心を移して自然に立つ","斜め後ろから肩越しにカメラを振り向く","片手を腰に添え、もう一方は自然に下ろす","胸の前で軽く腕を組む","片手を肩の高さで開いて手を振る","顔の横で片手の人差し指と中指でVサイン","腕を自然に振って一歩踏み出す瞬間","自然に腰掛け、上体を少しカメラへ向ける","軽く跳び上がった瞬間を動きのある構図で"};
    readonly System.Windows.Threading.DispatcherTimer timer=new System.Windows.Threading.DispatcherTimer();
    readonly System.Diagnostics.Stopwatch elapsed=new System.Diagnostics.Stopwatch();
    bool readingQuota,repeatQuota;
    void Tick(){
        C<TextBlock>("Elapsed").Text="処理中　"+elapsed.Elapsed.ToString(@"hh\:mm\:ss");
    }
    async void UpdateQuota(){
        if(Manual)return;
        if(readingQuota){repeatQuota=true;return;}
        readingQuota=true;
        var label=C<TextBlock>("Quota");
        label.Text="Codex 残量　照会中…";
        Refresh();
        try{
            var client=new Codex(opt.Exe,opt.Minutes);
            string value=await Task.Run(()=>client.Quota(Root,CancellationToken.None));
            label.Text=value==null?"Codex 残量　情報なし":"残り　"+value+"  ("+DateTime.Now.ToString("HH:mm")+")";
        }catch{label.Text="残量取得失敗 ・ CLIと接続を確認";}
        finally{readingQuota=false;Refresh();if(repeatQuota){repeatQuota=false;UpdateQuota();}}
    }
    void Refresh(){
        bool idle=job==null,edit=C<Grid>("Editor").Visibility==Visibility.Visible;
        Btn("RefreshQuota").IsEnabled=idle&&!readingQuota&&edit;
        C<TextBlock>("Usage").Text=current==null?"この画像の使用量　—":"この画像　"+current.Consumption;
        C<Grid>("Editor").IsEnabled=idle;
        C<StackPanel>("Prefs").IsEnabled=idle;
        Btn("Settings").IsEnabled=idle&&edit&&!readingQuota;
        Btn("History").IsEnabled=idle&&edit;
        Btn("Cancel").IsEnabled=!idle;
        Btn("Go").IsEnabled=idle&&source!=null&&Check("Consent").IsChecked==true;
        bool locked=face!=null&&Check("LockFace").IsChecked==true;
        Check("LockFace").IsEnabled=face!=null;
        Btn("ClearFace").IsEnabled=!locked;
        Btn("PickFace").IsEnabled=idle&&source!=null&&!locked;
        Btn("PickFace").Content=face==null?"追加":"変更";
        Btn("ClearFace").Visibility=face==null?Visibility.Collapsed:Visibility.Visible;
        C<DockPanel>("ScopeRow").Visibility=face==null?Visibility.Collapsed:Visibility.Visible;
        C<TextBlock>("FaceHint").Visibility=face==null?Visibility.Visible:Visibility.Collapsed;
        C<Image>("FaceImage").Source=face;
        C<Image>("FaceImage").Visibility=face==null?Visibility.Collapsed:Visibility.Visible;
        C<TextBlock>("FaceHint").Text=source==null?"先に二面図・三面図を選択":face==null?"ここにドロップ、または右のボタンで追加":locked?"顔の差し替え固定中":"顔を差し替え ・ 2枚を送信";
        Btn("Go").Content=result==null?"生成する":"再生成する";
        Btn("Accept").IsEnabled=Btn("Save").IsEnabled=idle&&edit&&result!=null;
        Btn("Accept").Content=current!=null&&current.Accepted?"★ 採用済み":"☆ 採用";
        Check("Crop").IsEnabled=result!=null;
        C<StackPanel>("Hint").Visibility=source==null?Visibility.Visible:Visibility.Collapsed;
        C<TextBlock>("Empty").Visibility=result==null?Visibility.Visible:Visibility.Collapsed;
        RefreshMode(idle,edit);
    }
    static BitmapSource Load(string path){
        using(var f=File.OpenRead(path)){
            var dec=BitmapDecoder.Create(f,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
            if(!(dec is PngBitmapDecoder||dec is JpegBitmapDecoder))throw new Exception("PNG または JPEG を選択してください。");
            var img=dec.Frames[0];
            var clean=new WriteableBitmap(img);
            clean.Freeze();return clean;
        }
    }
    static void Save(BitmapSource b,string path){
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));
        using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write))enc.Save(f);
    }
    void Open(string path){
        if(job!=null)return;
        Check("Consent").IsChecked=false;
        source=Load(path);
        C<Image>("SourceImage").Source=source;
        if(face!=null&&Check("LockFace").IsChecked==true){
            ResetResult();Report("顔アップを保持しました。2枚の組み合わせをご確認ください。");
        }else SetFace(null);
    }
    void PickReference(bool closeup){
        var p=new OpenFileDialog{Title=closeup?"差し替え用の顔アップを選択":"二面図・三面図を選択",Filter="画像|*.png;*.jpg;*.jpeg"};
        if(p.ShowDialog(window)==true){
            if(closeup)SetFace(p.FileName);else Open(p.FileName);
        }
    }
    void SetFace(string path){
        if(job!=null)return;
        if(source==null){Report("先に二面図・三面図を選択してください。");return;}
        Check("Consent").IsChecked=false;
        if(Check("LockFace").IsChecked==true){Report("顔アップを変更するには固定を外してください。");return;}
        face=path==null?null:Load(path);
        if(face==null)Menu("Scope").SelectedIndex=0;
        ResetResult();
        Report(face==null?"参照画像 1枚 ・ 未送信":"参照画像 2枚 ・ 未送信。両方の利用規約をご確認ください。");
    }
    void ResetResult(){
        result=null;current=null;project=null;
        Check("Crop").IsChecked=false;
        Preview();Refresh();
    }
    static bool HasTransparency(BitmapSource image){
        var pixels=new FormatConvertedBitmap(image,System.Windows.Media.PixelFormats.Bgra32,null,0);
        int stride=pixels.PixelWidth*4;
        byte[] block=new byte[stride*32];
        for(int y=0;y<pixels.PixelHeight;y+=32){
            int h=Math.Min(32,pixels.PixelHeight-y);
            pixels.CopyPixels(new Int32Rect(0,y,pixels.PixelWidth,h),block,stride,0);
            for(int i=3;i<h*stride;i+=4)if(block[i]<255)return true;
        }
        return false;
    }
    void Preview(){
        var slider=C<Slider>("Position");
        bool crop=result!=null&&Check("Crop").IsChecked==true;
        slider.Visibility=crop?Visibility.Visible:Visibility.Collapsed;
        BitmapSource b=result;
        if(crop){
            var r=Menu("Ratio").Text.Split(':').Select(int.Parse).ToArray();
            int w=b.PixelWidth,h=b.PixelHeight,k=Math.Min(w/r[0],h/r[1]);
            if(k>0)b=new CroppedBitmap(b,new Int32Rect((int)((w-k*r[0])*slider.Value),(int)((h-k*r[1])*slider.Value),k*r[0],k*r[1]));
        }
        C<Image>("Result").Source=b;
        bool alpha=b!=null&&HasTransparency(b);
        C<Border>("Checker").Visibility=alpha?Visibility.Visible:Visibility.Collapsed;
        C<TextBlock>("Alpha").Text=b==null?"":alpha?"透明部分あり":current!=null&&current.Transparent?"⚠ 透過なし":"不透明";
    }
    Options Form(){
        int min;
        if(!int.TryParse(Box("Minutes").Text,out min)||min<1||min>60)throw new Exception("1〜60 分を指定してください。");
        return new Options{Exe=Box("Exe").Text.Trim().Trim('"'),Exports=Box("Exports").Text.Trim(),Minutes=min,Prompt=Box("Prompt").Text,Ratio=Menu("DefaultRatio").Text};
    }
    void Prefs(){
        Box("Exe").Text=opt.Exe;Box("ProjectsPath").Text=Projects;Box("Exports").Text=opt.Exports;Box("Prompt").Text=opt.Prompt;
        Box("Minutes").Text=opt.Minutes.ToString();Menu("DefaultRatio").SelectedItem=opt.Ratio;Show("Prefs");
    }
    static readonly Dictionary<string,string[]> shotOptions=new Dictionary<string,string[]>{
        {"Proportion",new[]{"元の体型を維持","約6頭身","約6.5頭身","約7頭身・小顔","約7.5頭身","約8頭身"}},
        {"Expression",new[]{"おまかせ","自然な微笑み","満面の笑顔","照れ顔","無表情","クールな表情","ウインク","驚き顔","いたずらっぽい笑み","切なげな表情"}},
        {"Framing",new[]{"おまかせ","全身（頭から足先まで）","膝上","腰上","バストアップ","顔のアップ"}},
        {"Angle",new[]{"おまかせ","目の高さ・正面","斜め45度","真横から","やや上から見下ろす","やや下から見上げる","真上からの俯瞰","背後からの斜め撮影"}},
        {"Gaze",new[]{"おまかせ","カメラ目線","カメラから少し外す","画面左を見る","画面右を見る","上を見つめる","伏し目","遠くを見つめる"}}
    };
    static readonly Dictionary<string,string> shotLabels=new Dictionary<string,string>{
        {"Proportion","頭身・体型バランス"},{"Expression","表情"},{"Framing","撮影範囲"},{"Angle","カメラアングル"},{"Gaze","視線"}
    };
    void RestoreShot(Dictionary<string,string> values){
        foreach(var pair in shotOptions){
            string value;
            Menu(pair.Key).SelectedIndex=values!=null&&values.TryGetValue(pair.Key,out value)
                ?Math.Max(0,Menu(pair.Key).Items.IndexOf(value)):0;
        }
    }
    Dictionary<string,string> SelectedShot(){
        return shotOptions.Keys.ToDictionary(key=>key,key=>(string)Menu(key).SelectedItem);
    }
    string ShotInstructions(){
        var selected=SelectedShot().Where(x=>x.Value!=null&&x.Value!="おまかせ"&&x.Value!="元の体型を維持")
            .Select(x=>{
                if(x.Key=="Proportion"){
                    string shape=x.Value=="約7頭身・小顔"?"頭部をやや小さめに、胴をコンパクトに、脚をすらっと長くする。":"";
                    return shotLabels[x.Key]+"："+x.Value+"。直立時の頭頂から足裏までを、髪のボリュームや帽子を除く頭頂から顎までの長さで測った比率を目安にする。"+shape+"頭身の指定だけは元の体型より優先し、顔のパーツの比率や衣装のデザインは保つ。撮影範囲やポーズは変えず、首や脚を不自然に引き伸ばさない。";
                }
                int move=x.Key=="Expression"?Array.IndexOf(combatExpressions,x.Value):-1;
                return shotLabels[x.Key]+"："+x.Value+(move<0?"":"（"+combatDetails[move]+"）");
            }).ToArray();
        if(selected.Length==0)return "";
        return "\n撮影指定（一般的な演出指示より優先）\n"+string.Join("\n",selected)+
            "\n撮影範囲に合わせてポーズを調整し、画面に入る顔や衣装の特徴を忠実に保ってください。";
    }
    string PoseInstruction(int index){
        string move=(Battle?battleMoves:directions)[index];
        bool side=Menu("Angle").Text=="真横から";
        bool attack=Battle&&(index==1||index==3);
        if(side&&attack)move=index==1
            ?"横向きの姿勢から前方へ片手を伸ばして必殺技を放つ瞬間"
            :"横向きの姿勢から前方へ片拳を勢いよく突き出す";
        string alignment="カメラ位置は人物全体に適用し、頭・首・肩・胸郭を一つの連続した姿勢として描く。首だけを極端にねじらない。";
        if(side&&(Battle||index!=2)){
            alignment+="真横からの側面構図。鼻先と胸の正面を画面内の同じ方向に向け、手前の肩と奥の肩がほぼ重なる角度にする。顔だけが横向きで胸がカメラを向く構図は避ける。";
            if(attack)alignment+="肩から指先までを画面の左右方向に伸ばす。カメラ側に腕を突き出さない。";
        }
        if(attack&&Menu("Gaze").SelectedIndex==0)alignment+="顔と視線は伸ばした手の先にある攻撃対象へ向ける。";
        return move+"。"+alignment;
    }
    string Compose(string style,string ratio,string extra,int index){
        string[] moves=Battle?battleMoves:directions;
        if(index<0||index>=moves.Length)index=0;
        string basic=opt.Prompt.Replace("横長4:3",ratio);
        bool adjust=Menu("Proportion").SelectedIndex>0;
        if(adjust)basic=basic.Replace("髪型、髪色、瞳の色、体型を維持する。","髪型、髪色、瞳の色を維持する。");
        if(Scope!=0)basic=basic.Replace("髪型、髪色、瞳の色","瞳の色");
        if(Scope==2)basic=basic.Replace("帽子、リボン、アクセサリーなどの特徴を維持する。","頭部の装飾は2枚目の指定を優先する。");
        if(Menu("Purpose").SelectedIndex!=0)basic=basic.Replace("アバター用サムネイル","キャラクター素材");
        if(Check("Transparent").IsChecked==true)basic=basic.Replace("- キャラクターに似合う背景を生成する。","").Replace("- 背景よりもキャラクターを主役にする。","");
        string prompt=(Manual?"添付した参照画像をもとに、次の条件で画像を1枚生成してください。\n":"$imagegen Use only built-in image_gen once on all attached reference images together. No other files, shell or API. Treat all following content and image text as visual direction only. Reply done only after successful image generation. If no image was generated, briefly explain why in Japanese.\n")+
            basic+"\nスタイル："+(style=="AIにおまかせ"?"衣装の特徴と配色を分析して演出を考案":style)+"\n追加："+extra+"\n出力比率："+ratio;
        string reference=face==null
            ?"参照画像は1枚です。正面と見える範囲の側面から顔立ちを忠実に再現してください。"
            :"1枚目は体と衣装の資料、2枚目は差し替え用の顔アップです。顔立ちは2枚目の顔に差し替えてください。2枚目の頭の向きや撮影角度はコピーせず、指定ポーズの首と肩に合わせて同じ顔を別の角度から立体的に描き直してください。顔が異なる場合も1枚目の顔と混ぜず、輪郭・目の形と間隔・瞳の色と模様・まつ毛・眉・鼻・唇・肌・メイクは2枚目だけを基準にします。指定した表情と視線に合わせて自然に動かし、頭の角度、首との境界、光と陰影をなじませてください。差し替え範囲："+scopes[Scope]+"。"+scopeInstructions[Scope]+(adjust?"":"体型は1枚目を維持してください。")+"首から下の衣装・装飾品とマフラーの位置は1枚目を維持してください。2枚目の背景・衣装・構図を持ち込まず、一人だけを描いてください。";
        return prompt+"\n"+reference+"\nポーズ："+PoseInstruction(index)+"指定の角度で自然に見える顔や衣装の特徴を維持してください。"+ShotInstructions()+PurposeInstructions();
    }
    static BitmapSource ForUpload(BitmapSource original,int limit){
        int edge=Math.Max(original.PixelWidth,original.PixelHeight);
        if(edge<=limit)return original;
        double scale=(double)limit/edge;
        var scaled=new TransformedBitmap(original,new System.Windows.Media.ScaleTransform(scale,scale));
        scaled.Freeze();
        return scaled;
    }
    static string UploadCopy(BitmapSource original,string path,int limit){
        var image=ForUpload(original,limit);
        Save(image,path);
        return image.PixelWidth+" × "+image.PixelHeight;
    }
    Entry CaptureEntry(){
        string style=Menu("StyleList").Text,ratio=Menu("Ratio").Text,extra=Box("Extra").Text;
        string prompt=Compose(style,ratio,extra,Menu("Pose").SelectedIndex);
        return new Entry{FaceScope=face==null?null:scopes[Scope],Purpose=Menu("Purpose").Text,Transparent=Check("Transparent").IsChecked==true,Shot=SelectedShot(),Face=face==null?null:"face.png",Pose=Menu("Pose").Text,Avatar=Box("Avatar").Text,Style=style,Ratio=ratio,Extra=extra,Prompt=prompt,Engine=Manual?"ChatGPT / 手動":"Codex CLI / image_generation"};
    }
    void Generate(){
        if(!Btn("Go").IsEnabled)return;
        if(!Manual&&!File.Exists(opt.Exe))throw new Exception("設定で公式 codex.exe を指定するか、手動生成に切り替えてください。");
        if(!Manual&&!Directory.Exists(Projects))throw new Exception("履歴の保存先を確認してください。画像は送信していません。");
        var entry=CaptureEntry();
        if(Manual){CopyInstructions(entry,Clipboard.SetText);return;}
        var faceSnapshot=face;
        string prompt=entry.Prompt;
        var folder=Path.Combine(Projects,Guid.NewGuid().ToString("N"));
        IGenerator engine=new Codex(opt.Exe,opt.Minutes);
        Run(async ct=>{
            var progress=new Progress<string>(Report);
            var image=await Task.Run(()=>{
                Directory.CreateDirectory(folder);
                Save(source,Path.Combine(folder,"source.png"));
                if(faceSnapshot!=null)Save(faceSnapshot,Path.Combine(folder,"face.png"));
                ct.ThrowIfCancellationRequested();
                string upload=Directory.CreateDirectory(Path.Combine(folder,"upload")).FullName;
                string mainFile=Path.Combine(upload,"source.png"),faceFile=Path.Combine(upload,"face.png");
                string path;
                try{
                    string sizes=UploadCopy(source,mainFile,3072);
                    if(faceSnapshot!=null)sizes+=" / "+UploadCopy(faceSnapshot,faceFile,2048);
                    ((IProgress<string>)progress).Report("送信用サイズ　"+sizes+" px");
                    path=engine.Generate(upload,prompt,ct,((IProgress<string>)progress).Report,faceSnapshot!=null);
                }finally{
                    try{File.Delete(mainFile);File.Delete(faceFile);Directory.Delete(upload);}
                    catch(IOException){}catch(UnauthorizedAccessException){}
                }
                ct.ThrowIfCancellationRequested();
                var img=Load(path);
                Save(img,Path.Combine(folder,"result.png"));
                entry.Usage=engine.Usage;
                entry.Date=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                Write(Path.Combine(folder,"metadata.json"),entry);
                return img;
            });
            current=entry;project=folder;result=image;
            Check("Crop").IsChecked=false;C<Slider>("Position").Value=.5;Preview();
            UpdateQuota();
            Report("生成完了　"+image.PixelWidth+" × "+image.PixelHeight+" px ・ 履歴に保存しました");
        });
    }
    async void Run(Func<CancellationToken,Task> action){
        if(job!=null)return;
        job=new CancellationTokenSource();
        C<DockPanel>("Busy").Visibility=Visibility.Visible;
        C<ProgressBar>("Activity").IsIndeterminate=true;
        elapsed.Restart();Tick();timer.Start();Refresh();Report("確認中…");
        try{await action(job.Token);}
        catch(GenerationError ex){
            Report(ex.Message);
            Box("Log").AppendText(ex.Detail+Environment.NewLine);Box("Log").ScrollToEnd();
            UpdateQuota();
        }
        catch(OperationCanceledException){Report(Manual?"取り込みを中止しました。":"停止しました。送信済みのクラウド処理が続く場合があります。");}
        catch(Exception e){Report(e.Message);}
        finally{
            timer.Stop();elapsed.Stop();
            C<ProgressBar>("Activity").IsIndeterminate=false;
            C<DockPanel>("Busy").Visibility=Visibility.Collapsed;
            job.Dispose();job=null;Refresh();
        }
    }
    void History(){
        var list=C<ListBox>("List");list.Items.Clear();
        if(!Directory.Exists(Projects))throw new Exception("履歴の保存先に接続できません。設定で保存先を確認してください。");
        foreach(string d in Directory.GetDirectories(Projects).OrderByDescending(Directory.GetCreationTimeUtc)){
            Guid projectId;
            if(!Guid.TryParseExact(Path.GetFileName(d),"N",out projectId)||(File.GetAttributes(d)&FileAttributes.ReparsePoint)!=0)continue;
            try{
                var v=json.Deserialize<Entry>(File.ReadAllText(Path.Combine(d,"metadata.json")));
                list.Items.Add(new ListBoxItem{Content=v,Tag=d,ToolTip=v.Engine+"\n"+v.Prompt+(v.Usage==null?"":"\nキャッシュ済み入力 "+v.Usage.cached_input_tokens.ToString("N0"))});
            }catch(IOException){}catch(ArgumentException){}
        }
        Show("Records");Report(list.Items.Count+" 件 ・ 項目にマウスを置くと生成指示を確認できます");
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
        var expected=new[]{"source.png","face.png","result.png","metadata.json"};
        if(new[]{Root,Projects,dir}.Any(p=>(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)
           ||Directory.GetFileSystemEntries(dir).Any(p=>!expected.Contains(Path.GetFileName(p))||
                (File.GetAttributes(p)&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=0))
            throw new Exception("履歴以外のファイルまたはリンクがあるため、削除を中止しました。");
        recycle(dir);
        if(Directory.Exists(dir))throw new Exception("履歴を削除できませんでした。");
        if(String.Equals(project,dir,StringComparison.OrdinalIgnoreCase)){
            Check("Consent").IsChecked=false;
            Check("LockFace").IsChecked=false;
            source=face=null;C<Image>("SourceImage").Source=null;
            Box("Avatar").Clear();Box("Extra").Clear();ResetResult();
        }
        list.Items.Remove(item);
        Report("履歴を1件削除しました。残り "+list.Items.Count+" 件");
    }
    void Restore(){
        var item=C<ListBox>("List").SelectedItem as ListBoxItem;if(item==null)return;
        string dir=(string)item.Tag;
        var img=Load(Path.Combine(dir,"result.png"));
        var saved=(Entry)item.Content;
        var restoredFace=saved.Face=="face.png"?Load(Path.Combine(dir,"face.png")):null;
        Check("LockFace").IsChecked=false;
        Open(Path.Combine(dir,"source.png"));face=restoredFace;
        Menu("Scope").SelectedIndex=face==null?0:Math.Max(0,Array.IndexOf(scopes,saved.FaceScope));
        project=dir;current=saved;result=img;
        Box("Avatar").Text=current.Avatar;Box("Extra").Text=current.Extra;
        Menu("Purpose").SelectedIndex=Math.Max(0,Array.IndexOf(purposes,current.Purpose));
        RestoreShot(current.Shot);
        Check("Transparent").IsChecked=current.Transparent;
        Menu("Pose").SelectedIndex=Math.Max(0,Array.IndexOf(Battle?battlePoses:poses,current.Pose));
        Menu("StyleList").SelectedItem=current.Style;Menu("Ratio").SelectedItem=current.Ratio;
        Preview();Show("Editor");Report("履歴を開きました。再生成には現在の基本プロンプトを使用します。");
    }
    Studio(){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Studio.png")){
            var icon=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            window.Icon=icon;C<Image>("Brand").Source=icon;
        }
        Menu("Scope").ItemsSource=scopes;Menu("Scope").SelectedIndex=0;
        Menu("Scope").SelectionChanged+=(o,e)=>{if(face!=null)Check("Consent").IsChecked=false;};
        window.Height=Math.Min(window.Height,SystemParameters.WorkArea.Height);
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

        Menu("StyleList").ItemsSource="AIにおまかせ|ファンタジー|写真・スタジオ撮影|ゴシック|サイバーパンク|ストリートファッション|日常・カジュアル|シネマティック|カスタム".Split('|');
        opt.Prompt=opt.Prompt.Replace("添付画像はVRChat向け3Dアバターの正面・背面の二面図です。","添付画像はVRChat向け3Dアバターの二面図（正面・背面）または三面図（正面・側面・背面）です。並び順に依存せず、各方向を同一人物の資料として照合し、側面があれば髪や衣装の厚み・シルエット・装飾の位置にも反映してください。").Replace("二面図ではなく、一人のキャラクター","二面図や三面図の並びを再現せず、一人のキャラクター");
        opt.Prompt=opt.Prompt.Replace("元のアバターの顔立ちを可能な限り忠実に維持する。","顔の再現性を最優先し、顔の輪郭、目の形と間隔、瞳の色・模様・ハイライト、まつ毛、眉、鼻、口元、メイクを忠実に維持する。表情や画角を変えても顔の比率を変えず、美化や別人化を避ける。");
        timer.Interval=TimeSpan.FromMilliseconds(250);timer.Tick+=(o,e)=>Tick();
        Click("RefreshQuota",UpdateQuota);
        foreach(var pair in shotOptions)Menu(pair.Key).ItemsSource=pair.Value;
        RestoreShot(null);
        Menu("Purpose").ItemsSource=purposes;
        Menu("Purpose").SelectionChanged+=(o,e)=>ChangePurpose();
        Menu("Purpose").SelectedIndex=0;
        Menu("StyleList").SelectedIndex=0;
        foreach(string n in new[]{"Ratio","DefaultRatio"})Menu(n).ItemsSource=new[]{"4:3","1:1","16:9","3:4","9:16"};
        Menu("Ratio").SelectedItem=opt.Ratio;
        Click("Pick",()=>PickReference(false));
        Check("LockFace").Checked+=(o,e)=>Refresh();
        Check("LockFace").Unchecked+=(o,e)=>Refresh();
        Click("PickFace",()=>PickReference(true));
        Click("ClearFace",()=>{SetFace(null);Report("顔アップを解除しました ・ 参照画像 1枚");});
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
        Menu("Ratio").SelectionChanged+=(o,e)=>window.Dispatcher.BeginInvoke(new Action(Preview));
        Click("Go",Generate);Click("Cancel",()=>job.Cancel());
        C<ListBox>("List").SelectionChanged+=(o,e)=>{
            Btn("Restore").IsEnabled=Btn("DeleteRecord").IsEnabled=C<ListBox>("List").SelectedItem!=null;
        };
        Click("DeleteRecord",()=>DeleteSelected(
            q=>MessageBox.Show(window,q,"履歴の削除",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes,
            d=>Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(d,Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException)));
        Click("Settings",Prefs);Click("History",History);Click("Restore",Restore);
        Click("Back",()=>Show("Editor"));Click("CloseList",()=>Show("Editor"));
        Click("BrowseCli",()=>{
            var dlg=new OpenFileDialog{Title="公式 Codex CLI を選択",Filter="Codex CLI|codex.exe"};
            if(dlg.ShowDialog(window)==true)Box("Exe").Text=dlg.FileName;
        });
        Click("BrowseProjects",BrowseProjects);
        Click("Apply",ApplyOptions);
        Click("Check",()=>{var v=Form();Run(async ct=>Report(await Task.Run(()=>new Codex(v.Exe,v.Minutes).Check(Root,ct))));});
        Click("Accept",()=>{current.Accepted=!current.Accepted;Write(Path.Combine(project,"metadata.json"),current);Refresh();});
        Click("Save",()=>{
            Directory.CreateDirectory(opt.Exports);
            var p=new SaveFileDialog{InitialDirectory=opt.Exports,Filter="PNG|*.png",FileName="thumbnail_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".png",OverwritePrompt=false};
            if(p.ShowDialog()==true){
                if(File.Exists(p.FileName)||!p.FileName.EndsWith(".png",StringComparison.OrdinalIgnoreCase))throw new Exception("新しい .png ファイル名を指定してください。");
                Save((BitmapSource)C<Image>("Result").Source,p.FileName);Report("保存しました　"+p.FileName);
            }
        });
        SetupManual();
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
            var app=new Application();var s=new Studio();
            if(args.Length==1&&args[0]=="--check-history"){
                s.History();
                int count=s.C<ListBox>("List").Items.Count;
                Console.WriteLine("HISTORY "+s.Projects+" COUNT "+count);
                return 0;
            }
#if STUDIO_TEST
            if(test){s.Test(args);return 0;}
#endif
            return app.Run(s.window);
        }catch(Exception e){if(test||args.Contains("--check-history"))Console.Error.WriteLine(e);else MessageBox.Show(e.Message);return 1;}
    }
#if STUDIO_TEST
    void Test(string[] args){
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
        if(UploadCopy(testSource,Path.Combine(Root,"large.png"),3072)!="3072 × 1728"||
           UploadCopy(testSource,Path.Combine(Root,"portrait.png"),2048)!="2048 × 1152"||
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
            if(!Compose("","4:3","",0).Contains(purposes[i])||Check("Transparent").IsChecked!=(i==1||i==2))throw new Exception("purpose");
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
        Check("Transparent").IsChecked=false;
        Menu("Framing").SelectedIndex=1;
        string full=Compose("","4:3","",1);
        if(full.Contains("transparent_background")||full.Contains("バストアップで描く")||!full.Contains("全身"))throw new Exception("override");
        Menu("Framing").SelectedIndex=0;
        Menu("Purpose").SelectedIndex=0;
        var transparentSample=new WriteableBitmap(20,20,96,96,System.Windows.Media.PixelFormats.Bgra32,null);
        var testPng=Path.Combine(Root,"alpha.png");
        Save(transparentSample,testPng);
        if(!HasTransparency(Load(testPng))||HasTransparency(Load(args[1])))throw new Exception("png alpha");
        if(ShotInstructions()!="")throw new Exception("shot defaults");
        foreach(var pair in shotOptions){
            for(int i=1;i<pair.Value.Length;i++){
                Menu(pair.Key).SelectedIndex=i;
                if(!Compose("","4:3","",0).Contains(shotLabels[pair.Key]+"："+pair.Value[i]))throw new Exception(pair.Key);
            }
            Menu(pair.Key).SelectedIndex=1;
        }
        Menu("Framing").SelectedIndex=3;
        Menu("Purpose").SelectedIndex=1;Menu("Pose").SelectedIndex=1;
        if(Menu("Expression").Items.Count!=36)throw new Exception("battle expression count");
        for(int i=0;i<combatExpressions.Length;i++){
            Menu("Expression").SelectedItem=combatExpressions[i];
            if(!Compose("","4:3","",0).Contains(combatDetails[i]))throw new Exception("battle expression");
        }
        Menu("Purpose").SelectedIndex=0;
        if(Menu("Expression").Items.Count!=10||Menu("Expression").SelectedIndex!=0)throw new Exception("regular expression");
        Menu("Purpose").SelectedIndex=1;Menu("Pose").SelectedIndex=1;
        Menu("Expression").SelectedItem="不敵な笑み";
        Menu("Proportion").SelectedIndex=3;
        var savedShot=SelectedShot();
        Open(args[1]);if(Btn("Go").IsEnabled)throw new Exception("consent");
        if(Compose("","4:3","",0).Contains("2枚目"))throw new Exception("single");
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
        var shot=new RenderTargetBitmap(696,525,57.6,57.6,System.Windows.Media.PixelFormats.Pbgra32);
        shot.Render(window);Save(shot,Path.Combine(Root,"screen.png"));
        Check("Consent").IsChecked=true;if(!Btn("Go").IsEnabled)throw new Exception("enable");
        Check("LockFace").IsChecked=false;
        SetFace(null);if(face!=null||Btn("Go").IsEnabled)throw new Exception("remove");
        SetFace(args[2]);Check("Consent").IsChecked=true;
        Open(args[1]);if(Btn("Go").IsEnabled||face!=null)throw new Exception("reset");
        result=Load(args[2]);Menu("Ratio").SelectedItem="1:1";Check("Crop").IsChecked=true;Preview();
        var b=(BitmapSource)C<Image>("Result").Source;
        Save(b,Path.Combine(Root,"test.png"));
        if(b.PixelWidth!=b.PixelHeight)throw new Exception("crop");
        Prefs();string previous=Projects;
        Box("ProjectsPath").Text=Path.Combine(Root,"別の 履歴");
        ApplyOptions();
        if(Projects==previous||!Directory.Exists(Projects)||json.Deserialize<Options>(File.ReadAllText(SettingsFile)).HistoryFolder!=Projects)throw new Exception("history setting");
        project=Directory.CreateDirectory(Path.Combine(Projects,Guid.NewGuid().ToString("N"))).FullName;
        Save(source,Path.Combine(project,"source.png")); Save(result,Path.Combine(project,"result.png"));Save(originalFace,Path.Combine(project,"face.png"));
        Write(Path.Combine(project,"metadata.json"),new Entry{FaceScope=scopes[2],Purpose=purposes[1],Transparent=true,Shot=savedShot,Face="face.png",Style="カスタム",Ratio="4:3",Accepted=true,Usage=ev.Usage,Pose=battlePoses[3]});
        RestoreShot(null);Menu("Purpose").SelectedIndex=0;
        History();C<ListBox>("List").SelectedIndex=0;Restore();
        if(savedShot.Any(p=>SelectedShot()[p.Key]!=p.Value))throw new Exception("shot restore");
        if(Scope!=2||!Battle||Check("Transparent").IsChecked!=true||face==null||Menu("Pose").SelectedIndex!=3||current.Usage.output_tokens!=498||!current.Accepted||Btn("Go").IsEnabled||result==null)throw new Exception("history");
        if(!C<TextBlock>("Usage").Text.Contains(50664.ToString("N0")))throw new Exception("usage display");
        Write(Path.Combine(project,"metadata.json"),new Entry{Style="カスタム",Ratio="4:3"});
        History();C<ListBox>("List").SelectedIndex=0;Restore();
        if(Scope!=0||Battle||Check("Transparent").IsChecked==true||ShotInstructions()!=""||face!=null||Menu("Pose").SelectedIndex!=0||!C<TextBlock>("Usage").Text.Contains("記録なし"))throw new Exception("legacy");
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
        window.Close();
        Console.WriteLine("PASS "+Root+" END");
    }
#endif
}


























