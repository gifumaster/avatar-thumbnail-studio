using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

partial class Studio {
    public class Preferences {
        public string Name,Purpose,Art,Style,Pose,Ratio,Extra;
        public bool Transparent,StrictLayoutFace,FillLayoutFace;
        public Dictionary<string,string> Shot;
    }
    string LastSettings {get{return Path.Combine(Root,"last-generation.json");}}
    string PresetFolder {get{return Path.Combine(Root,"presets");}}
    Preferences Snapshot(string name=null){
        return new Preferences{Art=SoloArt,Name=name,Purpose=Menu("Purpose").Text,Style=Menu("StyleList").Text,
            Pose=Menu("Pose").Text,Ratio=Menu("Ratio").Text,Shot=SelectedShot(),
            Transparent=IsTransparent,FillLayoutFace=FillLayoutFace,StrictLayoutFace=Check("StrictLayoutFace").IsChecked==true,Extra=name==null?null:Box("Extra").Text};
    }
    void ApplyPreferences(Preferences value){
        if(value==null)return;
        SoloArt=value.Art;
        Menu("Purpose").SelectedIndex=Math.Max(0,Array.IndexOf(purposes,value.Purpose));
        RestoreShot(value.Shot);
        Check("StrictLayoutFace").IsChecked=value.StrictLayoutFace;
        Check("FillLayoutFace").IsChecked=value.FillLayoutFace;
        RestoreBackground(value.Style,value.Transparent);
        Menu("Pose").SelectedIndex=Math.Max(0,Menu("Pose").Items.IndexOf(value.Pose));
        if(value.Name!=null){
            if(Menu("Ratio").Items.Contains(value.Ratio))Menu("Ratio").SelectedItem=value.Ratio;
            Box("Extra").Text=value.Extra??"";
        }

        Check("Consent").IsChecked=false;
    }
    void SavePreset(string name){
        name=name.Trim();
        if(name.Length==0)return;
        if(name.Length>48||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)throw new Exception("名前はファイル名に使える48文字以内で指定してください。");
        Directory.CreateDirectory(PresetFolder);
        string file=Path.Combine(PresetFolder,"preset-"+name+".json");
        if(File.Exists(file)&&MessageBox.Show(window,"「"+name+"」を上書きしますか？","プリセット",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        Write(file,Snapshot(name));Report("プリセットを保存しました　"+name);
    }
    MenuItem Option(string title,Action action){
        var item=new MenuItem{Header=title};
        item.Click+=(o,e)=>Safe(action);
        return item;
    }
    void ShowPresets(){
        var menu=new ContextMenu{PlacementTarget=Btn("Presets"),Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
        menu.Items.Add(Option("現在の設定を保存…",()=>SavePreset(Microsoft.VisualBasic.Interaction.InputBox("生成条件・比率・追加プロンプトを保存します。画像は含みません。","プリセット名"))));
        menu.Items.Add(Option("初期設定に戻す",()=>ApplyPreferences(new Preferences{Name="",Ratio=opt.Ratio})));
        if(Directory.Exists(PresetFolder)){
            var remove=new MenuItem{Header="削除"};
            foreach(string file in Directory.GetFiles(PresetFolder,"preset-*.json").OrderBy(x=>x)){
                string label=Path.GetFileNameWithoutExtension(file).Substring(7);
                menu.Items.Add(Option(label,()=>{ApplyPreferences(json.Deserialize<Preferences>(File.ReadAllText(file)));Report("プリセットを適用しました　"+label);}));
                remove.Items.Add(Option(label,()=>{
                    if(MessageBox.Show(window,"「"+label+"」を削除しますか？","プリセット",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(file,Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                }));
            }
            if(remove.Items.Count>0){menu.Items.Add(new Separator());menu.Items.Add(remove);}
        }
        menu.IsOpen=true;
    }
    void SetupPreferences(){
        Click("Presets",ShowPresets);
        Click("Sessions",ManageSessions);
        if(File.Exists(LastSettings))Safe(()=>ApplyPreferences(json.Deserialize<Preferences>(File.ReadAllText(LastSettings))));
    }
}
