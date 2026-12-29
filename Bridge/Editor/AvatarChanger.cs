using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Gifumaster {
public sealed partial class StudioBridge {
    [InitializeOnLoadMethod]
    static void StartAvatarNotifications() {
        if(Application.isBatchMode)return;
        EditorApplication.update+=ChangerWatcher.Tick;
        AssemblyReloadEvents.beforeAssemblyReload+=ChangerWatcher.Detach;
        ChangerWatcher.CleanAtStartup();
    }

    static class ChangerWatcher {
        static readonly Type panel=Find("VRCSdkControlPanel");
        static readonly Type user=Find("VRC.Core.APIUser");
        static object builder;
        static EventInfo success;
        static FieldInfo original,saveButton;
        static Button button;
        static double nextScan,nextCheck,deadline;
        static string savingId,before;
        static bool warned;
        const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;

        static void Warn(Exception e) {
            if(warned)return;
            warned=true;
            Debug.LogWarning("Avatar Changer 連携を確認してください: "+e.Message);
        }
        internal static void Detach() {
            if(button!=null)button.clicked-=BeginSave;
            button=null;savingId=null;
            if(success!=null && builder!=null)success.RemoveEventHandler(builder,(EventHandler<string>)Uploaded);
            success=null;builder=null;
        }
        static void Bind(object current) {
            if(!ReferenceEquals(current,builder)){
                Detach();
                if(current==null)return;
                var type=current.GetType();
                builder=current;
                success=type.GetEvent("OnSdkUploadSuccess");
                success?.AddEventHandler(current,(EventHandler<string>)Uploaded);
                original=type.GetField("_originalAvatarData",Fields);
                saveButton=type.GetField("_saveChangesButton",Fields);
                if(success==null||original==null||saveButton==null)
                    Warn(new MissingMemberException("SDK の一部の保存操作を検知できません。"));
            }
            if(current==null)return;
            var next=saveButton?.GetValue(current) as Button;
            if(next==button)return;
            if(button!=null)button.clicked-=BeginSave;
            button=next;savingId=null;
            if(button!=null)button.clicked+=BeginSave;
        }
        internal static void Tick() {
            double now=EditorApplication.timeSinceStartup;
            if(panel==null||now<nextCheck)return;
            nextCheck=now+0.2;
            try {
                if(now>=nextScan){
                    nextScan=now+1;
                    object current=null;
                    if(Resources.FindObjectsOfTypeAll(panel).Length!=0){
                        try{current=Builder();}
                        catch(Exception){current=null;} // Panel can be open before Builder initialization.
                    }
                    Bind(current);
                }
                CheckSave(now);
            }catch(Exception e){Warn(e);}
        }
        static string Value(object data,string key) {
            return data?.GetType().GetProperty(key)?.GetValue(data)?.ToString();
        }
        // The SDK replaces its committed snapshot only after the API call succeeds.
        static string Revision(object data) {
            var type=data.GetType();
            var tags=type.GetProperty("Tags")?.GetValue(data) as System.Collections.Generic.IEnumerable<string>;
            return string.Join("\0",type.GetProperty("UpdatedAt")?.GetValue(data) is DateTime date?date.Ticks.ToString():"",
                Value(data,"Version"),Value(data,"ImageUrl"),Value(data,"ThumbnailImageUrl"),
                Value(data,"Name"),Value(data,"Description"),Value(data,"ReleaseStatus"),
                tags==null?"":string.Join("\n",tags));
        }
        static void BeginSave() {
            savingId=null;
            try{
                var data=original?.GetValue(builder);
                if(data==null)return;
                before=Revision(data);
                deadline=EditorApplication.timeSinceStartup+300;
                savingId=Value(data,"ID");
            }catch(Exception e){Warn(e);}
        }
        static void CheckSave(double now) {
            if(string.IsNullOrEmpty(savingId))return;
            var data=original.GetValue(builder);
            if(now>deadline||savingId!=Value(data,"ID")){savingId=null;return;}
            if(before!=Revision(data)){
                var id=savingId;savingId=null;
                Notify(id,Value(data,"AuthorId"));
            }else if(button.enabledSelf)savingId=null;
        }
        static void Uploaded(object sender,string id) {
            try{
                savingId=null;
                const BindingFlags statics=BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy;
                var owner=user?.GetProperty("CurrentUser",statics)?.GetValue(null)
                    ??user?.GetField("CurrentUser",statics)?.GetValue(null);
                var author=Value(owner,"id")??owner?.GetType().GetField("id")?.GetValue(owner) as string;
                if(string.IsNullOrEmpty(author)){
                    var data=original?.GetValue(builder);
                    if(Value(data,"ID")==id)author=Value(data,"AuthorId");
                }
                Notify(id,author);
            }catch(Exception e){Warn(e);}
        }
        static string inbox=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AvatarThumbnailStudio","AvatarChanger","Inbox");
        internal static void CleanAtStartup() {
            const string key="Gifumaster.StudioBridge.ChangerCleaned";
            try {
                // InitializeOnLoadMethod also runs on script reloads.
                if(SessionState.GetBool(key,false))return;
                SessionState.SetBool(key,true);
                CleanInbox(inbox);
            }catch(Exception){ /* Optional integration. */ }
        }
        static void CleanInbox(string dir) {
            try {
                if(!Directory.Exists(dir)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return;
                foreach(var path in Directory.EnumerateFiles(dir,"*.json",SearchOption.TopDirectoryOnly)){
                    try {
                        var name=Path.GetFileNameWithoutExtension(path);
                        if(Path.GetExtension(path)!=".json"||!Guid.TryParseExact(name,"N",out var guid)
                            ||guid.ToString("N")!=name||name[12]!='4')continue;
                        var file=new FileInfo(path);
                        if((file.Attributes&FileAttributes.ReparsePoint)!=0||file.Length>1024)continue;
                        var json=File.ReadAllText(path);
                        var n=JsonUtility.FromJson<Notice>(json);
                        // Only accept the exact compact payload emitted by Write.
                        if(n==null||n.version!=1||n.@event!="avatar_updated"||!Valid(n.avatarId,"avtr_")
                            ||!Valid(n.authorId,"usr_")||!DateTime.TryParseExact(n.createdAtUtc,"o",
                                System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.RoundtripKind,
                                out var created)||created.Kind!=DateTimeKind.Utc||JsonUtility.ToJson(n)!=json)continue;
                        File.Delete(path);
                    }catch(Exception){ /* Locked, malformed or already consumed. */ }
                }
            }catch(Exception){ /* Inbox may be unavailable. */ }
        }
        static void Notify(string id,string author) {
            Write(inbox,id,author);
        }
        [Serializable] sealed class Notice {
            public int version=1;
            public string @event="avatar_updated",avatarId,authorId,createdAtUtc;
        }
        static bool Valid(string id,string prefix) {
            return id!=null && id.Length==prefix.Length+36 && id.StartsWith(prefix,StringComparison.Ordinal)
                && Guid.TryParseExact(id.Substring(prefix.Length),"D",out var guid) && guid!=Guid.Empty;
        }
        static void Write(string dir,string id,string author) {
            if(!Valid(id,"avtr_")||!Valid(author,"usr_"))return;
            Directory.CreateDirectory(dir);
            var path=Path.Combine(dir,Guid.NewGuid().ToString("N"));
            var json=JsonUtility.ToJson(new Notice{avatarId=id,authorId=author,createdAtUtc=DateTime.UtcNow.ToString("o")});
            try{
                File.WriteAllText(path+".tmp",json,new UTF8Encoding(false));
                File.Move(path+".tmp",path+".json");
            }finally{if(File.Exists(path+".tmp"))File.Delete(path+".tmp");}
        }
    }
}
}
