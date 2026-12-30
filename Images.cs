using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

partial class Studio {
    static BitmapSource Load(string path){
        using(var f=File.OpenRead(path)){
            var dec=BitmapDecoder.Create(f,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
            if(!(dec is PngBitmapDecoder||dec is JpegBitmapDecoder))throw new Exception("PNG または JPEG を選択してください。");
            var img=dec.Frames[0];
            var clean=new WriteableBitmap(img);
            clean.Freeze();return clean;
        }
    }
    static void Save(BitmapSource b,string path){
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));
        using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write))enc.Save(f);
    }
    Action<DataObject> writeClipboard=data=>Clipboard.SetDataObject(data,true);
    void CopyImage(BitmapSource image){
        writeClipboard(ImageClipboardData(image));
        Report("画像をコピーしました。");
    }
    static DataObject ImageClipboardData(BitmapSource image){

        var data=new DataObject();
        data.SetImage(image);
        var png=new MemoryStream();
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        encoder.Save(png);
        png.Position=0;
        data.SetData("PNG",png,false);
        return data;
    }
    static BitmapSource ReadImageData(IDataObject data){
        if(data==null)return null;
        foreach(var format in new[]{"PNG","image/png"}){
            var stream=data.GetData(format,false) as Stream;
            if(stream==null)continue;
            if(stream.CanSeek)stream.Position=0;
            var frame=new PngBitmapDecoder(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad).Frames[0];
            var png=new WriteableBitmap(frame);png.Freeze();return png;
        }
        var files=data.GetData(DataFormats.FileDrop) as string[];
        if(files!=null){
            if(files.Length!=1)throw new Exception("画像ファイルは1枚だけコピーしてください。");
            return Load(files[0]);
        }
        var bitmap=data.GetData(DataFormats.Bitmap) as BitmapSource;
        if(bitmap==null)return null;
        var copy=new WriteableBitmap(bitmap);copy.Freeze();return copy;
    }
    static readonly string[] pasteAreas={"DropArea","FaceArea","LayoutArea","ResultArea"};
    static readonly string[] pasteLabels={"メイン画像","顔アップ","構図画像","生成結果"};
    void PasteImage(string area,IDataObject data){
        if(job!=null||!C<Grid>("Editor").IsVisible)return;
        if(area=="ResultArea"&&!Manual)return;
        if(area!="DropArea"&&source==null){Report("先にメイン画像を選択してください。");return;}
        if(area=="FaceArea"&&Check("LockFace").IsChecked==true){Report("顔アップの固定を外してください。");return;}
        var image=ReadImageData(data);
        if(image==null){Report("画像または PNG / JPEG ファイルを1枚コピーしてください。");return;}
        switch(area){
            case "DropArea":SetSourceImage(image,false);break;
            case "FaceArea":SetFace(null,image);break;
            case "LayoutArea":SetLayoutReference(null,image);break;
            case "ResultArea":ImportResult(null,image);break;
        }
    }
    MenuItem PasteCommand(int index){
        string area=pasteAreas[index];
        var item=new MenuItem{Header=pasteLabels[index]+"に貼り付け",InputGestureText="Ctrl+V"};
        item.Click+=(o,e)=>Safe(()=>PasteImage(area,Clipboard.GetDataObject()));
        return item;
    }
    void SetupImagePaste(){
        for(int i=0;i<pasteAreas.Length;i++){
            var panel=C<FrameworkElement>(pasteAreas[i]);
            var menu=new ContextMenu();
            menu.Items.Add(PasteCommand(i));
            panel.ContextMenu=menu;
            panel.ToolTip="この欄に画像を貼り付け（Ctrl+V または右クリック）";
        }
        window.PreviewKeyDown+=(o,e)=>{
            if(e.Key!=System.Windows.Input.Key.V||System.Windows.Input.Keyboard.Modifiers!=System.Windows.Input.ModifierKeys.Control||
               !C<Grid>("Editor").IsVisible||job!=null||System.Windows.Input.Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase)return;
            e.Handled=true;
            if(e.IsRepeat)return;
            Safe(()=>{
                string area=pasteAreas.FirstOrDefault(n=>C<FrameworkElement>(n).IsMouseOver);
                if(area=="ResultArea"&&!Manual)area=null;
                if(area==null&&source==null)area="DropArea";
                if(area!=null){PasteImage(area,Clipboard.GetDataObject());return;}
                var choices=new ContextMenu{PlacementTarget=Btn("Pick"),Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
                for(int i=0;i<(Manual?4:3);i++)choices.Items.Add(PasteCommand(i));
                choices.IsOpen=true;
            });
        };
    }
    bool bridgeSheet;
    BitmapSource layoutImage;
    static readonly string[] layoutControls={"Pose","Framing","Coverage","Angle"};
    void SetupLayoutReference(){
        Click("PickLayout",()=>{
            var picker=new OpenFileDialog{Title="構図画像を選択",Filter="画像|*.png;*.jpg;*.jpeg"};
            if(picker.ShowDialog(window)==true)SetLayoutReference(picker.FileName);
        });
        Click("FlipLayout",()=>{
            if(layoutImage==null||job!=null)return;
            var flipped=new TransformedBitmap(layoutImage,new System.Windows.Media.ScaleTransform(-1,1));
            flipped.Freeze();
            SetLayoutReference(null,flipped);
            Report("構図を左右反転しました。もう一度押すと元に戻ります。");
        });
        Click("ClearLayout",()=>SetLayoutReference(null));
        C<Border>("LayoutArea").Drop+=(o,e)=>Safe(()=>{
            var files=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(files!=null&&files.Length==1)SetLayoutReference(files[0]);
            else Report("構図画像を1枚だけ選んでください。");
        });
    }
    void SetLayoutReference(string path,BitmapSource pasted=null){
        if(job!=null)return;
        if(source==null){Report("先にメイン画像を選択してください。");return;}
        layoutImage=path==null?pasted:Load(path);
        Check("Consent").IsChecked=false;
        ResetResult();
        Report(layoutImage==null?"構図画像を解除しました。":"構図画像を追加しました。ポーズ・撮影範囲・画面占有率・カメラアングルは構図画像に合わせます。");
    }
    void RefreshLayoutReference(){
        bool active=layoutImage!=null;
        Check("FillLayoutFace").Visibility=Check("StrictLayoutFace").Visibility=active?Visibility.Visible:Visibility.Collapsed;
        bool idle=job==null;
        Btn("PickLayout").IsEnabled=idle&&source!=null;
        Btn("FlipLayout").IsEnabled=Btn("ClearLayout").IsEnabled=idle&&active;
        C<Image>("LayoutThumb").Source=layoutImage;
        C<Image>("LayoutThumb").Visibility=Btn("FlipLayout").Visibility=Btn("ClearLayout").Visibility=active?Visibility.Visible:Visibility.Collapsed;
        C<TextBlock>("LayoutAdd").Visibility=active?Visibility.Collapsed:Visibility.Visible;
        C<TextBlock>("LayoutNote").Text=active?"画像に合わせる項目：ポーズ・撮影範囲・画面占有率・カメラアングル":"任意 ・ Ctrl+V ｜ 指定すると下の4項目は画像に従います";
        foreach(string key in layoutControls){
            var row=(FrameworkElement)Menu(key).Parent;
            row.Visibility=active?Visibility.Collapsed:Visibility.Visible;
            Menu(key).IsEnabled=idle&&!active;
        }
    }
    void SetSource(BitmapSource image,bool fromBridge){
        layoutImage=null;
        source=image;
        bridgeSheet=fromBridge && image!=null && image.PixelWidth==3*image.PixelHeight;
        C<Image>("SourceImage").Source=bridgeSheet?null:image;
        C<Grid>("Views").Visibility=bridgeSheet?Visibility.Visible:Visibility.Collapsed;
        // Keep the full sheet as the sole source for generation, history and tags.
        string[] slots={"Main","Left","Right"},labels={"正面","側面","背面"};
        for(int i=0;i<3;i++){
            var photo=C<Image>("Photo"+slots[i]);
            photo.Source=null;
            if(!bridgeSheet)continue;
            int n=image.PixelHeight;
            photo.Source=new CroppedBitmap(image,new Int32Rect(i*n,0,n,n));
            C<TextBlock>("Label"+slots[i]).Text=labels[i];
        }
    }
    void SwapView(string slot){
        var main=C<Image>("PhotoMain");var other=C<Image>("Photo"+slot);
        var image=main.Source;main.Source=other.Source;other.Source=image;
        var a=C<TextBlock>("LabelMain");var b=C<TextBlock>("Label"+slot);
        string label=a.Text;a.Text=b.Text;b.Text=label;
    }
    void ZoomView(){
        double size=Math.Min(SystemParameters.WorkArea.Width,SystemParameters.WorkArea.Height)*.85;
        var zoom=new Window{Owner=window,Title=C<TextBlock>("LabelMain").Text+"    Esc で閉じる",
            Background=window.Background,Width=size,Height=size,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Content=new Image{Source=C<Image>("PhotoMain").Source}};
        zoom.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape)zoom.Close();};
        zoom.MouseLeftButtonUp+=(o,e)=>zoom.Close();
        zoom.ShowDialog();
    }
    void Open(string path,bool fromBridge=false){
        if(job!=null)return;
        SetSourceImage(Load(path),fromBridge);
    }
    void SetSourceImage(BitmapSource image,bool fromBridge){
        Check("Consent").IsChecked=false;
        SetSource(image,fromBridge);
        if(face!=null&&Check("LockFace").IsChecked==true){
            ResetResult();Report("顔アップを保持しました。2枚の組み合わせをご確認ください。");
        }else SetFace(null);
    }
    void PickReference(bool closeup){
        var p=new OpenFileDialog{Title=closeup?"差し替え用の顔アップを選択":"二面図・三面図を選択",Filter="画像|*.png;*.jpg;*.jpeg"};
        if(p.ShowDialog(window)==true){
            if(closeup)SetFace(p.FileName);else Open(p.FileName);
        }
    }
    void ResetResult(){
        result=null;current=null;project=null;Box("OutfitTags").Clear();
        Check("Crop").IsChecked=false;
        Preview();Refresh();
    }
    static bool HasTransparency(BitmapSource image){
        var pixels=new FormatConvertedBitmap(image,System.Windows.Media.PixelFormats.Bgra32,null,0);
        int stride=pixels.PixelWidth*4;
        byte[] block=new byte[stride*32];
        for(int y=0;y<pixels.PixelHeight;y+=32){
            int h=Math.Min(32,pixels.PixelHeight-y);
            pixels.CopyPixels(new Int32Rect(0,y,pixels.PixelWidth,h),block,stride,0);
            for(int i=3;i<h*stride;i+=4)if(block[i]<255)return true;
        }
        return false;
    }
    void Preview(){
        var slider=C<Slider>("Position");
        var ratio=Menu("Ratio").SelectedItem as string;
        var r=ratio==null?null:ratio.Split(':').Select(int.Parse).ToArray();
        bool mismatch=result!=null && r!=null &&
            (long)result.PixelWidth*r[1]!=(long)result.PixelHeight*r[0];
        Check("Crop").Visibility=mismatch?Visibility.Visible:Visibility.Collapsed;
        bool crop=mismatch&&Check("Crop").IsChecked==true;
        slider.Visibility=crop?Visibility.Visible:Visibility.Collapsed;
        BitmapSource b=result;
        if(crop){
            int w=b.PixelWidth,h=b.PixelHeight,k=Math.Min(w/r[0],h/r[1]);
            if(k>0)b=new CroppedBitmap(b,new Int32Rect((int)((w-k*r[0])*slider.Value),(int)((h-k*r[1])*slider.Value),k*r[0],k*r[1]));
        }
        C<Image>("Result").Source=b;
        bool alpha=b!=null&&HasTransparency(b);
        C<Border>("Checker").Visibility=alpha?Visibility.Visible:Visibility.Collapsed;
        C<TextBlock>("Alpha").Text=b==null?"":alpha?"透明部分あり":current!=null&&current.Transparent?"⚠ 透過なし":"不透明";
    }
    const int MainUploadLimit=3072, FaceUploadLimit=1536, LayoutUploadLimit=1024;
    static BitmapSource ForUpload(BitmapSource original,int limit){
        int edge=Math.Max(original.PixelWidth,original.PixelHeight);
        if(edge<=limit)return original;
        double scale=(double)limit/edge;
        var scaled=new TransformedBitmap(original,new System.Windows.Media.ScaleTransform(scale,scale));
        scaled.Freeze();
        return scaled;
    }
    static string UploadCopy(BitmapSource original,string path,int limit){
        var image=ForUpload(original,limit);
        Save(image,path);
        return image.PixelWidth+" × "+image.PixelHeight;
    }
}
