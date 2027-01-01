using System;
using System.Collections.Generic;
using SharpShooter.Gameplay;
using UnityEngine.InputSystem;

namespace SharpShooter.EditorTools
{
    internal static class ReadMouseBindings
    {
        private static bool Supports(InputActionMap map) => map != null &&
            map.FindAction("Move") != null && map.FindAction("Look") != null &&
            map.FindAction("Jump") != null && map.FindAction("Sprint") != null &&
            (map.FindAction("Shoot") ?? map.FindAction("Fire")) != null &&
            (map.FindAction("Zoom") ?? map.FindAction("Aim")) != null;

        private static InputActionMap PlayerMap(PlayerInput player)
        {
            var asset = player.actions;
            if (!asset) throw new InvalidOperationException("Assign the Actions asset on Player Input first.");
            if (!string.IsNullOrEmpty(player.defaultActionMap))
            {
                var primary = asset.FindActionMap(player.defaultActionMap);
                if (Supports(primary)) return primary;
            }
            InputActionMap found = null;
            foreach (var candidate in asset.actionMaps)
            {
                if (!Supports(candidate)) continue;
                if (found != null)
                    throw new InvalidOperationException("Choose the gameplay Default Map on Player Input and retry.");
                found = candidate;
            }
            return found ?? throw new InvalidOperationException(
                "Check the Player Input action map. Expected Move, Look, Jump, Sprint, Shoot (or Fire) and Zoom (or Aim).");
        }

        internal static MouseBindingLayout From(PlayerInput player)
        {
            var map = PlayerMap(player);
            var look = map.FindAction("Look");
            bool hasMouse = false;
            foreach (var b in look.bindings)
            {
                string path = MouseBindingLayout.Canonical(b.path);
                if (path == "<mouse>/delta" || path == "<pointer>/delta") hasMouse = true;
            }
            if (!hasMouse)
                throw new InvalidOperationException("Look needs a Mouse or Pointer delta binding in " + map.name + ".");

            var move = map.FindAction("Move");
            var slots = new[]
            {
                Find(move, "Forward", "<Keyboard>/w", "up"),
                Find(move, "Backward", "<Keyboard>/s", "down"),
                Find(move, "Left", "<Keyboard>/a", "left"),
                Find(move, "Right", "<Keyboard>/d", "right"),
                Find(map.FindAction("Jump"), "Jump", "<Keyboard>/space"),
                Find(map.FindAction("Sprint"), "Sprint", "<Keyboard>/leftShift"),
                Find(map.FindAction("Shoot") ?? map.FindAction("Fire"), "Fire", "<Mouse>/leftButton"),
                Find(map.FindAction("Zoom") ?? map.FindAction("Aim"), "Zoom", "<Mouse>/rightButton")
            };

            var chosen = new HashSet<string>();
            var originals = new HashSet<string>();
            foreach (var slot in slots)
            {
                if (!chosen.Add(slot.bindingId) || !originals.Add(MouseBindingLayout.Canonical(slot.original)))
                    throw new InvalidOperationException("Two gameplay actions share an input. Check " + slot.label + " on Player Input.");
            }

            // Alternate controls remain live. Prevent creating a conflict with one of those too.
            var extra = new HashSet<string>();
            foreach (var action in map.actions)
            foreach (var binding in action.bindings)
            {
                if (!binding.isComposite && !chosen.Contains(binding.id.ToString()) &&
                    MouseBindingLayout.IsButtonPath(binding.path))
                    extra.Add(binding.path);
            }

            return new MouseBindingLayout
            {
                map = map.name, look = look.name, slots = slots, reserved = new List<string>(extra).ToArray()
            };
        }

        private static MouseBindingLayout.Slot Find(InputAction action, string label, string preferred, string part = null)
        {
            int best = -1, score = -1;
            for (int i = 0; i < action.bindings.Count; ++i)
            {
                var b = action.bindings[i];
                if (b.isComposite || !MouseBindingLayout.IsButtonPath(b.path)) continue;
                if (part != null && (!b.isPartOfComposite || !string.Equals(b.name, part, StringComparison.OrdinalIgnoreCase))) continue;
                if (part == null && b.isPartOfComposite) continue;

                string path = MouseBindingLayout.Canonical(b.path);
                int priority = path == MouseBindingLayout.Canonical(preferred) ? 3 :
                    path.EndsWith("arrow", StringComparison.Ordinal) ? 1 : 2;
                if (priority <= score) continue;
                best = i;
                score = priority;
            }
            if (best < 0)
                throw new InvalidOperationException("No keyboard or mouse binding found for " + label +
                    ". Check " + action.name + (part == null ? "." : " and its 2D Vector composite (" + part + ")."));
            var found = action.bindings[best];
            if (found.id == Guid.Empty)
                throw new InvalidOperationException("Save the Input Actions asset before connecting " + label + ".");
            return new MouseBindingLayout.Slot
            {
                label = label, action = action.name, bindingId = found.id.ToString(), original = found.path
            };
        }
    }
}
