using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.Finish.Editor
{
    // Positions are in the project's 1920 by 1080 canvas units.
    internal static class FinishUI
    {
        // Resolve from this script's Unity ID after a Project-window move.
        // The name lookup also supports an import with freshly generated metadata.
        internal static string Root
        {
            get
            {
                const string suffix = "/Editor/FinishUI.cs";
                string script = AssetDatabase.GUIDToAssetPath("7489a6fa0ea158d0a8b0d40e436ab218");
                if (string.IsNullOrEmpty(script) || !script.EndsWith(suffix, StringComparison.Ordinal))
                {
                    script = null;
                    foreach (string id in AssetDatabase.FindAssets("FinishUI t:MonoScript"))
                    {
                        string candidate = AssetDatabase.GUIDToAssetPath(id);
                        if (!candidate.EndsWith(suffix, StringComparison.Ordinal)) continue;
                        if (script != null) throw new InvalidOperationException("More than one copy of FinishUI.cs was found.");
                        script = candidate;
                    }
                }
                if (string.IsNullOrEmpty(script))
                    throw new InvalidOperationException("Cannot locate FinishUI.cs. Keep its Editor folder inside the package.");
                return script.Substring(0, script.Length - suffix.Length);
            }
        }
        internal static readonly Vector2 Center=new Vector2(.5f,.5f);
        internal static readonly Vector2 Top=new Vector2(.5f,1);
        internal static readonly Vector2 Left=new Vector2(0,.5f);
        internal static readonly Vector2 TL=new Vector2(0,1);
        internal static readonly Color Cyan=new Color32(92,235,255,255);
        internal static readonly Color Pale=new Color32(234,245,255,255);
        internal static readonly Color Muted=new Color32(177,198,225,255);
        internal static readonly Color Ink=new Color32(4,22,41,255);

        internal static void Require(bool ok,string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        internal static T Need<T>(Transform root,string path) where T:Component
        {
            var child=string.IsNullOrEmpty(path) ? root : root.Find(path);
            var component=child ? child.GetComponent<T>() : null;
            Require(component,"Missing "+typeof(T).Name+" at "+root.name+"/"+path);
            return component;
        }
        internal static T Link<T>(Component owner,string field) where T:UnityEngine.Object
        {
            using(var serialized=new SerializedObject(owner))
            {
                var prop=serialized.FindProperty(field);
                var value=prop==null ? null : prop.objectReferenceValue as T;
                Require(value,owner.name+" needs its "+field+" reference.");
                return value;
            }
        }
        internal static T One<T>(UnityEngine.SceneManagement.Scene scene) where T:Component
        {
            T match=null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var c in root.GetComponentsInChildren<T>(true))
                {
                    Require(!match,scene.name+" has more than one "+typeof(T).Name+".");
                    match=c;
                }
            Require(match,scene.name+" needs "+typeof(T).Name+".");
            return match;
        }
        internal static Sprite Art(string file)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Artwork/"+file+".png");
            Require(sprite,"Missing sprite "+file+". Extract the whole folder including its .meta files under Assets.");
            return sprite;
        }
        internal static void SetRect(RectTransform r,Vector2 anchor,Vector2 pivot,float x,float y,float w,float h)
        {
            r.anchorMin=r.anchorMax=anchor;
            r.pivot=pivot;
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition3D=new Vector3(x,y,0);
            r.localScale=Vector3.one;
            r.localRotation=Quaternion.identity;
        }
        internal static RectTransform Box(Transform parent,string name,Vector2 anchor,Vector2 pivot,
                                           float x,float y,float w,float h)
        {
            var go=new GameObject(name,typeof(RectTransform));
            go.layer=parent.gameObject.layer;
            var r=(RectTransform)go.transform;
            r.SetParent(parent,false);
            SetRect(r,anchor,pivot,x,y,w,h);
            return r;
        }
        internal static RectTransform Fill(Transform parent,string name,float inset=0)
        {
            var r=Box(parent,name,Center,Center,0,0,0,0);
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
            r.offsetMin=Vector2.one*inset;r.offsetMax=-Vector2.one*inset;
            return r;
        }
        internal static Image Paint(RectTransform r,Color color,string sprite=null,bool ray=false)
        {
            var i=r.gameObject.AddComponent<Image>();
            i.color=color;i.raycastTarget=ray;
            if (sprite!=null) i.sprite=Art(sprite);
            return i;
        }
        internal static TextMeshProUGUI AddLabel(RectTransform r,TMP_FontAsset face,string message,int size,Color color,
                                                bool bold=false,TextAlignmentOptions align=TextAlignmentOptions.Center)
        {
            var t=r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font=face;
            t.text=message;
            t.fontStyle=bold ? FontStyles.Bold : FontStyles.Normal;
            t.alignment=align;
            t.fontSize=size;
            t.textWrappingMode=TextWrappingModes.NoWrap;
            t.raycastTarget=false;
            t.color=color;
            return t;
        }
        internal static void Tint(Selectable element,Color normal,Color over,Color down)
        {
            var c=ColorBlock.defaultColorBlock;
            c.normalColor=normal;
            c.highlightedColor=over;
            c.selectedColor=over;
            c.pressedColor=down;
            c.disabledColor=normal;
            c.fadeDuration=.09f;
            element.colors=c;
            element.transition=Selectable.Transition.ColorTint;
        }
        internal static Button MakeButton(RectTransform r)
        {
            var background=Paint(r,Color.white,null,true);
            var b=r.gameObject.AddComponent<Button>();
            b.targetGraphic=background;
            Tint(b,Color.clear,new Color32(69,181,230,41),new Color32(69,181,230,68));
            b.navigation=new Navigation {mode=Navigation.Mode.None};
            return b;
        }
        internal static void Dirty(UnityEngine.Object item)
        {
            EditorUtility.SetDirty(item);
            if (PrefabUtility.IsPartOfPrefabInstance(item)) PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        }
    }
}
