using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Web.Script.Serialization;

partial class Studio {
    sealed class CachedRecord {
        public string Stamp;
        public Entry Data;
    }
    readonly Dictionary<string,CachedRecord> historyCache=new Dictionary<string,CachedRecord>();
    CancellationTokenSource soloScan;
    static string FileStamp(string path){
        var f=new FileInfo(path);
        return f.Exists?f.LastWriteTimeUtc.Ticks+"-"+f.Length:"-";
    }
    static string RecordStamp(string dir,bool pair){
        if(!pair)return FileStamp(Path.Combine(dir,"metadata.json"));
        return string.Join("/",new[]{"pair.json","history.json","result.png","repair.txt","prompt.txt"}
            .Select(name=>FileStamp(Path.Combine(dir,name))));
    }
    // Only immutable snapshots cross the dispatcher. Edits affect the displayed copy.
    void ScanHistory(string root,string[] names,CancellationToken token,Action<List<KeyValuePair<string,Entry>>,int> publish){
        bool pair=names!=null;
        if(pair&&!Directory.Exists(root)){publish(new List<KeyValuePair<string,Entry>>(),0);return;}
        var reader=new JavaScriptSerializer();
        var folders=new DirectoryInfo(root).GetDirectories().Where(d=>(d.Attributes&FileAttributes.ReparsePoint)==0);
        var ordered=pair?folders.OrderByDescending(d=>d.Name):folders.OrderByDescending(d=>d.CreationTimeUtc);
        var batch=new List<KeyValuePair<string,Entry>>();
        var seen=new HashSet<string>();
        int skipped=0;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        foreach(var folder in ordered){
            if(token.IsCancellationRequested)return;
            string dir=folder.FullName;
            try{
                Guid id;
                if(pair ? !PairRecord(dir) : !Guid.TryParseExact(folder.Name,"N",out id))continue;
                seen.Add(dir);
                string stamp=RecordStamp(dir,pair);
                CachedRecord record;
                lock(historyCache)historyCache.TryGetValue(dir,out record);
                if(record==null||record.Stamp!=stamp){
                    var data=pair?DescribePair(dir,names,reader):reader.Deserialize<Entry>(File.ReadAllText(Path.Combine(dir,"metadata.json")));
                    if(data==null){skipped++;continue;}
                    record=new CachedRecord{Stamp=stamp,Data=data};
                    lock(historyCache)historyCache[dir]=record;
                }
                batch.Add(new KeyValuePair<string,Entry>(dir,record.Data.Copy()));
            }catch(Exception ex){
                if(!(ex is IOException||ex is InvalidDataException||ex is UnauthorizedAccessException||ex is ArgumentException||ex is InvalidOperationException||ex is FormatException||ex is OverflowException))throw;
                skipped++;
            }
            if(batch.Count>=30||(batch.Count>0&&timer.ElapsedMilliseconds>=100)){
                publish(batch,skipped);
                batch=new List<KeyValuePair<string,Entry>>();
                timer.Restart();
            }
        }
        if(token.IsCancellationRequested)return;
        lock(historyCache){
            foreach(var key in historyCache.Keys.Where(k=>Path.GetDirectoryName(k)==root&&!seen.Contains(k)).ToArray())historyCache.Remove(key);
        }
        publish(batch,skipped);
    }
    async Task ReadHistory(ListBox list,string root,string[] names,CancellationToken token,bool immediate,
        Action<string,Entry> add,Action<bool,int> progress){
        int skipped=0;
        Action scan=()=>ScanHistory(root,names,token,(batch,errors)=>{
            Action append=()=>{
                if(token.IsCancellationRequested)return;
                skipped=errors;
                foreach(var item in batch)add(item.Key,item.Value);
                progress(true,skipped);
            };
            if(immediate)append();
            else if(!token.IsCancellationRequested)list.Dispatcher.Invoke(append,System.Windows.Threading.DispatcherPriority.Background,token);
        });
        try{
            if(immediate)scan();else await Task.Run(scan,token);
            if(!token.IsCancellationRequested)progress(false,skipped);
        }catch(OperationCanceledException){if(!token.IsCancellationRequested)throw;}
    }
    static string ThumbPath(string path){
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            string key=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(path))).Replace("-","");
            return Path.Combine(Root,"HistoryThumbnails",key+".png");
        }
    }
    static BitmapImage DecodeThumb(string path){
        using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            var b=new BitmapImage();
            b.BeginInit();b.DecodePixelWidth=224;b.CacheOption=BitmapCacheOption.OnLoad;
            b.StreamSource=stream;b.EndInit();b.Freeze();return b;
        }
    }
    static BitmapImage ReadThumb(string path){
        string cache=ThumbPath(path);
        var stamp=File.GetLastWriteTimeUtc(path);
        try{
            if(File.Exists(path)&&File.Exists(cache)&&File.GetLastWriteTimeUtc(cache)==stamp)return DecodeThumb(cache);
        }catch(Exception){}
        var image=DecodeThumb(path);
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(cache));
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using(var output=File.Create(cache))encoder.Save(output);
            File.SetLastWriteTimeUtc(cache,stamp);
            if(!File.Exists(path))File.Delete(cache);
        }catch(Exception){} // A read-only or full cache must not hide the original.
        return image;
    }
    void ForgetRecord(string dir){
        lock(historyCache)historyCache.Remove(dir);
        foreach(string name in new[]{"result.png","3-pose.png"}){
            try{File.Delete(ThumbPath(Path.Combine(dir,name)));}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
