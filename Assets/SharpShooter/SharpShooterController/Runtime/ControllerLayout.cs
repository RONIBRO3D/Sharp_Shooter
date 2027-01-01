using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SharpShooter.Gameplay
{
    [Serializable]
    public sealed class ControllerLayout
    {
        public static readonly string[] Actions = { "Jump", "Sprint", "Fire", "Zoom" };
        public static readonly string[] Labels =
        {
            "A / Cross", "B / Circle", "X / Square", "Y / Triangle", "LB / L1",
            "RB / R1", "LT / L2", "RT / R2", "L3", "R3"
        };
        public static readonly string[] Controls =
        {
            "buttonSouth", "buttonEast", "buttonWest", "buttonNorth", "leftShoulder",
            "rightShoulder", "leftTrigger", "rightTrigger", "leftStickPress", "rightStickPress"
        };

        public string mapName, scheme, group;
        public bool addScheme, addMove, addLook, leftHanded;
        public string[] actionNames, bindingIds;
        // Keep the original button separate from the repaired default. For instance,
        // a Sprint binding on LT can be moved to L3 while Zoom keeps LT.
        public int[] sourceButtons;
        public string[] duplicateIds;
        public int[] defaults;
        public bool[] reserved;

        public bool Valid(int[] mapping)
        {
            if (mapping == null || mapping.Length != Actions.Length) return false;
            int used = 0;
            foreach (int button in mapping)
            {
                if (button < 0 || button >= Controls.Length || reserved[button] ||
                    (used & (1 << button)) != 0) return false;
                used |= 1 << button;
            }
            return true;
        }

        public static int ButtonIndex(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("<Gamepad>/", StringComparison.OrdinalIgnoreCase))
                return -1;
            string control = path.Substring("<Gamepad>/".Length);
            for (int i = 0; i < Controls.Length; ++i)
                if (string.Equals(Controls[i], control, StringComparison.OrdinalIgnoreCase)) return i;
            switch (control.ToLowerInvariant())
            {
                case "a": case "cross": return 0;
                case "b": case "circle": return 1;
                case "x": case "square": return 2;
                case "y": case "triangle": return 3;
                case "lb": case "l1": return 4;
                case "rb": case "r1": return 5;
                case "lt": case "l2": return 6;
                case "rt": case "r2": return 7;
                case "l3": return 8;
                case "r3": return 9;
                default: return -1;
            }
        }

        public bool NeedsCopy(int[] buttons)
        {
            if (addScheme || addMove || addLook) return true;
            if (duplicateIds != null && duplicateIds.Length != 0) return true;
            for (int i = 0; i < Actions.Length; i++)
                if (string.IsNullOrEmpty(bindingIds[i]) || buttons[i] != SourceButton(i)) return true;
            return false;
        }

        // Existing scenes saved with the first version have no sourceButtons array.
        private int SourceButton(int i) =>
            sourceButtons != null && sourceButtons.Length == Actions.Length ? sourceButtons[i] : defaults[i];

        private void RemoveDuplicatesFromCopy(InputActionMap map)
        {
            if (duplicateIds == null || duplicateIds.Length == 0) return;
            int removed = 0;
            foreach (string name in actionNames)
            {
                var action = map.FindAction(name, true);
                for (int i = action.bindings.Count - 1; i >= 0; --i)
                {
                    var b = action.bindings[i];
                    if (b.isComposite || b.isPartOfComposite || ButtonIndex(b.path) < 0) continue;
                    string id = b.id.ToString();
                    if (Array.IndexOf(duplicateIds, id) < 0 || Array.IndexOf(bindingIds, id) >= 0) continue;
                    action.ChangeBinding(i).Erase();
                    ++removed;
                }
            }
            if (removed != duplicateIds.Length)
                throw new InvalidOperationException("Controller bindings have changed. Run step 11 on Player again.");
        }

        // Use a disabled private asset. Never write the project's .inputactions file.
        public InputActionAsset BuildCopy(InputActionAsset source, int[] buttons)
        {
            if (!Valid(buttons)) throw new InvalidOperationException("Invalid controller button assignment.");
            var copy = InputActionAsset.FromJson(source.ToJson());
            try
            {
                copy.name = source.name + " (Sharp Shooter)";
                copy.hideFlags = HideFlags.DontSave;
                if (addScheme) copy.AddControlScheme(scheme).WithRequiredDevice("<Gamepad>");
                var map = copy.FindActionMap(mapName, true);
                RemoveDuplicatesFromCopy(map);
                string groups = string.IsNullOrEmpty(group) ? null : group;
                if (addMove)
                    map.FindAction("Move", true).AddBinding(leftHanded ? "<Gamepad>/rightStick" : "<Gamepad>/leftStick", groups: groups);
                if (addLook)
                    map.FindAction("Look", true).AddBinding(leftHanded ? "<Gamepad>/leftStick" : "<Gamepad>/rightStick", groups: groups);

                for (int i = 0; i < Actions.Length; i++)
                {
                    var action = map.FindAction(actionNames[i], true);
                    string path = "<Gamepad>/" + Controls[buttons[i]];
                    if (string.IsNullOrEmpty(bindingIds[i]))
                    {
                        action.AddBinding(path, groups: groups);
                        continue;
                    }
                    int index = -1;
                    for (int j = 0; j < action.bindings.Count; j++)
                    {
                        var b = action.bindings[j];
                        if (b.id.ToString() == bindingIds[i] && !b.isComposite && !b.isPartOfComposite &&
                            ButtonIndex(b.path) == SourceButton(i))
                        {
                            index = j;
                            break;
                        }
                    }
                    if (index < 0)
                        throw new InvalidOperationException("Controller binding changed for " + Actions[i] + ". Check Player Input.");
                    if (buttons[i] != SourceButton(i)) action.ChangeBinding(index).WithPath(path);
                }
                return copy;
            }
            catch
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(copy);
                else UnityEngine.Object.DestroyImmediate(copy);
                throw;
            }
        }
    }
}
