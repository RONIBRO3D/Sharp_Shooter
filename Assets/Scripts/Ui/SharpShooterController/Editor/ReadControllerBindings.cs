using System;
using System.Collections.Generic;
using SharpShooter.Gameplay;
using UnityEngine.InputSystem;

namespace SharpShooter.EditorTools
{
    internal static class ReadControllerBindings
    {
        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        internal static ControllerLayout From(InputActionAsset source, string mapName)
        {
            var map = source.FindActionMap(mapName, true);
            var result = new ControllerLayout
            {
                mapName = map.name, scheme = "", group = "",
                actionNames = new string[4], bindingIds = new string[4],
                defaults = new[] { -1, -1, -1, -1 }, reserved = new bool[ControllerLayout.Controls.Length]
            };
            SelectScheme(source, result);
            var move = map.FindAction("Move", true);
            var look = map.FindAction("Look", true);
            int moveStick = Stick(move, result.group);
            int lookStick = Stick(look, result.group);
            if (lookStick != 0 && moveStick == lookStick)
                throw new InvalidOperationException("Move and Look share a stick. Check the Player Input bindings.");
            result.leftHanded = lookStick == -1 || moveStick == 1;
            result.addMove = moveStick == 0;
            result.addLook = lookStick == 0;

            var actions = new[]
            {
                map.FindAction("Jump", true), map.FindAction("Sprint", true),
                map.FindAction("Shoot") ?? map.FindAction("Fire", true),
                map.FindAction("Zoom") ?? map.FindAction("Aim", true)
            };
            var entries = new List<InputBinding>[actions.Length];
            var owners = new List<string>[ControllerLayout.Controls.Length];
            for (int i = 0; i < actions.Length; i++)
            {
                result.actionNames[i] = actions[i].name;
                entries[i] = new List<InputBinding>();
            }

            // Only standalone bindings on the four editable actions can be moved.
            // Other actions and parts of composites always keep their controls.
            foreach (var action in map.actions)
            {
                int slot = Array.IndexOf(actions, action);
                foreach (var binding in action.bindings)
                {
                    if (binding.isComposite || !InGroup(binding, result.group)) continue;
                    int button = ControllerLayout.ButtonIndex(binding.path);
                    if (button < 0) continue;
                    if (owners[button] == null) owners[button] = new List<string>();
                    owners[button].Add(action.name);
                    if (slot < 0 || binding.isPartOfComposite)
                    {
                        result.reserved[button] = true;
                        continue;
                    }
                    if (binding.id == Guid.Empty)
                        throw new InvalidOperationException("Save the Player Input actions before connecting the controller.");
                    entries[slot].Add(binding);
                }
            }
            ResolveButtons(entries, result);
            VerifyCopy(source, map, result);

            var notes = new List<string>();
            for (int i = 0; i < owners.Length; i++)
                if (owners[i] != null && owners[i].Count > 1)
                    notes.Add(ControllerLayout.Labels[i] + " (" + string.Join(", ", owners[i]) + ")");
            var assignments = new string[actions.Length];
            for (int i = 0; i < assignments.Length; i++)
                assignments[i] = ControllerLayout.Actions[i] + " = " + ControllerLayout.Labels[result.defaults[i]];
            string overlap = notes.Count > 0 ? "Original overlaps: " + string.Join(", ", notes) + ". " : "";
            UnityEngine.Debug.Log("Sharp Shooter controller. " + overlap + "Gameplay defaults: " +
                string.Join(", ", assignments) + ". The Input Actions asset is unchanged.");
            return result;
        }

        private static void ResolveButtons(List<InputBinding>[] entries, ControllerLayout result)
        {
            int[] preferred = { 0, 8, 7, 6 }; // A, L3, RT, LT
            var taken = (bool[])result.reserved.Clone();
            var selected = new int[] { -1, -1, -1, -1 };
            result.sourceButtons = new int[] { -1, -1, -1, -1 };

            // Assign the original primary buttons first. When two actions share one
            // button, its conventional owner gets priority. Then try existing alternates.
            for (int round = 0; round < 4; round++)
            {
                bool primary = round < 2;
                bool preferStandard = (round % 2 == 0);
                for (int i = 0; i < entries.Length; i++)
                {
                    if (selected[i] >= 0) continue;
                    for (int j = primary ? 0 : 1; j < entries[i].Count; j++)
                    {
                        if (primary && j > 0) break;
                        int button = ControllerLayout.ButtonIndex(entries[i][j].path);
                        if (taken[button] || (preferStandard && button != preferred[i])) continue;
                        selected[i] = j;
                        result.defaults[i] = button;
                        taken[button] = true;
                        break;
                    }
                }
            }

            var duplicates = new List<string>();
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].Count == 0) continue;
                // Reuse the original binding (including interactions and processors)
                // when its button must be changed. Never add a second live primary.
                int use = selected[i] < 0 ? 0 : selected[i];
                var source = entries[i][use];
                result.bindingIds[i] = source.id.ToString();
                result.sourceButtons[i] = ControllerLayout.ButtonIndex(source.path);
                for (int j = 0; j < entries[i].Count; ++j)
                {
                    if (j == use) continue;
                    var extra = entries[i][j];
                    int button = ControllerLayout.ButtonIndex(extra.path);
                    if (taken[button]) duplicates.Add(extra.id.ToString());
                    else result.reserved[button] = taken[button] = true;
                }
            }
            result.duplicateIds = duplicates.ToArray();

            // Only unresolved slots get new buttons. Keep existing custom mappings.
            for (int i = 0; i < entries.Length; i++)
            {
                if (result.defaults[i] >= 0 || taken[preferred[i]]) continue;
                result.defaults[i] = preferred[i];
                taken[preferred[i]] = true;
            }
            int[] fallback = { 2, 9, 5, 4 }; // X, R3, RB, LB
            for (int i = 0; i < entries.Length; i++)
            {
                if (result.defaults[i] >= 0) continue;
                int free = !taken[fallback[i]] ? fallback[i] : Array.IndexOf(taken, false);
                if (free < 0)
                    throw new InvalidOperationException("No free gamepad button for " + result.actionNames[i] +
                        ". Check the other actions in the Player map.");
                result.defaults[i] = free;
                taken[free] = true;
            }
        }

        private static void SelectScheme(InputActionAsset source, ControllerLayout result)
        {
            if (source.controlSchemes.Count == 0) return;
            foreach (var scheme in source.controlSchemes)
            {
                bool supports = Same(scheme.name, "Gamepad");
                foreach (var device in scheme.deviceRequirements)
                    supports |= Same(device.controlPath, "<Gamepad>");
                if (!supports) continue;
                result.scheme = scheme.name;
                result.group = scheme.bindingGroup;
                return;
            }
            result.scheme = result.group = "Gamepad";
            result.addScheme = true;
        }

        private static bool InGroup(InputBinding binding, string group)
        {
            if (string.IsNullOrEmpty(binding.groups) || string.IsNullOrEmpty(group)) return true;
            foreach (string item in binding.groups.Split(';'))
                if (Same(item, group)) return true;
            return false;
        }

        private static int Stick(InputAction action, string group)
        {
            foreach (var binding in action.bindings)
            {
                if (binding.isComposite || binding.isPartOfComposite || !InGroup(binding, group)) continue;
                if (Same(binding.path, "<Gamepad>/leftStick")) return -1;
                if (Same(binding.path, "<Gamepad>/rightStick")) return 1;
            }
            return 0;
        }

        // Check both the initial assignments and a swap before changing the scene.
        private static void VerifyCopy(InputActionAsset source, InputActionMap map, ControllerLayout layout)
        {
            var original = layout.defaults;
            VerifyMapping(source, map, layout, original);
            VerifyMapping(source, map, layout, new[] { original[1], original[2], original[3], original[0] });
        }

        private static void VerifyMapping(InputActionAsset source, InputActionMap map, ControllerLayout layout, int[] trial)
        {
            var copy = layout.BuildCopy(source, trial);
            try
            {
                var changed = copy.FindActionMap(layout.mapName, true);
                var counts = new int[trial.Length];
                foreach (var action in changed.actions)
                foreach (var binding in action.bindings)
                {
                    if (binding.isComposite || !InGroup(binding, layout.group)) continue;
                    int button = ControllerLayout.ButtonIndex(binding.path);
                    if (button < 0) continue;
                    int slot = Array.IndexOf(trial, button);
                    if (slot < 0) continue;
                    if (binding.isPartOfComposite || !Same(action.name, layout.actionNames[slot]))
                        throw new InvalidOperationException(ControllerLayout.Labels[button] +
                            " would still activate " + action.name + " as well as " + layout.actionNames[slot] + ".");
                    counts[slot]++;
                }
                for (int i = 0; i < counts.Length; ++i)
                    if (counts[i] != 1)
                        throw new InvalidOperationException("Expected one controller binding for " + layout.actionNames[i] + ".");
                if (Stick(changed.FindAction("Move", true), layout.group) == 0 ||
                    Stick(changed.FindAction("Look", true), layout.group) == 0)
                    throw new InvalidOperationException("Could not verify the controller sticks.");

                foreach (var action in map.actions)
                foreach (var before in action.bindings)
                {
                    if (!MouseBindingLayout.IsButtonPath(before.path)) continue;
                    bool found = false;
                    foreach (var after in changed.FindAction(action.name, true).bindings)
                        if (after.id == before.id && Same(after.path, before.path)) found = true;
                    if (!found)
                        throw new InvalidOperationException("Could not verify the existing keyboard and mouse binding for " + action.name + ".");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
        }
    }
}
