using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace SharpShooter.Gameplay
{
    // The installer snapshots only the chosen keyboard and mouse slots from the player's map.
    [Serializable]
    public sealed class MouseBindingLayout
    {
        [Serializable]
        public struct Slot
        {
            public string label, action, bindingId, original;
        }

        public string map, look;
        public Slot[] slots;
        public string[] reserved;

        public string[] OriginalPaths()
        {
            var result = new string[slots.Length];
            for (int i = 0; i < result.Length; ++i) result[i] = slots[i].original;
            return result;
        }

        public static string Canonical(string path)
        {
            string lower = (path ?? "").ToLowerInvariant();
            switch (lower)
            {
                case "<keyboard>/shift": return "<keyboard>/leftshift";
                case "<keyboard>/ctrl": return "<keyboard>/leftctrl";
                case "<keyboard>/alt": return "<keyboard>/leftalt";
                case "<pointer>/press":
                case "<mouse>/press": return "<mouse>/leftbutton";
                default: return lower;
            }
        }

        public static bool IsButtonPath(string path)
        {
            string p = Canonical(path);
            switch (p)
            {
                case "<mouse>/leftbutton":
                case "<mouse>/rightbutton":
                case "<mouse>/middlebutton":
                case "<mouse>/forwardbutton":
                case "<mouse>/backbutton": return true;
            }
            const string prefix = "<keyboard>/";
            if (!p.StartsWith(prefix, StringComparison.Ordinal) || p.Length <= prefix.Length ||
                p.Length > 64 || p == "<keyboard>/anykey") return false;
            for (int i = prefix.Length; i < p.Length; i++)
                if (!char.IsLetterOrDigit(p[i]) && p[i] != '_') return false;
            return true;
        }

        public bool Reserved(string path)
        {
            if (reserved == null) return false;
            string p = Canonical(path);
            foreach (string other in reserved)
                if (Canonical(other) == p) return true;
            return false;
        }

        public bool Valid(string[] paths)
        {
            if (paths == null || paths.Length != slots.Length) return false;
            var used = new HashSet<string>();
            for (int i = 0; i < paths.Length; i++)
            {
                if (!IsButtonPath(paths[i]) || !used.Add(Canonical(paths[i]))) return false;
                if (paths[i] != slots[i].original &&
                    (Reserved(paths[i]) || Canonical(paths[i]) == "<keyboard>/escape")) return false;
            }
            return true;
        }

        // Action-relative indices are resolved again on scene load. A reordered asset is safe.
        public int Resolve(InputAction action, int slot)
        {
            if (action == null) return -1;
            for (int i = 0; i < action.bindings.Count; ++i)
            {
                var binding = action.bindings[i];
                if (binding.isComposite || binding.id.ToString() != slots[slot].bindingId) continue;
                if (Canonical(binding.path) == Canonical(slots[slot].original)) return i;
            }
            return -1;
        }
    }
}
