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
            if(mode=="single"||mode=="pair"){
                if(Array.IndexOf(a,"--model")>=0)Environment.Exit(3);
                int i=Array.IndexOf(a,"-i");
                if(i<0||a[i+1]!=Path.Combine(Environment.CurrentDirectory,"source.png")||
                   a.Length!=i+(mode=="pair"?5:3)||a[a.Length-1]!="-"||
                   (mode=="pair"&&(a[i+2]!="-i"||a[i+3]!=Path.Combine(Environment.CurrentDirectory,"face.png"))))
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
    foreach(var mode in new[]{"single","pair"}){
        try{new Codex(exe,1).Generate(pathTest,mode,CancellationToken.None,Console.WriteLine,mode=="pair");throw new Exception();}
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



