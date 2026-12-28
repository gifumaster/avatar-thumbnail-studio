using System;
using UnityEditor;
using UnityEngine;

namespace Gifumaster {
public sealed partial class StudioBridge {
    static Type descriptor;
    static GUIContent shortcut;

    [InitializeOnLoadMethod]
    static void RegisterShortcut() {
        descriptor=Find("VRC.SDK3.Avatars.Components.VRCAvatarDescriptor");
        EditorApplication.hierarchyWindowItemOnGUI-=DrawShortcut;
        if(descriptor!=null && EditorPrefs.GetBool(Pref+".icon",true)) EditorApplication.hierarchyWindowItemOnGUI+=DrawShortcut;
    }
    static void DrawShortcut(int id,Rect row) {
        var e=Event.current;
        if(e.type!=EventType.Repaint && !(e.type==EventType.MouseDown && e.button==0)) return;
        // Reserve the 14 points immediately before the object icon for the foldout.
        if(row.x<26) return;
        var rect=new Rect(row.x-26,row.center.y-6,12,12);
        if(e.type==EventType.MouseDown && !rect.Contains(e.mousePosition)) return;
        var go=EditorUtility.InstanceIDToObject(id) as GameObject;
        if(!go || !go.scene.IsValid() || !go.GetComponent(descriptor)) return;
        if(e.type==EventType.Repaint) {
            if(shortcut==null) shortcut=new GUIContent(EditorGUIUtility.IconContent("Camera Icon").image,
                "Avatar Thumbnail Studio でこのアバターを開く");
            GUI.Label(rect,shortcut,GUIStyle.none);
        } else {
            e.Use();
            EditorApplication.delayCall+=()=>{ if(go) OpenFor(go); };
        }
    }
    [MenuItem("Tools/Avatar Thumbnail Studio")]
    static void Open() => OpenFor(Selection.activeGameObject);
    static void OpenFor(GameObject target) {
        var window = GetWindow<StudioBridge>("Thumbnail Studio");
        if(window.waiting && target && target!=window.sent)
            window.ShowNotification(new GUIContent("受信待ちです。切り替えるには受信待ちを解除してください。"));
        else if(!window.waiting && target) window.avatar=target;
        window.Focus();
        window.Repaint();
    }
}
}
