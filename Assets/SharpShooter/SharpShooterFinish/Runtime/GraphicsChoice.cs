using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace SharpShooter.Finish
{
    // Horizontal input steps through options. Clicking the value opens the whole list.
    [DisallowMultipleComponent, RequireComponent(typeof(Button))]
    public sealed class GraphicsChoice : MonoBehaviour, IMoveHandler
    {
        [SerializeField] GraphicsPage page;
        [SerializeField] int row;
        [SerializeField] Button main, left, right;
        [SerializeField] TMP_Text label, value;
        public Button Control => main;
        public TMP_Text Value => value;

        void OnEnable()
        {
            main.onClick.AddListener(Open);
            left.onClick.AddListener(Previous);
            right.onClick.AddListener(Next);
        }
        void OnDisable()
        {
            main.onClick.RemoveListener(Open);
            left.onClick.RemoveListener(Previous);
            right.onClick.RemoveListener(Next);
        }
        void Open() => page.Open(row);
        void Previous() => Step(-1);
        void Next() => Step(1);
        void Step(int direction)
        {
            if (!main.IsInteractable()) return;
            main.Select();
            page.Step(row,direction);
        }
        public void OnMove(AxisEventData data)
        {
            if (data.moveDir == MoveDirection.Left) Previous();
            else if (data.moveDir == MoveDirection.Right) Next();
            else return;
            data.Use();
        }
        public void Refresh(string text, bool enabledRow)
        {
            value.text = text;
            main.interactable = enabledRow;
            left.gameObject.SetActive(enabledRow);
            right.gameObject.SetActive(enabledRow);
            label.alpha = enabledRow ? 1f : .63f;
            value.alpha = enabledRow ? 1f : .7f;
        }
#if UNITY_EDITOR
        public void Configure(GraphicsPage owner,int index,Button button,Button minus,Button plus,TMP_Text caption,TMP_Text text)
        {
            page=owner; row=index; main=button; left=minus; right=plus; label=caption; value=text;
        }
#endif
    }
}
