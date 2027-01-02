using SharpShooter.UI;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SharpShooter.RunMenus
{
    // Check Escape before SettingsShortcuts and the UI module. An Escape
    // which closes a dialog cannot become Resume later in that frame.
    [DefaultExecutionOrder(-9000), DisallowMultipleComponent]
    public sealed class RunMenus : MonoBehaviour
    {
        [SerializeField] GameManager manager;
        [SerializeField] PlayerInput player;
        [SerializeField] StarterAssetsInputs input;
        [SerializeField] FirstPersonController motor;
        [SerializeField] ActiveWeapon weapon;
        [SerializeField] MenuPlayback music;
        [SerializeField] GameObject[] hud;
        [SerializeField] TMP_Text oldWin;
        [SerializeField] RectTransform pause, victory, localSettings;
        [SerializeField] Button[] pauseItems, victoryItems;
        [SerializeField] GameObject settings;
        [SerializeField] Selectable firstSetting;
        [SerializeField] Button back;
        [SerializeField] SettingsPrompt prompt;
        [SerializeField] TMP_Text promptMessage;

#if UNITY_WEBGL && !UNITY_EDITOR
        bool originalSticky;
#endif
        bool[] hudVisible;
        bool paused, transitioning, hadInput, motorWasOn, weaponWasOn;
        bool oldCursor, oldLook, oldVisible, listenerPaused, locked;
        float oldTime;
        CursorLockMode oldLock;
        Selectable last;
        Vector2 lastSize;
        public bool Paused => paused;
        public bool InSettings => settings.activeSelf;
        bool Playing => manager && manager.State == GameManager.GameState.Playing;

        void Awake()
        {
            hudVisible = new bool[hud.Length];
            bool web = Application.platform == RuntimePlatform.WebGLPlayer;
            victoryItems[2].gameObject.SetActive(!web);
            Link(pauseItems, 4);
            Link(victoryItems, web ? 2 : 3);
            pauseItems[0].onClick.AddListener(Resume);
            pauseItems[1].onClick.AddListener(OpenSettings);
            pauseItems[2].onClick.AddListener(AskRestart);
            pauseItems[3].onClick.AddListener(AskMenu);
            victoryItems[0].onClick.AddListener(Restart);
            victoryItems[1].onClick.AddListener(ReturnToTitle);
            if (!web) victoryItems[2].onClick.AddListener(manager.QuitGameButton);
            Fit();
        }

        void OnEnable()
        {
            manager.GameEnded += Ended;
#if UNITY_WEBGL && !UNITY_EDITOR
            // Let Cursor.lockState reflect the browser releasing the pointer.
            originalSticky = WebGLInput.stickyCursorLock;
            WebGLInput.stickyCursorLock = false;
#endif
        }

        void OnDisable()
        {
            if (manager) manager.GameEnded -= Ended;
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.stickyCursorLock = originalSticky;
#endif
            if (!paused) return;
            RestoreGlobals();
            if (Playing && !transitioning && player && motor && weapon && input)
            {
                RestorePlayer();
                if (music) music.LeavePause();
                if (pause) pause.gameObject.SetActive(false);
                if (settings) settings.SetActive(false);
                if (prompt && prompt.Open) prompt.Hide();
                ShowHud(true);
            }
        }

        static void Link(Button[] items, int count)
        {
            for (int i = 0; i < count; i++)
                items[i].navigation = new Navigation {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = items[(i + count - 1) % count],
                    selectOnDown = items[(i + 1) % count]
                };
        }

        void Fit()
        {
            lastSize = ((RectTransform)transform.parent).rect.size;
            if (lastSize.x <= 0 || lastSize.y <= 0) return;
            // The original HUD uses Match Width. Fit the approved columns on ultrawide screens too.
            Scale(pause, 850, 830);
            Scale(victory, 870, 860);
            float s = Mathf.Min(1f, lastSize.x / 1920f, lastSize.y / 1080f);
            localSettings.localScale = Vector3.one * s;
            localSettings.sizeDelta = lastSize / s;
        }

        void Scale(RectTransform root, float height, float width)
        {
            var column = (RectTransform)root.GetChild(root.childCount - 1);
            column.localScale = Vector3.one * Mathf.Min(1f,lastSize.y / height,lastSize.x / width);
        }

        static bool TogglePressed()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
            foreach (var pad in Gamepad.all)
                if (pad.startButton.wasPressedThisFrame) return true;
            return false;
        }

        // Browser Escape can release a captured pointer without delivering a key.
        // Never infer pause from an initial, not-yet-granted lock.
        public static bool LostPointer(bool browser, bool previouslyLocked, bool nowLocked)
            => browser && previouslyLocked && !nowLocked;

        void Update()
        {
            if (transitioning || !Playing) return;
            if (paused)
            {
                if (InSettings || prompt.Open) return;
                if (TogglePressed()) Resume();
                return;
            }
            bool nowLocked = Cursor.lockState == CursorLockMode.Locked;
            bool lost = LostPointer(Application.platform == RuntimePlatform.WebGLPlayer, locked, nowLocked);
            locked = nowLocked;
            if (TogglePressed() || lost) Pause(lost);
        }

        void LateUpdate()
        {
            if (transitioning || (!paused && !victory.gameObject.activeSelf)) return;
            if (lastSize != ((RectTransform)transform.parent).rect.size) Fit();
            if (InSettings)
            {
                if (prompt.Open && promptMessage.text == "Save all changes before returning to the main menu?")
                    prompt.SetBody("Save all changes before returning to Pause?");
                return;
            }
            if (prompt.Open) return;
            var system = EventSystem.current;
            if (!system || system.alreadySelecting) return;
            Transform group = paused ? pause : victory;
            var go = system.currentSelectedGameObject;
            if (go && go.transform.IsChildOf(group) && go.TryGetComponent(out Button b) && b.isActiveAndEnabled)
                last = b;
            else if (last && last.isActiveAndEnabled) last.Select();
        }

        void ShowHud(bool restore)
        {
            for (int i = 0; i < hud.Length; i++)
            {
                if (!hud[i]) continue;
                if (!restore) hudVisible[i] = hud[i].activeSelf;
                hud[i].SetActive(restore && hudVisible[i]);
            }
        }

        void ClearActions()
        {
            input.MoveInput(Vector2.zero);
            input.LookInput(Vector2.zero);
            input.JumpInput(false);
            input.SprintInput(false);
            input.ShootInput(false);
            input.ZoomInput(false);
        }

        void Pause(bool lost)
        {
            if (paused || !Playing || transitioning) return;
            paused = true;
            oldTime = Time.timeScale;
            listenerPaused = AudioListener.pause;
            oldCursor = input.cursorLocked;
            oldLook = input.cursorInputForLook;
            bool relock = oldCursor && (lost || Application.platform == RuntimePlatform.WebGLPlayer);
            oldLock = relock ? CursorLockMode.Locked : Cursor.lockState;
            oldVisible = !relock && Cursor.visible;
            hadInput = player.inputIsActive;
            motorWasOn = motor.enabled;
            weaponWasOn = weapon.enabled;
            if (hadInput) player.DeactivateInput();
            motor.enabled = false;
            weapon.enabled = false;
            input.cursorLocked = input.cursorInputForLook = false;
            ClearActions();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            locked = false;
            Time.timeScale = 0;
            music.EnterPause();
            AudioListener.pause = true;
            ShowHud(false);
            pause.gameObject.SetActive(true);
            Focus(pauseItems[0]);
        }

        void Focus(Selectable item)
        {
            last = item;
            if (EventSystem.current && !EventSystem.current.alreadySelecting) item.Select();
        }

        void RestoreGlobals()
        {
            paused = false;
            Time.timeScale = oldTime;
            AudioListener.pause = listenerPaused;
        }

        void RestorePlayer()
        {
            input.cursorLocked = oldCursor;
            input.cursorInputForLook = oldLook;
            Cursor.lockState = oldLock;
            Cursor.visible = oldVisible;
            ClearActions();
            motor.enabled = motorWasOn;
            weapon.enabled = weaponWasOn;
            if (hadInput) player.ActivateInput();
        }

        void Resume()
        {
            if (!paused || transitioning || !Playing || InSettings || prompt.Open) return;
            pause.gameObject.SetActive(false);
            ShowHud(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            RestoreGlobals();
            RestorePlayer();
            music.LeavePause();
        }

        void OpenSettings()
        {
            if (!paused || prompt.Open || InSettings) return;
            pause.gameObject.SetActive(false);
            settings.SetActive(true);
            Focus(firstSetting);
        }

        // Connected to the copied Back event before SettingsFooter captures it.
        public void CloseSettings()
        {
            if (!paused || !InSettings || transitioning) return;
            settings.SetActive(false);
            music.RefreshLevels();
            pause.gameObject.SetActive(true);
            Focus(pauseItems[1]);
        }

        void AskRestart() => Confirm(pauseItems[2], "Restart level?", "Restart", Restart);
        void AskMenu() => Confirm(pauseItems[3], "Return to Main Menu?", "Main Menu", ReturnToTitle);
        void Confirm(Button origin, string title, string accept, System.Action action)
        {
            if (!paused || !Playing || prompt.Open || InSettings || transitioning) return;
            prompt.Show(title, "Your current run will end. Unsaved progress will be lost.",
                "Cancel", () => Focus(origin), accept, action);
        }

        void Ended()
        {
            if (paused)
            {
                RestoreGlobals();
                pause.gameObject.SetActive(false);
                settings.SetActive(false);
                if (prompt.Open) prompt.Hide();
                ShowHud(true);
            }
            music.StopBoth();
            if (manager.State != GameManager.GameState.Victory) return;
            // GameManager still activates its original victory text object after the event.
            oldWin.enabled = false;
            ShowHud(false);
            victory.gameObject.SetActive(true);
            Focus(victoryItems[0]);
        }

        bool BeginExit()
        {
            if (transitioning) return false;
            transitioning = true;
            if (paused) RestoreGlobals();
            Time.timeScale = 1f;
            music.StopBoth();
            return true;
        }

        void Restart()
        {
            if (BeginExit()) manager.RestartLevelButton();
        }

        void ReturnToTitle()
        {
            if (BeginExit()) SceneManager.LoadScene("MainMenu");
        }
    }
}
