using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

partial class Studio {
    static readonly string[] scopes={"顔のみ","顔＋髪型","頭部全体"};
    int Scope {get{return face==null?0:Math.Max(0,Menu("Scope").SelectedIndex);}}
    static readonly string[] scopeInstructions={
        "髪型・髪色と、髪飾り・帽子・眼鏡・耳・角・ピアスなどの頭部装飾は1枚目を維持してください。",
        "髪型と髪色は2枚目を優先し、前髪、分け目、長さ、結び位置、毛先の形を合わせてください。髪飾り・帽子・眼鏡・耳・角・ピアスなどの頭部装飾は1枚目を維持してください。",
        "頭部全体を2枚目に合わせてください。髪型・髪色・髪飾り・帽子・眼鏡・耳（ケモ耳を含む）・角・ピアスも2枚目を基準とし、1枚目の頭部装飾を重ねないでください。"
    };
    class SavedReference {
        public string Name {get;set;}
        public string Label {get;set;}
        public BitmapImage Thumb {get;set;}
        public bool Wide {get;set;}
        public int CardWidth {get{return Wide?244:150;}}
        public int CardHeight {get{return Wide?183:140;}}
        public int Range;
        public string FilePath;
    }
    bool layoutLibrary,standardLayouts;
    string layoutFilter="AllLayouts";
    bool MatchesLayout(string path){
        if(layoutFilter=="AllLayouts")return true;
        string prefix=layoutFilter=="MaleLayouts"?"[Mm]":"";
        return System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileNameWithoutExtension(path),"^"+prefix+@"[0-9]+(?:\s|$)");
    }
    string PresetImages {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LayoutPresets");}}
    void SwitchLayouts(bool standard){
        standardLayouts=standard;
        ReloadLibrary();
    }
    string LibraryKind {get{return layoutLibrary?"構図":"顔";}}
    string LibraryFolder {get{return Path.Combine(Root,layoutLibrary?"layouts":"faces");}}
    SavedReference SelectedReference {get{return C<ListBox>("SavedReferences").SelectedItem as SavedReference;}}
    void OpenLibrary(bool layouts){
        layoutLibrary=layouts;
        standardLayouts=layouts;
        C<DockPanel>("LayoutTabs").Visibility=layouts?Visibility.Visible:Visibility.Collapsed;
        C<TextBlock>("LibraryTitle").Text=LibraryKind+"ライブラリ";
        Btn("SaveReference").Content="現在の"+LibraryKind+"を保存";
        Btn("SaveReference").ToolTip=layouts?"構図画像だけを名前付きで保存":"現在の顔画像と差し替え範囲を名前付きで保存";
        Btn("UseReference").Content="選択した"+LibraryKind+"を適用";
        ReloadLibrary();
        Show("ReferenceLibrary");
    }
    void UpdateLibraryButtons(){
        bool selected=SelectedReference!=null;
        bool locked=!layoutLibrary && Check("LockFace").IsChecked==true;
        C<TextBlock>("LibraryHint").Text=locked?"別の顔を適用するには、編集画面で固定を外してください。":
            source==null?"適用するには先に参照画像を選択してください。":
            !selected?"保存した"+LibraryKind+"はありません。画像を追加して「現在の"+LibraryKind+"を保存」を選んでください。":
            layoutLibrary?"構図画像だけを適用します。メイン画像と顔は変わりません。":"顔画像と差し替え範囲を一緒に適用します。";
        Btn("SaveReference").IsEnabled=job==null&&(layoutLibrary?layoutImage:face)!=null;
        if(standardLayouts)C<TextBlock>("LibraryHint").Text=source==null?"先にメイン画像を選択してください。":
            selected?"選択したポーズと画角を構図画像として使います。":"自作画像は「自分の構図」の保存先に追加してください。";
        Btn("DeleteReference").Visibility=standardLayouts?Visibility.Collapsed:Visibility.Visible;
        Btn("DeleteReference").IsEnabled=!standardLayouts&&job==null&&selected;
        Btn("UseReference").IsEnabled=job==null&&selected&&SelectedReference.Thumb!=null&&source!=null&&!locked;
    }
    void ReloadLibrary(string selection=null){
        var list=C<ListBox>("SavedReferences");
        C<StackPanel>("LayoutFilters").Visibility=standardLayouts?Visibility.Visible:Visibility.Collapsed;
        foreach(string key in new[]{"AllLayouts","FemaleLayouts","MaleLayouts"})
            Btn(key).Background=Btn(key==layoutFilter?"UseReference":"CloseLibrary").Background;
        list.Items.Clear();
        string folder=standardLayouts?PresetImages:LibraryFolder;
        bool personal=layoutLibrary&&!standardLayouts;
        if(Directory.Exists(folder)||personal){
            var files=(Directory.Exists(folder)?Directory.GetFiles(folder,standardLayouts?"*":"?_*.png"):new string[0])
                .Concat(personal&&Directory.Exists(CustomPresets)?Directory.GetFiles(CustomPresets).Where(LayoutFile):Enumerable.Empty<string>())
                .Where(p=>!standardLayouts||MatchesLayout(p))
                .Where(p=>!standardLayouts||new[]{".png",".jpg",".jpeg"}.Contains(Path.GetExtension(p),StringComparer.OrdinalIgnoreCase))
                .OrderBy(p=>standardLayouts && Path.GetFileNameWithoutExtension(p).Contains("二面"))
                .ThenBy(p=>standardLayouts||personal?Path.GetFileName(p):Path.GetFileName(p).Substring(2));
            foreach(var path in files){
                string name=Path.GetFileNameWithoutExtension(path);
                int range=0;
                if(!standardLayouts&&Path.GetDirectoryName(path)!=CustomPresets){
                    if(name.Length<3||name[1]!='_')continue;
                    range=name[0]-'0';
                    if(layoutLibrary?name[0]!='L':range<0||range>=scopes.Length)continue;
                    name=name.Substring(2);
                }
                var item=new SavedReference{Name=name,Wide=layoutLibrary,Range=range,FilePath=path,Label=layoutLibrary?name:name+" ・ "+scopes[range]};
                try{
                    using(var stream=File.OpenRead(path)){
                        var thumb=new BitmapImage();
                        thumb.BeginInit();thumb.DecodePixelWidth=item.CardWidth;thumb.CacheOption=BitmapCacheOption.OnLoad;
                        thumb.StreamSource=stream;thumb.EndInit();thumb.Freeze();
                        item.Thumb=thumb;
                    }
                }catch(Exception){item.Label+="（読み込み不可）";}
                list.Items.Add(item);
                if(path==selection)list.SelectedItem=item;
            }
        }
        if(layoutLibrary){
            var active=Btn("UseReference").Background;
            var normal=Btn("CloseLibrary").Background;
            Btn("StandardLayouts").Background=standardLayouts?active:normal;
            Btn("CustomFolder").Visibility=standardLayouts?Visibility.Collapsed:Visibility.Visible;
            Btn("PersonalLayouts").Background=standardLayouts?normal:active;
            C<TextBlock>("LayoutCount").Text=list.Items.Count+" 件";
        }
        if(list.SelectedIndex<0&&list.Items.Count>0)list.SelectedIndex=0;
        UpdateLibraryButtons();
    }
    void StoreReference(string name,BitmapSource sketch=null){
        name=name.Trim();
        if(name.Length==0)return;
        if(name.Length>60||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
            throw new Exception("画像の名前にはファイル名に使える文字を60文字以内で指定してください。");
        if(layoutLibrary)EnsureCustom();
        Directory.CreateDirectory(LibraryFolder);
        if(Directory.GetFiles(LibraryFolder,"?_*.png").Any(p=>String.Equals(Path.GetFileNameWithoutExtension(p).Substring(2),name,StringComparison.OrdinalIgnoreCase)))
            throw new Exception("同じ名前の画像があります。別の名前を指定してください。");
        string path=layoutLibrary?Path.Combine(CustomPresets,name+".png"):Path.Combine(LibraryFolder,Scope+"_"+name+".png");
        if(File.Exists(path))throw new Exception("同じ名前の画像があります。別の名前を指定してください。");
        string temp=path+"."+Guid.NewGuid().ToString("N");
        try{Save(sketch??(layoutLibrary?layoutImage:face),temp);File.Move(temp,path);}
        finally{if(File.Exists(temp))File.Delete(temp);}
        standardLayouts=false;ReloadLibrary(path);
        Report(LibraryKind+"を保存しました　"+name+(layoutLibrary?"":" ・ "+scopes[Scope]));
    }
    void UseSavedReference(){
        var item=SelectedReference;
        if(item==null||source==null||job!=null)return;
        if(layoutLibrary){
            SetLayoutReference(item.FilePath);
            Show("Editor");
            Report("保存した構図を適用しました　"+item.Name);
            return;
        }
        if(Check("LockFace").IsChecked==true)return;
        SetFace(item.FilePath);Show("Editor");
        Menu("Scope").SelectedIndex=item.Range;
        Report("保存した顔を適用しました　"+item.Name+" ・ "+scopes[item.Range]);
    }
    void SetupLibraries(){
        Click("StandardLayouts",()=>SwitchLayouts(true));
        foreach(string key in new[]{"AllLayouts","FemaleLayouts","MaleLayouts"}){
            string filter=key;
            Click(filter,()=>{layoutFilter=filter;ReloadLibrary();});
        }
        Click("PersonalLayouts",()=>SwitchLayouts(false));
        Click("CustomFolder",()=>{EnsureCustom();System.Diagnostics.Process.Start("explorer.exe","\""+CustomPresets+"\"");});
        Click("ReloadLayouts",()=>{ImportLayouts(PresetImages,true);ReloadLibrary();});
        Click("OpenFaces",()=>OpenLibrary(false));
        Click("OpenLayouts",()=>OpenLibrary(true));
        Click("CloseLibrary",()=>Show("Editor"));
        C<ListBox>("SavedReferences").SelectionChanged+=(o,e)=>UpdateLibraryButtons();
        Click("SaveReference",()=>StoreReference(Microsoft.VisualBasic.Interaction.InputBox(layoutLibrary?"構図画像をこのPCに保存します。名前を入力してください。":"顔画像と差し替え範囲をこのPCに保存します。名前を入力してください。",LibraryKind+"を保存",layoutLibrary?"":Box("Avatar").Text)));
        Click("UseReference",UseSavedReference);
        Click("DeleteReference",()=>{
            var item=SelectedReference;
            if(standardLayouts||item==null||MessageBox.Show(window,"「"+item.Name+"」を保存一覧から削除しますか？現在の画像と生成履歴は残ります。","保存した"+LibraryKind,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(item.FilePath,Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
            ReloadLibrary();Report("保存一覧から削除しました。");
        });

    }
    void SetFace(string path,BitmapSource pasted=null){
        if(job!=null)return;
        if(source==null){Report("先に二面図・三面図を選択してください。");return;}
        Check("Consent").IsChecked=false;
        if(Check("LockFace").IsChecked==true){Report("顔アップを変更するには固定を外してください。");return;}
        face=path==null?pasted:Load(path);
        if(face==null)Menu("Scope").SelectedIndex=0;
        ResetResult();
        Report("参照画像 "+(1+(face==null?0:1)+(layoutImage==null?0:1))+"枚 ・ 未送信。利用規約をご確認ください。");
    }
}
