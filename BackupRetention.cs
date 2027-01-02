using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;

partial class Studio {
    static bool Linked(string path){
        return (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0;
    }
    static bool LayoutFile(string path){
        return new[]{".png",".jpg",".jpeg"}.Contains(Path.GetExtension(path),StringComparer.OrdinalIgnoreCase);
    }
    static string LayoutDigest(Stream input){
        input.Position=0;
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input));
    }
    // Keep the new distribution's name. The first unused suffix belongs to the imported image.
    static string LayoutTarget(string folder,string name,string digest){
        string stem=Path.GetFileNameWithoutExtension(name),ext=Path.GetExtension(name);
        for(int n=0;n<10000;n++){
            string path=Path.Combine(folder,n==0?name:stem+" (引継ぎ "+n+")"+ext);
            if(Directory.Exists(path))continue;
            if(!File.Exists(path))return path;
            if(Linked(path))throw new IOException("リンク先の構図は変更できません。");
            using(var existing=File.OpenRead(path))if(LayoutDigest(existing)==digest)return path;
        }
        throw new IOException("構図の保存名を確保できません。");
    }
    static string CustomPresets {get{return Path.Combine(Root,"CustomPresets");}}
    static readonly HashSet<string> OfficialLayouts=new HashSet<string>(
        Resource("OfficialLayouts.txt").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries),StringComparer.OrdinalIgnoreCase);
    static bool Official(string path,string digest){
        return OfficialLayouts.Contains(digest.Replace("-","")+"  "+Path.GetFileName(path));
    }
    static void EnsureCustom(){
        Directory.CreateDirectory(CustomPresets);
        if(Linked(Root)||Linked(CustomPresets))throw new IOException("自作構図の保存先がリンクです。");
    }
    // No overwrites, including if another instance creates the destination during migration.
    static void ImportLayouts(string source,bool separate){
        if(!Directory.Exists(source))return;
        if(Linked(source))throw new IOException();
        EnsureCustom();
        foreach(var path in Directory.GetFiles(source).Where(LayoutFile)){
            if(Linked(path))throw new IOException();
            using(var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
                string digest=LayoutDigest(input);
                if(Official(path,digest))continue;
                string target=LayoutTarget(CustomPresets,Path.GetFileName(path),digest);
                if(!File.Exists(target))File.Copy(path,target,false);
                if(Linked(target))throw new IOException();
                using(var copy=File.OpenRead(target)){
                    if(LayoutDigest(copy)!=digest)throw new IOException("自作構図の照合に失敗しました。");
                    if(separate)File.Delete(path);
                }
            }
        }
    }
    static bool IsStudioBackup(string path,string fileName){
        const string prefix="Studio-backup-";
        string name=Path.GetFileName(path);
        Guid id;
        if(!name.StartsWith(prefix,StringComparison.Ordinal)||!Guid.TryParseExact(name.Substring(prefix.Length),"N",out id)
            ||Linked(path))return false;
        string exe=Path.Combine(path,fileName);
        if(!File.Exists(exe)||Linked(exe))return false;
        var info=FileVersionInfo.GetVersionInfo(exe);
        return info.ProductName=="Avatar Thumbnail Studio"&&info.FileDescription=="Avatar Thumbnail Studio";
    }
    // Only flat, recognized backups may be retired. Never recurse through user data.
    static void RetireBackup(string path,string fileName){
        string layouts=Path.Combine(path,"LayoutPresets"),exe=Path.Combine(path,fileName);
        if(Directory.GetFileSystemEntries(path).Any(p=>p!=exe&&p!=layouts))throw new IOException();
        if(Directory.Exists(layouts)){
            if(Linked(layouts))throw new IOException();
            var files=Directory.GetFileSystemEntries(layouts);
            foreach(string file in files){
                if(!LayoutFile(file)||Linked(file)||Directory.Exists(file)||(File.GetAttributes(file)&FileAttributes.ReadOnly)!=0)
                    throw new IOException();
            }
            // ImportLayouts has completed for the entire generation. Recheck under read locks.
            foreach(string file in files){
                if(Linked(file)||Linked(layouts)||Linked(CustomPresets))throw new IOException();
                using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
                    string digest=LayoutDigest(input);
                    if(Official(file,digest)){File.Delete(file);continue;}
                    string target=LayoutTarget(CustomPresets,Path.GetFileName(file),digest);
                    using(var copy=File.OpenRead(target)){
                        if(LayoutDigest(copy)!=digest)throw new IOException();
                        File.Delete(file);
                    }
                }
            }
            Directory.Delete(layouts,false);
        }else if(File.Exists(layouts))throw new IOException();
        File.Delete(exe);
        Directory.Delete(path,false);
    }
    // With no confirmed installation, only import old images. Never infer backup age from timestamps.
    static bool MigrateLayouts(string exe,string keep){
        bool complete=true;
        try{
            string root=Path.GetDirectoryName(exe),fileName=Path.GetFileName(exe);
            if(Linked(root)||!File.Exists(exe))return false;
            if(keep==null){
                try{ImportLayouts(Path.Combine(root,"LayoutPresets"),true);}
                catch(Exception){complete=false;}
            }
            else{
                if(!File.Exists(Path.Combine(keep,fileName)))return false;
                ImportLayouts(Path.Combine(keep,"LayoutPresets"),false);
            }
            foreach(var path in Directory.GetDirectories(root,"Studio-backup-*")){
                if(String.Equals(path,keep,StringComparison.OrdinalIgnoreCase))continue;
                try{
                    if(!IsStudioBackup(path,fileName)){complete=false;continue;}
                    ImportLayouts(Path.Combine(path,"LayoutPresets"),false);
                    if(keep!=null){
                        var prior=System.Reflection.AssemblyName.GetAssemblyName(Path.Combine(path,fileName));
                        if(prior.Version>System.Reflection.Assembly.GetExecutingAssembly().GetName().Version){complete=false;continue;}
                        RetireBackup(path,fileName);
                    }
                }catch(Exception){complete=false;}
            }
        }catch(Exception){return false;}
        return complete;
    }
}
