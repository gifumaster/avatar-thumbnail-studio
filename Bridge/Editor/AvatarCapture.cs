using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gifumaster {
public sealed partial class StudioBridge {
    // Render on transparent black so the user's background and pale hair cannot blend together.
    static Bounds MeasureVisible(Camera cam,Bounds initial,float size,Action<float,Vector3,float> render) {
        const int pixels=256;
        var previous=RenderTexture.active;
        var background=cam.backgroundColor;
        var probe=RenderTexture.GetTemporary(pixels,pixels,24,RenderTextureFormat.ARGB32);
        Texture2D readback=null;
        try {
            readback=new Texture2D(pixels,pixels,TextureFormat.RGBA32,false);
            cam.targetTexture=probe;
            cam.backgroundColor=Color.clear;
            for(int attempt=0;attempt<3;attempt++) {
                float radius=size*.70f*Mathf.Pow(1.5f,attempt);
                var visible=new Bounds();
                bool clipped=false;
                for(int view=0;view<3;view++) {
                    render(view*90,initial.center,radius);
                    readback.ReadPixels(new Rect(0,0,pixels,pixels),0,0,false);
                    var data=readback.GetRawTextureData<Color32>();
                    int left=pixels,right=-1,bottom=pixels,top=-1;
                    for(int j=0;j<data.Length;j++) {
                        var c=data[j];
                        if(c.a<8 && c.r<8 && c.g<8 && c.b<8) continue;
                        int x=j%pixels,y=j/pixels;
                        left=Math.Min(left,x); right=Math.Max(right,x);
                        bottom=Math.Min(bottom,y); top=Math.Max(top,y);
                    }
                    if(right<0 || left==0 || bottom==0 || right==pixels-1 || top==pixels-1) {
                        clipped=true;
                        break;
                    }
                    // Orthographic projections share Y. Front and back measure X, side measures Z.
                    float step=2*radius/pixels;
                    float y0=initial.center.y+(bottom-pixels/2)*step;
                    float y1=initial.center.y+(top+1-pixels/2)*step;
                    int axis=view==1?2:0;
                    float dx=cam.transform.right[axis]*step;
                    float a=initial.center[axis]+(left-pixels/2)*dx;
                    float b=initial.center[axis]+(right+1-pixels/2)*dx;
                    var lo=visible.min;
                    var hi=visible.max;
                    lo.y=view==0?y0:Mathf.Min(lo.y,y0);
                    hi.y=view==0?y1:Mathf.Max(hi.y,y1);
                    lo[axis]=view==2?Mathf.Min(lo[axis],Mathf.Min(a,b)):Mathf.Min(a,b);
                    hi[axis]=view==2?Mathf.Max(hi[axis],Mathf.Max(a,b)):Mathf.Max(a,b);
                    visible.SetMinMax(lo,hi);
                }
                if(!clipped && visible.size.y>size*.1f) return visible;
            }
            // If the shader obscures the silhouette, keep a wider safety margin.
            initial.Expand(size*.20f);
            return initial;
        } finally {
            cam.targetTexture=null;
            cam.backgroundColor=background;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(probe);
            if(readback) DestroyImmediate(readback);
        }
    }

    public static void Capture(GameObject original,string dir,bool face,bool bake,Color bg,int n=1024) {
        if((n!=512 && n!=1024 && n!=2048) || n*3>SystemInfo.maxTextureSize)
            throw new Exception("対応する解像度を選んでください。");
        var scene=EditorSceneManager.NewPreviewScene();
        var previous=RenderTexture.active;
        RenderTexture rt=null;
        Texture2D sheet=null,portrait=null;
        try {
            var parent=new GameObject("Studio Preview");
            SceneManager.MoveGameObjectToScene(parent,scene);
            var model=Instantiate(original,parent.transform);
            model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            model.transform.localScale=original.transform.lossyScale;
            if(bake) {
                var process=Find("nadena.dev.ndmf.AvatarProcessor")?.GetMethod("ProcessAvatar",new[]{typeof(GameObject)});
                if(process==null) throw new Exception("対応する NDMF がありません。");
                process.Invoke(null,new object[]{model});
            }
            foreach(var c in model.GetComponentsInChildren<Camera>()) c.enabled=false;
            var meshes=model.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer)).ToArray();
            if(meshes.Length==0) throw new Exception("表示できるメッシュがありません。");
            var bounds=new Bounds();
            bool first=true;
            foreach(var r in meshes) {
                var skin=r as SkinnedMeshRenderer;
                var mesh=skin ? new Mesh() : r.GetComponent<MeshFilter>()?.sharedMesh;
                if(!mesh) continue;
                try {
                    if(skin) skin.BakeMesh(mesh);
                    var b=mesh.bounds;
                    for(int i=0;i<8;i++) {
                        var p=r.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                        if(first) bounds=new Bounds(p,Vector3.zero);
                        bounds.Encapsulate(p); first=false;
                    }
                } finally { if(skin) DestroyImmediate(mesh); }
            }
            float size=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
            if(size<=0) throw new Exception("サイズを取得できません。");
            var lamp=new GameObject("Light");
            lamp.transform.SetParent(parent.transform,false);
            var light=lamp.AddComponent<Light>();
            light.type=LightType.Directional;
            var go=new GameObject("Camera");
            go.transform.SetParent(parent.transform,false);
            var cam=go.AddComponent<Camera>();
            cam.enabled=false; cam.scene=scene; cam.orthographic=true;
            cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=bg;
            cam.nearClipPlane=.001f; cam.farClipPlane=size*5;
            cam.aspect=1f;
            void Render(float yaw,Vector3 center,float radius) {
                var dirToCamera=Quaternion.Euler(0,yaw,0)*Vector3.forward;
                cam.transform.SetPositionAndRotation(center+dirToCamera*size*2,Quaternion.LookRotation(-dirToCamera));
                light.transform.rotation=cam.transform.rotation*Quaternion.Euler(25,-20,0);
                cam.orthographicSize=radius;
                cam.Render();
                RenderTexture.active=cam.targetTexture;
            }
            var fitted=MeasureVisible(cam,bounds,size,Render);
            float halfHeight=.5f*Mathf.Max(fitted.size.y/.90f,Mathf.Max(fitted.size.x,fitted.size.z)/.94f);
            rt=RenderTexture.GetTemporary(n,n,24,RenderTextureFormat.ARGB32);
            cam.targetTexture=rt;
            void Shot(Texture2D dest,int x,float yaw,Vector3 center,float radius) {
                Render(yaw,center,radius);
                dest.ReadPixels(new Rect(0,0,n,n),x,0);
            }
            sheet=new Texture2D(n*3,n,TextureFormat.RGBA32,false);
            for(int i=0;i<3;i++) Shot(sheet,i*n,90*i,fitted.center,halfHeight);
            File.WriteAllBytes(Path.Combine(dir,"source.png"),sheet.EncodeToPNG());
            if(face) {
                var animator=model.GetComponentInChildren<Animator>();
                var head=animator && animator.isHuman?animator.GetBoneTransform(HumanBodyBones.Head):null;
                var center=head?head.position+Vector3.up*bounds.size.y*.05f:bounds.center+Vector3.up*bounds.size.y*.37f;
                portrait=new Texture2D(n,n,TextureFormat.RGBA32,false);
                Shot(portrait,0,0,center,bounds.size.y*.16f);
                File.WriteAllBytes(Path.Combine(dir,"face.png"),portrait.EncodeToPNG());
            }
        } finally {
            RenderTexture.active=previous;
            EditorSceneManager.ClosePreviewScene(scene);
            if(rt) RenderTexture.ReleaseTemporary(rt);
            if(sheet) DestroyImmediate(sheet);
            if(portrait) DestroyImmediate(portrait);
        }
    }
}
}
