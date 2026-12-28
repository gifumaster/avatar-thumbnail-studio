using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gifumaster {
public sealed partial class StudioBridge {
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
            rt=RenderTexture.GetTemporary(n,n,24,RenderTextureFormat.ARGB32);
            cam.targetTexture=rt;
            void Shot(Texture2D dest,int x,float yaw,Vector3 center,float radius) {
                var dirToCamera=Quaternion.Euler(0,yaw,0)*Vector3.forward;
                cam.transform.SetPositionAndRotation(center+dirToCamera*size*2,Quaternion.LookRotation(-dirToCamera));
                light.transform.rotation=cam.transform.rotation*Quaternion.Euler(25,-20,0);
                cam.orthographicSize=radius;
                cam.Render();
                RenderTexture.active=rt;
                dest.ReadPixels(new Rect(0,0,n,n),x,0);
            }
            sheet=new Texture2D(n*3,n,TextureFormat.RGBA32,false);
            for(int i=0;i<3;i++) Shot(sheet,i*n,90*i,bounds.center,size*.54f);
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
