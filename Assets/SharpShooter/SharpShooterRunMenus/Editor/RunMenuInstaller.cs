using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static SharpShooter.RunMenus.Editor.RunWiring;

namespace SharpShooter.RunMenus.Editor
{
    public static class RunMenuInstaller
    {
        const string Title = "Sharp Shooter • Run Menus";
        const string Menu = "Assets/Scenes/MainMenu.unity";
        const string Level = "Assets/Scenes/MainLevel.unity";
        public const string MusicPath = "Assets/SharpShooter/Menu Music.asset";

        [MenuItem("Tools/Sharp Shooter/Install Pause, Victory and Music",false,530)]
        static void Install() => Report(true);

        [MenuItem("Tools/Sharp Shooter/Verify Pause, Victory and Music",false,531)]
        static void Verify() => Report(false);

        static void Report(bool install)
        {
            try
            {
                var message = Run(install);
                Debug.Log(Title + "\n" + message);
                var music = AssetDatabase.LoadAssetAtPath<RunMusic>(MusicPath);
                Selection.activeObject = music;
                EditorGUIUtility.PingObject(music);
                EditorUtility.DisplayDialog(Title,message,"OK");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title,e.Message + "\nDetails in the Console.","OK");
            }
        }

        static (Scene title, Scene level) Open()
        {
            var title = EditorSceneManager.OpenScene(Menu, OpenSceneMode.Single);
            var level = EditorSceneManager.OpenScene(Level, OpenSceneMode.Additive);
            Require(title.isLoaded && level.isLoaded,"Open MainMenu and MainLevel and resolve any load errors.");
            return (title, level);
        }

        static string Backup()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SharpShooter", "SceneBackups", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff"));
            Directory.CreateDirectory(dir);
            foreach (string file in new[]{Menu,Level,Menu+".meta",Level+".meta"})
                File.Copy(file,Path.Combine(dir,Path.GetFileName(file)),false);
            return dir;
        }

        static void Restore(string folder)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            foreach (var scene in new[]{Menu,Level})
            {
                File.Copy(Path.Combine(folder,Path.GetFileName(scene)),scene,true);
                AssetDatabase.ImportAsset(scene, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }
        }

        // Preflight both scenes before any save. Verify a fresh deserialization
        // and roll both files back together even if only one save succeeded.
        public static string Run(bool install)
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling &&
                    PrefabStageUtility.GetCurrentPrefabStage()==null, "Exit Play or Prefab Mode and wait for compilation.");
            var setup=EditorSceneManager.GetSceneManagerSetup();
            for (int i=0;i<SceneManager.sceneCount;i++)
            {
                var s=SceneManager.GetSceneAt(i);
                Require(!s.isDirty && (!string.IsNullOrEmpty(s.path) || s.rootCount==0),
                    "Save the open scenes before running this tool.");
            }
            foreach(var path in new[]{Menu,Level})
            {
                Require(File.Exists(path) && File.Exists(path+".meta") &&
                        EditorBuildSettings.scenes.Any(s=>s.enabled && s.path==path),
                        "Enable the existing "+path+" in Build Profiles.");
                Require(!install || (!new FileInfo(path).IsReadOnly && AssetDatabase.IsOpenForEdit(path)),
                        path+" is read-only.");
            }
            bool writing=false, created=false;
            string backup=null;
            try
            {
                var scenes=Open();
                var tracks=AssetDatabase.LoadAssetAtPath<RunMusic>(MusicPath);
                Require(tracks || (!File.Exists(MusicPath) && !File.Exists(MusicPath+".meta")),
                        "Another asset occupies "+MusicPath+". Resolve this before installing.");
                bool existing=Inspect(scenes.title,scenes.level,tracks,!install);
                if (!existing)
                {
                    backup=Backup();
                    if (!tracks)
                    {
                        tracks=ScriptableObject.CreateInstance<RunMusic>();
                        AssetDatabase.CreateAsset(tracks,MusicPath);
                        Require(AssetDatabase.Contains(tracks),"Could not create "+MusicPath);
                        created=true;
                        AssetDatabase.SaveAssetIfDirty(tracks);
                    }
                    SceneManager.SetActiveScene(scenes.level);
                    Build(scenes.title,scenes.level,tracks);
                    Inspect(scenes.title,scenes.level,tracks,true);
                    EditorSceneManager.MarkSceneDirty(scenes.title);
                    EditorSceneManager.MarkSceneDirty(scenes.level);
                    writing=true;
                    Require(EditorSceneManager.SaveScene(scenes.title) && EditorSceneManager.SaveScene(scenes.level),
                            "Unity could not save both scenes.");
                    scenes=Open();
                    Inspect(scenes.title,scenes.level,tracks,true);
                }
                return (existing ? "Verified. Both scenes are already wired. No changes." :
                    "Installed and verified. Scene backup:\n"+backup) +
                    "\n\n"+MusicPath+"\n"+(tracks.MenuMusic ? "Menu Music: "+tracks.MenuMusic.name :
                    "Menu Music is empty. Assign an authorized clip in the Inspector. Title and pause stay silent until assigned.");
            }
            catch (Exception failure)
            {
                try
                {
                    if (writing) Restore(backup);
                    if (created) AssetDatabase.DeleteAsset(MusicPath);
                }
                catch (Exception recovery)
                {
                    throw new InvalidOperationException("Restore both scenes from "+backup+
                        "\n"+failure.Message+"\n"+recovery.Message,failure);
                }
                throw new InvalidOperationException(failure.Message+
                    (writing ? "\nRestored both scenes from "+backup : "\nNo scenes were saved."),failure);
            }
            finally
            {
                if (setup.Length>0 && setup.All(s=>!string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            }
        }
    }
}
