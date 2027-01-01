using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace SharpShooter.Finish
{
    public sealed class GraphicsPicker : MonoBehaviour
    {
        [SerializeField] RectTransform card;
        [SerializeField] TMP_Text title, hint;
        [SerializeField] Button[] buttons;
        [SerializeField] TMP_Text[] captions;
        [SerializeField] Button cancel, outside;
        GraphicsPage page;
        int row;
        Button caller;
        readonly List<Button> available=new List<Button>(9);
        public bool Open => gameObject.activeSelf;

        void Awake()
        {
            for (int i=0;i<buttons.Length;i++)
            {
                int index=i;
                buttons[i].onClick.AddListener(()=>SelectOption(index));
            }
            cancel.onClick.AddListener(Cancel);
            outside.onClick.AddListener(Cancel);
        }
        public void Show(GraphicsPage owner,int kind,int old,Button source)
        {
            page=owner;
            caller=source;
            row=kind;
            string[] options=page.Options(kind);
            title.text=GraphicsPage.Names[kind]; hint.text=page.Hint(kind);
            card.sizeDelta=new Vector2(900,286+options.Length*72);
            available.Clear();
            for (int i=0;i<buttons.Length;i++)
            {
                bool used=i<options.Length;
                buttons[i].gameObject.SetActive(used);
                if (!used) continue;
                bool supported=owner.Available(row,i);
                captions[i].text=options[i]+(supported ? i==old ? "    (Selected)" : "" : "   (Unavailable)");
                captions[i].color=!supported ? new Color32(136,157,181,255) :
                    i==old ? new Color32(92,235,255,255) : new Color32(234,245,255,255);
                buttons[i].interactable=supported;
                if (supported) available.Add(buttons[i]);
            }
            available.Add(cancel);
            for (int i=0;i<available.Count;i++)
            {
                var prev=available[(i+available.Count-1)%available.Count];
                var next=available[(i+1)%available.Count];
                available[i].navigation=new Navigation { mode=Navigation.Mode.Explicit,
                    selectOnUp=prev,selectOnDown=next,selectOnLeft=prev,selectOnRight=next };
            }
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            (old>=0 && old<options.Length && buttons[old].interactable ? buttons[old] : available[0]).Select();
        }
        void LateUpdate()
        {
            var es=EventSystem.current;
            if (!es || es.alreadySelecting) return;
            var focus=es.currentSelectedGameObject;
            if (!focus || !focus.transform.IsChildOf(card)) cancel.Select();
        }
        void SelectOption(int index)
        {
            if (!Open || !page || !page.isActiveAndEnabled) return;
            page.Choose(row,index);
            Close(true);
        }
        public void Cancel()=>Close(true);
        public void Close(bool focus)
        {
            gameObject.SetActive(false);
            if (focus && caller && caller.isActiveAndEnabled) caller.Select();
        }
#if UNITY_EDITOR
        public void Configure(RectTransform panel,TMP_Text heading,TMP_Text note,Button[] items,TMP_Text[] texts,Button dismiss,Button backdrop)
        {
            card=panel; title=heading; hint=note; buttons=items; captions=texts; cancel=dismiss; outside=backdrop;
        }
#endif
    }
}
