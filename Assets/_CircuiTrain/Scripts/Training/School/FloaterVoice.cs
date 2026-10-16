using UnityEngine;

namespace CircuiTrain.Training
{
    public enum FloaterCue { Entrance, Laugh, Hurt, Angry, Defeat }

    /// <summary>
    /// The Floater's voice, synthesized (nothing recorded): a hollow, breathy wail of odd harmonics
    /// with a slow waver, over the hiss of air and a faint glassy shimmer. It rises as it seeps out of
    /// the metal, laughs "hoo-hoo-hoo", yelps when a bond is proved, moans when cornered, and sinks
    /// away in a long fading "ooooh" at the end. Each clip is made once and kept.
    /// </summary>
    public static class FloaterVoice
    {
        const int Rate=22050;
        static readonly AudioClip[] clips=new AudioClip[5];

        public static AudioClip Clip(FloaterCue cue)
        {
            int index=(int)cue;
            if(clips[index]==null) clips[index]=Create(cue);
            return clips[index];
        }

        static AudioClip Create(FloaterCue cue)
        {
            float length=cue switch { FloaterCue.Entrance=>1.9f, FloaterCue.Laugh=>1.45f, FloaterCue.Hurt=>.75f, FloaterCue.Angry=>.95f, _=>2.6f };
            var data=new float[Mathf.CeilToInt(Rate*length)];
            var random=new System.Random(37+(int)cue);
            switch(cue) {
                case FloaterCue.Entrance:
                    // "Wooo-OOO-ooo": a hollow wail rising out of a breath, with a shimmer as it takes shape.
                    Breath(data,0,1.8f,.22f,random);
                    Wail(data,.1f,1.7f,170,360,1,5.5f,.05f,true);
                    Shimmer(data,.5f,1.3f,1250,.14f);
                    break;
                case FloaterCue.Laugh:
                    // "Hoo-hoo-hoo-hooo", each syllable a little lower and breathier.
                    for(int i=0;i<4;i++) {
                        float start=i*.3f, f=430-i*34;
                        Wail(data,start,i==3 ? .55f:.22f,f,f-40,.85f,9,.04f,false);
                        Breath(data,start,.18f,.12f,random);
                    }
                    break;
                case FloaterCue.Hurt:
                    // A sharp "OOH!" that drops away, a crackle through it.
                    Breath(data,0,.35f,.3f,random);
                    Wail(data,0,.7f,540,200,1,12,.07f,false);
                    break;
                case FloaterCue.Angry:
                    // A low, hollow moan.
                    Wail(data,0,.9f,140,118,.95f,4,.03f,false);
                    Breath(data,0,.9f,.2f,random);
                    break;
                default:
                    // "Ooooooh..." sinking away, ending in a soft hiss and a last glint.
                    Wail(data,0,2.3f,360,85,1,4,.06f,false);
                    Breath(data,1.5f,1.05f,.26f,random);
                    Shimmer(data,1.8f,.75f,1650,.1f);
                    break;
            }
            float peak=.001f; foreach(var s in data) peak=Mathf.Max(peak,Mathf.Abs(s));
            for(int i=0;i<data.Length;i++) data[i]=data[i]/peak*.85f;
            var clip=AudioClip.Create("Floater "+cue.ToString().ToLowerInvariant(),data.Length,1,Rate,false);
            clip.SetData(data,0); return clip;
        }

        /// <summary>
        /// A hollow tone gliding from <paramref name="fromHz"/> to <paramref name="toHz"/>: odd harmonics only,
        /// like air across a pipe, wavering slowly; <paramref name="swell"/> rises and falls in the middle.
        /// </summary>
        static void Wail(float[] data,float start,float length,float fromHz,float toHz,float amp,float vibratoHz,float vibrato,bool swell)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            double phase=0;
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n, t=(float)i/Rate;
                float f=Mathf.Lerp(fromHz,toHz,swell ? Mathf.Sin(u*Mathf.PI*.5f):u)*(1+vibrato*Mathf.Sin(2*Mathf.PI*vibratoHz*t));
                if(swell && u>.6f) f=Mathf.Lerp(toHz,fromHz*1.3f,(u-.6f)/.4f);
                phase+=2*System.Math.PI*f/Rate;
                float v=(float)(System.Math.Sin(phase)+.32*System.Math.Sin(3*phase)+.12*System.Math.Sin(5*phase));
                float envelope=Mathf.Clamp01(u/.15f)*Mathf.Clamp01((1-u)/.3f);
                data[a+i]+=v*envelope*amp*.3f;
            }
        }
        /// <summary>Breath: soft low-passed noise.</summary>
        static void Breath(float[] data,float start,float length,float amp,System.Random random)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            float y=0;
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n;
                y+=(((float)random.NextDouble()*2-1)-y)*.09f;
                float envelope=Mathf.Clamp01(u/.1f)*Mathf.Clamp01((1-u)/.25f);
                data[a+i]+=y*envelope*amp;
            }
        }
        /// <summary>A glassy shimmer: a few high partials ringing out.</summary>
        static void Shimmer(float[] data,float start,float length,float baseHz,float amp)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n, t=(float)i/Rate;
                float v=Mathf.Sin(2*Mathf.PI*baseHz*t)+.6f*Mathf.Sin(2*Mathf.PI*baseHz*1.5f*t)+.4f*Mathf.Sin(2*Mathf.PI*baseHz*2.03f*t);
                float envelope=Mathf.Clamp01(u/.05f)*Mathf.Exp(-u*3.5f)*(.6f+.4f*Mathf.Sin(2*Mathf.PI*7*t));
                data[a+i]+=v*envelope*amp;
            }
        }
    }
}
