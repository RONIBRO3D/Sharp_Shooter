using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Unity.Cinemachine;
#if UNITY_WEBGL && !UNITY_EDITOR
using UnityEngine.SceneManagement;
#endif

namespace SharpShooter.Finish
{
    // Only the existing GameOverPresentation.Show activates this component.
    // This overlay never decides whether the player died or won.
    [DisallowMultipleComponent]
    public sealed class DefeatOverlay : MonoBehaviour
    {
        [SerializeField] Image shade, quitCaption;
        [SerializeField] Sprite menuCaption;
        [SerializeField] CanvasGroup shield,title,restartGroup,quitGroup;
        [SerializeField] Button restart, quit;
        [SerializeField] GameObject[] hud;
        // Retain the reference for the original LevelBuilder verification.
        // Camera timing belongs to Cinemachine and GameOverPresentation.
        [SerializeField, Tooltip("For scene verification. The overlay never changes the camera blend.")]
        CinemachineBrain brain;
        [Header("Game Over UI")]
        [SerializeField, Range(0f, 3f), Tooltip("Optional wait before the overlay starts. Zero keeps the existing animation timing. The camera and game-over sound start immediately.")]
        float revealDelay = 0f;
        readonly Vector2 anchor=new Vector2(.2578125f,.5f);
        bool[] visible;
        bool ready;
        double start;
        Vector2 size;

        void Awake()
        {
            visible=new bool[hud.Length];
#if UNITY_WEBGL && !UNITY_EDITOR
            // A browser cannot close its host tab. Return to the existing menu.
            quitCaption.sprite=menuCaption;
            quitCaption.rectTransform.sizeDelta=new Vector2(404,64);
            quit.onClick=new Button.ButtonClickedEvent();
            quit.onClick.AddListener(ReturnToMenu);
#endif
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        void ReturnToMenu() => SceneManager.LoadScene("MainMenu");
#endif
        void OnEnable()
        {
            start=Time.unscaledTimeAsDouble + Mathf.Max(0f,revealDelay);
            ready=false;
            for(int i=0;i<hud.Length;i++)
            {
                if (!hud[i]) continue;
                visible[i]=hud[i].activeSelf;
                hud[i].SetActive(false);
            }
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            Allow(false);
            Paint(0f);
        }
        void Allow(bool value)
        {
            restartGroup.interactable=quitGroup.interactable=value;
            restartGroup.blocksRaycasts=quitGroup.blocksRaycasts=value;
        }
        void OnDisable()
        {
            if (visible==null || !gameObject.scene.isLoaded || !transform.parent || !transform.parent.gameObject.activeInHierarchy) return;
            for(int i=0;i<hud.Length;i++) if (hud[i] && visible[i]) hud[i].SetActive(true);
        }
        static float Ease(float v) { float k=1f-Mathf.Clamp01(v);return 1f-k*k*k; }
        void Place(CanvasGroup item, float y, float a, float s, bool stamp=false)
        {
            var r=(RectTransform)item.transform;
            r.anchorMin=r.anchorMax=anchor;
            item.alpha=a;
            r.localScale=Vector3.one*(s*(stamp ? 1f+.125f*(1f-a) : 1f));
            r.anchoredPosition=new Vector2(0,s*(y-(stamp ? 0 : 24f*(1f-a))));
        }
        void Paint(float t)
        {
            size=((RectTransform)transform).rect.size;
            float s=Mathf.Min(1f,Mathf.Min(size.y/803f,size.x/1340f));
            shade.color=new Color(1,1,1,Ease((t-.08f)/.35f));
            Place(shield,295.5f,Ease((t-.15f)/.33f),s,true);
            Place(title,70.5f,Ease((t-.19f)/.32f),s);
            float a=Ease((t-.31f)/.28f);
            Place(restartGroup,-184.5f,a,s);
            Place(quitGroup,-301.5f,a,s);
        }
        void Update()
        {
            if (!ready)
            {
                float t=(float)(Time.unscaledTimeAsDouble-start);
                Paint(t);
                if (t<.59f) return;
                ready=true;
                Allow(true);
                restart.Select();
            }
            else if (size!=((RectTransform)transform).rect.size) Paint(1);
            var es=EventSystem.current;
            if (es && !es.alreadySelecting && es.currentSelectedGameObject!=restart.gameObject &&
                es.currentSelectedGameObject!=quit.gameObject) restart.Select();
        }
#if UNITY_EDITOR
        public void Configure(Image screen,CanvasGroup badge,CanvasGroup logo,Button primary,Button secondary,
            Image caption,Sprite webText,GameObject[] gameplay,CinemachineBrain owner)
        {
            shade=screen; shield=badge; title=logo; restart=primary; quit=secondary;
            restartGroup=primary.GetComponent<CanvasGroup>(); quitGroup=secondary.GetComponent<CanvasGroup>();
            quitCaption=caption; menuCaption=webText; hud=gameplay; brain=owner;
        }
#endif
    }
}
