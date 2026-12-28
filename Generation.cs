using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

partial class Studio {
    readonly System.Windows.Threading.DispatcherTimer timer=new System.Windows.Threading.DispatcherTimer();
    readonly System.Diagnostics.Stopwatch elapsed=new System.Diagnostics.Stopwatch();
    bool readingQuota,repeatQuota;
    void Tick(){
        C<TextBlock>("Elapsed").Text="処理中　"+elapsed.Elapsed.ToString(@"hh\:mm\:ss");
    }
    async void UpdateQuota(){
        if(Manual)return;
        if(readingQuota){repeatQuota=true;return;}
        readingQuota=true;
        var label=C<TextBlock>("Quota");
        label.Text="Codex 残量　照会中…";
        Refresh();
        try{
            var client=new Codex(opt.Exe,opt.Minutes);
            string value=await Task.Run(()=>client.Quota(Root,CancellationToken.None));
            label.Text=value==null?"Codex 残量　情報なし":"残り　"+value+"  ("+DateTime.Now.ToString("HH:mm")+")";
        }catch{label.Text="残量取得失敗 ・ CLIと接続を確認";}
        finally{readingQuota=false;Refresh();if(repeatQuota){repeatQuota=false;UpdateQuota();}}
    }
    void Generate(){
        if(!Btn("Go").IsEnabled)return;
        if(!Manual&&!File.Exists(opt.Exe))throw new Exception("設定で公式 codex.exe を指定するか、手動生成に切り替えてください。");
        if(!Manual&&!Directory.Exists(Projects))throw new Exception("履歴の保存先を確認してください。画像は送信していません。");
        var groups=ReadTags();
        var entry=CaptureEntry(groups);
        Safe(()=>Write(LastSettings,Snapshot()));
        if(Manual){CopyInstructions(entry,Clipboard.SetText);return;}
        var faceSnapshot=face;var layoutSnapshot=layoutImage;
        string prompt=entry.Prompt;
        var folder=Path.Combine(Projects,Guid.NewGuid().ToString("N"));
        var engine=new Codex(opt.Exe,opt.Minutes);
        Run(async ct=>{
            var progress=new Progress<string>(Report);
            var image=await Task.Run(()=>{
                Directory.CreateDirectory(folder);
                Save(source,Path.Combine(folder,"source.png"));
                if(layoutSnapshot!=null)Save(layoutSnapshot,Path.Combine(folder,"layout.png"));
                if(faceSnapshot!=null)Save(faceSnapshot,Path.Combine(folder,"face.png"));
                ct.ThrowIfCancellationRequested();
                string upload=Directory.CreateDirectory(Path.Combine(folder,"upload")).FullName;
                string mainFile=Path.Combine(upload,"source.png"),faceFile=Path.Combine(upload,"face.png"),layoutFile=Path.Combine(upload,"layout.png");
                string path;
                try{
                    string sizes=UploadCopy(source,mainFile,MainUploadLimit);
                    if(faceSnapshot!=null)sizes+=" / "+UploadCopy(faceSnapshot,faceFile,FaceUploadLimit);
                    if(layoutSnapshot!=null)sizes+=" / "+UploadCopy(layoutSnapshot,layoutFile,LayoutUploadLimit);
                    ((IProgress<string>)progress).Report("送信用サイズ　"+sizes+" px");
                    path=engine.Generate(upload,prompt,ct,((IProgress<string>)progress).Report,faceSnapshot!=null,layoutSnapshot!=null);
                }finally{
                    try{File.Delete(mainFile);File.Delete(faceFile);File.Delete(layoutFile);Directory.Delete(upload);}
                    catch(IOException){}catch(UnauthorizedAccessException){}
                }
                ct.ThrowIfCancellationRequested();
                var img=Load(path);
                Save(img,Path.Combine(folder,"result.png"));
                entry.Usage=engine.Usage;
                entry.Tags=SuggestedTags(engine.Reply,groups);
                entry.Date=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                Write(Path.Combine(folder,"metadata.json"),entry);
                return img;
            });
            current=entry;project=folder;result=image;
            Box("OutfitTags").Text=entry.Tags;
            Check("Crop").IsChecked=false;C<Slider>("Position").Value=.5;Preview();
            UpdateQuota();
            Report("生成完了　"+image.PixelWidth+" × "+image.PixelHeight+" px ・ 履歴に保存しました");
        });
    }
    async void Run(Func<CancellationToken,Task> action){
        if(job!=null)return;
        job=new CancellationTokenSource();
        C<DockPanel>("Busy").Visibility=Visibility.Visible;
        C<ProgressBar>("Activity").IsIndeterminate=true;
        elapsed.Restart();Tick();timer.Start();Refresh();Report("確認中…");
        try{await action(job.Token);}
        catch(GenerationError ex){
            Report(ex.Message);
            Box("Log").AppendText(ex.Detail+Environment.NewLine);Box("Log").ScrollToEnd();
            UpdateQuota();
        }
        catch(OperationCanceledException){Report(Manual?"取り込みを中止しました。":"停止しました。送信済みのクラウド処理が続く場合があります。");}
        catch(Exception e){Report(e.Message);}
        finally{
            timer.Stop();elapsed.Stop();
            C<ProgressBar>("Activity").IsIndeterminate=false;
            C<DockPanel>("Busy").Visibility=Visibility.Collapsed;
            job.Dispose();job=null;Refresh();
        }
    }
}
