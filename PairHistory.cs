using System;
using System.IO;
using System.Web.Script.Serialization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;

partial class Studio {
    class PairInfo {
        public string Name,Tags,Engine;
        public bool Accepted;
        public TokenCount Usage;
    }
    static PairInfo PairDetails(string dir,JavaScriptSerializer reader=null){
        string path=Path.Combine(dir,"history.json");
        return File.Exists(path)?(reader??json).Deserialize<PairInfo>(File.ReadAllText(path))??new PairInfo():new PairInfo();
    }
    static bool PairRecord(string dir){
        return Regex.IsMatch(Path.GetFileName(dir),@"\A[0-9]{8}-[0-9]{6}-P[0-9]{2}-[a-f0-9]{6}\z")
            &&(File.GetAttributes(dir)&FileAttributes.ReparsePoint)==0&&File.Exists(Path.Combine(dir,"prompt.txt"));
    }
    static void DeletePairRecord(string archive,string dir,Action<string> recycle){
        dir=Path.GetFullPath(dir);
        if(!string.Equals(Path.GetDirectoryName(dir),Path.GetFullPath(archive),StringComparison.OrdinalIgnoreCase)
            ||!PairRecord(dir)||new[]{archive,Path.GetDirectoryName(archive),Root}.Any(p=>(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0))
            throw new IOException("ペア履歴の保存先を確認できません。");
        var files=new[]{"1-A.png","2-B.png","3-pose.png","4-face-A.png","4-face-B.png","5-face-B.png","prompt.txt","pair.json","result.png","history.json","repair.txt"};
        foreach(string path in Directory.GetFileSystemEntries(dir)){
            var attr=File.GetAttributes(path);
            if((attr&FileAttributes.ReparsePoint)==0){
                if((attr&FileAttributes.Directory)==0&&files.Contains(Path.GetFileName(path)))continue;
                if((attr&FileAttributes.Directory)!=0&&Regex.IsMatch(Path.GetFileName(path),@"\Aicons-[0-9]{8}-[0-9]{6}-[0-9]{3}\z")
                    &&Directory.GetFileSystemEntries(path).All(p=>new[]{"left.png","right.png"}.Contains(Path.GetFileName(p))&&
                    (File.GetAttributes(p)&(FileAttributes.Directory|FileAttributes.ReparsePoint))==0))continue;
            }
            throw new IOException("履歴以外のファイルまたはリンクがあるため、削除を中止しました。");
        }
        recycle(dir);
        if(Directory.Exists(dir))throw new IOException("履歴を削除できませんでした。");
    }
    Entry DescribePair(string dir,string[] names,JavaScriptSerializer reader=null){
        var parts=Path.GetFileName(dir).Split('-');
        string name=names.FirstOrDefault(n=>n.StartsWith(parts[2]+" "));
        DateTime time;
        string stamp=DateTime.TryParseExact(parts[0]+parts[1],"yyyyMMddHHmmss",null,System.Globalization.DateTimeStyles.None,out time)?time.ToString("yyyy/MM/dd HH:mm:ss"):parts[0];
        string meta=Path.Combine(dir,"pair.json");
        var state=File.Exists(meta)?(reader??json).Deserialize<PairState>(File.ReadAllText(meta)):new PairState();
        if(state==null)throw new InvalidDataException("pair.json");
        var info=PairDetails(dir,reader);
        bool done=File.Exists(Path.Combine(dir,"result.png"));
        string label=done?(File.Exists(Path.Combine(dir,"repair.txt"))?"部分修正":"生成済み"):"資料のみ";
        return new Entry{Avatar=string.IsNullOrWhiteSpace(info.Name)?"ペア":info.Name,Date=stamp,Pose=Path.GetFileNameWithoutExtension(name)??parts[2],
            Accepted=info.Accepted,Tags=info.Tags,Usage=info.Usage,Engine=info.Engine,
            Style=string.Join(" / ",new[]{state.Art,state.Background,state.Height,state.Mirror?"左右反転":null}.Where(s=>!string.IsNullOrEmpty(s))),
            Purpose=label,Result=done?"result.png":"3-pose.png",Extra=state.Note??File.ReadAllText(Path.Combine(dir,"prompt.txt"))};
    }
    void PairHistory(Window owner,string archive,string[] names,bool readOnly,Action<string> restore,Action<int> repair,Action<string> deleted){
        var dlg=new Window{Owner=owner,Title="ペア履歴",Width=Math.Min(1000,SystemParameters.WorkArea.Width),Height=Math.Min(720,SystemParameters.WorkArea.Height),
            MinWidth=760,MinHeight=440,Background=owner.Background,Foreground=owner.Foreground,FontFamily=owner.FontFamily,FontSize=14,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        dlg.Resources.MergedDictionaries.Add(window.Resources);
        var body=new DockPanel{Margin=new Thickness(16)};dlg.Content=body;
        var list=new ListBox{Background=owner.Background,Foreground=owner.Foreground,BorderThickness=new Thickness(0),ItemContainerStyle=C<ListBox>("List").ItemContainerStyle};
        var records=new System.Collections.ObjectModel.ObservableCollection<ListBoxItem>();
        list.ItemsSource=records;
        ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
        var top=new DockPanel{Margin=new Thickness(0,0,0,8)};
        var filters=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,10)};
        var bottom=new DockPanel{Margin=new Thickness(0,10,0,0)};
        foreach(var panel in new Panel[]{top,filters,bottom}){
            DockPanel.SetDock(panel,panel==bottom?Dock.Bottom:Dock.Top);body.Children.Add(panel);
        }
        body.Children.Add(list);
        Action<Action> guard=work=>{try{work();}catch(OperationCanceledException){}catch(Exception ex){MessageBox.Show(dlg,ex.Message,"ペア履歴");}};
        Func<string,Action,Button> btn=(label,work)=>{
            var b=new Button{Content=label,Padding=new Thickness(11,8,11,8),Margin=new Thickness(3)};
            b.Click+=(s,e)=>guard(work);return b;
        };
        var search=new TextBox{ToolTip="名前・タグ・構図・背景・追加指示などをスペースで絞り込み"};
        var stars=new CheckBox{Content="★ 採用のみ",Foreground=Brushes.Gold,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,10,0)};
        var gallery=new CheckBox{Content="画像のみ",Foreground=Brushes.Aquamarine,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,10,0)};
        var mode=new ComboBox{ItemsSource=new[]{"すべて","生成済み","資料のみ"},SelectedIndex=0,Width=120};
        var pose=new ComboBox{ItemsSource=new[]{"すべての構図"}.Concat(names.Select(n=>Path.GetFileNameWithoutExtension(n))).ToArray(),SelectedIndex=0,Width=248,Margin=new Thickness(8,0,12,0)};
        var count=new TextBlock{Foreground=Brushes.Aquamarine};
        filters.Children.Add(mode);filters.Children.Add(pose);filters.Children.Add(count);
        var clear=btn("クリア",()=>{search.Clear();stars.IsChecked=false;mode.SelectedIndex=pose.SelectedIndex=0;});
        foreach(var c in new Control[]{clear,gallery,stars}){DockPanel.SetDock(c,Dock.Right);top.Children.Add(c);}
        top.Children.Add(new TextBlock{Text="検索   "});top.Children.Add(search);
        Func<ListBoxItem> selected=()=>list.SelectedItem as ListBoxItem;
        Func<string> directory=()=>(string)selected().Tag;
        int slot=-1;
        Action open=()=>{
            if(selected()==null)return;
            if(readOnly){OpenHistoryImage(selected());return;}
            dlg.DialogResult=true;
        };
        var load=btn(readOnly?"生成画像を開く":"選択した履歴を開く",open);
        load.Background=new SolidColorBrush(Color.FromRgb(56,109,101));
        Action refresh=null;
        Action<bool> edit=toggle=>{
            if(readOnly||selected()==null)return;
            var row=selected();string dir=directory();
            var info=PairDetails(dir);
            if(toggle)info.Accepted=!info.Accepted;
            else{
                var editWindow=new Window{Title="名前とタグ",Owner=dlg,Width=450,Height=270,Background=dlg.Background,Foreground=dlg.Foreground,WindowStartupLocation=WindowStartupLocation.CenterOwner};
                editWindow.Resources.MergedDictionaries.Add(window.Resources);
                var fields=new StackPanel{Margin=new Thickness(18)};
                var title=new TextBox{Text=info.Name??"",Margin=new Thickness(0,4,0,10)};
                var tags=new TextBox{Text=info.Tags??"",Margin=new Thickness(0,4,0,10)};
                fields.Children.Add(new TextBlock{Text="ペア名・アバター名"});fields.Children.Add(title);
                fields.Children.Add(new TextBlock{Text="検索用タグ"});fields.Children.Add(tags);
                var save=btn("保存",()=>editWindow.DialogResult=true);save.IsDefault=true;
                fields.Children.Add(save);editWindow.Content=fields;
                if(editWindow.ShowDialog()!=true)return;
                info.Name=title.Text.Trim();info.Tags=tags.Text.Trim();
            }
            Write(Path.Combine(dir,"history.json"),info);
            row.Content=DescribePair(dir,names);row.ToolTip=((Entry)row.Content).Heading;
            refresh();
        };
        var star=btn("★ 採用を切り替え",()=>edit(true));
        var labels=btn("名前・タグ",()=>edit(false));
        var remove=btn("履歴を削除",()=>{
            if(readOnly||selected()==null)return;
            var row=selected();string dir=directory();
            string warning=((Entry)row.Content).Heading+"\n"+((Entry)row.Content).Summary+
                "\n\nこの履歴1件をWindowsのごみ箱に移しますか？\n履歴内の資料・結果・設定"+
                (Directory.GetDirectories(dir,"icons-*").Length>0?"・分割アイコン":"")+"が対象です。\n元画像・登録資料・他の履歴は残ります。";
            if(MessageBox.Show(dlg,warning,"ペア履歴の削除",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            DeletePairRecord(archive,dir,d=>FileSystem.DeleteDirectory(d,UIOption.OnlyErrorDialogs,RecycleOption.SendToRecycleBin,UICancelOption.ThrowException));
            ForgetRecord(dir);deleted(dir);records.Remove(row);refresh();
        });
        remove.Background=new SolidColorBrush(Color.FromRgb(121,57,72));
        foreach(var b in new[]{btn("戻る",dlg.Close),remove,star,labels}){DockPanel.SetDock(b,Dock.Right);bottom.Children.Add(b);}
        bottom.Children.Add(load);
        Action buttons=()=>{
            bool valid=selected()!=null;
            remove.IsEnabled=star.IsEnabled=labels.IsEnabled=valid&&!readOnly;
            load.IsEnabled=valid&&(!readOnly||((Entry)selected().Content).Result=="result.png");
        };
        list.SelectionChanged+=(s,e)=>buttons();
        string status=" 読込中";
        Action updateCount=()=>count.Text=list.Items.Count+" 件"+status+(readOnly?"   生成中は閲覧のみ":"");
        refresh=()=>{
            var prior=selected();
            int index=list.SelectedIndex;
            var words=search.Text.Split(new[]{' ','　',','},StringSplitOptions.RemoveEmptyEntries);
            list.Items.Filter=o=>{
                var item=(ListBoxItem)o;
                var entry=(Entry)item.Content;
                if(stars.IsChecked==true&&!entry.Accepted)return false;
                if(mode.SelectedIndex>0&&(entry.Result=="result.png")!=(mode.SelectedIndex==1))return false;
                if(pose.SelectedIndex>0&&entry.Pose!=(string)pose.SelectedItem)return false;
                if(words.Length==0)return true;
                string text=entry.Heading+" "+entry.Summary+" "+entry.Keywords+" "+entry.Extra;
                return words.All(word=>text.IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0);
            };
            updateCount();
            if(prior!=null&&list.Items.Contains(prior))list.SelectedItem=prior;
            else list.SelectedIndex=Math.Min(Math.Max(0,index),list.Items.Count-1);
            buttons();
        };
        var defaultPanel=list.ItemsPanel;
        var wrap=GalleryPanel.Template();
        Action view=()=>{
            list.Tag=gallery.IsChecked==true;
            list.ItemsPanel=gallery.IsChecked==true?wrap:defaultPanel;
            if(selected()!=null)list.ScrollIntoView(selected());
        };
        gallery.Checked+=(s,e)=>view();gallery.Unchecked+=(s,e)=>view();
        mode.SelectionChanged+=(s,e)=>refresh();pose.SelectionChanged+=(s,e)=>refresh();
        stars.Checked+=(s,e)=>refresh();stars.Unchecked+=(s,e)=>refresh();search.TextChanged+=(s,e)=>refresh();
        var menu=new ContextMenu();
        Func<ListBoxItem> target=()=>menu.PlacementTarget as ListBoxItem;
        Func<string,Action,MenuItem> add=(title,work)=>{
            var m=new MenuItem{Header=title};
            m.Click+=(s,e)=>guard(()=>{list.SelectedItem=target();if(selected()!=null)work();});menu.Items.Add(m);return m;
        };
        var show=add("生成画像を開く",()=>OpenHistoryImage(selected()));
        var copy=add("画像をコピー",()=>CopyImage(Load(HistoryImagePath(selected()))));
        add("保存フォルダーを開く",()=>openHistoryPath(directory()));
        var a=add("A の資料で部分修正…",()=>{slot=0;open();});
        var bRepair=add("B の資料で部分修正…",()=>{slot=1;open();});
        menu.Opened+=(s,e)=>{
            bool done=target()!=null&&((Entry)target().Content).Result=="result.png";
            show.IsEnabled=copy.IsEnabled=done;
            a.IsEnabled=bRepair.IsEnabled=done&&!readOnly;
        };
        var scan=new System.Threading.CancellationTokenSource();
        dlg.Closed+=(s,e)=>scan.Cancel();
        refresh();
        Func<bool,System.Threading.Tasks.Task> populate=immediate=>ReadHistory(list,archive,names,scan.Token,immediate,(dir,info)=>{
                var row=new ListBoxItem{Tag=dir,Content=info,ContextMenu=menu,ToolTip=info.Heading+"  "+info.Summary};
                row.Loaded+=(s,e)=>LoadStudioThumbnail(row,row.Template.FindName("PreviewImage",row) as Image,Path.Combine(dir,info.Result));
                row.Unloaded+=(s,e)=>{var pic=row.Template.FindName("PreviewImage",row) as Image;if(pic!=null)pic.Source=null;};
                row.MouseDoubleClick+=(s,e)=>{if(e.ChangedButton==System.Windows.Input.MouseButton.Left)guard(()=>{list.SelectedItem=row;if(load.IsEnabled)open();});};
                records.Add(row);
        },(loading,errors)=>{
            status=(loading?" 読込中":"")+(errors>0?" 読込失敗 "+errors+" 件":"");
            updateCount();
            if(list.SelectedIndex<0&&list.Items.Count>0)list.SelectedIndex=0;
            buttons();
        });
        dlg.Loaded+=async (s,e)=>{
            try{await populate(false);}
            catch(Exception ex){if(!scan.IsCancellationRequested){status=" 読込失敗";updateCount();dlg.Title+=" "+ex.Message;}}
        };
#if STUDIO_TEST
        if(Environment.GetCommandLineArgs().Contains("--pair-test")){
            populate(true).GetAwaiter().GetResult();
            mode.SelectedIndex=2;
            if(list.Items.Count!=0||remove.IsEnabled)throw new Exception("empty filter");
            mode.SelectedIndex=1;pose.SelectedIndex=7;
            if(list.Items.Count!=1)throw new Exception("pose filter");
            if(readOnly){
                if(star.IsEnabled||labels.IsEnabled||remove.IsEnabled||!load.IsEnabled)throw new Exception("read only");
                return;
            }
            edit(true);stars.IsChecked=true;search.Text="手をつないで 旧版";
            if(list.Items.Count!=1||!PairDetails(directory()).Accepted)throw new Exception("history search");
            if(Environment.GetCommandLineArgs().Contains("--render-pair")){
                var render=new Action<string>(suffix=>{
                    body.Measure(new Size(950,630));body.Arrange(new Rect(0,0,950,630));body.UpdateLayout();
                    var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(950,630,96,96,PixelFormats.Pbgra32);
                    bitmap.Render(body);
                    Save(bitmap,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"history-"+suffix+".png"));
                });
                render("list");gallery.IsChecked=true;render("tiles");
            }
            gallery.IsChecked=true;gallery.IsChecked=false;
            edit(true);
            if(list.Items.Count!=0)throw new Exception("star filter");
            return;
        }
#endif
        if(dlg.ShowDialog()==true&&selected()!=null&&!readOnly){
            restore(directory());
            if(slot>=0)repair(slot);
        }
    }
}
