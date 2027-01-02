using UnityEngine;

namespace SharpShooter.RunMenus
{
    // Both scenes reference the same project asset. No persistent scene object.
    public sealed class RunMusic : ScriptableObject
    {
        [Tooltip("Optional. Assign an authorized looping track for Main Menu, Pause and Settings. Empty means silence.")]
        [SerializeField] AudioClip menuMusic;
        public AudioClip MenuMusic => menuMusic;
    }
}
