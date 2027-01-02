using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;

partial class Studio {
    const string Repo="gifumaster/avatar-thumbnail-studio";
    bool checkingUpdate,updateReady;
    static void Fetch(string url,Stream output,long limit,CancellationToken token){
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        for(int hop=0;hop<3;hop++){
            var uri=new Uri(url);
            if(uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo!=""||
               (uri.Host!="api.github.com" && uri.Host!="github.com" && uri.Host!="release-assets.githubusercontent.com"))
                throw new InvalidDataException("許可されていない配布元です。");
            var req=(HttpWebRequest)WebRequest.Create(uri);
            req.AllowAutoRedirect=false;
            req.UserAgent="AvatarThumbnailStudio";
            req.Timeout=req.ReadWriteTimeout=15000;
            using(token.Register(req.Abort))
            using(var response=(HttpWebResponse)req.GetResponse()){
                if(response.StatusCode==HttpStatusCode.Found || response.StatusCode==HttpStatusCode.TemporaryRedirect){
                    url=response.Headers["Location"];
                    continue;
                }
                if(response.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException();
                using(var input=response.GetResponseStream()){
                    var buffer=new byte[65536];
                    int n;
                    while((n=input.Read(buffer,0,buffer.Length))>0){
                        token.ThrowIfCancellationRequested();
                        if((limit-=n)<0)throw new InvalidDataException("配布ファイルが大きすぎます。");
                        output.Write(buffer,0,n);
                    }
                }
                return;
            }
        }
        throw new InvalidDataException("転送回数が多すぎます。");
    }
    static byte[] FetchSmall(string url,CancellationToken token){
        using(var data=new MemoryStream()){
            Fetch(url,data,4096,token);
            return data.ToArray();
        }
    }
    static bool ValidSignature(byte[] data,byte[] signature,string publicKey){
        using(var rsa=new RSACryptoServiceProvider(new CspParameters(24))){
            rsa.PersistKeyInCsp=false;
            rsa.FromXmlString(publicKey);
            try{return rsa.VerifyData(data,"SHA256",signature);}
            catch(CryptographicException){return false;}
        }
    }
    static long ValidateManifest(byte[] data,byte[] signature,Version version,out string hash,string publicKey,string recoveryKey){
        if(!ValidSignature(data,signature,publicKey) && !ValidSignature(data,signature,recoveryKey))
            throw new InvalidDataException("更新情報の電子署名が無効です。");
        string[] fields=System.Text.Encoding.ASCII.GetString(data).Split('|');
        long size;
        DateTime expiry;
        if(fields.Length!=7||fields[0]!="AvatarThumbnailStudio"||ReleaseVersion(fields[1])!=version||
           version<=Assembly.GetExecutingAssembly().GetName().Version||fields[2]!="win-x64"||
           fields[3]!="AvatarThumbnailStudio-"+fields[1]+"-win-x64.zip"||
           !long.TryParse(fields[4],out size)||size<=0||size>268435456||
           !System.Text.RegularExpressions.Regex.IsMatch(fields[5],"^[A-F0-9]{64}$")||
           !DateTime.TryParseExact(fields[6],"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,
               System.Globalization.DateTimeStyles.None,out expiry)||expiry<=DateTime.UtcNow.Date)
            throw new InvalidDataException("更新情報の対象・バージョン・有効期限を確認できません。");
        hash=fields[5];
        return size;
    }
    static string FetchText(string url,CancellationToken token){
        using(var data=new MemoryStream()){
            Fetch(url,data,1048576,token);
            return System.Text.Encoding.UTF8.GetString(data.ToArray());
        }
    }
    static Version ReleaseVersion(string tag){
        Version v;
        if(tag==null||!tag.StartsWith("v")||!Version.TryParse(tag.Substring(1),out v)
            ||v.Build<0||v.Revision!=-1||tag!="v"+v)throw new InvalidDataException("リリース番号を確認できません。");
        return new Version(v.Major,v.Minor,v.Build,0);
    }
    static Version Latest(){
        string body=FetchText("https://api.github.com/repos/"+Repo+"/releases/latest",CancellationToken.None);
        var info=new JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,object>>(body);
        if((bool)info["draft"]||(bool)info["prerelease"])throw new InvalidDataException("正式版ではありません。");
        return ReleaseVersion((string)info["tag_name"]);
    }
    static void VerifyPackage(string zip,string expected,string folder,Version version){
        using(var sha=SHA256.Create())
        using(var file=File.OpenRead(zip)){
            string hash=BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
            if(!hash.Equals(expected,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("SHA-256 が一致しません。");
        }
        ZipFile.ExtractToDirectory(zip,folder);
        string exe=Path.Combine(folder,"AvatarThumbnailStudio.exe");
        if(AssemblyName.GetAssemblyName(exe).Version!=version ||
           Directory.GetFiles(Path.Combine(folder,"LayoutPresets"),"*.png").Length==0)
            throw new InvalidDataException("更新内容が不正です。");
    }
    static string InstallPackage(string exe,string folder){
        string root=Path.GetDirectoryName(exe);
        string backup=Path.Combine(root,"Studio-backup-"+Guid.NewGuid().ToString("N"));

        string presets=Path.Combine(root,"LayoutPresets"),old=Path.Combine(backup,"LayoutPresets");
        string saved=Path.Combine(backup,Path.GetFileName(exe));
        string fresh=Path.Combine(folder,"LayoutPresets");
        ImportLayouts(presets,false);
        Directory.CreateDirectory(backup);

        try{
            File.Move(exe,saved);
            try{
                if(Directory.Exists(presets))Directory.Move(presets,old);
                try{
                    Directory.Move(fresh,presets);
                    try{File.Move(Path.Combine(folder,"AvatarThumbnailStudio.exe"),exe);}
                    catch{Directory.Move(presets,fresh);throw;}
                }catch{if(Directory.Exists(old))Directory.Move(old,presets);throw;}
            }catch{File.Move(saved,exe);throw;}
            return backup;
        }catch{
            try{Directory.Delete(backup,false);}catch(IOException){}catch(UnauthorizedAccessException){}
            throw;
        }
    }
    async void CheckUpdate(bool manual){
        if(checkingUpdate||job!=null||updateReady)return;
        checkingUpdate=true;
        Btn("CheckUpdate").IsEnabled=false;
        try{
            var latest=await Task.Run(()=>Latest());
            if(!window.IsVisible||job!=null||(!manual&&!opt.AutoUpdate))return;
            var current=Assembly.GetExecutingAssembly().GetName().Version;
            if(latest<=current){
                if(manual)MessageBox.Show(window,"新しい正式版はありません。現在 v"+current.ToString(3),"更新の確認");
                return;
            }
            string tag="v"+latest.ToString(3);
            if(MessageBox.Show(window,tag+" をダウンロードして更新しますか？\n直前の1世代を残し、旧バックアップは自作構図の保全後に整理します。次回起動から有効です。","Studio の更新",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            Run(async token=>{
                string exe=Assembly.GetExecutingAssembly().Location;
                string work=Path.Combine(Path.GetDirectoryName(exe),".studio-update-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(work);
                try{
                    string folder=Path.Combine(work,"package");
                    Report(tag+" をダウンロード中…");
                    await Task.Run(()=>{
                        string url="https://github.com/"+Repo+"/releases/download/"+tag+"/AvatarThumbnailStudio-"+tag+"-win-x64.zip";
                        string hash;
                        long size=ValidateManifest(FetchSmall(url+".manifest",token),FetchSmall(url+".manifest.sig",token),latest,out hash,Resource("UpdateKey.xml"),Resource("RecoveryKey.xml"));
                        string zip=Path.Combine(work,"release.zip");
                        using(var output=File.Create(zip))Fetch(url,output,size,token);
                        if(new FileInfo(zip).Length!=size)throw new InvalidDataException("ZIP サイズが一致しません。");
                        VerifyPackage(zip,hash,folder,latest);
                    });
                    token.ThrowIfCancellationRequested();
                    string backup=InstallPackage(exe,folder);
                    updateReady=true;
                    Btn("CheckUpdate").IsEnabled=false;
                    bool cleaned=await Task.Run(()=>MigrateLayouts(exe,backup));
                    MessageBox.Show(window,tag+" への更新が完了しました。Studio を閉じて再度起動してください。\n旧版の保存先\n"+backup+"\n自作構図は構図ライブラリの「自分の構図」で使えます。"+(cleaned?"":"\n安全に整理できないバックアップを残しました。"),"Studio の更新");
                }catch(Exception ex){
                    if(!token.IsCancellationRequested)MessageBox.Show(window,"更新できませんでした。\n"+ex.Message,"Studio の更新");
                }finally{try{Directory.Delete(work,true);}catch(IOException){}}
            });
        }catch(Exception ex){
            if(window.IsVisible){
                if(manual)MessageBox.Show(window,"更新を確認できませんでした。\n"+ex.Message,"更新の確認");
                else Report("GitHub で更新を確認できませんでした。");
            }
        }finally{checkingUpdate=false;Btn("CheckUpdate").IsEnabled=!updateReady;}
    }
}
