using System;
using UnityEngine;
using UnityEngine.UI;

namespace SharpShooter.UI
{
    // All pages keep a draft while the menu is open, even when another tab has focus.
    public abstract class SettingsSection : MonoBehaviour
    {
        public abstract string SectionTitle { get; }
        public abstract Selectable LastControl { get; }
        public abstract bool HasChanges { get; }
        public abstract string PreferenceKey { get; }
        public abstract string EncodeDraft();
        public abstract void LoadSaved();
        public abstract void RestoreDefaults();
        public abstract void Discard();
        public abstract void Accept();
        public event Action Changed;
        protected void NotifyChanged() => Changed?.Invoke();
    }
}
