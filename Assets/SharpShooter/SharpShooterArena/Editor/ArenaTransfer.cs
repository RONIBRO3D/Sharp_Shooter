using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SharpShooter.Arena.Editor
{
    // Edit-time only. All decisions are made before registering the first scene change.
    internal static partial class ArenaTransfer
    {
        internal const string ScenePath = "Assets/Scenes/MainLevel.unity";
        private const string SceneGuid = "3f213962e9853174e8f2488505ec9ee9";
        // Resolve from this script's Unity ID after a Project-window move.
        // The name lookup also supports an import with freshly generated metadata.
        internal static string AssetRoot
        {
            get
            {
                const string suffix = "/Editor/ArenaTransfer.cs";
                string script = AssetDatabase.GUIDToAssetPath("b7f09f74ff185d92b29efe2aa106619e");
                if (string.IsNullOrEmpty(script) || !script.EndsWith(suffix, StringComparison.Ordinal))
                {
                    script = null;
                    foreach (string id in AssetDatabase.FindAssets("ArenaTransfer t:MonoScript"))
                    {
                        string candidate = AssetDatabase.GUIDToAssetPath(id);
                        if (!candidate.EndsWith(suffix, StringComparison.Ordinal)) continue;
                        if (script != null) throw new InvalidOperationException("More than one copy of ArenaTransfer.cs was found.");
                        script = candidate;
                    }
                }
                if (string.IsNullOrEmpty(script))
                    throw new InvalidOperationException("Cannot locate ArenaTransfer.cs. Keep its Editor folder inside the package.");
                return script.Substring(0, script.Length - suffix.Length) + "/";
            }
        }
        private const string UndoLabel = "Apply Sharp Shooter arena lighting and materials";

        internal sealed class Plan
        {
            internal readonly Dictionary<MeshRenderer, Material[]> Replacements = new Dictionary<MeshRenderer, Material[]>();
            internal readonly Dictionary<Light, Action> Adjustments = new Dictionary<Light, Action>();
            internal readonly List<Action> Additions = new List<Action>();
            internal int Slots;
            internal bool Complete => Slots == 0 && Adjustments.Count == 0 && Additions.Count == 0;
            internal string Report => Complete
                ? "Verified 114 slots on 103 renderers, 3 existing lights and 4 new spots. No changes pending."
                : $"{Slots} material slots on {Replacements.Count} renderers\n" +
                  $"{Adjustments.Count} lights to adjust     {Additions.Count} spots to add";
        }

        private static Scene CurrentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("Exit Play Mode and Prefab Mode. Wait for Unity to finish importing.");
            Scene scene = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount != 1 || !scene.isLoaded || scene.path != ScenePath ||
                AssetDatabase.AssetPathToGUID(scene.path) != SceneGuid)
                throw new InvalidOperationException("Open the original Assets/Scenes/MainLevel.unity by itself, with its original .meta file.");
            return scene;
        }

        // Scene-local file IDs distinguish many identically named pipes, cubes and platforms.
        // Only direct scene components appear in the layout. Prefab internals are deliberately skipped.
        private static Dictionary<ulong, Object> Index(Scene scene)
        {
            var components = new List<Object>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                components.AddRange(root.GetComponentsInChildren<MeshRenderer>(true));
                components.AddRange(root.GetComponentsInChildren<Light>(true));
                components.AddRange(root.GetComponentsInChildren<Transform>(true));
            }
            var ids = new GlobalObjectId[components.Count];
            GlobalObjectId.GetGlobalObjectIdsSlow(components.ToArray(), ids);
            var index = new Dictionary<ulong, Object>();
            for (int i = 0; i < ids.Length; ++i)
            {
                ulong fileId = ids[i].targetObjectId;
                if (fileId == 0 || ids[i].targetPrefabId != 0) continue;
                if (index.ContainsKey(fileId))
                    throw new InvalidOperationException($"Duplicate scene ID {fileId}. Reopen the saved MainLevel.");
                index.Add(fileId, components[i]);
            }
            return index;
        }

        private static T Find<T>(Dictionary<ulong, Object> index, ulong id) where T : Component
        {
            if (index.TryGetValue(id, out Object obj) && obj is T component) return component;
            throw new InvalidOperationException($"Missing {typeof(T).Name} with scene ID {id}. Check that MainLevel matches the supplied scene.");
        }

        internal static GameObject Locate(ulong id) => Find<Component>(Index(CurrentScene()), id).gameObject;

        private static Dictionary<Finish, Material> LoadMaterials()
        {
            var result = new Dictionary<Finish, Material>();
            string packageRoot = AssetRoot;
            Shader panels = AssetDatabase.LoadAssetAtPath<Shader>(packageRoot + "Shaders/ArenaPanels.shader");
            if (!panels || !panels.isSupported || ShaderUtil.ShaderHasError(panels))
                throw new InvalidOperationException("Check the shader under " + packageRoot + "Shaders and any Console errors. Use the project's URP profile.");
            foreach (Finish finish in Enum.GetValues(typeof(Finish)))
            {
                string path = packageRoot + "Materials/Arena_" + finish + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material || !material.shader || !material.shader.isSupported ||
                    (finish == Finish.Lamp ? material.shader.name != "Universal Render Pipeline/Lit" : material.shader != panels))
                    throw new InvalidOperationException("Missing material or unexpected shader. Check " + path);
                result.Add(finish, material);
            }
            return result;
        }

        private static void PlanSurfaces(Plan plan, Dictionary<ulong, Object> index)
        {
            var materials = LoadMaterials();
            var copies = new Dictionary<MeshRenderer, Material[]>();
            foreach (Slot slot in Layout)
            {
                var mesh = Find<MeshRenderer>(index, slot.RendererId);
                if (!copies.TryGetValue(mesh, out Material[] slots))
                {
                    // Unity returns a copy of the array. Avoid .materials, which creates material instances.
                    slots = mesh.sharedMaterials;
                    copies.Add(mesh, slots);
                }
                if (slots.Length != slot.Count)
                    throw new InvalidOperationException($"{mesh.name} has {slots.Length} slots. Expected {slot.Count} (renderer {slot.RendererId}).");
                Material current = slots[slot.Index];
                Material desired = materials[slot.Role];
                if (current == desired) continue;
                if (!current || AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(current)) != OriginalGuid(slot.Role))
                {
                    string actual = current ? current.name : "missing";
                    throw new InvalidOperationException($"{mesh.name}, Element {slot.Index} contains {actual}. " +
                        $"Review this slot before changing it to {desired.name} (renderer {slot.RendererId}).");
                }
                slots[slot.Index] = desired;
                plan.Replacements[mesh] = slots;
                ++plan.Slots;
            }
            if (copies.Count != 103 || Layout.Length != 114)
                throw new InvalidOperationException("The arena layout is incomplete. Reimport the workshop files.");
        }

        private static bool Near(float a, float b) => Mathf.Abs(a - b) < 0.001f;

        private readonly struct Beam
        {
            private readonly Color color;
            private readonly float intensity, range, inner, outer;

            internal Beam(byte red, byte green, byte blue, float power, float distance, float inside, float outside)
            {
                color = new Color32(red, green, blue, 255);
                intensity = power;
                range = distance;
                inner = inside;
                outer = outside;
            }

            internal bool Matches(Light light)
            {
                Color c = light.color;
                return light.type == LightType.Spot && Near(c.r, color.r) && Near(c.g, color.g) && Near(c.b, color.b)
                    && Near(light.intensity, intensity) && Near(light.range, range)
                    && Near(light.innerSpotAngle, inner) && Near(light.spotAngle, outer);
            }

            internal void Set(Light light)
            {
                light.color = color;
                light.intensity = intensity;
                light.range = range;
                light.spotAngle = outer;
                light.innerSpotAngle = inner;
            }
        }

        private static void AdjustSpot(Plan plan, Light light, Beam before, Beam after)
        {
            if (after.Matches(light)) return;
            if (!before.Matches(light))
                throw new InvalidOperationException(light.name + " has different light settings. Review them before applying.");
            plan.Adjustments.Add(light, () => after.Set(light));
        }

        private sealed class Accent
        {
            private readonly string name;
            private readonly Vector3 position;
            private readonly Quaternion rotation;
            private readonly Beam beam;
            private readonly float shadowStrength;

            internal Accent(string label, Vector3 origin, Vector3 aim, Beam settings, float shadows = 0)
            {
                name = label;
                position = origin;
                rotation = Quaternion.LookRotation(aim - origin, Vector3.up);
                beam = settings;
                shadowStrength = shadows;
            }

            private LightShadows ShadowMode => shadowStrength > 0 ? LightShadows.Soft : LightShadows.None;

            internal void Check(Plan plan, Transform parent, Light template)
            {
                // Check names as well as poses. Newly created objects can have different file IDs after saving.
                Transform match = null;
                foreach (Transform child in parent)
                {
                    bool samePose = (child.position - position).sqrMagnitude < 0.000001f &&
                                    Mathf.Abs(Quaternion.Dot(child.rotation, rotation)) > 0.99999f;
                    if (child.name != name)
                    {
                        if (samePose && child.GetComponent<Light>())
                            throw new InvalidOperationException(child.name + " already occupies the position of " + name + ".");
                        continue;
                    }
                    Light light = child.GetComponent<Light>();
                    if (match || !samePose || !light || !light.isActiveAndEnabled || !beam.Matches(light) ||
                        light.shadows != ShadowMode || (shadowStrength > 0 && !Near(light.shadowStrength, shadowStrength)))
                        throw new InvalidOperationException("Conflicting or edited spotlight under SpotLights. Review " + name + ".");
                    match = child;
                }
                if (!match) plan.Additions.Add(() => Create(parent, template));
            }

            private void Create(Transform parent, Light template)
            {
                // Preserve this project's URP light data and masks. No prefab or runtime script is added.
                GameObject copy = Object.Instantiate(template.gameObject, parent, false);
                Undo.RegisterCreatedObjectUndo(copy, UndoLabel);
                Undo.RegisterFullObjectHierarchyUndo(copy, UndoLabel);
                copy.name = name;
                // World space matters because the existing Lights group is offset from the origin.
                copy.transform.SetPositionAndRotation(position, rotation);
                Light light = copy.GetComponent<Light>();
                beam.Set(light);
                light.shadows = ShadowMode;
                if (shadowStrength > 0) light.shadowStrength = shadowStrength;
            }
        }

        private static readonly Accent[] Accents =
        {
            new Accent("Bridge wash", new Vector3(8.8f, 10.5f, -11.4f), new Vector3(1.25f, 4.5f, -9.4f),
                new Beam(200, 229, 255, 270, 21, 22, 56), 0.82f),
            new Accent("Rear pillar", new Vector3(11.2f, 11.2f, 0.35f), new Vector3(14.19f, 8.45f, 7.93f),
                new Beam(158, 206, 255, 18, 15, 50, 82)),
            new Accent("Upper landing", new Vector3(12.1f, 12.2f, -15.45f), new Vector3(21.8f, 7.65f, -10.1f),
                new Beam(185, 223, 255, 45, 22, 29, 78)),
            new Accent("Stair key", new Vector3(5.35f, 8.85f, -12.5f), new Vector3(14.5f, 6.25f, -11.45f),
                new Beam(187, 225, 255, 29, 15, 26, 65))
        };

        private static void PlanLights(Plan plan, Dictionary<ulong, Object> index)
        {
            var sun = Find<Light>(index, 410571837UL);
            var pillar = Find<Light>(index, 801637423UL);
            var flood = Find<Light>(index, 19638297031991826UL);
            var parent = Find<Transform>(index, 567726100UL);
            if (!sun.isActiveAndEnabled || !pillar.isActiveAndEnabled || !flood.isActiveAndEnabled ||
                !parent.gameObject.activeInHierarchy || sun.type != LightType.Directional)
                throw new InvalidOperationException("Check the original lights and the SpotLights group. All must be active.");
            if (!Near(sun.intensity, 0.31f) || !Near(sun.shadowStrength, 0.64f))
            {
                if (!Near(sun.intensity, 0.5f) || !Near(sun.shadowStrength, 0.4f))
                    throw new InvalidOperationException("Directional Light has edited intensity or shadow strength. Review it first.");
                plan.Adjustments.Add(sun, () => { sun.intensity = 0.31f; sun.shadowStrength = 0.64f; });
            }

            AdjustSpot(plan, pillar, new Beam(145, 197, 255, 20, 14, 70, 90), new Beam(174, 216, 255, 30, 15, 66, 90));
            AdjustSpot(plan, flood, new Beam(255, 255, 255, 125, 40, 25, 60), new Beam(209, 233, 255, 210, 40, 26, 65));
            foreach (Accent accent in Accents) accent.Check(plan, parent, pillar);

            if (plan.Additions.Count == 0) return;
            if (pillar.transform.childCount != 0 || pillar.GetComponents<Component>().Length != 3 ||
                !pillar.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>() ||
                pillar.shadows != LightShadows.None || pillar.lightmapBakeType != LightmapBakeType.Realtime)
                throw new InvalidOperationException("Pillar_Rim_Test no longer matches the original URP light template. Check its components.");
        }

        internal static Plan Inspect()
        {
            var index = Index(CurrentScene());
            var plan = new Plan();
            PlanSurfaces(plan, index);
            PlanLights(plan, index);
            return plan;
        }

        internal static string Apply()
        {
            // Re-read everything even if the check button was used moments ago.
            Scene scene = CurrentScene();
            Plan plan = Inspect();
            if (plan.Complete) return null;
            if (scene.isDirty)
                throw new InvalidOperationException("Save MainLevel first so the backup includes your latest work. Then check again.");

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "SharpShooterBackups"));
            Directory.CreateDirectory(folder);
            string backup = Path.Combine(folder, "MainLevel-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".unity");
            File.Copy(Path.GetFullPath(Path.Combine(Application.dataPath, "..", scene.path)), backup, false);
            Debug.Log("Backed up MainLevel to " + backup);

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoLabel);
            try
            {
                foreach (Action create in plan.Additions) create();
                foreach (var entry in plan.Replacements)
                {
                    Undo.RegisterCompleteObjectUndo(entry.Key, UndoLabel);
                    entry.Key.sharedMaterials = entry.Value;
                }
                foreach (var entry in plan.Adjustments)
                {
                    Undo.RegisterCompleteObjectUndo(entry.Key, UndoLabel);
                    entry.Value();
                }
                if (!Inspect().Complete)
                    throw new InvalidOperationException("Verification found pending changes. The transfer was cancelled.");
                EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(group);
                return backup;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
            finally
            {
                Undo.IncrementCurrentGroup();
            }
        }
    }
}
