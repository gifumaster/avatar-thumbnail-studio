using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Gifumaster {
public sealed partial class StudioBridge : EditorWindow {
    [SerializeField] GameObject avatar, sent;
    [SerializeField] string folder, status;
    [SerializeField] bool face = true, bake, waiting;
    [SerializeField] string tags="";
    enum Registration { 追加, 上書き }
    Registration mode, pasteMode;
    static Registration ChooseMode(Registration value) {
        value=(Registration)EditorGUILayout.EnumPopup("タグの登録方法",value);
        if(value==Registration.上書き)
            EditorGUILayout.HelpBox("入力にない既存のユーザータグを削除します。削除前に一覧を表示します。",MessageType.Warning);
        return value;
    }
    [SerializeField] bool setThumbnail=true;
    [NonSerialized] bool pasteTags;
    [NonSerialized] string pasted="";
    bool TagsOnly => received!=null && received.StartsWith("tags-",StringComparison.Ordinal);
    [SerializeField] string received;
    [SerializeField] bool stopped;
    [SerializeField] Color background = new Color(.82f,.82f,.82f);
    [NonSerialized] Texture2D preview,portrait;
    [SerializeField] bool previewOnly;
    [SerializeField] int resolution=1024;
    static readonly int[] sizes={512,1024,2048};
    static readonly string[] sizeNames={"512 px","1024 px","2048 px"};
    void OnEnable() {
        resolution=EditorPrefs.GetInt(Pref+".resolution",1024);
        if(!sizes.Contains(resolution)) resolution=1024;
    }
    const string Pref = "Gifumaster.StudioExe";
    string Result => Path.Combine(folder,"result.png");
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies()
        .Select(a=>a.GetType(name)).FirstOrDefault(t=>t!=null);
    void OnDisable() {
        if(preview) DestroyImmediate(preview);
        if(portrait) DestroyImmediate(portrait);
    }
    [NonSerialized] bool showSettings, showOther;
    [NonSerialized] Vector2 scroll;
    void OnGUI() {
        using(var view=new EditorGUILayout.ScrollViewScope(scroll)) {
            scroll=view.scrollPosition;
            DrawStudio();
            GUILayout.FlexibleSpace();
            EditorGUILayout.Space(6);
            using(new EditorGUI.IndentLevelScope()) {
                if(Directory.Exists(folder)) {
                    showOther=EditorGUILayout.Foldout(showOther,"その他の操作",true);
                    if(showOther) DrawOtherActions();
                }
                showSettings=EditorGUILayout.Foldout(showSettings,"設定",true);
                if(showSettings) {
                    bool visible=EditorPrefs.GetBool(Pref+".icon",true);
                    if(EditorGUILayout.ToggleLeft("Hierarchy にカメラを表示",visible)!=visible) {
                        EditorPrefs.SetBool(Pref+".icon",!visible);
                        RegisterShortcut();
                        EditorApplication.RepaintHierarchyWindow();
                    }
                    string exe=EditorPrefs.GetString(Pref);
                    EditorGUILayout.HelpBox(string.IsNullOrEmpty(exe) ? "初回の撮影時に Studio の EXE を選択できます。" : exe,MessageType.None);
                    if(GUILayout.Button("Studio の EXE を選択")) Choose();
                }
            }
        }
    }
    void DrawStudio() {
        EditorGUILayout.LabelField("Avatar Thumbnail Studio",EditorStyles.boldLabel);
        using(new EditorGUI.DisabledScope(waiting || EditorApplication.isPlayingOrWillChangePlaymode)) {
            avatar=(GameObject)EditorGUILayout.ObjectField("アバター",avatar,typeof(GameObject),true);
            int size=EditorGUILayout.IntPopup("撮影解像度（1面）",resolution,sizeNames,sizes);
            if(size!=resolution) { resolution=size; EditorPrefs.SetInt(Pref+".resolution",size); }
            face=EditorGUILayout.Toggle("顔アップ",face);
            background=EditorGUILayout.ColorField("背景色",background);
            bake=EditorGUILayout.Toggle("NDMF を適用",bake);
            if(bake) EditorGUILayout.HelpBox("複製で NDMF を実行します。プラグインが生成アセットを保存する場合があります。",MessageType.Info);
            using(new EditorGUI.DisabledScope(!avatar))
            using(new EditorGUILayout.HorizontalScope()) {
                if(GUILayout.Button("撮影プレビュー",GUILayout.Height(30))) Try(TakePreview);
                if(GUILayout.Button("撮影して Studio を開く",GUILayout.Height(30))) Try(()=>{TakePreview();OpenPreview();});
            }
            pasteTags=EditorGUILayout.Foldout(pasteTags,"撮影せずにタグを貼り付けて登録",true);
            if(pasteTags) {
                DrawSdkInfo(avatar);
                pasted=EditorGUILayout.TextArea(pasted,GUILayout.MinHeight(36));
                pasteMode=ChooseMode(pasteMode);
                using(new EditorGUI.DisabledScope(!avatar || string.IsNullOrWhiteSpace(pasted)))
                    if(GUILayout.Button("上のアバターにタグのみ登録")) Try(()=>{
                        Apply(Builder(),avatar,null,pasted,pasteMode==Registration.上書き);
                        pasteMode=Registration.追加;
                        status="タグのみ設定しました。SDK で保存してください。";
                    });
            }
        }
        if(waiting && GUILayout.Button("受信待ちを解除")) { waiting=false; stopped=true; status="受信を停止しました。"; }
        if(!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status,MessageType.Info);
        if(!Directory.Exists(folder)) return;

        bool ready=received!=null && (TagsOnly || File.Exists(Result));
        if(!preview) Try(()=>ShowImage(ready&&!TagsOnly?Result:Path.Combine(folder,"source.png")));
        if(!ready && !portrait && File.Exists(Path.Combine(folder,"face.png"))) Try(LoadPortrait);
        if(preview) {
            var rect=GUILayoutUtility.GetRect(10,ready?Mathf.Clamp(position.height-360,80,320):Mathf.Max(72,position.width/(portrait?4:3)));
            if(!ready && portrait) {
                GUI.DrawTexture(new Rect(rect.x+rect.width*.75f,rect.y,rect.width*.25f,rect.height),portrait,ScaleMode.ScaleToFit);
                rect.width*=.75f;
            }
            GUI.DrawTexture(rect,preview,ScaleMode.ScaleToFit);
        }
        if(previewOnly && !ready && !waiting && sent && GUILayout.Button("この撮影を Studio で使う",GUILayout.Height(28))) Try(OpenPreview);
        if(!ready || !sent) return;
        EditorGUILayout.LabelField("撮影対象",sent.name);
        DrawSdkInfo(sent);
        EditorGUILayout.LabelField("衣装タグ（カンマ区切り・最大8件）");
        tags=EditorGUILayout.TextArea(tags,GUILayout.MinHeight(36));
        if(!TagsOnly) setThumbnail=EditorGUILayout.ToggleLeft("サムネイルを設定",setThumbnail);
        bool withImage=!TagsOnly && setThumbnail;
        bool hasTags=!string.IsNullOrWhiteSpace(tags);
        using(new EditorGUI.DisabledScope(!hasTags))
            mode=ChooseMode(mode);
        using(new EditorGUILayout.HorizontalScope()) {
            if(withImage && GUILayout.Button(new GUIContent("VRCSDK に反映","サムネイルだけを設定します。タグは変更しません。"),GUILayout.Height(28)))
                ApplyReceived(true,false);
            using(new EditorGUI.DisabledScope(!hasTags))
                if(GUILayout.Button(new GUIContent(withImage?"タグも反映":"VRChat Tags のみ登録",
                    withImage?"サムネイルと衣装タグを一緒に設定します。":"サムネイルを変更せずタグを設定します。"),GUILayout.Height(28)))
                    ApplyReceived(withImage,true);
        }
    }
    void ApplyReceived(bool withImage,bool withTags) {
        Try(()=>{
            var builder=Builder();
            // Keep the SDK's selected image stable when Studio sends a new preview.
            string snapshot=null;
            using(File.Open(Path.Combine(folder,"transfer.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)) {
                string marker=Path.Combine(folder,"ready.txt");
                if(received!=(File.Exists(marker)?File.ReadAllText(marker):"legacy"))
                    throw new Exception("新しい画像の受信後に再度セットしてください。");
                if(withImage && !TagsOnly) {
                    snapshot=Path.Combine(folder,"sdk-"+Guid.NewGuid().ToString("N")+".png");
                    File.Copy(Result,snapshot);
                }
            }
            Apply(builder,sent,snapshot,withTags?tags:null,withTags && mode==Registration.上書き);
            mode=Registration.追加;
            status=snapshot==null?"タグのみ設定しました。SDK で保存してください。":withTags?"サムネイルとタグを設定しました。未アップロードです。":"サムネイルのみ設定しました。未アップロードです。";
        });
    }
    void Try(Action action) {
        try { action(); }
        catch(OperationCanceledException) { status="上書きをキャンセルしました。SDK は変更していません。"; }
        catch(Exception e) { status=e.GetBaseException().Message; Debug.LogWarning(e); }
    }
}
}
