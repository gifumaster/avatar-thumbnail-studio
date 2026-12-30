using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Text.RegularExpressions;

class TokenCount {
    public long input_tokens {get;set;}
    public long output_tokens {get;set;}
    public long cached_input_tokens {get;set;}
    public override string ToString(){
        return String.Format("{0:N0} トークン（入力 {1:N0} / 出力 {2:N0}）",input_tokens+output_tokens,input_tokens,output_tokens);
    }
    public static TokenCount Parse(string line){
        try{
            var j=new JavaScriptSerializer();
            var root=(Dictionary<string,object>)j.DeserializeObject(line);
            var u=(Dictionary<string,object>)root["usage"];
            if(u["input_tokens"]==null||u["output_tokens"]==null)return null;
            return j.ConvertToType<TokenCount>(u);
        }catch{return null;}
    }
}
interface IGenerator {
    TokenCount Usage {get;}
    string Generate(string folder,string prompt,CancellationToken token,Action<string> report,bool includeFace=false,bool includeLayout=false);
}
class GenerationError : Exception {
    public readonly string Detail;
    public GenerationError(string message,string detail):base(message){Detail=detail;}
}
class Codex : IGenerator {
    public TokenCount Usage {get;private set;}
    public string Reply;
    public string Exe;
    public int Minutes;
    public Codex(string exe,int minutes) { Exe=exe; Minutes=minutes; }
    public static string Detect(){
        foreach(string d in Environment.GetEnvironmentVariable("PATH").Split(';')){
            string p=Path.Combine(d.Trim('"'),"codex.exe");
            if(Path.IsPathRooted(p)&&File.Exists(p))return p;
        }
        return "";
    }
    public static string Failure(string s){
        if(Regex.IsMatch(s,@"payload too large|image_too_large|request too large|HTTP 413|image size exceeds",RegexOptions.IgnoreCase))
            return "送信サイズの上限を超えました。小さな参照画像でお試しください。";
        if(Regex.IsMatch(s,@"usage.limit|rate.limit|quota|429|credits|limit.reached",RegexOptions.IgnoreCase))
            return "利用上限または混雑です。Codex の利用状況を確認し、時間をおいてください。";
        if(s.Contains("model_not"))return "モデルが利用できません。デスクトップ同梱 CLI を確認してください。";
        return "CLI が失敗しました。認証、接続、CLI のバージョンを確認してください。";
    }
    ProcessStartInfo StartInfo(string args,string dir){
        if(!Path.IsPathRooted(Exe)||!File.Exists(Exe)||!Exe.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))
            throw new Exception("公式 codex.exe の絶対パスを指定してください。");
        var si=new ProcessStartInfo(Exe,args){WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
        foreach(string k in new[]{"OPENAI_API_KEY","CODEX_API_KEY","OPENAI_BASE_URL","OPENAI_ORG_ID","OPENAI_PROJECT_ID","CODEX_ACCESS_TOKEN"})
            si.EnvironmentVariables.Remove(k);
        return si;
    }
    static Dictionary<string,object> Response(Process p,int id,CancellationToken ct,Stopwatch clock){
        while(true){
            var read=p.StandardOutput.ReadLineAsync();
            while(!read.Wait(100,ct)){
                if(clock.Elapsed.TotalSeconds>12)throw new TimeoutException();
            }
            if(read.Result==null||clock.Elapsed.TotalSeconds>12)throw new IOException();
            var obj=new JavaScriptSerializer().DeserializeObject(read.Result) as Dictionary<string,object>;
            if(obj!=null&&obj.ContainsKey("id")&&Equals(obj["id"],id)){
                if(!obj.ContainsKey("result"))throw new IOException();
                return (Dictionary<string,object>)obj["result"];
            }
        }
    }
    public static string Limits(Dictionary<string,object> limits){
        var labels=new List<string>();
        foreach(string key in new[]{"primary","secondary"}){
            if(!limits.ContainsKey(key)||limits[key]==null)continue;
            var v=(Dictionary<string,object>)limits[key];
            if(!v.ContainsKey("usedPercent")||v["usedPercent"]==null)continue;
            double used=Convert.ToDouble(v["usedPercent"]);
            if(used<0||used>100)continue;
            int m=v.ContainsKey("windowDurationMins")?Convert.ToInt32(v["windowDurationMins"]):0;
            string period=m==0?(key=="primary"?"主枠":"副枠"):m==10080?"週間":m%1440==0?m/1440+"日":m%60==0?m/60+"時間":m+"分";
            labels.Add(period+" "+(100-used).ToString("0.##")+"%");
        }
        return labels.Count==0?null:string.Join("  /  ",labels);
    }
    public string Quota(string dir,CancellationToken ct){
        ct.ThrowIfCancellationRequested();
        using(var p=new Process{StartInfo=StartInfo("app-server --stdio --forced-login-method chatgpt",dir)}){
            p.Start();
            try{
                p.BeginErrorReadLine();
                var clock=Stopwatch.StartNew();
                using(var writer=new StreamWriter(p.StandardInput.BaseStream,new UTF8Encoding(false))){
                    writer.AutoFlush=true;
                    writer.WriteLine(@"{""method"":""initialize"",""id"":1,""params"":{""clientInfo"":{""name"":""avatar_thumbnail_studio"",""version"":""1.1.0""}}}");
                    Response(p,1,ct,clock);
                    writer.WriteLine(@"{""method"":""initialized""}");
                    writer.WriteLine(@"{""method"":""account/rateLimits/read"",""id"":2}");
                    var result=Response(p,2,ct,clock);
                    return Limits((Dictionary<string,object>)result["rateLimits"]);
                }
            }finally{if(!p.HasExited&&!p.WaitForExit(400))p.Kill();}
        }
    }
    string Run(string args,string dir,string input,CancellationToken ct,Action<string> line){
        var si=StartInfo(args,dir);
        var err=new StringBuilder();
        var output=new StringBuilder();
        ct.ThrowIfCancellationRequested();
        using(var p=new Process{StartInfo=si}){
            p.OutputDataReceived+=(o,e)=>{if(e.Data!=null){if(output.Length<65536)output.AppendLine(e.Data);if(line!=null)line(e.Data);}};
            p.ErrorDataReceived+=(o,e)=>{if(e.Data!=null&&err.Length<65536)err.AppendLine(e.Data);};
            p.Start();
            try{
                p.BeginOutputReadLine();p.BeginErrorReadLine();
                byte[] bytes=Encoding.UTF8.GetBytes(input);
                var write=p.StandardInput.BaseStream.WriteAsync(bytes,0,bytes.Length);
                var timer=Stopwatch.StartNew();
                bool sent=false;
                while(!p.WaitForExit(100)){
                    if(write.IsCompleted&&!sent){write.Wait();p.StandardInput.Close();sent=true;}
                    ct.ThrowIfCancellationRequested();
                    if(timer.Elapsed.TotalSeconds>(line==null?20:Minutes*60))throw new TimeoutException("時間切れです。設定で制限時間を変更できます。");
                }
                p.WaitForExit();
                ct.ThrowIfCancellationRequested();
                string all=output.ToString()+err.ToString();

                if(p.ExitCode!=0)throw new Exception(Failure(all));
                return all;
            }finally{if(!p.HasExited)p.Kill();}
        }
    }
    string CheckLogin(string dir,CancellationToken ct){
        string v=Regex.Match(Run("--version",dir,"",ct,null),@"codex-cli [\w.\-]+").Value;
        if(v==""||!Regex.IsMatch(Run("login status",dir,"",ct,null),@"(?m)^Logged in using ChatGPT\s*$"))
            throw new Exception("ChatGPT ログインを確認できません。codex.exe login を実行してください。");
        return v;
    }
    public string AnalyzeTags(string dir,string prompt,CancellationToken ct){
        CheckLogin(dir,ct);
        var events=new Events();
        string args="exec --ignore-user-config --ephemeral --skip-git-repo-check -s read-only --disable shell_tool --disable image_generation -c forced_login_method=chatgpt --json -i \""+Path.GetFullPath(Path.Combine(dir,"source.png"))+"\" -";
        string log=Run(args,dir,prompt,ct,l=>events.Read(l,s=>{}));
        if(events.Failed)throw new Exception(Failure(log));
        if(!events.Done||events.Started||String.IsNullOrWhiteSpace(events.Reply))
            throw new Exception("タグの判定結果を取得できませんでした。");
        Usage=events.Usage;
        return events.Reply;
    }
    public string Check(string dir,CancellationToken ct){
        string v=CheckLogin(dir,ct);
        if(!Regex.IsMatch(Run("features list",dir,"",ct,null),@"(?m)^image_generation\s+\S+\s+true\s*$"))
            throw new Exception("画像生成機能が無効、または確認できません。");
        return v+" / ChatGPT / 画像生成 ON";
    }
    public class Events {
        public string Id;
        public TokenCount Usage;
        public bool Done,Failed,Image,Started;
        public string Reply;
        public GenerationError Explain(string summary){
            string detail=String.IsNullOrWhiteSpace(Reply)?"CLIから理由の説明はありませんでした。":Regex.Replace(Reply,@"\s+"," ").Trim();
            detail=Regex.Replace(detail,@"(?i)(bearer\s+\S+|sk-\S+|[A-Za-z0-9+/=_-]{64,})","[非表示]");
            if(detail.Length>500)detail=detail.Substring(0,500)+"…";
            return new GenerationError(summary+"（設定のログを参照）","CLI 応答: "+detail+(Usage==null?"":"\n使用量: "+Usage.ToString()));
        }
        public void Read(string line,Action<string> report){
            try{
                dynamic e=new JavaScriptSerializer().DeserializeObject(line);
                string t=e["type"];
                if(t=="thread.started"){if(Id!=null)Failed=true;Id=Guid.ParseExact(e["thread_id"],"D").ToString();}
                if(t=="turn.failed"||t=="error")Failed=true;
                if(t=="turn.completed"){Done=true;Usage=TokenCount.Parse(line);}
                if(t=="item.started"||t=="item.completed"){
                    var item=(Dictionary<string,object>)e["item"];
                    if(t=="item.completed"&&item.ContainsKey("type")&&Equals(item["type"],"agent_message")&&item.ContainsKey("text")&&
                       (!item.ContainsKey("phase")||!Equals(item["phase"],"commentary")))Reply=item["text"] as string;
                    if(item.ContainsKey("tool")&&Equals(item["tool"],"image_generation")){
                        Started=true;
                        if(t=="item.completed")Image=true;
                        report(Image?"出力を確認中":"クラウドで画像を生成中");
                    }
                }
            }catch{Failed=true;}
        }
        public string Resolve(string root){
            if(Failed||!Done||Id==null)throw Explain("CLIの処理完了を確認できませんでした。");
            if(!Image)throw Explain(Started?"画像生成が途中で終了しました。":"CLIは画像生成を開始せずに終了しました。");
            string dir=Path.Combine(root,"generated_images",Id);
            var files=Directory.Exists(dir)?Directory.GetFiles(dir,"*.png"):new string[0];
            if(files.Length!=1)throw Explain("対象スレッドのPNGが"+files.Length+"枚のため取得できません。");
            return files[0];
        }
    }
    public string Generate(string folder,string prompt,CancellationToken token,Action<string> report,bool includeFace=false,bool includeLayout=false){
        return Generate(folder,prompt,token,report,includeFace,includeLayout,null);
    }
    public string Generate(string folder,string prompt,CancellationToken token,Action<string> report,bool includeFace,bool includeLayout,string[] pairFiles){
        folder=Path.GetFullPath(folder);
        string images="-i \""+Path.Combine(folder,"source.png")+"\"";
        if(includeFace)images+=" -i \""+Path.Combine(folder,"face.png")+"\"";
        if(includeLayout)images+=" -i \""+Path.Combine(folder,"layout.png")+"\"";
        if(pairFiles!=null)images=string.Join(" ",Array.ConvertAll(pairFiles,name=>"-i \""+Path.Combine(folder,name)+"\""));
        report(Check(folder,token));
        var events=new Events();
        report("参照画像を送信中");
        string log=Run("exec --ignore-user-config --ephemeral --skip-git-repo-check -s read-only --disable shell_tool -c forced_login_method=chatgpt --json "+images+" -",folder,prompt,token,l=>events.Read(l,report));
        if(events.Failed)throw new Exception(Failure(log));
        Usage=events.Usage;
        Reply=events.Reply;
        return events.Resolve(Environment.GetEnvironmentVariable("CODEX_HOME")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex"));
    }
}








