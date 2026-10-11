using UnityEngine;

namespace CircuiTrain.Training
{
    public enum RevvyCue { Entrance, Laugh, Hurt, Angry, Defeat, Boing, Whee }

    /// <summary>
    /// Revvy's voice and noises, synthesized (nothing recorded): a squeaky cartoon voice built from
    /// harmonics shaped by vowel formants, with a mains buzz through it, over the whine of a little
    /// motor revving. He revs up as he arrives, cackles "nyeh-heh-heh", yelps when zapped, growls,
    /// and winds down with a long "nooo" at the end. Each clip is made once and kept.
    /// </summary>
    public static class RevvyVoice
    {
        const int Rate=22050;
        static readonly AudioClip[] clips=new AudioClip[7];

        public static AudioClip Clip(RevvyCue cue)
        {
            int index=(int)cue;
            if(clips[index]==null) clips[index]=Create(cue);
            return clips[index];
        }

        static AudioClip Create(RevvyCue cue)
        {
            float length=cue switch { RevvyCue.Entrance=>1.4f, RevvyCue.Laugh=>1.55f, RevvyCue.Hurt=>.8f, RevvyCue.Angry=>.85f,
                RevvyCue.Defeat=>2.0f, RevvyCue.Boing=>.32f, _=>.5f };
            var data=new float[Mathf.CeilToInt(Rate*length)];
            var random=new System.Random(91+(int)cue);
            switch(cue) {
                case RevvyCue.Entrance:
                    // Vrrr-RRRM! then two squeaky "hee"s.
                    Motor(data,0,.78f,60,250,.55f,26);
                    Crackle(data,.05f,.65f,.22f,random);
                    Voice(data,.80f,.17f,880,990,330,300,2550,2700,1,7,.03f,.25f);
                    Voice(data,1.03f,.24f,950,1080,320,300,2600,2750,1,7,.03f,.25f);
                    break;
                case RevvyCue.Laugh:
                    // "Nyeh-heh-heh-heh-heh!" each syllable falling, the whole laugh sliding down.
                    for(int i=0;i<6;i++) {
                        float start=i*.21f, f=720-i*28;
                        bool first=i==0;
                        Voice(data,start,i==5 ? .3f:.15f,f,f-90,first ? 320:640,660,first ? 2400:1950,1900,1,9,.02f,.3f);
                        if(i<5) Crackle(data,start+.16f,.04f,.12f,random);
                    }
                    break;
                case RevvyCue.Hurt:
                    // A zap, then "yee-OWW".
                    Crackle(data,0,.18f,.65f,random);
                    Motor(data,0,.16f,130,90,.35f,0);
                    Voice(data,.09f,.23f,520,980,300,820,2500,1400,1,14,.04f,.35f);
                    Voice(data,.30f,.46f,980,340,830,380,1350,900,1,14,.05f,.35f);
                    break;
                case RevvyCue.Angry:
                    // A growling "grrrr" over the motor.
                    Motor(data,0,.85f,85,120,.45f,32);
                    Voice(data,.05f,.75f,270,235,620,600,1150,1100,.9f,30,.07f,.4f);
                    break;
                case RevvyCue.Defeat:
                    // "Nooooo..." sliding down while the motor winds down, then a fizzle.
                    Voice(data,0,1.4f,600,150,400,330,950,800,1,5,.05f,.3f);
                    Motor(data,1.05f,.65f,140,38,.32f,18);
                    Crackle(data,1.3f,.65f,.32f,random);
                    break;
                case RevvyCue.Boing:
                    Boing(data,0,.32f,180,520,.55f);
                    break;
                default:
                    // "Wheee!" as he spins in a hop.
                    Voice(data,0,.48f,760,1180,330,310,2600,2800,.9f,9,.03f,.2f);
                    break;
            }
            float peak=.001f; foreach(var s in data) peak=Mathf.Max(peak,Mathf.Abs(s));
            for(int i=0;i<data.Length;i++) data[i]=data[i]/peak*.85f;
            var clip=AudioClip.Create("Revvy "+cue.ToString().ToLowerInvariant(),data.Length,1,Rate,false);
            clip.SetData(data,0); return clip;
        }

        /// <summary>
        /// One voiced syllable: the pitch glides from <paramref name="f0From"/> to <paramref name="f0To"/>
        /// and the vowel from one pair of formants to another; <paramref name="buzz"/> mixes in a 60 Hz edge.
        /// </summary>
        static void Voice(float[] data,float start,float length,float f0From,float f0To,float f1From,float f1To,float f2From,float f2To,float amp,float vibratoHz,float vibrato,float buzz)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            double phase=0;
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n, t=(float)i/Rate;
                float f0=Mathf.Lerp(f0From,f0To,u)*(1+vibrato*Mathf.Sin(2*Mathf.PI*vibratoHz*t));
                float f1=Mathf.Lerp(f1From,f1To,u), f2=Mathf.Lerp(f2From,f2To,u);
                phase+=2*System.Math.PI*f0/Rate;
                float v=0; int harmonics=Mathf.Clamp((int)(5200/f0),3,24);
                for(int k=1;k<=harmonics;k++) {
                    float f=k*f0, d1=(f-f1)/(f1*.35f), d2=(f-f2)/(f2*.18f);
                    float gain=Mathf.Exp(-d1*d1)+.6f*Mathf.Exp(-d2*d2)+.06f/k;
                    v+=gain*(float)System.Math.Sin(k*phase);
                }
                float edge=Mathf.Sign(Mathf.Sin(2*Mathf.PI*60*t));
                v*=1-buzz+buzz*(.6f+.4f*edge);
                float envelope=Mathf.Clamp01(u/.06f)*Mathf.Clamp01((1-u)/.2f);
                data[a+i]+=v*envelope*amp*.12f;
            }
        }
        /// <summary>A small motor revving: a sawtooth sweeping in pitch, chopped by a tremolo.</summary>
        static void Motor(float[] data,float start,float length,float fromHz,float toHz,float amp,float tremolo)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            double phase=0;
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n, t=(float)i/Rate;
                float f=Mathf.Lerp(fromHz,toHz,u*u*(3-2*u));
                phase+=f/Rate; float saw=(float)(phase-System.Math.Floor(phase))*2-1;
                float chop=tremolo>0 ? .65f+.35f*Mathf.Sin(2*Mathf.PI*tremolo*t):1;
                float envelope=Mathf.Clamp01(u/.08f)*Mathf.Clamp01((1-u)/.15f);
                data[a+i]+=(saw*.7f+Mathf.Sin((float)(phase*2*System.Math.PI*2))*.3f)*chop*envelope*amp*.35f;
            }
        }
        /// <summary>Electric crackle: sparse sharp clicks over a hiss.</summary>
        static void Crackle(float[] data,float start,float length,float amp,System.Random random)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            float click=0;
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n;
                if(random.NextDouble()<.006) click=(float)random.NextDouble()*.9f+.1f;
                click*=.86f;
                float hiss=((float)random.NextDouble()*2-1)*.18f;
                float envelope=Mathf.Clamp01(u/.03f)*Mathf.Clamp01((1-u)/.2f);
                data[a+i]+=(click*((float)random.NextDouble()*2-1)+hiss)*envelope*amp;
            }
        }
        /// <summary>A spring's boing: a fast rising wobble with a metallic overtone, dying away.</summary>
        static void Boing(float[] data,float start,float length,float fromHz,float toHz,float amp)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            double phase=0, ring=0;
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n, t=(float)i/Rate;
                float f=fromHz*Mathf.Pow(toHz/fromHz,Mathf.Sqrt(u))*(1+.06f*Mathf.Sin(2*Mathf.PI*28*t));
                phase+=2*System.Math.PI*f/Rate; ring+=2*System.Math.PI*f*2.76/Rate;
                float envelope=Mathf.Clamp01(u/.02f)*Mathf.Exp(-u*4.5f);
                data[a+i]+=((float)System.Math.Sin(phase)+.3f*(float)System.Math.Sin(ring))*envelope*amp*.5f;
            }
        }
    }
}
