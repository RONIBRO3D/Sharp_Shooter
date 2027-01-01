using System;
using System.IO;
using Unity.AI.Navigation;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static SharpShooter.Finish.Editor.FinishUI;

namespace SharpShooter.Finish.Editor
{
    internal static class FinishInstaller
    {
        const string Menu="Tools/Sharp Shooter/";
        const string Title="Sharp Shooter • Graphics and Game Over";
        const string MenuPath="Assets/Scenes/MainMenu.unity";
        const string LevelPath="Assets/Scenes/MainLevel.unity";
        const ImportAssetOptions Sync=ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate;

        [MenuItem(Menu+"Install Graphics and Game Over",false,500)]
        static void Install() => Run(true);
        [MenuItem(Menu+"Verify Graphics and Game Over",false,501)]
        static void Verify() => Run(false);

        const string NavRepair = "Restore MainLevel NavMesh";
        const string OriginalLevelId = "3f213962e9853174e8f2488505ec9ee9";
        const string OriginalBakeId = "206d2220dae8a374195f099796566089";

        static NavMeshSurface LevelSurface(Scene level)
        {
            var surface=One<NavMeshSurface>(level);
            Require(surface.enabled && surface.gameObject.activeInHierarchy,
                "Enable the existing Nav Mesh Surface and its parents in MainLevel first.");
            return surface;
        }

        static string BakePath(Scene level)
        {
            var surface=LevelSurface(level);
            Require(surface.navMeshData,
                "MainLevel has no NavMesh Data. Open MainLevel and use Tools > Sharp Shooter > "+NavRepair+".");
            string path=AssetDatabase.GetAssetPath(surface.navMeshData);
            Require(!string.IsNullOrEmpty(path),"The NavMesh needs a saved data asset.");
            return path;
        }

        // A missing field in the Inspector is read-only. Only reconnect the known
        // bake on the correct scene. Never clear, rebake or replace an existing map.
        [MenuItem(Menu+NavRepair,false,502)]
        static void RestoreNavMesh()
        {
            try
            {
                Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                    !EditorApplication.isUpdating && PrefabStageUtility.GetCurrentPrefabStage()==null,
                    "Exit Play Mode and Prefab Mode and wait for Unity to finish importing.");
                var level=SceneManager.GetActiveScene();
                Require(level.IsValid() && level.isLoaded && level.path==LevelPath &&
                    AssetDatabase.AssetPathToGUID(level.path)==OriginalLevelId,
                    "Open the original Assets/Scenes/MainLevel.unity and make it active.");
                var surface=LevelSurface(level);
                if (surface.navMeshData)
                {
                    Selection.activeGameObject=surface.gameObject;
                    EditorUtility.DisplayDialog(NavRepair,"A NavMesh is already assigned. No changes made.","OK");
                    return;
                }
                Require(surface.agentTypeID==0 && surface.name=="Nav Mesh Surface",
                    "The original Robot surface settings have changed. Check the agent type and surface first.");
                string path=AssetDatabase.GUIDToAssetPath(OriginalBakeId);
                var bake=string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
                Require(bake,"The original bake is missing. Restore the MainLevel NavMesh asset and its .meta from Git, or bake this surface in MainLevel.");
                foreach (var other in NavMeshSurface.activeSurfaces)
                    Require(!other || other==surface || other.navMeshData!=bake,
                        "Another open scene is using this NavMesh. Close that scene and try again.");

                Undo.RecordObject(surface,NavRepair);
                surface.navMeshData=bake;
                surface.AddData();
                Dirty(surface);
                EditorSceneManager.MarkSceneDirty(level);
                Require(surface.navMeshData==bake,"Unity did not retain the bake. Check for a second open level.");
                Selection.activeGameObject=surface.gameObject;
                EditorUtility.DisplayDialog(NavRepair,
                    "Reconnected the existing bake. Save MainLevel with Ctrl+S, then test the robots in Play Mode.\n\n"+path,"OK");
            }
            catch (Exception e)
            {
                Debug.LogWarning(NavRepair+" — "+e.Message);
                EditorUtility.DisplayDialog(NavRepair,e.Message,"OK");
            }
        }

        // Build in temporary copies. Reopen them and validate the serialized references
        // before replacing either scene. The real scene GUIDs and prefab assets never move.
        sealed class Target
        {
            internal readonly string path;
            readonly string staged;
            internal string backup;
            internal bool changed,wasOpen,written;
            Scene opened;
            internal Target(string scenePath,string token)
            {
                path=scenePath;
                staged=Root+"/Editor/Stage_"+token+"_"+Path.GetFileName(path);
            }
            internal void CheckClean()
            {
                Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(path),"Missing "+path);
                var source=SceneManager.GetSceneByPath(path);
                Require(!source.IsValid() || (source.isLoaded && !source.isDirty),
                    "Save your changes to "+path+" and make sure it is loaded or closed, then try again.");
                wasOpen=source.IsValid() && source.isLoaded;
            }
            string expectedBake;
            internal void Stage()
            {
                if (path!=LevelPath) { StageCopy(); return; }

                // AI Navigation 2.0.x unshares the bake when two non-prefab surfaces
                // point to it at once. Never open the stage alongside the source.
                Scene active=SceneManager.GetActiveScene();
                bool levelWasActive=active.path==path;
                Scene placeholder=default;
                try
                {
                    var original=SceneManager.GetSceneByPath(path);
                    if (!wasOpen) original=opened=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                    Require(original.IsValid() && original.isLoaded,"Cannot open MainLevel.");
                    expectedBake=BakePath(original);
                    var existing=new LevelBuilder(original);
                    if (existing.Installed) { existing.Verify(); return; }
                    if (wasOpen)
                    {
                        if (LoadedCount()==1)
                            placeholder=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                        CloseSource();
                    }
                    else CloseTemporary();
                    StageCopy();
                }
                finally
                {
                    CloseTemporary();
                    Reopen();
                    if (levelWasActive) active=SceneManager.GetSceneByPath(path);
                    if (active.IsValid() && active.isLoaded && active!=SceneManager.GetActiveScene())
                        SceneManager.SetActiveScene(active);
                    if (placeholder.IsValid() && LoadedCount()>1) EditorSceneManager.CloseScene(placeholder,true);
                }
            }
            void StageCopy()
            {
                Require(AssetDatabase.CopyAsset(path,staged),"Cannot make a temporary copy of "+path);
                Inspect(staged,true);
                if (changed) Inspect(staged,false);
            }
            internal void Inspect(string scenePath,bool build)
            {
                var active=SceneManager.GetActiveScene();
                var scene=SceneManager.GetSceneByPath(scenePath);
                if (!scene.IsValid() || !scene.isLoaded)
                    scene=opened=EditorSceneManager.OpenScene(scenePath,OpenSceneMode.Additive);
                Require(scene.IsValid() && scene.isLoaded,"Failed to open "+scenePath);
                try
                {
                    if (build) Require(SceneManager.SetActiveScene(scene),"Cannot edit the temporary scene.");
                    bool modified=false;
                    if (path==MenuPath)
                    {
                        var menu=new MenuBuilder(scene);
                        if (build && !menu.Installed) { menu.Build(); modified=true; }
                        new MenuBuilder(scene).Verify();
                    }
                    else
                    {
                        string currentBake=BakePath(scene);
                        Require(expectedBake==null || currentBake==expectedBake,
                            "MainLevel changed its NavMesh reference during installation.");
                        var level=new LevelBuilder(scene);
                        if (build && !level.Installed) { level.Build(); modified=true; }
                        new LevelBuilder(scene).Verify();
                    }
                    if (modified)
                    {
                        EditorSceneManager.MarkSceneDirty(scene);
                        Require(EditorSceneManager.SaveScene(scene),"Unable to save "+scenePath);
                        changed=true;
                    }
                }
                finally
                {
                    if (active.IsValid() && active.isLoaded && SceneManager.GetActiveScene()!=active)
                        SceneManager.SetActiveScene(active);
                    CloseTemporary();
                }
            }
            void CloseTemporary()
            {
                if (opened.IsValid() && opened.isLoaded)
                    Require(EditorSceneManager.CloseScene(opened,true),"Could not close "+opened.path);
                opened=default;
            }
            internal void Cleanup()
            {
                CloseTemporary();
                if (File.Exists(staged) && !AssetDatabase.DeleteAsset(staged))
                    Debug.LogWarning("Temporary scene could not be removed. Remove "+staged+" after closing it.");
            }
            internal void Backup(string folder)
            {
                backup=Path.Combine(folder,Path.GetFileName(path));
                File.Copy(path,backup,false);
            }
            internal void CloseSource()
            {
                var current=SceneManager.GetSceneByPath(path);
                if (current.IsValid() && current.isLoaded)
                    Require(!current.isDirty && EditorSceneManager.CloseScene(current,true),"Could not close "+path);
            }
            internal void Write()
            {
                if (!changed) return;
                written=true;
                File.Copy(staged,path,true);
                AssetDatabase.ImportAsset(path,Sync);
            }
            internal void UndoWrite()
            {
                if (!written) return;
                File.Copy(backup,path,true);
                AssetDatabase.ImportAsset(path,Sync);
            }
            internal void Reopen()
            {
                var current=SceneManager.GetSceneByPath(path);
                if (wasOpen && (!current.IsValid() || !current.isLoaded))
                    EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            }
        }

        static int LoadedCount()
        {
            int count=0;
            for(int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isLoaded) count++;
            return count;
        }
        static void Apply(Target[] targets,string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (var t in targets)
            {
                t.CheckClean();
                Require(!t.changed || (AssetDatabase.IsOpenForEdit(t.path) &&
                    (File.GetAttributes(t.path) & FileAttributes.ReadOnly)==0),"Scene is read-only. Check out "+t.path+" and retry.");
                t.Backup(folder);
            }
            var active=SceneManager.GetActiveScene();
            string activePath=active.path;
            Scene placeholder=default;
            try
            {
                int closing=0;
                foreach (var t in targets) if (t.wasOpen && t.changed) closing++;
                if (closing>0 && closing>=LoadedCount())
                    placeholder=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                foreach (var t in targets) if (t.changed) t.CloseSource();
                foreach (var t in targets) t.Write();
                foreach (var t in targets) if (t.changed) t.Inspect(t.path,false);
            }
            catch
            {
                foreach (var t in targets)
                {
                    try { t.UndoWrite(); }
                    catch (Exception problem) { Debug.LogError("Restore "+t.path+" from "+t.backup+" manually. "+problem); }
                }
                throw;
            }
            finally
            {
                foreach (var t in targets) t.Reopen();
                if ((!active.IsValid() || !active.isLoaded) && !string.IsNullOrEmpty(activePath)) active=SceneManager.GetSceneByPath(activePath);
                if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
                if (placeholder.IsValid() && LoadedCount()>1) EditorSceneManager.CloseScene(placeholder,true);
            }
        }

        static void CheckProfiles()
        {
            for(int preset=0;preset<3;preset++)
                for(int cap=0;cap<GraphicsProfile.Caps.Length;cap++)
                {
                    var profile=GraphicsProfile.Make(preset,cap);
                    var decoded=JsonUtility.FromJson<GraphicsProfile>(JsonUtility.ToJson(profile));
                    Require(decoded.Valid && decoded.Same(profile) && decoded.PresetIndex==preset,
                        "Could not round-trip a graphics preset.");
                    decoded.Set(GraphicsProfile.Method,GraphicsProfile.MSAA);
                    decoded.Set(GraphicsProfile.Detail,2);
                    decoded.FitDevice(4);
                    Require(decoded.detail==1 && decoded.Valid,"Failed MSAA sample test.");
                    decoded.FitDevice(1);
                    Require(decoded.method==GraphicsProfile.FXAA && decoded.detail==0 && decoded.Valid,"Failed AA fallback test.");
                    decoded.Set(GraphicsProfile.Scale,65);
                    Require(decoded.PresetIndex==-1 && decoded.frameIndex==cap,"Invalid Custom preset.");
                }
        }

        static void Run(bool install)
        {
            string token=Guid.NewGuid().ToString("N").Substring(0,12);
            var targets=new[]{new Target(MenuPath,token),new Target(LevelPath,token)};
            string folder=null;
            try
            {
                Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                    !EditorApplication.isUpdating && PrefabStageUtility.GetCurrentPrefabStage()==null,
                    "Exit Play Mode and Prefab Mode and wait for compilation to finish.");
                foreach (var t in targets) t.CheckClean();
                CheckProfiles();
                foreach(var name in new[]{"Bar","GraphicsCube","Previous","Next","SettingsShade","DeathShade","Shield","GameOver","Restart","Quit","MainMenu"})
                    Art(name);
                for(int i=0;i<targets.Length;i++)
                {
                    var t=targets[i];
                    EditorUtility.DisplayProgressBar(Title,"Checking "+t.path,.1f+i*.32f);
                    if (install) t.Stage();
                    else t.Inspect(t.path,false);
                }
                bool changed=targets[0].changed || targets[1].changed;
                if (changed)
                {
                    EditorUtility.DisplayProgressBar(Title,"Saving backups and checking both scenes again",.82f);
                    folder=Path.Combine("UserSettings","SharpShooterBackups",DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+token.Substring(0,6));
                    Apply(targets,folder);
                }
                string result=changed ? "Installed and verified. Scene backups are in\n"+folder :
                    "Both scenes passed verification. No scene files changed.";
                Debug.Log(Title+"\n"+result);
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog(Title,result+"\n\nOpen MainMenu and try Settings → Graphics.","OK");
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.ClearProgressBar();
                string info=folder!=null && Directory.Exists(folder) ? "\nBackup folder\n"+folder : "";
                EditorUtility.DisplayDialog(Title,"Check stopped. "+ex.Message+info+"\nSee the Console for details.","OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                foreach(var t in targets)
                    try { t.Cleanup(); } catch (Exception ex) { Debug.LogException(ex); }
            }
        }
    }
}
