using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

partial class Studio {
    public class UnityRequest { public string avatar {get;set;} }
    string unityDir,unityAvatar,originalTitle;
    BitmapSource returnedSource,returnedFace,returnedResult;
    readonly System.Windows.Threading.DispatcherTimer inboxTimer=new System.Windows.Threading.DispatcherTimer();
    bool receiving;
    string pendingReceipt;
    void CheckReceipt(){
        if(pendingReceipt==null)return;
        string file=Path.Combine(unityDir,"received.txt");
        if(!File.Exists(file)||File.ReadAllText(file)!=pendingReceipt)return;
        if(pendingReceipt.StartsWith("tags-"))Btn("SendTags").Content="タグ受信済み・再送";
        else Btn("UnityReturn").Content="受信済み・再送";
        pendingReceipt=null;
        if(job==null)Report("Unity が受信しました　"+unityAvatar);
    }
    static void ForwardUnity(string inbox,string id){
        string key=Guid.ParseExact(id,"N").ToString("N");
        Directory.CreateDirectory(inbox);
        File.WriteAllText(Path.Combine(inbox,key+".pending"),"");
    }
    void ListenUnity(string inbox){
        Directory.CreateDirectory(inbox);
        inboxTimer.Interval=TimeSpan.FromMilliseconds(500);
        inboxTimer.Tick+=(o,e)=>Safe(()=>{CheckReceipt();ReceiveUnity(inbox);});
        inboxTimer.Start();
        window.Closed+=(o,e)=>inboxTimer.Stop();
    }
    void ReceiveUnity(string inbox){
        if(receiving||repairing||job!=null||!window.IsEnabled||!Directory.Exists(inbox))return;
        string file=Directory.EnumerateFiles(inbox,"*.pending").OrderBy(File.GetCreationTimeUtc).FirstOrDefault();
        if(file==null)return;
        receiving=true;
        try{
            string id=Path.GetFileNameWithoutExtension(file);
            File.Delete(file);
            if(window.WindowState==WindowState.Minimized)window.WindowState=WindowState.Normal;
            window.Activate();
            if(unityDir!=null && Path.GetFileName(unityDir)==id){
                File.WriteAllText(Path.Combine(unityDir,"studio.ok"),"");
                Report("この撮影は読み込み済みです。現在の作業を保持しました。");
                return;
            }
            if((source!=null && (source!=returnedSource||face!=returnedFace||result!=returnedResult))||
                C<Grid>("Editor").Visibility!=Visibility.Visible){
                if(MessageBox.Show(window,"Unity から新しい撮影が届きました。現在の作業を終了して切り替えますか？\n「いいえ」の場合は Bridge で受信待ちを解除してください。","Avatar Thumbnail Studio",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            }
            ConnectUnity(id);
        }finally{receiving=false;}
    }
    void ConnectUnity(string id){
        Guid key;
        if(!Guid.TryParseExact(id,"N",out key))throw new Exception("Unity セッションが不正です。");
        string dir=Path.Combine(Root,"Bridge",key.ToString("N"));
        string name=json.Deserialize<UnityRequest>(File.ReadAllText(Path.Combine(dir,"request.json"))).avatar;
        var main=Load(Path.Combine(dir,"source.png"));
        string close=Path.Combine(dir,"face.png");
        var portrait=File.Exists(close)?Load(close):null;
        Show("Editor");
        unityDir=dir;
        unityAvatar=name;
        Check("LockFace").IsChecked=false;
        Check("Consent").IsChecked=false;
        SetSource(main,true);
        face=portrait;
        Menu("Scope").SelectedIndex=0;
        ResetResult();
        Box("Avatar").Text=unityAvatar;
        Menu("Ratio").SelectedIndex=0;
        Check("Crop").IsChecked=true;
        Btn("UnityReturn").Visibility=Visibility.Visible;
        Btn("SendTags").Visibility=Visibility.Visible;
        Btn("SendTags").Content="タグだけ送る";
        Btn("UnityReturn").Content="Unity に送る";
        pendingReceipt=null;
        File.WriteAllText(Path.Combine(dir,"studio.ok"),"");
        if(originalTitle==null)originalTitle=window.Title;
        window.Title=originalTitle+"  |  Unity → "+unityAvatar;
        Report("Unity から読み込みました。画像と利用条件をご確認ください。");
    }
    void ReturnToUnity(){SendUnity(false);}
    void SendUnity(bool only){
        string dest=Path.Combine(unityDir,"result.png");
        string tags=only?CurrentTags():CleanTags(Box("OutfitTags").Text,null);
        string id=(only?"tags-":"")+Guid.NewGuid().ToString("N");
        string temp=dest+id;
        string marker=Path.Combine(unityDir,"ready.txt");
        try{
            if(!only)Save((BitmapSource)C<Image>("Result").Source,temp);
            using(File.Open(Path.Combine(unityDir,"transfer.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
                File.WriteAllText(marker,"writing");
                File.WriteAllText(Path.Combine(unityDir,"tags.txt"),tags);
                if(!only){
                    if(File.Exists(dest))File.Replace(temp,dest,null);else File.Move(temp,dest);
                }
                File.WriteAllText(marker,id);
            }
        }finally{if(File.Exists(temp))File.Delete(temp);}
        pendingReceipt=id;
        if(!only||result==null){returnedSource=source;returnedFace=face;returnedResult=result;}
        if(only)Btn("SendTags").Content="タグだけ再送";
        else Btn("UnityReturn").Content="Unity に再送";
        Report("Unity の受信確認待ち　"+unityAvatar+"（再送できます）");
    }
}
