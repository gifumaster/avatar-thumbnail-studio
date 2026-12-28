using UnityEngine;
using Gifumaster;
using System.IO;
public class AutoFitProbe {
 public static void Run(){
  var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
  var mesh=obj.GetComponent<MeshFilter>().mesh;
  mesh.bounds=new Bounds(new Vector3(.12f,-.16f,.09f),new Vector3(1,.85f,1));
  var tex=new Texture2D(2,2);
  Directory.CreateDirectory("fit");
  foreach(int n in new[]{512,1024,2048}){
   foreach(bool tall in new[]{true,false}){
    obj.transform.localScale=tall?new Vector3(.7f,2,.6f):new Vector3(2,1,.5f);
    StudioBridge.Capture(obj,"fit",true,false,Color.gray,n);
    tex.LoadImage(File.ReadAllBytes("fit/source.png"));
    var data=tex.GetPixels32();var bg=data[0];
    for(int i=0;i<3;i++){
     int l=n,r=-1,b=n,t=-1;
     for(int y=0;y<n;y++)for(int x=0;x<n;x++){
      var c=data[y*n*3+i*n+x];if(c.r==bg.r&&c.g==bg.g&&c.b==bg.b)continue;
      l=Mathf.Min(l,x);r=Mathf.Max(r,x);b=Mathf.Min(b,y);t=Mathf.Max(t,y);
     }
     Debug.Log($"FIT {n} {tall} {i} margins {l} {n-1-r} {b} {n-1-t}");
     if(r<0||Mathf.Abs(l-(n-1-r))>.02f*n||Mathf.Abs(b-(n-1-t))>.02f*n||Mathf.Abs((t-b+1f)/n-(tall?.90f:.47f))>.02f||l<n*.02f)throw new System.Exception("FIT FAILED");
    }
   }
  }
  Debug.Log("FIT PASS");
 }
}
