using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SharpShooter.Arena.Editor
{
    public sealed class ArenaWorkshop : EditorWindow
    {
        private enum Check { None, Ready, Done, Problem }
        private Check state;
        private string report = "";
        private string backup;
        private Vector2 scroll;
        private readonly List<Action> restore = new List<Action>();
        private string experiment;
        private string error;

        [MenuItem("Tools/Sharp Shooter/Arena Workshop")]
        private static void Open()
        {
            var window = GetWindow<ArenaWorkshop>("Arena Workshop");
            window.minSize = new Vector2(350, 380);
            window.Show();
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlay;
            EditorApplication.pauseStateChanged += OnPause;
            Undo.undoRedoPerformed += ResetCheck;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlay;
            EditorApplication.pauseStateChanged -= OnPause;
            Undo.undoRedoPerformed -= ResetCheck;
            Restore();
        }

        private void OnPlay(PlayModeStateChange mode)
        {
            if (mode == PlayModeStateChange.ExitingPlayMode) Restore();
            ResetCheck();
        }

        private void OnPause(PauseState pause)
        {
            if (pause == PauseState.Unpaused) Restore();
            Repaint();
        }

        private void ResetCheck()
        {
            state = Check.None;
            report = "";
            Repaint();
        }

        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("SHARP SHOOTER    /    ARENA", EditorStyles.boldLabel);
            EditorGUILayout.Space(6);
            if (EditorApplication.isPlayingOrWillChangePlaymode) DrawExperiments();
            else DrawTransfer();
            EditorGUILayout.EndScrollView();
        }

        private void DrawTransfer()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ArenaTransfer.ScenePath || SceneManager.sceneCount != 1)
            {
                ResetIfNeeded();
                EditorGUILayout.HelpBox("Open Assets/Scenes/MainLevel.unity by itself in the Project window. Leave BridgePreview closed.", MessageType.Info);
                if (GUILayout.Button("Show MainLevel in Project", GUILayout.Height(28)))
                    EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(ArenaTransfer.ScenePath));
                return;
            }

            EditorGUILayout.LabelField("01    Check MainLevel", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Reads the material slots and lights without changing the scene.", EditorStyles.wordWrappedLabel);
            if (GUILayout.Button("Check scene", GUILayout.Height(30))) Run(false);
            if (state != Check.None)
                EditorGUILayout.HelpBox(report, state == Check.Problem ? MessageType.Error : MessageType.Info);
            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("02    Transfer the bridge look", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Creates a backup first. The transfer stays unsaved for review. Use Edit > Undo to roll it back.", EditorStyles.wordWrappedLabel);
            if (scene.isDirty && state != Check.Done)
                EditorGUILayout.HelpBox("Save your latest scene edits before applying.", MessageType.Warning);

            using (new EditorGUI.DisabledScope(state != Check.Ready || scene.isDirty))
            {
                if (GUILayout.Button("Apply arena look", GUILayout.Height(32))) Run(true);
            }
            if (state == Check.Done)
            {
                Color old = GUI.contentColor;
                GUI.contentColor = EditorGUIUtility.isProSkin ? new Color(0.50f, 1f, 0.78f) : new Color(0.02f, 0.45f, 0.22f);
                EditorGUILayout.LabelField(scene.isDirty ? "Verified. Review the scene, then press Ctrl+S." : "Verified. MainLevel is saved.", EditorStyles.boldLabel);
                GUI.contentColor = old;
            }
            if (!string.IsNullOrEmpty(backup) && File.Exists(backup) && GUILayout.Button("Show last backup"))
                EditorUtility.RevealInFinder(backup);

            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("03    Inspect a mesh or light group", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Bridge")) Select(1978830180UL);
                if (GUILayout.Button("Pillar")) Select(2143063265UL);
                if (GUILayout.Button("Stairs")) Select(622249847UL);
                if (GUILayout.Button("Spots")) Select(567726100UL);
            }
            EditorGUILayout.HelpBox("After saving, press Play and walk to the bridge. Use the Unity Pause button to unlock live comparisons here.", MessageType.Info);
        }

        private void ResetIfNeeded()
        {
            if (state != Check.None) ResetCheck();
        }

        private void Select(ulong id)
        {
            try
            {
                Selection.activeGameObject = ArenaTransfer.Locate(id);
                EditorGUIUtility.PingObject(Selection.activeGameObject);
            }
            catch (Exception ex) { Problem(ex); }
        }

        private void Run(bool apply)
        {
            try
            {
                if (apply) backup = ArenaTransfer.Apply() ?? backup;
                var plan = ArenaTransfer.Inspect();
                report = plan.Report;
                state = plan.Complete ? Check.Done : Check.Ready;
            }
            catch (Exception ex) { Problem(ex); }
        }

        private void Problem(Exception ex)
        {
            report = ex.Message;
            state = Check.Problem;
            Debug.LogException(ex);
        }

        // These exercises operate only on the paused Play Mode scene, never the stored material assets.
        private void DrawExperiments()
        {
            EditorGUILayout.LabelField("Live comparison", EditorStyles.boldLabel);
            if (!EditorApplication.isPlaying || !EditorApplication.isPaused ||
                SceneManager.GetActiveScene().path != ArenaTransfer.ScenePath)
            {
                EditorGUILayout.HelpBox("Play MainLevel, stand on the bridge and pause with the Unity toolbar. Keep this window open.", MessageType.Info);
                return;
            }
            EditorGUILayout.HelpBox("Compare in Game or Scene view. Each button removes one effect. Restoring, resuming or leaving Play Mode clears the temporary overrides.", MessageType.Info);
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(experiment ?? "Full arena look", EditorStyles.boldLabel);
            Trial("Hide pillar seams", () => Override("Pillar", "_Seam"));
            Trial("Turn off the pillar rim", () => SwitchLight("Pillar_Rim_Test"));
            Trial("Turn off the bridge wash", () => SwitchLight("Bridge wash"));
            Trial("Remove the wash shadow", () => SwitchLight("Bridge wash", true));
            Trial("Flatten the metal finish", () => Override("Trim", "_Steel"));
            Trial("Turn off the stair key", () => SwitchLight("Stair key"));
            EditorGUILayout.Space(8);
            if (GUILayout.Button("Restore full look", GUILayout.Height(34))) Restore();
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Warning);
        }

        private void Trial(string label, Action run)
        {
            if (!GUILayout.Button(label, GUILayout.Height(25))) return;
            Restore();
            try
            {
                run();
                experiment = label;
                RefreshViews();
            }
            catch (Exception ex)
            {
                Restore();
                error = ex.Message;
            }
        }

        private void SwitchLight(string label, bool shadowOnly = false)
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Light light in root.GetComponentsInChildren<Light>(true))
            {
                if (light.name != label) continue;
                if (shadowOnly)
                {
                    LightShadows original = light.shadows;
                    restore.Add(() => { if (light) light.shadows = original; });
                    light.shadows = LightShadows.None;
                }
                else
                {
                    bool original = light.enabled;
                    restore.Add(() => { if (light) light.enabled = original; });
                    light.enabled = false;
                }
                return;
            }
            throw new InvalidOperationException("Could not find " + label + ". Verify the transfer in Edit Mode.");
        }

        private void Override(string finish, string property)
        {
            var target = AssetDatabase.LoadAssetAtPath<Material>(ArenaTransfer.AssetRoot + "Materials/Arena_" + finish + ".mat");
            if (!target) throw new InvalidOperationException("The arena material is missing.");
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var mesh in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] materials = mesh.sharedMaterials;
                for (int i = 0; i < materials.Length; ++i)
                {
                    if (materials[i] != target) continue;
                    int slot = i;
                    var prior = new MaterialPropertyBlock();
                    var trial = new MaterialPropertyBlock();
                    mesh.GetPropertyBlock(prior, slot);
                    mesh.GetPropertyBlock(trial, slot);
                    if (trial.isEmpty) mesh.GetPropertyBlock(trial);
                    trial.SetFloat(property, 0);
                    restore.Add(() => { if (mesh) mesh.SetPropertyBlock(prior.isEmpty ? null : prior, slot); });
                    mesh.SetPropertyBlock(trial, slot);
                }
            }
            if (restore.Count == 0) throw new InvalidOperationException("Apply the arena look in Edit Mode first.");
        }

        private void Restore()
        {
            error = experiment = null;
            if (restore.Count == 0) return;
            for (int i = restore.Count - 1; i >= 0; --i) restore[i]();
            restore.Clear();
            RefreshViews();
        }

        private static void RefreshViews()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
    }
}
