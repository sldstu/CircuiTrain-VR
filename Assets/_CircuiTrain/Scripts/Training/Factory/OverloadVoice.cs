using UnityEngine;

namespace CircuiTrain.Training
{
    public enum OverloadCue { Entrance, Laugh, Hurt, Angry, Defeat }

    /// <summary>
    /// Lord Overload's voice, synthesized (nothing recorded): a deep chest voice laced with the buzz of
    /// an overloaded transformer, 60 and 120 Hz hum under every syllable, and a crackle when it strains.
    /// He arrives with a rising "HOOOO" over the hum, laughs a slow, heavy "HO. HO. HO.", grunts when
    /// a fix lands, growls when cornered, and at the end his voice winds down like a motor losing its
    /// supply. Each clip is made once and kept.
    /// </summary>
    public static class OverloadVoice
    {
        const int Rate=22050;
        static readonly AudioClip[] clips=new AudioClip[5];

        public static AudioClip Clip(OverloadCue cue)
        {
            int index=(int)cue;
            if(clips[index]==null) clips[index]=Create(cue);
            return clips[index];
        }

        static AudioClip Create(OverloadCue cue)
        {
            float length=cue switch { OverloadCue.Entrance=>2.2f, OverloadCue.Laugh=>1.9f, OverloadCue.Hurt=>.7f, OverloadCue.Angry=>1.1f, _=>3.0f };
            var data=new float[Mathf.CeilToInt(Rate*length)];
            var random=new System.Random(53+(int)cue);
            switch(cue) {
                case OverloadCue.Entrance:
                    // The hum swells first, then "HOOOO-ah", deep and rising, crackling at its peak.
                    Hum(data,0,2.2f,.35f,1,true);
                    Voice(data,.35f,1.6f,62,96,1,.9f);
                    Crackle(data,1.1f,.6f,.22f,random);
                    break;
                case OverloadCue.Laugh:
                    // "HO. HO. HO.", slow and heavy, each a little lower, the hum under it.
                    Hum(data,0,1.9f,.18f,.8f,false);
                    for(int i=0;i<3;i++) {
                        float start=i*.55f, f=88-i*7;
                        Voice(data,start,.38f,f,f-10,1,.7f);
                        Crackle(data,start+.05f,.12f,.12f,random);
                    }
                    break;
                case OverloadCue.Hurt:
                    // "UGH!": a short grunt that drops, the hum stuttering.
                    Voice(data,0,.55f,120,70,1,.8f);
                    Hum(data,0,.7f,.22f,1.3f,false);
                    Crackle(data,0,.35f,.3f,random);
                    break;
                case OverloadCue.Angry:
                    // A low growl over a hum that strains upward.
                    Voice(data,0,1.0f,58,64,.9f,1.1f);
                    Hum(data,0,1.1f,.3f,1.15f,true);
                    break;
                default:
                    // "Nooooo..." winding down like a motor losing its supply: pitch and hum both sink away.
                    Voice(data,0,2.4f,92,34,1,.8f);
                    Wind(data,0,3.0f,.3f);
                    Crackle(data,1.6f,1.0f,.18f,random);
                    break;
            }
            float peak=.001f; foreach(var s in data) peak=Mathf.Max(peak,Mathf.Abs(s));
            for(int i=0;i<data.Length;i++) data[i]=data[i]/peak*.85f;
            var clip=AudioClip.Create("Lord Overload "+cue.ToString().ToLowerInvariant(),data.Length,1,Rate,false);
            clip.SetData(data,0); return clip;
        }

        /// <summary>
        /// A chest voice gliding from <paramref name="fromHz"/> to <paramref name="toHz"/>: a rich pulse
        /// shaped by a low "o" formant, with a rough buzz riding on it (<paramref name="buzz"/>).
        /// </summary>
        static void Voice(float[] data,float start,float length,float fromHz,float toHz,float amp,float buzz)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            double phase=0;
            float low=0, band=0;
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n, t=(float)i/Rate;
                float f=Mathf.Lerp(fromHz,toHz,u)*(1+.012f*Mathf.Sin(2*Mathf.PI*5*t));
                phase+=2*System.Math.PI*f/Rate;
                // A glottal-like pulse: many harmonics, falling off.
                float pulse=0; for(int h=1;h<=9;h++) pulse+=(float)System.Math.Sin(h*phase)/h;
                // A two-pole "o" formant around 450 Hz, by a simple state-variable filter.
                float k=2*Mathf.Sin(Mathf.PI*450f/Rate);
                low+=k*band; float high=pulse-low-.5f*band; band+=k*high;
                float growl=1+buzz*.35f*Mathf.Sign(Mathf.Sin(2*Mathf.PI*60*t))*Mathf.Clamp01(u*3);
                float envelope=Mathf.Clamp01(u/.08f)*Mathf.Clamp01((1-u)/.25f);
                data[a+i]+=(low*.6f+band*.9f)*growl*envelope*amp*.12f;
            }
        }
        /// <summary>Mains hum: 60 Hz and its buzzy harmonics, swelling if asked, <paramref name="pitch"/> times higher.</summary>
        static void Hum(float[] data,float start,float length,float amp,float pitch,bool swell)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n, t=(float)i/Rate, f=60*pitch;
                float v=Mathf.Sin(2*Mathf.PI*f*t)+.7f*Mathf.Sin(2*Mathf.PI*2*f*t)+.25f*Mathf.Sign(Mathf.Sin(2*Mathf.PI*2*f*t));
                float envelope=swell ? Mathf.SmoothStep(0,1,u*1.4f)*Mathf.Clamp01((1-u)/.15f):Mathf.Clamp01(u/.05f)*Mathf.Clamp01((1-u)/.2f);
                data[a+i]+=v*envelope*amp*.25f;
            }
        }
        /// <summary>A hum running down: its pitch and level falling to nothing, like a motor switched off.</summary>
        static void Wind(float[] data,float start,float length,float amp)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            double phase=0;
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n;
                float f=Mathf.Lerp(120,18,Mathf.Pow(u,.7f));
                phase+=2*System.Math.PI*f/Rate;
                float v=(float)(System.Math.Sin(phase)+.5*System.Math.Sign(System.Math.Sin(phase)));
                data[a+i]+=v*(1-u)*(1-u)*amp*.3f;
            }
        }
        /// <summary>Electric crackle: sparse sharp clicks with a hiss between them.</summary>
        static void Crackle(float[] data,float start,float length,float amp,System.Random random)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            float y=0;
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n;
                y+=(((float)random.NextDouble()*2-1)-y)*.6f;
                float click=random.NextDouble()<.0025 ? ((float)random.NextDouble()*2-1)*3:0;
                data[a+i]+=(y*.25f+click)*Mathf.Clamp01(u/.1f)*Mathf.Clamp01((1-u)/.3f)*amp;
            }
        }
    }
}
