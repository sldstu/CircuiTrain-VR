using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The lab's PCs on the circuit being worked on. With the lab breaker off every screen and
    /// power light goes dark; when it comes back on each PC boots (a dark start-up screen with a
    /// loading bar), a moment apart, then shows its desktop. Presentation only: what the breaker
    /// is doing comes from the replayed board.
    /// </summary>
    public sealed class LabComputers : MonoBehaviour
    {
        [SerializeField] Renderer[] screens=new Renderer[0];
        [SerializeField] Renderer[] lights=new Renderer[0];
        [SerializeField] Material screenOff, screenBoot, screenDesktop, lightOn, lightOff;
        const float BootSeconds=2.2f, Stagger=.12f;
        bool powered=true;
        float poweredAt=-100;

        public bool Powered => powered;
        public int Count => screens.Length;

        public void Configure(Renderer[] screenRenderers,Renderer[] lightRenderers,Material off,Material boot,Material desktop,Material on,Material dark)
        {
            screens=screenRenderers; lights=lightRenderers; screenOff=off; screenBoot=boot; screenDesktop=desktop; lightOn=on; lightOff=dark;
            Show(true);
        }
        /// <summary>Power to the lab's outlets. <paramref name="instant"/> skips the boot (when a mission opens).</summary>
        public void SetPowered(bool on,bool instant=false)
        {
            if(on==powered && !instant) return;
            powered=on; poweredAt=instant ? -100:Time.unscaledTime;
            Show(instant);
        }
        void Update() { if(powered && Time.unscaledTime-poweredAt<BootSeconds+Stagger*screens.Length+.1f) Show(false); }
        void Show(bool instant)
        {
            for(int i=0;i<screens.Length;i++) {
                if(screens[i]==null) continue;
                float since=Time.unscaledTime-poweredAt-i*Stagger;
                var material=!powered ? screenOff:instant || since>=BootSeconds ? screenDesktop:since>=0 ? screenBoot:screenOff;
                if(screens[i].sharedMaterial!=material) screens[i].sharedMaterial=material;
            }
            foreach(var light in lights) if(light!=null) light.sharedMaterial=powered ? lightOn:lightOff;
        }
    }
}
