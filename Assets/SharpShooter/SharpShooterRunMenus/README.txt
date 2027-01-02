SHARP SHOOTER  /  PAUSE, VICTORY AND MUSIC
Unity 6000.3.11f1  |  Existing MainMenu and MainLevel project

INSTALL

1. Exit Play and Prefab Mode. Save all open scenes. Keep a project backup.
2. Extract the ZIP outside the project. Copy SharpShooterRunMenus and
   SharpShooterRunMenus.meta together into the existing Assets/SharpShooter
   folder. For example, the installer file should be at
   Assets/SharpShooter/SharpShooterRunMenus/Editor/RunMenuInstaller.cs
   Avoid adding a second nested SharpShooterRunMenus folder.
3. Let Unity finish importing. Run
   Tools > Sharp Shooter > Install Pause, Victory and Music
   once. Keep MainMenu and MainLevel enabled in Build Profiles. If a check
   fails, read the Console and fix that reference before trying again.
4. Unity selects Assets/SharpShooter/Menu Music.asset. Drop your own
   authorized AudioClip into Menu Music. Use a different track from the
   GameManager gameplay BGM. Title and Pause stay silent if left blank.
   Save the project. Both scenes use this single asset.
5. For a read-only wiring check run
   Tools > Sharp Shooter > Verify Pause, Victory and Music
   Start Play Mode from Assets/Scenes/MainMenu.unity.

CONTROLS

Escape or controller Start / Options / Menu toggles Pause during gameplay.
Share / Capture does not pause. Arrows or D-pad move focus. Enter or the
south face button activates the selection. Resume is first, followed by
Settings, Restart and Main Menu. Abandoning a live run requires confirmation
with Cancel selected first. Back and Discard in pause Settings return to
Pause. Your existing Apply and display confirmation rules still apply.

Victory offers Replay, Main Menu and desktop Quit Game. Game Over keeps the
existing controls and camera transition. Web hides the Victory Quit button.
Browsers can reserve Escape or require a click in the canvas to grant mouse
capture or audio permission. Check in the target browser after publishing.

MUSIC CHECK

Play starts the existing level loop. Pause holds its playback position and
starts the title music. Resume returns to the level loop. Each ending stops
music and uses the original one-shot cue. A new run starts from the beginning.
Check master, music and effects levels using your actual track on the target
device. The installer includes no audio files.

SAFETY

On the first installation the tool saves the two scenes and their .meta files
under %LOCALAPPDATA%\SharpShooter\SceneBackups\<UTC timestamp> before writing.
The exact folder appears in the success dialog and Console. Running Install
again on a valid setup verifies the existing links without creating additional
objects or replacing your assigned clip. Keep the music asset and its .meta
file when updating. Do not install a second copy under a different name.

To roll back, close Unity and keep a copy of any later scene edits you need.
Restore MainMenu.unity and MainLevel.unity with their original .meta files
from the same backup into Assets/Scenes. Reopen Unity and verify the scenes.
The package and the installer-created Menu Music asset can remain unused.
The package does not contain replacement scenes, prefab edits, graphics
preview code, robot animations or testing scripts.
