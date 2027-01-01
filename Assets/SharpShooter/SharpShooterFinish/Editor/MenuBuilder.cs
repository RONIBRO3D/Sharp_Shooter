using System;
using SharpShooter.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SharpShooter.Finish.Editor.FinishUI;

namespace SharpShooter.Finish.Editor
{
    internal sealed class MenuBuilder
    {
        static readonly string[] Names={"Display","Graphics","Audio","Mouse & Keys","Controller"};
        static readonly float[] Widths={158,175,138,232,193};
        readonly RectTransform panel, canvas, strip, pages;
        readonly TMP_FontAsset face;
        readonly Button back;
        readonly SettingsMenuPolish original;
        readonly SettingsTabGroup group;
        readonly Button[] tabs=new Button[5];
        readonly SettingsTabButton[] links=new SettingsTabButton[5];
        readonly SettingsBackNavigation backNav;
        readonly SettingsFooter footer;
        readonly SettingsPrompt prompt;
        readonly ControllerMappingDialog mapping;
        readonly KeyBindingDialog bindings;

        internal MenuBuilder(Scene scene)
        {
            group=One<SettingsTabGroup>(scene);
            panel=group.GetComponent<RectTransform>();
            Require(panel && panel.name=="Settings Panel","Expected Settings Panel in MainMenu.");
            canvas=panel.parent as RectTransform;
            Require(canvas && canvas.GetComponent<Canvas>(),"Expected the main canvas above Settings Panel.");
            strip=Need<RectTransform>(panel,"Settings Tabs");
            pages=Need<RectTransform>(panel,"Settings Pages");
            back=Need<Button>(panel,"Back Button");
            backNav=Need<SettingsBackNavigation>(back.transform,"");
            original=Need<SettingsMenuPolish>(panel,"");
            footer=Need<SettingsFooter>(panel,"Settings Footer");
            prompt=Need<SettingsPrompt>(canvas,"Settings Prompt");
            mapping=Need<ControllerMappingDialog>(canvas,"Controller Mapping Dialog");
            bindings=Need<KeyBindingDialog>(canvas,"Key Binding Dialog");
            Need<Button>(footer.transform,"Apply Button");
            Need<TMP_Text>(footer.transform,"Status");
            Need<TMP_Text>(footer.transform,"Unsaved Changes");
            face=Need<TMP_Text>(strip,"Display Tab/Label").font;
            Require(face && group.enabled && footer.enabled,"The existing Settings components must be enabled and have a label font.");
            for(int i=0;i<Names.Length;i++)
            {
                if (i==1) continue;
                tabs[i]=Need<Button>(strip,Names[i]+" Tab");
                var r=tabs[i].transform;
                links[i]=Need<SettingsTabButton>(r,"");
                Need<TMP_Text>(r,"Label"); Need<Image>(r,"Icon"); Need<Image>(r,"Active Line");
                var page=Need<RectTransform>(pages,Names[i]+" Page");
                Require(links[i].Control==tabs[i] && Link<GameObject>(links[i],"page")==page.gameObject,
                    Names[i]+" tab has an unexpected page binding.");
                var first=tabs[i].navigation.selectOnDown;
                Require(first && first.transform.IsChildOf(page),"Missing first control on "+Names[i]+".");
            }
        }
        internal bool Installed
        {
            get
            {
                bool ready=panel.GetComponent<SettingsShortcuts>();
                Require((bool)strip.Find("Graphics Tab")==ready && (bool)pages.Find("Graphics Page")==ready &&
                    (bool)canvas.GetComponent<ArenaGraphics>()==ready && (bool)canvas.Find("Graphics Picker")==ready,
                    "The Graphics page is only partially installed. Restore the original scene before running Install.");
                return ready;
            }
        }
        internal void Build()
        {
            var runtime=canvas.gameObject.AddComponent<ArenaGraphics>();
            // MainMenuUI already hides Quit on Web. Use that space for the browser tip.
            var content=Need<RectTransform>(canvas,"Menu Content");
            var tip=Box(content,"Browser graphics tip",Top,Top,0,-524,666,84);
            tip.gameObject.SetActive(false);
            AddLabel(tip,face,"For smoother play, enable graphics acceleration\nin your browser settings.",25,Muted);
            runtime.Configure(true,null,null,null,tip.gameObject);
            var picker=BuildPicker();
            var page=Fill(pages,"Graphics Page");
            page.gameObject.SetActive(false);
            page.offsetMax=new Vector2(0,10);
            page.SetSiblingIndex(1);
            var body=Fill(page,"Graphics Controls");
            var view=body.gameObject.AddComponent<GraphicsPage>();
            var shade=Box(panel,"Graphics Shade",Left,Left,-108,0,1133,2450);
            Paint(shade,Color.white,"SettingsShade");
            shade.SetAsFirstSibling();
            shade.gameObject.SetActive(false);

            tabs[1]=UnityEngine.Object.Instantiate(tabs[0],strip,false);
            tabs[1].name="Graphics Tab";
            tabs[1].transform.SetSiblingIndex(tabs[0].transform.GetSiblingIndex()+1);
            links[1]=tabs[1].GetComponent<SettingsTabButton>();
            var symbol=Need<Image>(tabs[1].transform,"Icon");
            var label=Need<TMP_Text>(tabs[1].transform,"Label");
            var line=Need<Image>(tabs[1].transform,"Active Line");
            symbol.sprite=Art("GraphicsCube");
            symbol.color=label.color=Muted;
            label.text="Graphics";
            line.gameObject.SetActive(false);
            links[1].Configure(group,tabs[1],symbol,label,line.gameObject,page.gameObject);
            float x=0f;
            for(int i=0;i<tabs.Length;i++)
            {
                var tab=tabs[i];float width=Widths[i];
                SetRect((RectTransform)tab.transform,TL,TL,x,0,width,90);
                var text=Need<TMP_Text>(tab.transform,"Label");
                var icon=Need<Image>(tab.transform,"Icon");
                text.fontSize=25;text.enableAutoSizing=true;text.fontSizeMax=25;text.fontSizeMin=19;
                text.alignment=TextAlignmentOptions.Center;
                text.textWrappingMode=TextWrappingModes.NoWrap;
                float len=Mathf.Min(width-48,text.GetPreferredValues(Names[i],1000,70).x+4);
                SetRect(text.rectTransform,Center,Center,20.5f,0,len,66);
                SetRect(icon.rectTransform,Center,Center,-(len+10)/2f,0,31,31);
                SetRect(Need<RectTransform>(tab.transform,"Active Line"),Vector2.zero,Vector2.zero,0,0,width,4);
                var nav=tab.navigation;nav.mode=Navigation.Mode.Explicit;
                nav.selectOnLeft=tabs[(i+tabs.Length-1)%tabs.Length];
                nav.selectOnRight=tabs[(i+1)%tabs.Length];
                nav.selectOnUp=back;
                tab.navigation=nav;
                x+=width;
            }
            group.Configure(links,back);
            var choices=new GraphicsChoice[7];
            var meter=new Image[3];
            Slider slider=null;
            TMP_Text percent=null;
            const float H=488f/7f;
            for(int i=0;i<7;i++)
            {
                var row=Box(body,GraphicsPage.Names[i]+" Row",TL,TL,0,-i*H,896,H);
                Paint(Box(row,"Divider",Vector2.zero,Vector2.zero,0,0,896,2),new Color32(127,178,227,64));
                bool sub=i==GraphicsProfile.Detail;
                if (sub)
                {
                    var color=new Color32(84,120,151,255);
                    Paint(Box(row,"Branch",Left,Left,5,4,2,21),color);
                    Paint(Box(row,"Stem",Left,Left,5,-6,25,2),color);
                }
                var text=AddLabel(Box(row,"Label",Left,Left,sub ? 45 : 0,0,sub ? 340 : 390,62),face,
                    GraphicsPage.Names[i],sub ? 29 : 31,sub ? Muted : Pale,false,TextAlignmentOptions.Left);
                if (i==GraphicsProfile.Scale)
                {
                    slider=BuildSlider(row);
                    percent=AddLabel(Box(row,"Value",Left,Left,766,0,130,62),face,"100%",29,Cyan,true,TextAlignmentOptions.Right);
                    continue;
                }
                var button=MakeButton(Box(row,"Cycle",Left,Left,400,0,496,H-2));
                var left=Arrow(button.transform,-210,"Previous");
                var right=Arrow(button.transform,210,"Next");
                var value=AddLabel(Box(button.transform,"Value",Center,Center,0,0,286,62),face,"",29,i==0 ? Cyan : Pale,true);
                if (i==0)
                {
                    for(int b=0;b<3;b++)
                    {
                        float height=11+7*b;
                        meter[b]=Paint(Box(button.transform,"Level "+(b+1),Center,Center,-47+b*10,12.5f-height/2,30,height*64f/51),Cyan,"Bar");
                    }
                }
                choices[i]=button.gameObject.AddComponent<GraphicsChoice>();
                choices[i].Configure(view,i,button,left,right,text,value);
            }
            view.Configure(choices,slider,percent,meter,tabs[1],back,picker,runtime,shade.gameObject);

            // Keep all of the existing Back destinations, adding the new last row.
            using (var so=new SerializedObject(backNav))
            {
                var rows=so.FindProperty("lastRows");
                int n=rows.arraySize;
                rows.arraySize=n+2;
                rows.GetArrayElementAtIndex(n).objectReferenceValue=choices[6].Control;
                rows.GetArrayElementAtIndex(n+1).objectReferenceValue=choices[5].Control;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            original.enabled=false;
            var navOwner=panel.gameObject.AddComponent<SettingsShortcuts>();
            navOwner.Configure(tabs,back,Need<Button>(footer.transform,"Apply Button"),prompt,bindings,mapping,picker,
                Need<TMP_Text>(footer.transform,"Status"),Need<TMP_Text>(footer.transform,"Unsaved Changes"));
        }

        Button Arrow(Transform row,float x,string icon)
        {
            var b=MakeButton(Box(row,icon,Center,Center,x,0,76,66));
            Paint(Box(b.transform,"Icon",Center,Center,0,0,36,36),Cyan,icon);
            return b;
        }

        Slider BuildSlider(Transform row)
        {
            var root=Box(row,"Render scale",Left,Left,405,0,359,64);
            Paint(root,Color.clear,null,true);
            var track=Box(root,"Track",Center,Center,0,0,359,6);
            Paint(track,new Color32(54,83,113,255));
            var fill=Fill(track,"Fill"); Paint(fill,Cyan);
            var area=Box(root,"Handle Area",Center,Center,0,0,342,32);
            var handle=Box(area,"Handle",Center,Center,0,0,17,32);
            handle.anchorMin=Vector2.zero; handle.anchorMax=Vector2.one;
            handle.sizeDelta=new Vector2(17,0);
            var thumb=Paint(handle,Color.white);
            var s=root.gameObject.AddComponent<Slider>();
            s.direction=Slider.Direction.LeftToRight;
            s.fillRect=fill; s.handleRect=handle; s.targetGraphic=thumb;
            s.wholeNumbers=true;s.minValue=10;s.maxValue=25;s.value=20;
            s.navigation=new Navigation {mode=Navigation.Mode.Explicit};
            Tint(s,new Color32(198,249,255,255),Color.white,Cyan);
            return s;
        }

        GraphicsPicker BuildPicker()
        {
            var root=Fill(canvas,"Graphics Picker");
            root.gameObject.SetActive(false);
            var outside=MakeButton(root);
            outside.transition=Selectable.Transition.None;
            outside.targetGraphic.color=new Color32(0,9,24,185);
            var panel=Box(root,"Dialog",Center,Center,0,0,900,646);
            Paint(panel,new Color32(7,23,45,253),null,true);
            Paint(Box(panel,"Line",Top,Top,0,0,900,4),Cyan);
            var title=AddLabel(Box(panel,"Title",Top,Top,0,-34,810,58),face,"Anti-aliasing",46,Pale,true,TextAlignmentOptions.Left);
            var desc=AddLabel(Box(panel,"Hint",Top,Top,0,-95,810,77),face,"",27,Muted,false,TextAlignmentOptions.Left);
            desc.textWrappingMode=TextWrappingModes.Normal;
            var options=new Button[8]; var captions=new TMP_Text[8];
            for (int i=0;i<8;i++)
            {
                var slot=Box(panel,"Choice "+i,Top,Top,0,-179-72*i,810,65);
                var b=options[i]=MakeButton(slot);
                Tint(b,new Color32(19,47,73,217),new Color32(27,76,101,255),new Color32(30,89,117,255));
                captions[i]=AddLabel(Fill(slot,"Value"),face,"",28,Pale,true);
            }
            var cancel=MakeButton(Box(panel,"Cancel",new Vector2(.5f,0),new Vector2(.5f,0),0,28,810,63));
            Tint(cancel,new Color32(33,56,79,255),new Color32(50,90,117,255),new Color32(37,98,139,255));
            AddLabel(Fill(cancel.transform,"Label"),face,"Cancel",28,Pale,true);
            var picker=root.gameObject.AddComponent<GraphicsPicker>();
            picker.Configure(panel,title,desc,options,captions,cancel,outside);
            return picker;
        }

        internal void Verify()
        {
            Require(Installed && !original.enabled,"The five-tab navigation is missing.");
            var shortcuts=Need<SettingsShortcuts>(panel,"");
            Require(shortcuts.enabled,"The five-tab shortcuts must be enabled.");
            var view=Need<GraphicsPage>(pages,"Graphics Page/Graphics Controls");
            Require(!view.gameObject.activeInHierarchy && !pages.Find("Graphics Page").gameObject.activeSelf,"Display must be the initial page.");
            using(var a=new SerializedObject(group))
            using(var b=new SerializedObject(shortcuts))
            {
                var actions=a.FindProperty("tabs");var shortcutsArray=b.FindProperty("tabs");
                Require(actions.arraySize==5 && shortcutsArray.arraySize==5,"Expected five tab bindings.");
                for (int i=0;i<5;i++)
                {
                    var current=tabs[i]=Need<Button>(strip,Names[i]+" Tab");
                    Require(actions.GetArrayElementAtIndex(i).objectReferenceValue==current.GetComponent<SettingsTabButton>() &&
                        shortcutsArray.GetArrayElementAtIndex(i).objectReferenceValue==current,"Unbound tab "+Names[i]);
                    Require(current.navigation.selectOnLeft==Need<Button>(strip,Names[(i+4)%5]+" Tab") &&
                        current.navigation.selectOnRight==Need<Button>(strip,Names[(i+1)%5]+" Tab"),"Check navigation on "+Names[i]);
                }
            }
            Require(Link<GameObject>(tabs[1].GetComponent<SettingsTabButton>(),"page")==view.transform.parent.gameObject,
                    "Graphics tab has no page.");
            Require(Link<ArenaGraphics>(view,"output")==canvas.GetComponent<ArenaGraphics>(),"Graphics runtime not connected.");
            Require(Link<GameObject>(canvas.GetComponent<ArenaGraphics>(),"browserHint")==
                Need<RectTransform>(canvas,"Menu Content/Browser graphics tip").gameObject,"Missing browser tip.");
            Require(view.GetComponentsInChildren<GraphicsChoice>(true).Length==6 &&
                view.GetComponentsInChildren<Slider>(true).Length==1,"Expected six choices and a render scale slider.");
            var picker=Need<GraphicsPicker>(canvas,"Graphics Picker");
            Require(Link<GraphicsPicker>(view,"picker")==picker && Link<GraphicsPicker>(shortcuts,"picker")==picker &&
                Link<Button>(view,"back")==back && Link<Button>(view,"tab")==tabs[1] &&
                Link<GameObject>(view,"shade")==panel.Find("Graphics Shade").gameObject &&
                Link<Button>(shortcuts,"apply")==Need<Button>(footer.transform,"Apply Button") &&
                Link<SettingsPrompt>(shortcuts,"prompt")==prompt &&
                Link<Button>(group,"backButton")==back,"Missing Graphics navigation or footer links.");
            using (var data=new SerializedObject(picker))
            {
                var buttons=data.FindProperty("buttons");
                var captions=data.FindProperty("captions");
                Require(buttons.arraySize==8 && captions.arraySize==8,"The options list needs eight slots.");
                for (int i=0;i<8;i++)
                    Require(buttons.GetArrayElementAtIndex(i).objectReferenceValue &&
                        captions.GetArrayElementAtIndex(i).objectReferenceValue,"An option is missing a button or label.");
            }
            foreach (var choice in view.GetComponentsInChildren<GraphicsChoice>(true))
                Require(Link<GraphicsPage>(choice,"page")==view && Link<Button>(choice,"main")==choice.GetComponent<Button>() &&
                    Link<Button>(choice,"left") && Link<Button>(choice,"right") && Link<TMP_Text>(choice,"value"),
                    "One of the Graphics row controls is missing a reference.");
            Selectable previous=tabs[1];
            for(int i=0;i<7;i++)
            {
                var next=previous.navigation.selectOnDown;
                Require(next && next.navigation.selectOnUp==previous && next.transform.IsChildOf(view.transform),
                    "Check vertical navigation on "+GraphicsPage.Names[i]);
                previous=next;
            }
            Require(previous==view.LastControl && previous.navigation.selectOnDown==back,"The last row must lead to Back.");
        }
    }
}
