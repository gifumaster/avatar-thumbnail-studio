using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using Gifumaster;
using VRC.SDK3A.Editor;
using VRC.SDKBase.Editor.Api;
public static class ChangerProbe {
    const BindingFlags Flags=BindingFlags.Static|BindingFlags.NonPublic;
    static readonly Type Watch=typeof(StudioBridge).GetNestedType("ChangerWatcher",BindingFlags.NonPublic);
    static void Call(string key,params object[] args){ Watch.GetMethod(key,Flags).Invoke(null,args); }
    static void Require(bool ok,string text){if(!ok)throw new Exception(text);}
    public static void Run(){
        var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"changer-"+Guid.NewGuid().ToString("N"))).FullName;
        Watch.GetField("inbox",Flags).SetValue(null,dir);
        var user=(Type)Watch.GetField("user",Flags).GetValue(null);
        Require(user!=null && user.GetMember("CurrentUser").Length>0 && user.GetMember("id").Length>0,"SDK account fields");
        Require(Watch.GetField("panel",Flags).GetValue(null)!=null,"SDK control panel");
        var b=new VRCSdkControlPanelAvatarBuilder();
        var f=BindingFlags.Instance|BindingFlags.NonPublic;
        var data=b.GetType().GetField("_originalAvatarData",f);
        var btn=new Button();
        b.GetType().GetField("_saveChangesButton",f).SetValue(b,btn);
        var av=new VRCAvatar{ID="avtr_"+Guid.NewGuid(),AuthorId="usr_"+Guid.NewGuid(),Name="private-test-name"};
        data.SetValue(b,av);
        Call("Bind",b);Call("Bind",b);
        Call("BeginSave");Call("CheckSave",0d);
        Call("Write",dir,"bad",av.AuthorId);
        Require(Directory.GetFiles(dir).Length==0,"cancel or invalid");
        Call("BeginSave");av.ThumbnailImageUrl="updated";data.SetValue(b,av);Call("CheckSave",0d);Call("CheckSave",0d);
        var files=Directory.GetFiles(dir,"*.json");
        Require(files.Length==1,"thumbnail");
        var json=File.ReadAllText(files[0]);
        Require(json.Contains(av.ID)&&json.Contains(av.AuthorId)&&json.Contains("avatar_updated")&&!json.Contains(av.Name),"payload");
        Call("BeginSave");av.Tags=new System.Collections.Generic.List<string>{"new"};data.SetValue(b,av);Call("CheckSave",0d);
        Call("BeginSave");av.ID="avtr_"+Guid.NewGuid();data.SetValue(b,av);Call("CheckSave",0d);
        Require(Directory.GetFiles(dir).Length==2,"tags or switching");
        var handler=(EventHandler<string>)b.GetType().GetField("OnSdkUploadSuccess",f).GetValue(b);
        handler(b,av.ID);
        Require(Directory.GetFiles(dir).Length==3,"upload");
        Call("Detach");
        Require(b.GetType().GetField("OnSdkUploadSuccess",f).GetValue(b)==null,"detach");
        Debug.Log("CHANGER PASS "+dir);
    }
}
