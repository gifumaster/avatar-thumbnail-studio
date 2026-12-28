using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Gifumaster {
public sealed partial class StudioBridge {
    [Serializable] class Request { public string avatar; }
    void OnInspectorUpdate() {
        UpdateSdkInfo();
        if(stopped || !Directory.Exists(folder)) return;
        try {
            string marker=Path.Combine(folder,"ready.txt");
            if(!File.Exists(Result) && !File.Exists(marker)) {
                if(waiting && File.Exists(Path.Combine(folder,"studio.ok")))
                    status="Studio が撮影画像を読み込みました。生成履歴の画像も送れます。";
                return;
            }
            string id=File.Exists(marker)?File.ReadAllText(marker):"legacy";
            if(received==id || id=="writing" || id.Length==0) return;
            using(File.Open(Path.Combine(folder,"transfer.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)) {
                if(id!=(File.Exists(marker)?File.ReadAllText(marker):"legacy")) return;
                string file=Path.Combine(folder,"tags.txt");
                string next=File.Exists(file)?File.ReadAllText(file):"";
                bool only=id.StartsWith("tags-",StringComparison.Ordinal);
                ShowImage(only?Path.Combine(folder,"source.png"):Result);
                tags=next;
                previewOnly=false;
                mode=Registration.追加;
                setThumbnail=!only;
                File.WriteAllText(Path.Combine(folder,"received.txt"),id);
                received=id;
                waiting=false;
                status=only?"タグのみ受信しました。表示中の三面図は登録されません。":"画像と衣装タグを受信しました。";
                Repaint();
            }
        } catch(Exception e) { status="受信を再試行中です。"+e.Message; }
    }
    void ShowImage(string path) {
        var data=File.ReadAllBytes(path);
        var image=new Texture2D(2,2);
        if(!image.LoadImage(data)) { DestroyImmediate(image); throw new IOException("PNG を読み込めません。"); }
        if(preview) DestroyImmediate(preview);
        preview=image;
    }
    void DrawOtherActions() {
        if(sent && Directory.Exists(folder) && GUILayout.Button("この撮影を Studio で開き直す（"+sent.name+"）"))
            Try(()=>{
                var exe=EditorPrefs.GetString(Pref);
                if(!File.Exists(exe)) exe=Choose();
                if(!File.Exists(exe)) return;
                File.Delete(Path.Combine(folder,"studio.ok"));
                Launch(exe,Path.GetFileName(folder));
                previewOnly=false;
                stopped=false;
                waiting=!File.Exists(Result);
                status="Studio に撮影を再通知しました。";
            });
        if(Directory.Exists(folder) && GUILayout.Button("送信済みの画像とタグを再読み込み")) {
            stopped=false; received=null;
            if(!File.Exists(Result)) { waiting=true; status="Studio からの送信を待っています。"; }
            OnInspectorUpdate();
        }
        if(GUILayout.Button("撮影・保存フォルダーを開く")) EditorUtility.RevealInFinder(Path.Combine(folder,"source.png"));
        if(received!=null && !TagsOnly && File.Exists(Result) && GUILayout.Button("PNG のパスをコピー")) EditorGUIUtility.systemCopyBuffer=Result;
    }
    static string Choose() {
        var exe=EditorUtility.OpenFilePanel("AvatarThumbnailStudio.exe","","exe");
        if(exe.Length>0) EditorPrefs.SetString(Pref,exe);
        return exe;
    }
    void TakePreview() {
        if(!avatar.scene.IsValid() || !avatar.activeInHierarchy) throw new Exception("Hierarchy の有効なルートを選択してください。");
        var id=Guid.NewGuid().ToString("N");
        var dir=Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AvatarThumbnailStudio","Bridge",id)).FullName;
        PreparePreview(dir);
    }
    void PreparePreview(string dir) {
        Capture(avatar,dir,face,bake,background,resolution);
        File.WriteAllText(Path.Combine(dir,"request.json"),JsonUtility.ToJson(new Request{avatar=avatar.name}));
        sent=avatar;
        tags="";
        folder=dir;
        stopped=false;
        received=null;
        waiting=false;
        previewOnly=true;
        ShowImage(Path.Combine(dir,"source.png"));
        if(portrait) DestroyImmediate(portrait);
        if(face) LoadPortrait();
        status=sent.name+"　"+resolution*3+" × "+resolution+" px";
    }
    void LoadPortrait() {
        var path=Path.Combine(folder,"face.png");
        if(!File.Exists(path)) return;
        portrait=new Texture2D(2,2);
        portrait.LoadImage(File.ReadAllBytes(path));
    }
    void OpenPreview() {
        if(!sent || sent!=avatar) throw new Exception("撮影対象が変わりました。再撮影してください。");
        var exe=EditorPrefs.GetString(Pref);
        if(!File.Exists(exe)) exe=Choose();
        if(!File.Exists(exe)) return;
        Launch(exe,Path.GetFileName(folder));
        previewOnly=false;
        waiting=true;
        status="Studio の読み込み待ちです。";
    }
    static void Launch(string exe,string id) {
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe,"--unity "+Guid.ParseExact(id,"N").ToString("N")){UseShellExecute=false});
    }
}
}
