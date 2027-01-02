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
        string direction="\n画風："+name+"。"+ArtDetails[Array.IndexOf(ArtNames,name)]+"。外見資料の顔立ち・髪色・衣装・装飾を保ち、構図資料の画風は取り入れない。";
        string technique;
        switch(name){
            case "厚塗り":
                technique="不透明な油彩。輪郭線を塗り込み、明暗と暖色・寒色の大きな色面で形を立ち上げる。頬や鼻、指の面に沿って幅広い平筆の跡を残す。髪は太い束ごとに絵具を重ね、光の当たる稜線に厚い一筆を置く。服の柄も折り目に沿った筆致で描く。均一な細線やエアブラシ仕上げは避ける。";
                break;
            case "色鉛筆":
                technique="乾いた色鉛筆の手描き。輪郭は筆圧で濃淡の変わる途切れた色線。頬や手の明部は紙の白を広く残し、影は斜線の密度と交差で作る。髪は流れに沿う長い線、服の柄は短い重ね線で描く。線の隙間に紙目を残し、滑らかなデジタル塗りや光沢を避ける。";
                break;
            case AnimeArt:
                technique="日本のテレビアニメの一場面。強弱のある整理された線画と明るいベース色。前髪の落ち影と顎下の影は境界の明快な一段影。鼻と口は短い線、瞳は澄んだ色と小さな光点で表す。髪は大きな束と帯状のハイライトにまとめ、服の柄は平面的に図案化する。肌の光沢、細密な毛筋、布の織り目は省く。";
                break;
            default:return direction;
        }
        return direction+"\n外見資料からは人物の特徴と配色を読み取り、顔・手・髪・衣装のすべてを次の技法で描き直す。表面にフィルターを重ねるだけの処理は禁止。"+technique;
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
