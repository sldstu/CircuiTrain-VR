using UnityEngine;

namespace CircuiTrain.Training
{
    public enum ArchibaldCue { Entrance, Laugh, Hurt, Angry, Defeat }

    /// <summary>
    /// Archibald the Arc's voice, synthesized (nothing recorded): a thin, hissing voice made of the
    /// arc itself, a high whine with a frying sizzle under it and sharp snaps. He arrives with a rising
    /// "Hssaaah" that ends in a crack, laughs a fast "khkh-khkh-khkh" of snaps, flinches with a "tzk!",
    /// hisses when cornered, and at the end his voice frays into a sputter that goes out. Each clip is
    /// made once and kept.
    /// </summary>
    public static class ArchibaldVoice
    {
        const int Rate=22050;
        static readonly AudioClip[] clips=new AudioClip[5];

        public static AudioClip Clip(ArchibaldCue cue)
        {
            int index=(int)cue;
            if(clips[index]==null) clips[index]=Create(cue);
            return clips[index];
        }

        static AudioClip Create(ArchibaldCue cue)
        {
            float length=cue switch { ArchibaldCue.Entrance=>2.4f, ArchibaldCue.Laugh=>1.6f, ArchibaldCue.Hurt=>.6f, ArchibaldCue.Angry=>1.2f, _=>3.0f };
            var data=new float[Mathf.CeilToInt(Rate*length)];
            var random=new System.Random(71+(int)cue);
            switch(cue) {
                case ArchibaldCue.Entrance:
                    // The sizzle swells, a voice rises out of it, and it ends in a crack.
                    Sizzle(data,0,2.4f,.5f,true,random);
                    Voice(data,.4f,1.5f,180,320,.9f);
                    Snap(data,1.9f,.9f,random); Snap(data,2.0f,.6f,random);
                    break;
                case ArchibaldCue.Laugh:
                    // "Khkh-khkh-khkh": quick bursts of snaps over a whining voice.
                    Sizzle(data,0,1.6f,.2f,false,random);
                    for(int i=0;i<3;i++) {
                        float start=i*.45f;
                        Voice(data,start,.3f,300-i*20,260-i*20,.8f);
                        for(int k=0;k<4;k++) Snap(data,start+k*.06f,.5f,random);
                    }
                    break;
                case ArchibaldCue.Hurt:
                    // "Tzk!": one hard snap and a short falling whine.
                    Snap(data,0,1f,random);
                    Voice(data,.02f,.45f,360,180,.8f);
                    Sizzle(data,0,.6f,.3f,false,random);
                    break;
                case ArchibaldCue.Angry:
                    // A rising hiss with a buzz under it.
                    Sizzle(data,0,1.2f,.5f,true,random);
                    Voice(data,0,1.1f,150,170,.7f);
                    break;
                default:
                    // The arc going out: the voice frays and falls, sputtering, then silence.
                    Voice(data,0,2.2f,300,60,.9f);
                    for(float t=.3f;t<2.6f;t+=.12f+(float)random.NextDouble()*.25f) Snap(data,t,.6f*(1-t/2.8f),random);
                    Sizzle(data,0,3.0f,.35f,false,random,true);
                    break;
            }
            float peak=.001f; foreach(var s in data) peak=Mathf.Max(peak,Mathf.Abs(s));
            for(int i=0;i<data.Length;i++) data[i]=data[i]/peak*.85f;
            var clip=AudioClip.Create("Archibald "+cue.ToString().ToLowerInvariant(),data.Length,1,Rate,false);
            clip.SetData(data,0); return clip;
        }

        /// <summary>A thin, nasal whine gliding from <paramref name="fromHz"/> to <paramref name="toHz"/>, an "ee" formant over a buzzing pulse.</summary>
        static void Voice(float[] data,float start,float length,float fromHz,float toHz,float amp)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            double phase=0; float low=0, band=0;
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n, t=(float)i/Rate;
                float f=Mathf.Lerp(fromHz,toHz,u)*(1+.03f*Mathf.Sin(2*Mathf.PI*11*t));
                phase+=2*System.Math.PI*f/Rate;
                float pulse=0; for(int h=1;h<=7;h++) pulse+=(float)System.Math.Sin(h*phase)/h;
                float k=2*Mathf.Sin(Mathf.PI*1900f/Rate);
                low+=k*band; float high=pulse-low-.4f*band; band+=k*high;
                float envelope=Mathf.Clamp01(u/.06f)*Mathf.Clamp01((1-u)/.2f);
                data[a+i]+=(band*.8f+high*.2f)*envelope*amp*.12f;
            }
        }
        /// <summary>The arc's frying sizzle: filtered noise, swelling if asked, dying away if <paramref name="fade"/>.</summary>
        static void Sizzle(float[] data,float start,float length,float amp,bool swell,System.Random random,bool fade=false)
        {
            int a=(int)(start*Rate), n=(int)(length*Rate);
            float y=0;
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n;
                y+=(((float)random.NextDouble()*2-1)-y)*.85f;
                float flutter=.6f+.4f*(float)random.NextDouble();
                float envelope=swell ? Mathf.SmoothStep(0,1,u*1.3f)*Mathf.Clamp01((1-u)/.1f):fade ? (1-u)*(1-u):Mathf.Clamp01(u/.05f)*Mathf.Clamp01((1-u)/.2f);
                data[a+i]+=y*flutter*envelope*amp*.35f;
            }
        }
        /// <summary>One sharp snap, a few milliseconds of crackle.</summary>
        static void Snap(float[] data,float start,float amp,System.Random random)
        {
            int a=(int)(start*Rate), n=(int)(.012f*Rate);
            for(int i=0;i<n && a+i<data.Length;i++) {
                float u=(float)i/n;
                data[a+i]+=((float)random.NextDouble()*2-1)*(1-u)*(1-u)*amp*1.6f;
            }
        }
    }
}
