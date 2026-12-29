using System;
using SharpShooter.Gameplay;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SharpShooter.EditorTools
{
    internal static class ConnectGameplayDisplay
    {
        private const string ActionName = "Connect Gameplay Display";
        private const string ObjectName = "Gameplay Display";

        [MenuItem("Tools/Sharp Shooter/6 - Connect Gameplay Display")]
        private static void Install()
        {
            try
            {
                var selected = Selection.activeGameObject;
                if (EditorApplication.isPlayingOrWillChangePlaymode || !selected ||
                    !selected.scene.IsValid() || !selected.scene.isLoaded ||
                    selected.scene != SceneManager.GetActiveScene() ||
                    PrefabStageUtility.GetCurrentPrefabStage() != null)
                    throw new InvalidOperationException("Exit Play Mode. In MainLevel select PlayerFollowCamera in the Hierarchy.");

                var follow = selected.GetComponent<CinemachineCamera>();
                if (!follow || !follow.isActiveAndEnabled)
                    throw new InvalidOperationException("Select the active Cinemachine PlayerFollowCamera in MainLevel.");

                var roots = selected.scene.GetRootGameObjects();
                foreach (var root in roots)
                {
                    if (root.GetComponentInChildren<GameplayDisplaySettings>(true) || root.name == ObjectName)
                        throw new InvalidOperationException("Gameplay Display already exists in this scene. Nothing was changed.");
                }

                CheckWeaponCamera(roots, follow);
                var shader = FindShader();
                var hud = FindHud(roots);
                if (hud && hud.sortingOrder == short.MinValue)
                    throw new InvalidOperationException("The HUD has the lowest possible sort order. Give it a higher order before adding the brightness layer.");

                Build(follow, hud, shader);
            }
            catch (Exception error)
            {
                EditorUtility.DisplayDialog("Sharp Shooter", error.Message, "OK");
            }
        }

        private static void CheckWeaponCamera(GameObject[] roots, CinemachineCamera follow)
        {
            // Inspect references only. No code generation or edits to the player's prefab.
            foreach (var root in roots)
            foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!component || component.GetType().Name != "ActiveWeapon" ||
                    !component.gameObject.activeInHierarchy) continue;

                var script = MonoScript.FromMonoBehaviour(component);
                if (script && MonoImporter.GetExecutionOrder(script) <= -10000)
                    throw new InvalidOperationException("ActiveWeapon has a custom early execution order. It must run after GameplayDisplaySettings (-10000).");

                using (var serialized = new SerializedObject(component))
                {
                    var field = serialized.FindProperty("PlayerFollowCamera") ??
                                serialized.FindProperty("playerFollowCamera");
                    if (field == null || field.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (field.objectReferenceValue == follow || field.objectReferenceValue == follow.gameObject) return;
                    throw new InvalidOperationException("Select the Cinemachine camera assigned to Active Weapon > Player Follow Camera.");
                }
            }

            if (follow.name != "PlayerFollowCamera")
                throw new InvalidOperationException("Could not verify the selected camera. Select PlayerFollowCamera, not the death camera.");
        }

        private static Shader FindShader()
        {
            foreach (var id in AssetDatabase.FindAssets("SharpShooterBrightness t:Shader"))
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(id));
                if (!shader || shader.name != "Sharp Shooter/Gameplay Brightness") continue;
                if (ShaderUtil.ShaderHasError(shader) || !shader.isSupported)
                    throw new InvalidOperationException("The brightness shader is unsupported or failed to compile. Check the Console.");
                return shader;
            }
            throw new InvalidOperationException("The brightness shader is missing. Import the entire SharpShooterGameplayDisplay folder.");
        }

        private static Canvas FindHud(GameObject[] roots)
        {
            Canvas first = null;
            foreach (var root in roots)
            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                if (canvas.name == "Overlay Canvas") return canvas;
                if (!first || canvas.sortingOrder < first.sortingOrder) first = canvas;
            }
            return first;
        }

        private static void Build(CinemachineCamera follow, Canvas hud, Shader shader)
        {
            var root = new GameObject(ObjectName, typeof(RectTransform), typeof(Canvas));
            try
            {
                int uiLayer = LayerMask.NameToLayer("UI");
                root.layer = hud ? hud.gameObject.layer : Mathf.Max(0, uiLayer);
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.targetDisplay = hud ? hud.targetDisplay : 0;
                if (hud) canvas.sortingLayerID = hud.sortingLayerID;
                canvas.sortingOrder = hud ? hud.sortingOrder - 1 : -100;
                canvas.enabled = false;

                var layer = new GameObject("Scene Brightness", typeof(RectTransform), typeof(CanvasRenderer));
                layer.layer = root.layer;
                var rect = (RectTransform)layer.transform;
                rect.SetParent(root.transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                var image = layer.AddComponent<Image>();
                image.enabled = false;
                image.raycastTarget = false;
                image.maskable = false;

                var settings = root.AddComponent<GameplayDisplaySettings>();
                settings.Configure(follow, image, shader);
                Undo.RegisterCreatedObjectUndo(root, ActionName);
                EditorSceneManager.MarkSceneDirty(follow.gameObject.scene);
                if (!hud)
                    Debug.LogWarning("No Screen Space - Overlay HUD found. Camera-rendered UI will also receive brightness.", root);
                Debug.Log("Gameplay Display connected. Save this scene, then test from MainMenu.", root);
            }
            catch
            {
                if (root) UnityEngine.Object.DestroyImmediate(root);
                throw;
            }
        }
    }
}
