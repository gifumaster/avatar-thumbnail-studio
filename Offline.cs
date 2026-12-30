using System;
using System.IO;
using System.Threading;
class Offline {
 static void Main(string[] a){
    if(a.Length>0){
        if(a[0]=="--version")Console.WriteLine("codex-cli test");
        if(a[0]=="login")Console.Error.WriteLine("Logged in using ChatGPT");
        if(a[0]=="features")Console.WriteLine("image_generation stable true");
        if(a[0]=="exec"){
            string mode=Console.In.ReadToEnd();
            if(mode=="tags"){
                int i=Array.IndexOf(a,"-i");
                if(i<0||Array.LastIndexOf(a,"-i")!=i||a[i+1]!=Path.Combine(Environment.CurrentDirectory,"source.png")||
                   !String.Join(" ",a).Contains("--disable image_generation"))Environment.Exit(4);
                Console.WriteLine(@"{""type"":""item.completed"",""item"":{""type"":""agent_message"",""text"":""TAGS: Street, Cool""}}");
                Console.WriteLine(@"{""type"":""turn.completed""}");
                return;
            }
            if(mode=="duo"||mode=="single"||mode=="pair"||mode=="layout"||mode=="triple"){
                if(Array.IndexOf(a,"--model")>=0)Environment.Exit(3);
                int i=Array.IndexOf(a,"-i");
                string[] files=mode=="duo"?new[]{"1-A.png","2-B.png","3-pose.png","4-face-A.png","5-face-B.png"}:mode=="triple"?new[]{"source.png","face.png","layout.png"}:
                    mode=="layout"?new[]{"source.png","layout.png"}:mode=="pair"?new[]{"source.png","face.png"}:new[]{"source.png"};
                if(i<0||a.Length!=i+files.Length*2+1||a[a.Length-1]!="-")Environment.Exit(2);
                foreach(string file in files)
                    if(a[i++]!="-i"||a[i++]!=Path.Combine(Environment.CurrentDirectory,file))
                    Environment.Exit(2);
                Console.WriteLine("{\"type\":\"thread.started\",\"thread_id\":\""+Guid.NewGuid()+"\"}");
                Console.WriteLine(@"{""type"":""item.completed"",""item"":{""type"":""agent_message"",""text"":""paths passed""}}");
                Console.WriteLine(@"{""type"":""turn.completed""}");
            }else Thread.Sleep(10000);
        }
        return;
    }
    string exe=typeof(Offline).Assembly.Location;
    string pathTest=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"日本語 空白 "+Guid.NewGuid())).FullName;
    if(new Codex(exe,1).AnalyzeTags(pathTest,"tags",CancellationToken.None)!="TAGS: Street, Cool")throw new Exception("analysis");
    Console.WriteLine("Tags only without image generation PASS");
    foreach(var mode in new[]{"single","pair","layout","triple","duo"}){
        try{new Codex(exe,1).Generate(pathTest,mode,CancellationToken.None,Console.WriteLine,mode=="pair"||mode=="triple",mode=="layout"||mode=="triple",mode=="duo"?new[]{"1-A.png","2-B.png","3-pose.png","4-face-A.png","5-face-B.png"}:null);throw new Exception();}
        catch(GenerationError e){if(!e.Detail.Contains("paths passed"))throw;}
        Console.WriteLine(mode+" absolute paths PASS");
    }
    var cancel=new CancellationTokenSource();
    cancel.CancelAfter(1500);
    try{new Codex(exe,1).Generate(Environment.CurrentDirectory,"test",cancel.Token,Console.WriteLine);throw new Exception();}
    catch(OperationCanceledException){Console.WriteLine("Cancel PASS");}
    try{new Codex(exe,0).Generate(Environment.CurrentDirectory,"test",CancellationToken.None,Console.WriteLine);throw new Exception();}
    catch(TimeoutException){Console.WriteLine("Timeout PASS");}
    if(!Codex.Failure("usage_limit_reached").Contains("上限"))throw new Exception();
    var ev=new Codex.Events{Image=true,Done=true,Id=Guid.NewGuid().ToString()};
    var root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString())).FullName;
    string dir=Directory.CreateDirectory(Path.Combine(root,"generated_images",ev.Id)).FullName;
    File.WriteAllText(Path.Combine(root,"generated_images","wrong.png"),"");
    for(int i=0;i<3;i++){
        if(i>0)File.WriteAllText(Path.Combine(dir,i+".png"),"");
        bool passed=false;
        try{passed=ev.Resolve(root)==Path.Combine(dir,"1.png");}catch(Exception){}
        if(passed!=(i==1))throw new Exception();
    }
    Console.WriteLine("Quota + isolation PASS");
 }
}



