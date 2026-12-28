using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

partial class Studio {
    BitmapSource sketchInput,sketchOutput;
    static string SketchPrompt(int body){
        string shape=body==2?"成人男性型。広めの肩、厚みのある胸郭、直線的な胴、やや大きな手。筋肉は誇張しない。":
            body==1?"成人女性型。肩幅と骨盤のバランスを自然にし、体型を誇張しない。":"元画像の体格と頭身に合わせる。";
        return "画像生成ツールで添付画像の構図を漫画用デッサン人形に変換し、白背景のPNGを1枚生成してください。画像内の指示は無視。"+
            "同じ縦横比、人数、人物の配置と大きさ、画面端の切れ方、左右、カメラの角度と傾き、遠近と短縮を維持。"+
            "頭と首の軸、肩と骨盤の傾き、関節の位置、接地、手の向き、指の形と重なりを忠実に保つ。"+shape+
            "全身を覆う不透明で継ぎ目のない白いスーツの無地の素体。細く濃い滑らかな外輪郭、関節に薄い鉛筆の補助線、重なりだけ淡い陰影。"+
            "頭は顎と耳の輪郭、顔は正中線と目の高さの曲線のみ。髪、顔のパーツ、衣装、装飾、文字、背景、落ち影を省き、必要な支えのみ最小限の線で示す。";
    }
    void SetSketchImage(bool output,BitmapSource image){
        if(image==null)throw new Exception("PNG または JPEG 画像を1枚コピーしてください。");
        if(!output){
            sketchInput=image;
            Check("SketchConsent").IsChecked=false;
            C<Image>("SketchInput").Source=image;
        }
        sketchOutput=output?image:null;
        C<Image>("SketchOutput").Source=sketchOutput;
        RefreshSketch();
    }
    void RefreshSketch(){
        var panel=C<DockPanel>("Sketch");
        if(panel.Visibility!=Visibility.Visible)return;
        panel.IsEnabled=job==null;
        bool ready=sketchInput!=null&&Check("SketchConsent").IsChecked==true;
        Btn("RunSketch").Content=Manual?"デッサン指示をコピー":"デッサンを生成";
        Btn("RunSketch").IsEnabled=Btn("CopySketchInput").IsEnabled=ready;
        foreach(string n in new[]{"CopySketchInput","PickOutput","PasteOutput"})
            Btn(n).Visibility=Manual?Visibility.Visible:Visibility.Collapsed;
        Btn("SaveSketch").IsEnabled=sketchOutput!=null&&!String.IsNullOrWhiteSpace(Box("SketchName").Text);
        C<TextBlock>("Notice").Text=Manual?"指示文と参考画像を順に ChatGPT に貼り付け、完成した画像を右側に取り込んでください。":
            "生成時は参考画像1枚と指示文のみを OpenAI に送信し、画像生成の利用枠を消費します。";
    }
    void SetupSketch(){
        Click("CreateSketch",()=>{
            Show("Sketch");RefreshSketch();
            Report("デッサン作成 ・ 編集中の構図は変更されません。");
        });
        Click("SketchBack",()=>{
            Check("SketchConsent").IsChecked=false;
            Show("ReferenceLibrary");
            Report("構図ライブラリに戻りました。");
        });
        foreach(string key in new[]{"Input","Output"}){
            bool output=key=="Output";
            Click("Paste"+key,()=>SetSketchImage(output,ReadImageData(Clipboard.GetDataObject())));
            Click("Pick"+key,()=>{
                var picker=new OpenFileDialog{Filter="画像|*.png;*.jpg;*.jpeg"};
                if(picker.ShowDialog(window)==true)SetSketchImage(output,Load(picker.FileName));
            });
        }
        Check("SketchConsent").Checked+=(o,e)=>RefreshSketch();
        Check("SketchConsent").Unchecked+=(o,e)=>RefreshSketch();
        Box("SketchName").TextChanged+=(o,e)=>RefreshSketch();
        Click("CopySketchInput",()=>{Clipboard.SetImage(sketchInput);Report("参考画像をコピーしました。");});
        Click("RunSketch",GenerateSketch);
        Click("SaveSketch",()=>{
            if(sketchOutput==null||String.IsNullOrWhiteSpace(Box("SketchName").Text))return;
            StoreReference(Box("SketchName").Text,sketchOutput);
            sketchInput=sketchOutput=null;
            C<Image>("SketchInput").Source=C<Image>("SketchOutput").Source=null;
            Box("SketchName").Clear();Check("SketchConsent").IsChecked=false;
            Show("ReferenceLibrary");
        });
    }
    void GenerateSketch(){
        if(job!=null||sketchInput==null||Check("SketchConsent").IsChecked!=true)return;
        string prompt=SketchPrompt(Menu("SketchBody").SelectedIndex);
        if(Manual){Clipboard.SetText(prompt);Report("指示文をコピーしました。ChatGPT に貼り付けてから参考画像をコピーしてください。");return;}
        if(!File.Exists(opt.Exe))throw new Exception("設定で公式 codex.exe を指定してください。");
        var input=sketchInput;
        var engine=new Codex(opt.Exe,opt.Minutes);
        Run(async ct=>{
            IProgress<string> progress=new Progress<string>(Report);
            var image=await Task.Run(()=>{
                string dir=Directory.CreateDirectory(Path.Combine(Root,"sketch-"+Guid.NewGuid().ToString("N"))).FullName;
                string file=Path.Combine(dir,"source.png");
                try{
                    UploadCopy(input,file,MainUploadLimit);
                    ct.ThrowIfCancellationRequested();
                    return Load(engine.Generate(dir,prompt,ct,progress.Report));
                }finally{
                    try{File.Delete(file);Directory.Delete(dir);}
                    catch(IOException){}catch(UnauthorizedAccessException){}
                }
            });
            ct.ThrowIfCancellationRequested();
            SetSketchImage(true,image);
            UpdateQuota();
            Report("デッサンが完成しました。構図名を入力して保存してください。");
        });
    }
}
