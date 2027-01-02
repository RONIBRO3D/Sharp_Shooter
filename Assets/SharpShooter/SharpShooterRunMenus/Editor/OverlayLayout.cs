using System;
using TMPro;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace SharpShooter.RunMenus.Editor
{
internal sealed class OverlayLayout
{
    readonly RectTransform stage,menu,loss;
    readonly TMP_Text sample;
    readonly Sprite shade;
    static readonly Vector2 ctr=new Vector2(.5f,.5f);
    static readonly Color32 cyan=new Color32(92,235,255,255), pale=new Color32(234,245,255,255),ink=new Color32(4,22,41,255);
    const string art="Assets/SharpShooter/SharpShooterFinish/Artwork/";

    public OverlayLayout(RectTransform parent, RectTransform home, RectTransform defeat)
    {
        stage=parent;
        menu=home;
        sample=menu.Find("Game Title").GetComponent<TMP_Text>();
        loss=defeat;
        shade=loss.GetComponent<Image>().sprite;
    }

    internal static void Stretch(RectTransform r)
    {
        r.anchorMin=Vector2.zero;
        r.anchorMax=Vector2.one;
        r.offsetMin=r.offsetMax=Vector2.zero;
    }

    internal static RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
    {
        var obj=new GameObject(name,typeof(RectTransform));
        obj.layer=5;
        var r=(RectTransform)obj.transform;r.SetParent(parent,false);
        Place(r,x,y,w,h);
        return r;
    }
    static void Place(RectTransform r,float x,float y,float w,float h)
    {
        r.anchorMin=r.anchorMax=r.pivot=ctr;r.sizeDelta=new Vector2(w,h);
        r.localScale=Vector3.one;r.anchoredPosition3D=new Vector3(x,y,0);
    }
    static Image Pic(Transform p,string n,Sprite s,float x,float y,float w,float h,Color color){
        var im=Box(p,n,x,y,w,h).gameObject.AddComponent<Image>();
        im.color=color;im.sprite=s;im.raycastTarget=false;return im;
    }
    RectTransform Root(string name,bool pause){
        var root=Box(stage.transform,name,0,0,1920,1080);
        Stretch(root);
        if(pause)Stretch(Pic(root,"Dim",null,0,0,1920,1080,new Color32(1,9,22,132)).rectTransform);
        Stretch(Pic(root,"Shade",shade,0,0,1920,1080,Color.white).rectTransform);
        return root;
    }
    TMP_Text Label(Transform p,string text,float y,float size,Color color){
        var t=Box(p,text,0,y,700,190).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=sample.font;t.fontSharedMaterial=sample.fontSharedMaterial;
        t.fontSize=size;t.color=color;t.text=text;t.raycastTarget=false;
        t.alignment=TextAlignmentOptions.Center;t.textWrappingMode=TextWrappingModes.NoWrap;
        t.ForceMeshUpdate(true,true);
        return t;
    }
    static void Fit(TMP_Text t, float x,float y,bool title){
        t.fontSize=title?166f:45.6f;
        if(title) t.rectTransform.sizeDelta=new Vector2(680,240);
        t.ForceMeshUpdate(true,true);
        var b=t.textBounds;
        t.rectTransform.anchoredPosition=new Vector2(x-b.center.x,y-b.center.y);

    }
    public RectTransform Pause(){
        var root=Root("Pause Panel",true);
        var content=Box(root,"Menu Content",-480,0,720,764);
        var head=Object.Instantiate(menu.Find("Game Title").gameObject,content,false);
        head.name="Game Title";
        var title=head.GetComponent<TMP_Text>();
        title.text="<line-height=96>GAME\n<color=#5CEBFF>PAUSED</color></line-height>";
        string[] labels={"Resume","Settings","Restart","Main Menu"};
        for(int j=0;j<labels.Length;j++){
            var source=menu.Find(j==0?"Play Button":"Settings Button");
            var r=(RectTransform)Object.Instantiate(source.gameObject,content,false).transform;
            r.name=labels[j]+" Button";
            r.anchoredPosition=new Vector2(0,-288-116*j);
            var b=r.GetComponent<Button>();
            var t=r.GetComponentInChildren<TMP_Text>(true);
            t.text=labels[j].ToUpperInvariant();
            ClearLinks(b);
        }
        root.gameObject.SetActive(false);
        return root;
    }
    static void ClearLinks(Button b)
    {
        b.onClick=new Button.ButtonClickedEvent();
        b.navigation=new Navigation {mode=Navigation.Mode.Explicit};
        b.interactable=true;
    }
    public RectTransform Victory(){
        var root=Root("Victory Panel",false);
        var content=Box(root,"Victory Content",-465,0,680,920);
        var crest=Box(content,"Shield",0,354,558,173);
        string hud="Assets/Imported assets/GDTV Sharp Shooter Assets/Images/Shield ";
        var icon=AssetDatabase.LoadAssetAtPath<Sprite>(hud+"Icon.png");
        var slash=AssetDatabase.LoadAssetAtPath<Sprite>(hud+"Bar.png");
        if(!icon||!slash)throw new Exception("Missing shield artwork");
        Pic(crest,"Shield Icon",icon,0,0,113,118,cyan).preserveAspect=true;
        foreach(int s in new[]{-1,1}){
            Pic(crest,"Line",null,s*189,0,116,2,cyan);
            for(int k=0;k<3;k++)
                Pic(crest,"Shield Bar",slash,s*(82+16*k),0,20,24,cyan);
        }
        var head=Box(content,"Title",0,132,622,342);
        var top=Label(head,"YOU",66,147,pale);
        var low=Label(head,"WIN!",-66,148,cyan);
        Fit(top,0,65,true);
        Fit(low,0,-65,true);
        for(int j=0;j<3;j++){
            string label=new[]{"Replay","Main Menu","Quit Game"}[j];
            var b=Object.Instantiate(loss.Find(j==0?"Restart Button":"Quit Button").GetComponent<Button>(),content,false);
            b.name=label+" Button";b.gameObject.SetActive(true);
            Place((RectTransform)b.transform,0,-67.5f-117*j,479,96);
            var group=b.GetComponent<CanvasGroup>();
            group.alpha=1;
            group.interactable=group.blocksRaycasts=true;
            ClearLinks(b);
            var old=b.transform.Find("Caption").GetComponent<Image>();
            if(j==1){
                old.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(art+"MainMenu.png");
                if(!old.sprite)throw new InvalidOperationException("Missing Finish MainMenu artwork.");
                Place(old.rectTransform,0,0,404,64);
                continue;
            }
            var caption=Box(b.transform,"Label",0,0,447,80);
            var t=Label(caption,label.ToUpperInvariant(),0,44,j==0?ink:pale);
            Fit(t,29,0,false);
            var tex=old.sprite.texture;
            old.gameObject.SetActive(false);
            var symbol=Box(caption,"Icon",-t.textBounds.extents.x-14,0,50,64).gameObject.AddComponent<RawImage>();
            symbol.texture=tex;
            symbol.uvRect=new Rect(32f/tex.width,0,100f/tex.width,1);
            symbol.raycastTarget=false;symbol.color=j==0?ink:pale;
        }
        root.gameObject.SetActive(false);
        return root;
    }
}
}
