using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using System.IO;
using System.Reflection;
using Gifumaster;
using VRC.SDK3A.Editor;
public class BridgeProbe : EditorWindow {
 public static void Run(){
  var a=GameObject.CreatePrimitive(PrimitiveType.Capsule);
  var path=Path.GetFullPath("source.png");
  StudioBridge.Capture(a,".",true,false,Color.gray);
  var tex=new Texture2D(2,2);tex.LoadImage(File.ReadAllBytes(path));
  if(tex.width!=3072||tex.GetPixel(512,512)==tex.GetPixel(0,0))throw new System.Exception("blank");
  Debug.Log("CAPTURE PASS");
  Directory.CreateDirectory("sizes");
  foreach(int size in new[]{512,2048}){
    StudioBridge.Capture(a,"sizes",true,false,Color.gray,size);
    tex.LoadImage(File.ReadAllBytes("sizes/source.png"));
    if(tex.width!=size*3||tex.height!=size)throw new System.Exception("sheet");
    tex.LoadImage(File.ReadAllBytes("sizes/face.png"));
    if(tex.width!=size||tex.height!=size)throw new System.Exception("portrait");
  }
  Debug.Log("512 + 2048 PASS");
  var b=new VRCSdkControlPanelAvatarBuilder();
  var t=b.GetType();
  const BindingFlags flags=BindingFlags.Static|BindingFlags.Instance|BindingFlags.NonPublic;
  void Set(string n,object v)=>t.GetField(n,flags).SetValue(b,v);
  Set("_selectedAvatar",a.AddComponent<VRC.SDK3.Avatars.Components.VRCAvatarDescriptor>());
  var bridge=typeof(StudioBridge);
  if(bridge.GetField("descriptor",flags).GetValue(null)==null || !EditorGUIUtility.IconContent("Camera Icon").image) throw new System.Exception("icon");
  var open=bridge.GetMethod("OpenFor",flags);
  open.Invoke(null,new object[]{a});
  var window=GetWindow<StudioBridge>();
  if((bool)bridge.GetField("showSettings",flags).GetValue(window)) throw new System.Exception("settings visible");
  if((bool)bridge.GetField("showOther",flags).GetValue(window)) throw new System.Exception("other actions visible");
  Debug.Log("SETTINGS + OTHER COLLAPSED PASS");
  var field=bridge.GetField("avatar",flags);
  if((GameObject)field.GetValue(window)!=a)throw new System.Exception("target");
  bridge.GetField("waiting",flags).SetValue(window,true);
  bridge.GetField("sent",flags).SetValue(window,a);
  open.Invoke(null,new object[]{new GameObject()});
  if((GameObject)field.GetValue(window)!=a)throw new System.Exception("waiting");
  bridge.GetField("waiting",flags).SetValue(window,false);
  var session=Directory.CreateDirectory(Path.GetFullPath("test-transfer")).FullName;
  void Put(string name,object value)=>bridge.GetField(name,flags).SetValue(window,value);
  void Poll()=>bridge.GetMethod("OnInspectorUpdate",flags).Invoke(window,null);
  Put("resolution",512);Put("bake",false);Put("face",true);
  string previewDir=Directory.CreateDirectory(Path.GetFullPath("preview-test")).FullName;
  bridge.GetMethod("PreparePreview",flags).Invoke(window,new object[]{previewDir});
  if((bool)bridge.GetField("waiting",flags).GetValue(window)||!File.Exists(Path.Combine(previewDir,"request.json"))||
    ((Texture2D)bridge.GetField("preview",flags).GetValue(window)).width!=1536||
    ((Texture2D)bridge.GetField("portrait",flags).GetValue(window)).width!=512)throw new System.Exception("preview");
  Debug.Log("PREVIEW NO LAUNCH PASS");
  Put("folder",session);Put("received",null);Put("stopped",false);
  foreach(string tag in new[]{"Black","Pink",""}) {
    string rev=System.Guid.NewGuid().ToString("N");
    File.Copy(tag=="Black"?path:Path.GetFullPath("face.png"),Path.Combine(session,"result.png"),true);
    File.WriteAllText(Path.Combine(session,"tags.txt"),tag);
    File.WriteAllText(Path.Combine(session,"ready.txt"),rev);
    Poll();
    var image=(Texture2D)bridge.GetField("preview",flags).GetValue(window);
    if(image.width!=(tag=="Black"?3072:1024) || File.ReadAllText(Path.Combine(session,"received.txt"))!=rev || (string)bridge.GetField("tags",flags).GetValue(window)!=tag)throw new System.Exception("repeat transfer");
  }
  void SendOnly(){
    string rev="tags-"+System.Guid.NewGuid().ToString("N");
    File.WriteAllText(Path.Combine(session,"tags.txt"),"Street");
    File.WriteAllText(Path.Combine(session,"ready.txt"),rev);
    Poll();
    if((bool)bridge.GetField("setThumbnail",flags).GetValue(window)||!(bool)bridge.GetProperty("TagsOnly",flags).GetValue(window)||File.ReadAllText(Path.Combine(session,"received.txt"))!=rev)throw new System.Exception("tags receipt");
  }
  File.Copy(path,Path.Combine(session,"source.png"),true);
  SendOnly();
  File.Delete(Path.Combine(session,"result.png"));
  SendOnly();
  Debug.Log("TAGS ONLY RECEIPT PASS");
  Debug.Log("REPEAT TRANSFER + ACK PASS");
  window.RemoveNotification();
  Debug.Log("ICON TARGET WAIT PASS");
  var win=GetWindow<BridgeProbe>();
  var thumb=new VRC.SDKBase.Editor.Elements.Thumbnail();
  win.rootVisualElement.Add(thumb);
  thumb.Loading=false;
  Set("_thumbnail",thumb);
  Set("_saveChangesBlock",new VisualElement());
  Set("_visualRoot",win.rootVisualElement);
  try {StudioBridge.Apply(b,new GameObject(),path);throw new System.Exception("wrong avatar");}
  catch(System.Exception e) when(e.Message.Contains("一致")){Debug.Log("MISMATCH PASS");}
  var data=new VRC.SDKBase.Editor.Api.VRCAvatar{ID="test",Name="test",Description="",ReleaseStatus="private",Tags=new System.Collections.Generic.List<string>()};
  Set("_avatarData",data);Set("_originalAvatarData",data);
  StudioBridge.Apply(b,a,path);
  if(!thumb.CurrentImageTexture || thumb.CurrentImageTexture.width!=3072 || !(bool)t.GetField("_isContentInfoDirty",flags).GetValue(b))throw new System.Exception("SDK preview or dirty flag");
  var desc=new VRC.SDKBase.Editor.Elements.VRCTextField();
  win.rootVisualElement.Add(desc);
  Set("_descriptionField",desc);
  desc.RegisterCallback<ChangeEvent<string>>(evt=>t.GetMethod("HandleDescriptionChange",flags).Invoke(b,new object[]{evt}));
  desc.value="既存の説明";
  StudioBridge.Apply(b,a,path);
  if(desc.value!="既存の説明")throw new System.Exception("OFF");
  var tagUI=new VRC.SDKBase.Editor.Elements.TagsField();
  win.rootVisualElement.name="content-info";
  win.rootVisualElement.Add(tagUI);
  var warnings=new VRC.SDKBase.Editor.Elements.ContentWarningsField();
  Set("_tagsField",tagUI);Set("_contentWarningsField",warnings);
  tagUI.TagLimit=10;
  tagUI.TagFilter=list=>list.FindAll(v=>v.StartsWith("author_tag_"));
  data.Tags=new System.Collections.Generic.List<string>{"author_tag_original","content_violence","system_test"};
  data.Description=desc.value;
  Set("_avatarData",data);
  warnings.OriginalOptions=new System.Collections.Generic.List<string>(data.Tags);
  tagUI.tags=data.Tags;
  bridge.GetMethod("InspectBuilder",flags).Invoke(window,new object[]{b});
  if((GameObject)bridge.GetField("sdkAvatar",flags).GetValue(window)!=a||(string)bridge.GetField("sdkTags",flags).GetValue(window)!="original")throw new System.Exception("sdk status");
  Debug.Log("SDK TARGET TAGS PASS");
  window.Close();
  tagUI.OnAddTag+=(sender,tag)=>t.GetMethod("HandleAddTag",flags).Invoke(b,new object[]{sender,tag});
  desc.maxLength=256;
  var oldTexture=thumb.CurrentImageTexture;
  Set("_newThumbnailImagePath","unchanged.png");
  StudioBridge.Apply(b,a,null,"Jirai Kei, jirai_kei, Original");
  if(thumb.CurrentImageTexture!=oldTexture || (string)t.GetField("_newThumbnailImagePath",flags).GetValue(b)!="unchanged.png") throw new System.Exception("thumbnail changed");
  Debug.Log("TAGS ONLY THUMBNAIL UNCHANGED PASS");
  if(desc.value!="既存の説明"||tagUI.tags.Count!=2||!data.Tags.Contains("author_tag_jirai_kei"))throw new System.Exception("tags only");
  StudioBridge.Apply(b,a,path,"Cool");
  StudioBridge.Apply(b,a,path,"Cool");
  if(tagUI.tags.Count!=3||desc.value!="既存の説明"||!data.Tags.Contains("content_violence")||!data.Tags.Contains("system_test")||!data.Tags.Contains("author_tag_original"))throw new System.Exception("both");
  StudioBridge.Apply(b,a,path,"a,b,c,d,e,f,g");
  if(tagUI.tags.Count!=10)throw new System.Exception("limit");
  Set("_newThumbnailImagePath",null);
  try { StudioBridge.Apply(b,a,path,"Pink"); throw new System.Exception("overflow accepted"); }
  catch(System.Exception e) when(e.Message.Contains("上限")){}
  if(tagUI.tags.Count!=10||desc.value.Contains("Pink")||t.GetField("_newThumbnailImagePath",flags).GetValue(b)!=null)throw new System.Exception("partial change");
  Debug.Log("VRCHAT TAGS DESCRIPTION UNCHANGED WARNINGS LIMIT PASS");
  tagUI.OnRemoveTag+=(sender,tag)=>t.GetMethod("HandleRemoveTag",flags).Invoke(b,new object[]{sender,tag});
  var savedTexture=thumb.CurrentImageTexture;
  try { StudioBridge.Apply(b,a,path,"Pink",true,msg=>false); throw new System.Exception("cancel ignored"); }
  catch(System.OperationCanceledException){}
  if(tagUI.tags.Count!=10||thumb.CurrentImageTexture!=savedTexture||t.GetField("_newThumbnailImagePath",flags).GetValue(b)!=null)throw new System.Exception("cancel changed SDK");
  try { StudioBridge.Apply(b,a,null," , ",true,msg=>true);throw new System.Exception("empty accepted"); }
  catch(System.Exception e) when(e.Message.Contains("入力")){}
  bool confirmed=false;
  StudioBridge.Apply(b,a,null,"Original, Pink, pink, Jirai Kei",true,msg=>confirmed=msg.Contains("cool")&&msg.Contains("pink"));
  if(!confirmed||tagUI.tags.Count!=3||!data.Tags.Contains("author_tag_original")||!data.Tags.Contains("author_tag_pink")||
     !data.Tags.Contains("author_tag_jirai_kei")||!data.Tags.Contains("content_violence")||!data.Tags.Contains("system_test")||
     thumb.CurrentImageTexture!=savedTexture||desc.value!="既存の説明")throw new System.Exception("replace");
  StudioBridge.Apply(b,a,path,"Pink, White",true,msg=>true);
  if(tagUI.tags.Count!=2||!data.Tags.Contains("author_tag_white")||!data.Tags.Contains("author_tag_pink")||
     !data.Tags.Contains("system_test")||!data.Tags.Contains("content_violence"))throw new System.Exception("combined replace");
  StudioBridge.Apply(b,a,null,"Black");
  if(tagUI.tags.Count!=3)throw new System.Exception("append after replace");
  Debug.Log("OVERWRITE FULL CANCEL EMPTY PROTECTED COMBINED APPEND PASS");
  Debug.Log("PREVIEW + DIRTY PASS");
  Debug.Log("SDK PASS "+t.GetField("_newThumbnailImagePath",flags).GetValue(b));
  StudioBridge.Capture(a,".",false,true,Color.gray);
  Debug.Log("NDMF PASS");
 }
}
