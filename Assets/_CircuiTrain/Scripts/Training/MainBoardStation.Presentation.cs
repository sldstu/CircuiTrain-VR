using CircuiTrain.UI.Audio;
using UnityEngine;

namespace CircuiTrain.Training
{
    public sealed partial class MainBoardStation
    {
        bool ownsCamera, framedHouse;
        Vector3 basePosition;
        Quaternion baseRotation;
        float homeFieldOfView, shakeUntil, shakeStrength, shakeLength;
        AudioSource effects;
        AudioClip bang, zap, beep, clack;
        float effectsVolume=.8f;
        public bool OwnsCamera => ownsCamera;

        // ---------------------------------------------------------------- camera
        void UpdateCamera()
        {
            if(!Active || CinematicOwned || Application.platform==RuntimePlatform.Android) { if(!CinematicOwned) ReleaseCamera(); else ownsCamera=false; return; }
            if(!ownsCamera) {
                ownsCamera=true; rig.SuspendFraming(true);
                if(homeFieldOfView<=0) homeFieldOfView=view.fieldOfView;
                basePosition=view.transform.position; baseRotation=view.transform.rotation;
            }
            Vector3 position; Quaternion rotation; float field;
            if(explainHeld) { position=explainPosition; rotation=explainRotation; field=explainField; }
            else if(Inspecting!=null) CloseLook(Inspecting.Value,out position,out rotation,out field);
            else Desired(Zone,out position,out rotation,out field);
            // Moving between the workshop and the house is a cut, not a 14 m swoop.
            if(OnHouse!=framedHouse) { framedHouse=OnHouse; basePosition=position; baseRotation=rotation; view.fieldOfView=field; }
            float ease=1-Mathf.Exp(-6.5f*Time.unscaledDeltaTime);
            basePosition=Vector3.Lerp(basePosition,position,ease);
            baseRotation=Quaternion.Slerp(baseRotation,rotation,ease);
            view.fieldOfView=Mathf.Lerp(view.fieldOfView,field,ease);
            var offset=Vector3.zero;
            if(Time.unscaledTime<shakeUntil) {
                float fade=(shakeUntil-Time.unscaledTime)/Mathf.Max(.01f,shakeLength);
                offset=new Vector3(Mathf.PerlinNoise(Time.unscaledTime*38,0)-.5f,Mathf.PerlinNoise(0,Time.unscaledTime*41)-.5f,0)*2*shakeStrength*fade;
            }
            view.transform.SetPositionAndRotation(basePosition+baseRotation*offset,baseRotation);
        }
        /// <summary>The desktop framing for one work zone: whole board, a device close-up or the wall panel.</summary>
        public void Desired(BoardZone zone,out Vector3 position,out Quaternion rotation,out float field)
        {
            if(OnHouse) { HouseFrame(zone,out position,out rotation,out field); return; }
            Vector3 focus; float pitch,distance; Vector2 viewport;
            switch(zone) {
                case BoardZone.Supply: case BoardZone.Switch: case BoardZone.Lamp:
                    focus=ZoneCentre(zone); pitch=60; distance=zone==BoardZone.Lamp ? .46f:.40f; field=34; viewport=new Vector2(.47f,.56f); break;
                case BoardZone.Panel:
                    focus=Board.SupplyPanel.position+Vector3.down*.02f; pitch=12; distance=.62f; field=36; viewport=new Vector2(.5f,.52f); break;
                default:
                    // Keeps the wall panel clear of the mission header, the board above the dialogue.
                    focus=Board.transform.position+new Vector3(-.02f,.04f,.07f); pitch=52; distance=1.30f; field=38; viewport=new Vector2(.42f,.52f); break;
            }
            rotation=Quaternion.Euler(pitch,0,0);
            float height=2*distance*Mathf.Tan(field*Mathf.Deg2Rad*.5f), width=height*Mathf.Max(.6f,view.aspect);
            position=focus-rotation*new Vector3((viewport.x-.5f)*width,(viewport.y-.5f)*height,distance);
        }
        /// <summary>A close look at one terminal: the screw, how the copper is hooked and any loose strands.</summary>
        public void CloseLook(BoardPoint point,out Vector3 position,out Quaternion rotation,out float field)
        {
            if(OnHouse) { HouseCloseLook(point,out position,out rotation,out field); return; }
            var focus=Board.TerminalPosition(point)+new Vector3(0,0,-.012f);
            const float pitch=62, distance=.17f; field=30;
            rotation=Quaternion.Euler(pitch,0,0);
            float height=2*distance*Mathf.Tan(field*Mathf.Deg2Rad*.5f);
            position=focus-rotation*new Vector3(0,.06f*height,distance);
        }
        void ReleaseCamera()
        {
            if(!ownsCamera) return;
            ownsCamera=false; rig.SuspendFraming(false);
            if(homeFieldOfView>0) view.fieldOfView=homeFieldOfView;
        }
        /// <summary>Takes the camera back after a cinematic without a jump.</summary>
        public void ResumeCamera() { basePosition=view.transform.position; baseRotation=view.transform.rotation; }
        public void Shake(float seconds,float strength) { if(!GameSettings.CameraShake) return; shakeLength=seconds; shakeUntil=Time.unscaledTime+seconds; shakeStrength=strength; }

        // ---------------------------------------------------------------- sound
        void BuildAudio()
        {
            effects=gameObject.AddComponent<AudioSource>(); effects.playOnAwake=false; effects.spatialBlend=0; effects.priority=70;
            var bank=Resources.Load<WorkshopSoundBank>("WorkshopAudio/WorkshopSoundBank");
            if(bank!=null) { effects.outputAudioMixerGroup=bank.effectsBus; effectsVolume=bank.volume; }
            bang=Synth("Short-circuit bang",.75f,(t,r)=> {
                float noise=(float)r.NextDouble()*2-1;
                return noise*Mathf.Exp(-t*9)*.75f+Mathf.Sin(t*2*Mathf.PI*58)*Mathf.Exp(-t*6)*.6f+(r.NextDouble()<.004 ? (float)r.NextDouble()*.6f:0);
            });
            zap=Synth("Live terminal zap",.42f,(t,r)=> {
                float buzz=Mathf.Sign(Mathf.Sin(t*2*Mathf.PI*120))*.35f+((float)r.NextDouble()*2-1)*.45f;
                return buzz*Mathf.Clamp01(t/.01f)*Mathf.Exp(-t*5);
            });
            beep=Synth("Continuity beep",.38f,(t,r)=>Mathf.Sin(t*2*Mathf.PI*2700)*.32f*Mathf.Clamp01(t/.01f)*Mathf.Clamp01((.38f-t)/.03f));
            clack=Synth("Breaker clack",.09f,(t,r)=>(((float)r.NextDouble()*2-1)*.6f+Mathf.Sin(t*2*Mathf.PI*900)*.5f)*Mathf.Exp(-t*55));
        }
        static AudioClip Synth(string name,float length,System.Func<float,System.Random,float> sample)
        {
            const int rate=22050; var random=new System.Random(name.GetHashCode());
            var data=new float[Mathf.CeilToInt(rate*length)];
            for(int i=0;i<data.Length;i++) data[i]=Mathf.Clamp(sample(i/(float)rate,random),-1,1);
            var clip=AudioClip.Create(name,data.Length,1,rate,false); clip.SetData(data,0); return clip;
        }
        void PlayClip(AudioClip clip,float volume)
        {
            if(clip==null || effects==null || UiSoundDirector.Instance?.Muted==true || !isActiveAndEnabled) return;
            effects.PlayOneShot(clip,volume*effectsVolume);
        }
        public void PlayBang() => PlayClip(bang,1);
        public void PlayZap() => PlayClip(zap,.9f);
        public void PlayBeep() => PlayClip(beep,.7f);
        public void PlayClack() => PlayClip(clack,.8f);
        void DisposeAudio() { foreach(var clip in new[]{bang,zap,beep,clack}) if(clip!=null) Destroy(clip); }
    }
}
