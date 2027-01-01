using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SharpShooter.UI;
using P = SharpShooter.Finish.GraphicsProfile;

namespace SharpShooter.Finish
{
    [DisallowMultipleComponent]
    public sealed class GraphicsPage : SettingsSection
    {
        public static readonly string[] Names = {"Quality preset","Render scale","Anti-aliasing","AA quality","Shadow quality","Post-processing","Frame limit"};
        static readonly string[] Levels = {"Low","Medium","High"};
        static readonly string[] Effects = {"Off","Low","Medium","High"};
        static readonly string[] Methods = {"Off","FXAA","SMAA","MSAA","TAA"};
        static readonly string[] Counts = {"2x","4x","8x"};
        static readonly string[] Frames = {"30 FPS","60 FPS","90 FPS","120 FPS","144 FPS","165 FPS","240 FPS","Uncapped"};
        [SerializeField] GraphicsChoice[] choices;
        [SerializeField] Slider scale;
        [SerializeField] TMP_Text percent;
        [SerializeField] Image[] bars;
        [SerializeField] Button tab, back;
        [SerializeField] GraphicsPicker picker;
        [SerializeField] ArenaGraphics output;
        [SerializeField] GameObject shade;
        P saved, draft;
        int samples=8;
        public override string SectionTitle => "Graphics";
        public override Selectable LastControl => choices[P.Web ? P.Post : P.Limit].Control;
        public override bool HasChanges => !draft.Same(saved);
        public override string PreferenceKey => P.Key;
        public override string EncodeDraft() => JsonUtility.ToJson(draft);
        public override void LoadSaved()
        {
            samples=P.SupportedSamples();
            saved=P.Load();
            saved.FitDevice(samples);
            Write(saved);
        }
        public override void RestoreDefaults() => Write(P.Defaults);
        public override void Discard() => Write(saved);
        public override void Accept()
        {
            saved=draft;
            if (output) output.ApplyLimit(saved);
        }
        void OnEnable()
        {
            shade.SetActive(true);
            scale.onValueChanged.AddListener(ChangeScale);
        }
        void OnDisable()
        {
            if (shade) shade.SetActive(false);
            if (scale) scale.onValueChanged.RemoveListener(ChangeScale);
            if (picker && picker.Open) picker.Close(false);
        }
        void ChangeScale(float x) => Choose(P.Scale,Mathf.RoundToInt(x)*5);
        public string[] Options(int row)
        {
            switch(row)
            {
                case P.Preset: return Levels;
                case P.Method: return Methods;
                case P.Detail: return draft.method==P.MSAA ? Counts : Levels;
                case P.Limit: return Frames;
                default: return Effects;
            }
        }
        public string Hint(int row)
        {
            switch(row)
            {
                case P.Preset: return "Pick a starting point. You can adjust individual settings afterwards.";
                case P.Method: return samples<2
                    ? "MSAA is unavailable on this device. TAA is unavailable with the weapon camera stack."
                    : "Smooth jagged edges. TAA is unavailable with the weapon camera stack.";
                case P.Detail: return draft.method==P.MSAA ? "More samples improve geometry edges at a higher GPU cost." : "Higher quality detects more edges.";
                case P.Shadows: return "Change shadow distance and detail.";
                case P.Post: return "Adjust bloom and other effects independently of anti-aliasing.";
                default: return "Set a desktop frame cap. The quality preset leaves this limit unchanged.";
            }
        }
        public bool Available(int row,int index)
        {
            if (row==P.Method) return index<=P.MSAA && (index!=P.MSAA || samples>=2);
            if (row==P.Detail && draft.method==P.MSAA) return (2<<index)<=samples;
            return row!=P.Limit || !P.Web;
        }
        public void Step(int row,int delta)
        {
            if (picker.Open) return;
            int i=draft.Get(row), n=Options(row).Length;
            if (i<0 && delta<0) i=0;
            for (int attempt=0;attempt<n;attempt++)
            {
                i=(i+n+delta)%n;
                if (!Available(row,i)) continue;
                Choose(row,i);
                return;
            }
        }
        public void Open(int row)
        {
            if (!picker.Open) picker.Show(this,row,draft.Get(row),choices[row].Control);
        }
        public void Choose(int row,int index)
        {
            if (!Available(row,index)) return;
            var next=draft;
            next.Set(row,index);
            next.FitDevice(samples);
            if (next.Same(draft) || !next.Valid) return;
            Write(next);
            NotifyChanged();
        }

        static void LinkVertical(Selectable item,Selectable up,Selectable down)
        {
            var nav=item.navigation;
            nav.mode=Navigation.Mode.Explicit;
            nav.selectOnUp=up;
            nav.selectOnDown=down;
            item.navigation=nav;
        }
        void Write(P p)
        {
            draft=p;
            scale.SetValueWithoutNotify(p.scale/5);
            percent.text=p.scale+"%";
            int preset=p.PresetIndex;
            for (int i=0;i<bars.Length;i++)
            {
                bars[i].gameObject.SetActive(preset>=0);
                var pos=bars[i].rectTransform.anchoredPosition;
                pos.x=(preset==1 ? -67f : preset==0 ? -41f : -47f)+i*10f;
                bars[i].rectTransform.anchoredPosition=pos;
                bars[i].color=i<=preset ? new Color32(92,235,255,255) : new Color32(39,69,98,255);
            }
            choices[0].Value.rectTransform.anchoredPosition=new Vector2(preset<0 ? 0f : 22f,0);
            Selectable previous=tab;
            for (int i=0;i<choices.Length;i++)
            {
                Selectable current;
                if (i==P.Scale) current=scale;
                else
                {
                    bool fixedAA=i==P.Detail && p.method<P.SMAA;
                    bool fixedLimit=i==P.Limit && P.Web;
                    int index=p.Get(i);
                    string label=fixedLimit ? "Browser" : fixedAA ? (p.method==P.FXAA ? "Fixed" : "Off") :
                        index<0 ? "Custom" : Options(i)[index];
                    bool active=!fixedAA && !fixedLimit;
                    choices[i].Refresh(label,active);
                    if (!active) continue;
                    current=choices[i].Control;
                }
                LinkVertical(previous,previous.navigation.selectOnUp,current);
                LinkVertical(current,previous,back);
                previous=current;
            }
        }
#if UNITY_EDITOR
        public void Configure(GraphicsChoice[] items,Slider slider,TMP_Text readout,Image[] meter,Button ownTab,
                              Button backButton,GraphicsPicker list,ArenaGraphics runtime,GameObject underlay)
        {
            choices=items; scale=slider; percent=readout; bars=meter; tab=ownTab; back=backButton;
            picker=list; output=runtime; shade=underlay;
            saved=P.Defaults;
            Write(saved);
        }
#endif
    }
}
