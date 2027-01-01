using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SharpShooter.Finish.Editor.FinishUI;

namespace SharpShooter.Finish.Editor
{
    // All changes belong to this instance in MainLevel. The original prefab stays intact.
    internal sealed class LevelBuilder
    {
        readonly Scene scene;
        readonly GameManager manager;
        readonly RectTransform screen;
        readonly Button restart, quit;
        readonly CinemachineBrain brain;
        readonly Volume volume;
        readonly UniversalAdditionalCameraData world, weapon;
        readonly GameObject[] hud;
        static readonly Vector2 Pivot=new Vector2(.2578125f,.5f);

        internal LevelBuilder(Scene target)
        {
            scene=target;
            manager=One<GameManager>(scene);
            var show=Link<GameOverPresentation>(manager,"gameOverPresentation");
            screen=Link<GameObject>(show,"gameOverContainer").transform as RectTransform;
            Require(screen && !screen.gameObject.activeSelf && screen.parent && screen.parent.GetComponent<Canvas>(),
                "The Game Over container must start inactive directly under the HUD canvas.");
            Require(screen.anchorMin==Vector2.zero && screen.anchorMax==Vector2.one,
                "The Game Over container must stretch to the HUD.");
            Link<CinemachineCamera>(show,"gameOverCamera");
            brain=One<CinemachineBrain>(scene);
            world=Need<UniversalAdditionalCameraData>(brain.transform,"");
            weapon=Need<UniversalAdditionalCameraData>(Link<Transform>(show,"weaponCamera"),"");
            Require(world.renderType==CameraRenderType.Base && weapon.renderType==CameraRenderType.Overlay,
                "Expected a base camera with a weapon overlay.");
            using(var data=new SerializedObject(world))
            {
                var stack=data.FindProperty("m_Cameras");
                Require(stack!=null && stack.arraySize>0 &&
                    stack.GetArrayElementAtIndex(stack.arraySize-1).objectReferenceValue==weapon.GetComponent<Camera>(),
                    "The weapon camera must be the last camera in the URP stack.");
            }
            foreach (var root in scene.GetRootGameObjects())
                foreach (var candidate in root.GetComponentsInChildren<Volume>(true))
                {
                    if (!candidate.isGlobal || candidate.name!="Global Volume") continue;
                    Require(!volume,"Expected a single global arena volume.");
                    volume=candidate;
                }
            Require(volume && volume.enabled && volume.sharedProfile,"The level needs its global volume and profile.");
            restart=Need<Button>(screen,"Restart Button");
            quit=Need<Button>(screen,"Quit Button");
            CheckButton(restart,nameof(GameManager.RestartLevelButton));
            CheckButton(quit,nameof(GameManager.QuitGameButton));
            Need<TMP_Text>(screen,"GameOver Text");
            string[] names={"Crosshair","Hit Marker","Zoom Vignette","Ammo Container","Shield Container","Enemies Left Text"};
            hud=new GameObject[names.Length];
            for (int i=0;i<names.Length;i++) hud[i]=Need<RectTransform>(screen.parent,names[i]).gameObject;
        }

        void CheckButton(Button button,string method)
        {
            Need<Image>(button.transform,"");
            Need<TMP_Text>(button.transform,"Text (TMP)");
            var action=button.onClick;
            for(int i=0;i<action.GetPersistentEventCount();i++)
                if (action.GetPersistentTarget(i)==manager && action.GetPersistentMethodName(i)==method &&
                    action.GetPersistentListenerState(i)!=UnityEngine.Events.UnityEventCallState.Off) return;
            Require(false,button.name+" must call GameManager."+method+" on the existing scene instance.");
        }

        internal bool Installed
        {
            get
            {
                bool ready=screen.GetComponent<DefeatOverlay>();
                int count=0;
                foreach(var root in scene.GetRootGameObjects())
                    count+=root.GetComponentsInChildren<ArenaGraphics>(true).Length;
                Require(count==(ready ? 1 : 0),"The level is partially installed. Restore the original scene first.");
                return ready;
            }
        }
        static void HideLegacy(TMP_Text text)
        {
            text.enabled=false;
            Dirty(text);
        }
        static Image Style(Button b, Button other, bool primary)
        {
            var r=(RectTransform)b.transform;
            SetRect(r,Pivot,Center,0,primary ? -184.5f : -301.5f,479,96);
            var image=b.GetComponent<Image>();
            image.enabled=true;
            image.type=Image.Type.Simple;
            image.sprite=null;
            image.overrideSprite=null;
            image.color=Color.white;
            image.raycastTarget=true;
            b.targetGraphic=image;
            b.interactable=true;
            b.navigation=new Navigation {mode=Navigation.Mode.Explicit,selectOnUp=other,selectOnDown=other};
            if (primary) Tint(b,Cyan,new Color32(158,247,255,255),new Color32(57,192,221,255));
            else
            {
                Tint(b,new Color32(87,145,172,255),Cyan,new Color32(53,192,229,255));
                Paint(Fill(r,"Inset",2),new Color32(4,19,37,241));
            }
            b.gameObject.AddComponent<CanvasGroup>();
            HideLegacy(Need<TMP_Text>(r,"Text (TMP)"));
            var label=Paint(Box(r,"Caption",Center,Center,0,0,primary ? 342 : 206,64),
                primary ? Ink : Pale,primary ? "Restart" : "Quit");
            Dirty(r); Dirty(image); Dirty(b);
            return label;
        }
        CanvasGroup Stamp(string sprite,float y,float w,float h)
        {
            var item=Box(screen,sprite,Pivot,Center,0,y,w,h);
            Paint(item,Color.white,sprite);
            return item.gameObject.AddComponent<CanvasGroup>();
        }
        internal void Build()
        {
            Require(!screen.GetComponent<Graphic>() && !restart.GetComponent<CanvasGroup>() && !quit.GetComponent<CanvasGroup>(),
                "The death UI has custom graphics or groups. Installation stopped to preserve your work.");
            var root=new GameObject("Arena Graphics");
            if (root.scene!=scene) SceneManager.MoveGameObjectToScene(root,scene);
            root.AddComponent<ArenaGraphics>().Configure(false,world,weapon,volume);
            HideLegacy(Need<TMP_Text>(screen,"GameOver Text"));
            var shade=Paint(screen,Color.white,"DeathShade",true);
            var icon=Stamp("Shield",295.5f,558,173);
            var title=Stamp("GameOver",70.5f,622,342);
            Style(restart,quit,true);
            var quitLabel=Style(quit,restart,false);
            screen.gameObject.AddComponent<DefeatOverlay>().Configure(shade,icon,title,restart,quit,quitLabel,Art("MainMenu"),hud,brain);
        }
        internal void Verify()
        {
            Require(Installed,"Missing Game Over overlay.");
            var overlay=One<DefeatOverlay>(scene);
            var runtime=One<ArenaGraphics>(scene);
            Require(runtime.enabled && runtime.gameObject.activeInHierarchy && Link<UniversalAdditionalCameraData>(runtime,"world")==world &&
                Link<UniversalAdditionalCameraData>(runtime,"weapon")==weapon && Link<Volume>(runtime,"arenaVolume")==volume,
                "Level graphics references were not preserved.");
            Require(overlay.enabled && Link<Button>(overlay,"restart")==restart && Link<Button>(overlay,"quit")==quit &&
                Link<CinemachineBrain>(overlay,"brain")==brain && Link<Image>(overlay,"shade").sprite==Art("DeathShade") &&
                Link<CanvasGroup>(overlay,"shield").GetComponent<Image>().sprite==Art("Shield") &&
                Link<CanvasGroup>(overlay,"title").GetComponent<Image>().sprite==Art("GameOver") &&
                Link<CanvasGroup>(overlay,"restartGroup")==restart.GetComponent<CanvasGroup>() &&
                Link<CanvasGroup>(overlay,"quitGroup")==quit.GetComponent<CanvasGroup>() &&
                Link<Sprite>(overlay,"menuCaption")==Art("MainMenu"),"Game Over is missing a binding.");
            Require(!Need<TMP_Text>(screen,"GameOver Text").enabled && !Need<TMP_Text>(restart.transform,"Text (TMP)").enabled &&
                !Need<TMP_Text>(quit.transform,"Text (TMP)").enabled && restart.navigation.selectOnDown==quit &&
                quit.navigation.selectOnUp==restart && Need<Image>(restart.transform,"Caption").sprite==Art("Restart") &&
                Link<Image>(overlay,"quitCaption").sprite==Art("Quit"),"Game Over buttons or labels failed verification.");
            using(var data=new SerializedObject(overlay))
            {
                var refs=data.FindProperty("hud");
                Require(refs.arraySize==hud.Length,"Unexpected number of HUD references.");
                for(int i=0;i<hud.Length;i++)
                    Require(refs.GetArrayElementAtIndex(i).objectReferenceValue==hud[i],"Missing HUD link to "+hud[i].name);
            }
        }
    }
}
