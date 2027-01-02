using System;
using System.Linq;
using SharpShooter.Finish;
using SharpShooter.Gameplay;
using SharpShooter.UI;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace SharpShooter.RunMenus.Editor
{
    internal static class RunWiring
    {
        internal static void Require(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException(error);
        }

        static T[] All<T>(Scene s) where T : Component =>
            s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

        static T Single<T>(Scene s) where T : Component
        {
            var components = All<T>(s);
            Require(components.Length == 1, s.name + " needs one " + typeof(T).Name + ". Found " + components.Length + ".");
            return components[0];
        }

        static T Need<T>(Transform parent, string path) where T : Component
        {
            var t = path == "" ? parent : parent.Find(path);
            var component = t ? t.GetComponent<T>() : null;
            Require(component, "Missing " + typeof(T).Name + " on " + parent.name + "/" + path);
            return component;
        }

        static T Read<T>(Object target, string field) where T : Object
        {
            using var data = new SerializedObject(target);
            var item = data.FindProperty(field)?.objectReferenceValue as T;
            Require(item, "Restore " + target.name + " → " + field + " before installing.");
            return item;
        }

        static void Set(Object target, string field, Object value)
        {
            using var data = new SerializedObject(target);
            data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        static void SetArray(Object target, string field, Object[] values)
        {
            using var data = new SerializedObject(target);
            var array = data.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; ++i)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static void VerifyEvent(Button b, Object target, string method)
        {
            var action = b.onClick;
            Require(Enumerable.Range(0, action.GetPersistentEventCount()).Any(i =>
                action.GetPersistentTarget(i) == target && action.GetPersistentMethodName(i) == method &&
                action.GetPersistentListenerState(i) != UnityEngine.Events.UnityEventCallState.Off),
                b.name + " must still call " + method + ".");
        }

        static void CheckUI(Scene scene)
        {
            var input = Single<EventSystem>(scene);
            var module = Need<InputSystemUIInputModule>(input.transform, "");
            Require(input.isActiveAndEnabled && module.isActiveAndEnabled && input.sendNavigationEvents &&
                module.move && module.submit && module.cancel && module.leftClick && module.point,
                scene.name + " needs its enabled UI input module and navigation actions.");
            Single<AudioListener>(scene);
        }

        static void CheckSettings(Transform host, Transform panel)
        {
            Need<SettingsShortcuts>(panel,"");
            Need<SettingsTabGroup>(panel,"");
            Need<SettingsFooter>(panel,"Settings Footer");
            Need<Button>(panel,"Settings Tabs/Display Tab");
            Need<Button>(panel,"Back Button");
            Need<SettingsPrompt>(host,"Settings Prompt");
            Need<ControllerMappingDialog>(host,"Controller Mapping Dialog");
            Need<KeyBindingDialog>(host,"Key Binding Dialog");
            Need<GraphicsPicker>(host,"Graphics Picker");
            foreach (var page in new[]{"Display","Graphics","Audio","Mouse & Keys","Controller"})
                Need<RectTransform>(panel,"Settings Pages/" + page + " Page");
        }

        const string Owner = "Run Menus";
        const string Voice = "Menu Music";
        internal static bool Inspect(Scene title, Scene level, RunMusic asset, bool installed)
        {
            CheckUI(title);
            CheckUI(level);
            var ui = Single<MainMenuUI>(title);
            var main = ui.transform;
            var navigation = Need<SettingsNavigation>(main, "");
            var home = Need<RectTransform>(main,"Menu Content");
            Require(Need<TMP_Text>(home, "Game Title").font, "Game Title needs its TMP font.");
            VerifyEvent(Need<Button>(home,"Play Button"),ui,nameof(MainMenuUI.PlayGame));
            VerifyEvent(Need<Button>(home,"Settings Button"),navigation,nameof(SettingsNavigation.OpenSettings));
            VerifyEvent(Need<Button>(main,"Settings Panel/Back Button"),navigation,nameof(SettingsNavigation.CloseSettings));
            CheckSettings(main,main.Find("Settings Panel"));
            var manager = Single<GameManager>(level);
            var bgm = Read<AudioSource>(manager,"backgroundMusic");
            var cue = Read<AudioSource>(manager,"gameAudioSource");
            Require(bgm != cue && bgm.clip && bgm.enabled && bgm.gameObject.activeInHierarchy &&
                bgm.playOnAwake && bgm.loop && !cue.loop && cue.enabled,
                "GameManager needs its original looping BGM and separate one-shot source.");
            Read<AudioClip>(manager,"victorySound");
            Read<AudioClip>(manager,"gameOverSound");
            Require(!asset || !asset.MenuMusic || asset.MenuMusic != bgm.clip,
                "Menu Music must be empty or use a different clip from gameplay.");
            Require(Read<AudioSource>(Single<GameplayAudioSettings>(level),"backgroundMusic") == bgm,
                "Gameplay Audio Settings must point to GameManager's BGM.");
            var win = Read<GameObject>(manager,"YouWinText");
            Need<TMP_Text>(win.transform,"");
            var show = Read<GameOverPresentation>(manager,"gameOverPresentation");
            var loss = Single<DefeatOverlay>(level).transform;
            Require(Read<GameObject>(show,"gameOverContainer") == loss.gameObject &&
                Need<Image>(loss,"").sprite && Need<Image>(loss,"Restart Button/Caption").sprite &&
                Need<Image>(loss,"Quit Button/Caption").sprite, "Restore the original Game Over overlay.");
            Read<Object>(show,"gameOverCamera");
            Read<Transform>(show,"weaponCamera");
            var hud = loss.parent;
            Need<Canvas>(hud,"");
            Need<GraphicRaycaster>(hud,"");
            Require(hud == win.transform.parent, "Victory and Game Over must share the HUD.");
            VerifyEvent(Need<Button>(loss,"Restart Button"),manager,nameof(GameManager.RestartLevelButton));
            var input = Single<PlayerInput>(level);
            Require(input.actions && input.actions.FindActionMap(input.defaultActionMap) != null &&
                !input.uiInputModule, "Expected the separate Starter Assets gameplay map and HUD input module.");
            Require(Read<GameManager>(Need<PlayerGameplayController>(input.transform,""),"gameManager") == manager,
                "Player gameplay owner changed.");
            Need<FirstPersonController>(input.transform,"");
            Need<StarterAssetsInputs>(input.transform,"");
            Single<ActiveWeapon>(level);
            Single<ArenaGraphics>(level);

            var count = All<MenuPlayback>(title).Length + All<MenuPlayback>(level).Length + All<RunMenus>(level).Length;
            if (count == 0 && !installed)
            {
                Require(!hud.Find(Owner) && !main.Find(Voice) && !manager.transform.Find(Voice),
                    "A reserved menu object already exists. Check the scene before installing.");
                return false;
            }
            Require(asset && count == 3, "Installation is incomplete. Restore both scene backups before reinstalling.");
            foreach (var s in new[]{title,level})
            {
                var voice = Single<MenuPlayback>(s);
                Require(voice.Tracks == asset && voice.MenuSource && voice.MenuSource.gameObject == voice.gameObject &&
                    voice.MenuSource != bgm && voice.GetComponents<AudioSource>().Length == 1 &&
                    !voice.MenuSource.playOnAwake && voice.enabled && voice.gameObject.activeInHierarchy,
                    "Check the Menu Music links in " + s.name + ".");
                Read<Button>(voice,"apply");
                if (s==title) Require(Read<Button>(voice,"play")==Need<Button>(home,"Play Button"),"Wrong Play link.");
                else Require(Read<AudioSource>(voice,"gameplay")==bgm &&
                    Read<GameplayAudioSettings>(voice,"audioSettings")==Single<GameplayAudioSettings>(level),"Wrong BGM link.");
            }
            var owner = Single<RunMenus>(level);
            Require(owner.enabled && owner.transform.parent == hud && owner.name==Owner, "Check the Run Menus owner.");
            Require(Read<GameManager>(owner,"manager")==manager && Read<PlayerInput>(owner,"player")==input &&
                Read<MenuPlayback>(owner,"music")==Single<MenuPlayback>(level), "Incorrect run bindings.");
            var host = Read<RectTransform>(owner,"localSettings");
            var panel = Need<RectTransform>(host,"Settings View/Settings Panel");
            CheckSettings(host,panel);
            VerifyEvent(Need<Button>(panel,"Back Button"),owner,nameof(RunMenus.CloseSettings));
            Require(!Read<GameObject>(owner,"settings").activeSelf && !Read<RectTransform>(owner,"pause").gameObject.activeSelf &&
                !Read<RectTransform>(owner,"victory").gameObject.activeSelf, "Run menus must start hidden.");
            CheckLinks(owner);
            return true;
        }

        static void CheckLinks(RunMenus owner)
        {
            using var data = new SerializedObject(owner);
            foreach (string field in new[]{"input","motor","weapon","oldWin","firstSetting","back","prompt","promptMessage"})
                Read<Object>(owner,field);
            foreach (var a in new[]{"pauseItems","victoryItems","hud"})
            {
                var list = data.FindProperty(a);
                int count = a=="pauseItems" ? 4 : a=="victoryItems" ? 3 : 6;
                Require(list.arraySize == count,"Unexpected number of " + a + ".");
                for (int i=0;i<count;i++) Require(list.GetArrayElementAtIndex(i).objectReferenceValue,"Missing "+a+" item.");
            }
            var scene = owner.gameObject.scene;
            foreach (var c in owner.GetComponentsInChildren<Component>(true))
            {
                Require(c,"Missing script below Run Menus.");
                using var so = new SerializedObject(c);
                var it = so.GetIterator();
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var obj = it.objectReferenceValue;
                    Require(obj || it.objectReferenceInstanceIDValue == 0, "Broken reference on "+c.name+" → "+it.propertyPath);
                    if (!obj || EditorUtility.IsPersistent(obj)) continue;
                    GameObject target = obj is Component component ? component.gameObject : obj as GameObject;
                    Require(!target || target.scene == scene,"External scene link on "+c.name+" → "+it.propertyPath);
                }
            }
        }

        static MenuPlayback AddMusic(Transform parent, RunMusic tracks, Button play,
                                     AudioSource bgm, GameplayAudioSettings audio)
        {
            var go = new GameObject(Voice);
            go.transform.SetParent(parent,false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            var controller = go.AddComponent<MenuPlayback>();
            controller.Configure(tracks,source,play,bgm,audio);
            return controller;
        }

        internal static void Build(Scene title, Scene level, RunMusic tracks)
        {
            var main = Single<MainMenuUI>(title).transform;
            var loss = (RectTransform)Single<DefeatOverlay>(level).transform;
            var manager = Single<GameManager>(level);
            var player = Single<PlayerInput>(level);
            var hud = loss.parent;
            var root = OverlayLayout.Box(hud,Owner,0,0,1920,1080);
            OverlayLayout.Stretch(root);
            var owner = root.gameObject.AddComponent<RunMenus>();
            var layout = new OverlayLayout(root,(RectTransform)main.Find("Menu Content"),loss);
            var pause = layout.Pause();
            var victory = layout.Victory();
            var voice = AddMusic(manager.transform,tracks,null,Read<AudioSource>(manager,"backgroundMusic"),
                                 Single<GameplayAudioSettings>(level));
            Set(owner,"manager",manager);
            Set(owner,"music",voice);
            Set(owner,"player",player);
            Set(owner,"input",player.GetComponent<StarterAssetsInputs>());
            Set(owner,"motor",player.GetComponent<FirstPersonController>());
            Set(owner,"weapon",Single<ActiveWeapon>(level));
            Set(owner,"oldWin",Read<GameObject>(manager,"YouWinText").GetComponent<TMP_Text>());
            Set(owner,"pause",pause);
            Set(owner,"victory",victory);
            SetArray(owner,"pauseItems",pause.GetComponentsInChildren<Button>(true));
            SetArray(owner,"victoryItems",victory.GetComponentsInChildren<Button>(true));
            var fields=new[]{"Crosshair","Hit Marker","Zoom Vignette","Ammo Container","Shield Container","Enemies Left Text"};
            SetArray(owner,"hud",fields.Select(n=>Need<RectTransform>(hud,n).gameObject).ToArray());
            CopySettings(main,level,owner,loss.GetComponent<Image>().sprite);
            var titleVoice=AddMusic(main,tracks,Need<Button>(main,"Menu Content/Play Button"),null,null);
            Set(titleVoice,"apply",Need<Button>(main,"Settings Panel/Settings Footer/Apply Button"));
            Set(voice,"apply",Need<Button>(root,"Run Settings/Settings View/Settings Panel/Settings Footer/Apply Button"));
        }

        // Copy all five pages and their sibling dialogs together, so Unity
        // remaps even the inactive buttons and binding-dialog references.
        static void CopySettings(Transform main, Scene level, RunMenus owner, Sprite shade)
        {
            var host = OverlayLayout.Box(owner.transform,"Run Settings",0,0,1920,1080);
            var view = OverlayLayout.Box(host,"Settings View",0,0,1920,1080);
            OverlayLayout.Stretch(view);
            var backdrop = OverlayLayout.Box(view,"Shade",0,0,1920,1080);
            OverlayLayout.Stretch(backdrop);
            var image = backdrop.gameObject.AddComponent<Image>();
            image.sprite=shade;
            image.raycastTarget=true;
            var graphics=Single<ArenaGraphics>(level);
            var copy=Object.Instantiate(main.gameObject,host,false);
            try
            {
                var t=copy.transform;
                var panel=Need<RectTransform>(t,"Settings Panel");
                var focus=Read<Selectable>(Need<SettingsNavigation>(t,""),"firstSettingsControl");
                var back=Need<Button>(panel,"Back Button");
                back.onClick=new Button.ButtonClickedEvent();
                UnityEventTools.AddPersistentListener(back.onClick,owner.CloseSettings);
                Set(panel.GetComponentInChildren<GraphicsPage>(true),"output",graphics);
                panel.SetParent(view,false);
                panel.gameObject.SetActive(true);
                foreach(string n in new[]{"Settings Prompt","Key Binding Dialog","Controller Mapping Dialog","Graphics Picker"})
                {
                    var dialog=Need<RectTransform>(t,n);
                    dialog.SetParent(host,false);
                    dialog.gameObject.SetActive(false);
                }
                var prompt=Need<SettingsPrompt>(host,"Settings Prompt");
                Set(owner,"localSettings",host);
                Set(owner,"settings",view.gameObject);
                Set(owner,"firstSetting",focus);
                Set(owner,"back",back);
                Set(owner,"prompt",prompt);
                Set(owner,"promptMessage",Read<TMP_Text>(prompt,"message"));
                view.gameObject.SetActive(false);
            }
            finally { Object.DestroyImmediate(copy); }
        }
    }
}
