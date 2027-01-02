using System;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Studio {
    const string OriginalArt="元画像の画風を維持";
    const string AnimeArt="アニメ調";
    static readonly string[] ArtNames={OriginalArt,AnimeArt,"セル塗り","水彩画","厚塗り","色鉛筆"};
    static readonly string[] ArtDetails={
        "外見資料の線・陰影・質感を維持",
        "繊細な線と透明感のある彩色",
        "明快な輪郭と段階的な影",
        "淡い色の重なりとにじみ",
        "筆跡を生かした立体的な陰影",
        "細かな色線と紙の風合い"
    };
    static string ArtName(string name,string fallback){
        if(name=="資料の画風を維持")return OriginalArt;
        return ArtNames.Contains(name)?name:fallback;
    }
    static string ArtDirection(string name){
        return "\n画風："+name+"。"+ArtDetails[Array.IndexOf(ArtNames,name)]+"。外見資料の顔立ち・髪色・衣装・装飾を保ち、構図資料の画風は取り入れない。";
    }
    string SoloArt {
        get{return (string)Btn("ChooseArt").Content;}
        set{Btn("ChooseArt").Content=ArtName(value,OriginalArt);}
    }
    static BitmapSource[] ArtTiles(){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("ArtSamples.png")){
            var sheet=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            int w=sheet.PixelWidth/3,h=sheet.PixelHeight/2;
            return Enumerable.Range(0,6).Select(i=>(BitmapSource)new CroppedBitmap(sheet,
                new Int32Rect(i%3*w+2,i/3*h+2,w-4,h-4))).ToArray();
        }
    }
    static string ChooseArt(Window owner,string selected){
        var dialog=new Window{Owner=owner,Title="画風プリセット",WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Background=owner.Background,Foreground=Brushes.White,FontFamily=owner.FontFamily,FontSize=14,
            Width=Math.Min(774,SystemParameters.WorkArea.Width),Height=Math.Min(710,SystemParameters.WorkArea.Height)};
        var root=new DockPanel{Margin=new Thickness(16)};
        dialog.Content=root;
        var heading=new TextBlock{Text="画風を選択",FontSize=21,FontWeight=FontWeights.Bold,Margin=new Thickness(6,0,0,4)};
        DockPanel.SetDock(heading,Dock.Top);root.Children.Add(heading);
        var hint=new TextBlock{Text="画像をクリックして適用します。見本は比較用です。元画像を維持する場合は、お使いの資料に合わせます。",
            TextWrapping=TextWrapping.Wrap,Foreground=Brushes.LightSteelBlue,Margin=new Thickness(6,0,6,10)};
        DockPanel.SetDock(hint,Dock.Top);root.Children.Add(hint);
        var cancel=new Button{Content="キャンセル",IsCancel=true,HorizontalAlignment=HorizontalAlignment.Right,
            Padding=new Thickness(14,5,14,5),Margin=new Thickness(6)};
        DockPanel.SetDock(cancel,Dock.Bottom);root.Children.Add(cancel);
        var grid=new UniformGrid{Columns=3,Rows=2};
        root.Children.Add(new ScrollViewer{Content=grid,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        var tiles=ArtTiles();
        for(int i=0;i<tiles.Length;i++){
            string name=ArtNames[i];
            bool active=name==selected;
            var panel=new StackPanel();
            panel.Children.Add(new Image{Source=tiles[i],Width=202,Height=202,Stretch=Stretch.Uniform});
            panel.Children.Add(new TextBlock{Text=(active?"✓ ":"")+name,FontWeight=FontWeights.Bold,
                HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,5,0,2)});
            panel.Children.Add(new TextBlock{Text=ArtDetails[i],FontSize=12,Foreground=Brushes.LightSteelBlue,
                HorizontalAlignment=HorizontalAlignment.Center});
            var card=new Button{Content=panel,Padding=new Thickness(5),Margin=new Thickness(5),
                Background=new SolidColorBrush(active?Color.FromRgb(32,85,78):Color.FromRgb(37,44,58)),
                Foreground=Brushes.White,BorderBrush=active?Brushes.Aquamarine:Brushes.Transparent,
                BorderThickness=new Thickness(2),Cursor=System.Windows.Input.Cursors.Hand};
            card.Style=new Style(typeof(Button));
            card.Click+=(o,e)=>{selected=name;dialog.DialogResult=true;};
            grid.Children.Add(card);
        }
        dialog.ShowDialog();
        return selected;
    }
}
