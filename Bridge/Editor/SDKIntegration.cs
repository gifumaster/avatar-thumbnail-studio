using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Gifumaster {
public sealed partial class StudioBridge {
    [NonSerialized] GameObject sdkAvatar;
    [NonSerialized] string sdkTags;
    [NonSerialized] double nextInspection;
    void InspectBuilder(object builder) {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        var t=builder.GetType();
        var selected=t.GetField("_selectedAvatar",flags)?.GetValue(builder) as Component;
        var field=t.GetField("_tagsField",flags)?.GetValue(builder) as VisualElement;
        var thumb=t.GetField("_thumbnail",flags)?.GetValue(builder) as VisualElement;
        if(!selected || field?.panel==null || thumb?.panel==null ||
            !Equals(thumb.GetType().GetProperty("Loading")?.GetValue(thumb),false)) return;
        var list=field.GetType().GetProperty("tags")?.GetValue(field) as System.Collections.Generic.IEnumerable<string>;
        if(list==null) return;
        sdkTags=string.Join(", ",list.Where(s=>s.StartsWith("author_tag_",StringComparison.Ordinal)).Select(s=>s.Substring(11)));
        sdkAvatar=selected.gameObject;
    }
    void UpdateSdkInfo() {
        if(EditorApplication.timeSinceStartup<nextInspection || (!pasteTags && received==null)) return;
        nextInspection=EditorApplication.timeSinceStartup+1;
        var old=sdkAvatar;
        var previous=sdkTags;
        sdkAvatar=null; sdkTags=null;
        try {
            var type=Find("VRCSdkControlPanel");
            if(type?.GetField("window")?.GetValue(null) is EditorWindow panel && panel)
                InspectBuilder(Builder());
        } catch(Exception) { sdkAvatar=null; }
        if(old!=sdkAvatar || previous!=sdkTags) Repaint();
    }
    void DrawSdkInfo(GameObject target) {
        if(!sdkAvatar) {
            EditorGUILayout.HelpBox("SDK の Builder で対象を選択してください。",MessageType.Info);
            return;
        }
        EditorGUILayout.HelpBox("SDK 対象　"+sdkAvatar.name+(target==sdkAvatar?"（一致）":"（不一致）")+
            "\n登録済みタグ　"+(string.IsNullOrEmpty(sdkTags)?"なし":sdkTags),
            target==sdkAvatar?MessageType.Info:MessageType.Warning);
    }
    static object Builder() {
        var panel=Find("VRCSdkControlPanel");
        var api=Find("VRC.SDK3A.Editor.IVRCSdkAvatarBuilderApi");
        object[] args={null};
        if(panel==null || api==null || Resources.FindObjectsOfTypeAll(panel).Length==0 ||
           !(bool)panel.GetMethod("TryGetBuilder").MakeGenericMethod(api).Invoke(null,args))
            throw new Exception("VRChat SDK の Builder を開いてください。");
        return args[0];
    }
    const string TagPrefix=@"(?im)^[ \t]*Tags[ \t]*[:：][ \t]*";
    static string[] SplitTags(string input) => Regex.Replace(input,TagPrefix,"")
        .Split(',','、','，','\r','\n').Select(s=>s.Trim()).Where(s=>s.Length>0)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    static string[] ValidateTags(string input) {
        var items=SplitTags(input);
        if(items.Length==0 || items.Length>8) throw new Exception("衣装タグを1〜8件入力してください。");
        return items;
    }
    static Action PrepareTags(VisualElement field,string input,bool overwrite,Func<string,bool> confirm) {
        if(field?.panel==null || !field.enabledInHierarchy)
            throw new Exception("SDK の Tags 欄を編集できません。");
        var type=field.GetType();
        var add=type.GetField("OnAddTag")?.GetValue(field) as EventHandler<string>;
        var canAdd=type.GetField("CanAddTag")?.GetValue(field) as Func<bool>;
        System.Collections.Generic.IList<string> Current()=>type.GetProperty("tags")?.GetValue(field) as System.Collections.Generic.IList<string>;
        var current=Current();
        if(add==null || current==null || !(type.GetField("TagLimit")?.GetValue(field) is int limit))
            throw new Exception("この SDK の Tags 登録には対応していません。");
        const string prefix="author_tag_";
        string Key(string s)=>prefix+s.ToLowerInvariant().Replace(' ','_');
        var desired=ValidateTags(input).GroupBy(Key).ToArray();
        var additions=desired.Where(g=>!current.Contains(g.Key,StringComparer.OrdinalIgnoreCase))
            .Select(g=>g.First()).ToArray();
        var remove=type.GetField("OnRemoveTag")?.GetValue(field) as EventHandler<string>;
        var protect=type.GetField("IsProtectedTag")?.GetValue(field) as Func<string,bool>;
        var removals=current.Where(key=>overwrite && key.StartsWith(prefix,StringComparison.Ordinal)
            && !(protect?.Invoke(key)??false) && !desired.Any(g=>StringComparer.OrdinalIgnoreCase.Equals(g.Key,key))).ToArray();
        if(current.Count-removals.Length+additions.Length>limit)
            throw new Exception($"VRChat Tags は登録済み {current.Count} 件、追加 {additions.Length} 件で上限 {limit} 件を超えます。タグを減らすか登録をオフにしてください。");
        if(additions.Length>0 && canAdd!=null && !canAdd()) throw new Exception("SDK がタグ追加を許可していません。");
        if(removals.Length>0) {
            if(remove==null) throw new Exception("この SDK ではタグを上書きできません。");
            string message="削除するタグ\n"+string.Join(", ",removals.Select(s=>s.Substring(prefix.Length)))+
                "\n\n登録するタグ一覧\n"+string.Join(", ",desired.Select(g=>g.Key.Substring(prefix.Length)));
            if(!confirm(message)) throw new OperationCanceledException();
        }
        return ()=>{
            foreach(var key in removals) {
                remove(field,key);
                if(Current().Contains(key)) throw new Exception("タグ削除の結果を SDK で確認してください。");
            }
            foreach(var item in additions) {
                add(field,item);
                if(!Current().Contains(Key(item))) throw new Exception("Tags の反映を SDK で確認してください。");
            }
        };
    }
    public static void Apply(object builder,GameObject target,string path,string vrchatTags=null,bool overwrite=false,Func<string,bool> confirm=null) {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        var t=builder.GetType();
        object Field(string name)=>t.GetField(name,flags)?.GetValue(builder);
        var selected=Field("_selectedAvatar") as Component;
        if(!target || !selected || selected.gameObject!=target) throw new Exception("Builder の対象が撮影したアバターと一致しません。");
        var thumb=Field("_thumbnail") as VisualElement;
        if(thumb?.panel==null || !thumb.enabledInHierarchy || Field("_saveChangesBlock")==null ||
           !Equals(thumb.GetType().GetProperty("Loading")?.GetValue(thumb),false))
            throw new Exception("Builder の読み込み完了後に再試行してください。");
        if(path==null && string.IsNullOrWhiteSpace(vrchatTags)) throw new Exception("衣装タグを入力してください。");
        if(confirm==null) confirm=message=>EditorUtility.DisplayDialog("VRChat Tags を上書き",target.name+"\n\n"+message,"上書き","キャンセル");
        var register=vrchatTags==null?null:PrepareTags(Field("_tagsField") as VisualElement,vrchatTags,overwrite,confirm);
        if(path==null) {
            register();
            return;
        }
        var change=t.GetMethod("HandleThumbnailChanged",flags,null,new[]{typeof(object),typeof(string)},null);
        if(change==null || t.GetField("_newThumbnailImagePath",flags)==null) throw new Exception("この SDK には対応していません。");
        change.Invoke(builder,new object[]{null,path});
        if(!Equals(Field("_newThumbnailImagePath"),path)) throw new Exception("画像の反映を確認できません。");
        register?.Invoke();
    }
}
}
