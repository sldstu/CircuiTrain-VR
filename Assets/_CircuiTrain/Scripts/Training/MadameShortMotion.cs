using UnityEngine;

namespace CircuiTrain.Training
{
    public enum BossReaction { Idle, Entrance, Laugh, Hurt, Angry, Defeat }

    /// <summary>Authored body performance for the supplied Generic rig, shared by clips and the fallback.</summary>
    public static class MadameShortMotion
    {
        public static readonly string[] JointNames={
            "Root","Hips","Spine","Chest","Neck","Head",
            "LeftShoulder","LeftUpperArm","LeftLowerArm","LeftHand",
            "RightShoulder","RightUpperArm","RightLowerArm","RightHand"
        };
        public static float Duration(BossReaction reaction)
        {
            switch(reaction) {
                case BossReaction.Entrance: return 4.2f;
                case BossReaction.Laugh: return 2.3f;
                case BossReaction.Hurt: return 1.05f;
                case BossReaction.Angry: return 2.4f;
                case BossReaction.Defeat: return 3.6f;
                default: return 3.2f;
            }
        }
        public static bool Loops(BossReaction reaction)=>reaction==BossReaction.Idle || reaction==BossReaction.Angry;
        static float Smooth(float value)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(value));

        public static Vector3 Rotation(string joint,BossReaction reaction,float seconds)
        {
            float duration=Duration(reaction);
            float t=Loops(reaction) ? Mathf.Repeat(seconds/duration,1):Mathf.Clamp01(seconds/duration);
            float wave=Mathf.Sin(t*Mathf.PI*2),half=Mathf.Sin(t*Mathf.PI);
            float side=joint.StartsWith("Left") ? 1:-1;
            switch(reaction) {
                case BossReaction.Entrance: {
                    float emerge=Smooth(t/.36f),threat=Smooth((t-.23f)/.32f);
                    float settle=1-Smooth((t-.76f)/.24f);
                    if(joint=="Hips") return new Vector3(8*(1-emerge),0,-3*settle);
                    if(joint=="Spine") return new Vector3(-12*emerge*settle,0,0);
                    if(joint=="Chest") return new Vector3(-14*threat*settle,9*half,0);
                    if(joint=="Head") return new Vector3(-12*threat*settle,18*half,-7*half);
                    if(joint.EndsWith("Shoulder")) return new Vector3(0,0,side*4*threat*settle);
                    if(joint.EndsWith("UpperArm")) return new Vector3(-8*half,side*8*half,side*24*threat*settle);
                    if(joint.EndsWith("LowerArm")) return new Vector3(17*threat*settle,0,side*8*half);
                    if(joint.EndsWith("Hand")) return new Vector3(-10*threat*settle,0,side*8*half);
                    break;
                }
                case BossReaction.Laugh: {
                    float envelope=Smooth(t/.16f)*(1-Smooth((t-.79f)/.21f));
                    float chuckle=Mathf.Sin(t*Mathf.PI*10)*envelope;
                    if(joint=="Spine") return new Vector3(-7*envelope,0,0);
                    if(joint=="Chest") return new Vector3(-17*envelope+5*chuckle,0,3*chuckle);
                    if(joint=="Head") return new Vector3(-20*envelope+6*chuckle,6*wave*envelope,4*chuckle);
                    if(joint.EndsWith("Shoulder")) return new Vector3(3*chuckle,0,side*4*envelope);
                    if(joint.EndsWith("UpperArm")) return new Vector3(4*chuckle,0,side*12*envelope);
                    if(joint.EndsWith("LowerArm")) return new Vector3(12*envelope+4*chuckle,0,0);
                    if(joint.EndsWith("Hand")) return new Vector3(5*chuckle,side*4*chuckle,0);
                    break;
                }
                case BossReaction.Hurt: {
                    float recoil=Smooth(t/.12f)*(1-Smooth((t-.22f)/.78f));
                    if(joint=="Hips") return new Vector3(-4*recoil,0,0);
                    if(joint=="Spine") return new Vector3(-11*recoil,0,4*recoil);
                    if(joint=="Chest") return new Vector3(-23*recoil,-13*recoil,6*recoil);
                    if(joint=="Head") return new Vector3(16*recoil,18*recoil,-10*recoil);
                    if(joint=="RightUpperArm") return new Vector3(-15*recoil,0,-24*recoil);
                    if(joint=="RightLowerArm") return new Vector3(28*recoil,0,0);
                    if(joint=="LeftUpperArm") return new Vector3(7*recoil,0,16*recoil);
                    if(joint=="LeftLowerArm") return new Vector3(-10*recoil,0,0);
                    break;
                }
                case BossReaction.Angry: {
                    float pulse=(1-Mathf.Cos(t*Mathf.PI*4))*.5f;
                    if(joint=="Spine") return new Vector3(7+2*pulse,0,0);
                    if(joint=="Chest") return new Vector3(12+3*pulse,3*wave,0);
                    if(joint=="Head") return new Vector3(9+2*pulse,-10*wave,-3);
                    if(joint.EndsWith("Shoulder")) return new Vector3(0,0,-side*4);
                    if(joint.EndsWith("UpperArm")) return new Vector3(-5*pulse,side*8,-side*(14+3*pulse));
                    if(joint.EndsWith("LowerArm")) return new Vector3(22+4*pulse,0,0);
                    if(joint.EndsWith("Hand")) return new Vector3(12+3*pulse,side*5,0);
                    break;
                }
                case BossReaction.Defeat: {
                    float fall=Smooth(t/.68f),sag=Smooth((t-.24f)/.58f);
                    if(joint=="Hips") return new Vector3(7*fall,0,5*fall);
                    if(joint=="Spine") return new Vector3(16*fall,0,0);
                    if(joint=="Chest") return new Vector3(22*fall,-8*fall,0);
                    if(joint=="Neck") return new Vector3(8*sag,0,0);
                    if(joint=="Head") return new Vector3(27*sag,0,-12*sag);
                    if(joint.EndsWith("Shoulder")) return new Vector3(0,0,-side*7*fall);
                    if(joint.EndsWith("UpperArm")) return new Vector3(9*fall,0,-side*28*fall);
                    if(joint.EndsWith("LowerArm")) return new Vector3(-19*sag,0,-side*10*fall);
                    if(joint.EndsWith("Hand")) return new Vector3(18*sag,0,side*8*sag);
                    break;
                }
                default:
                    if(joint=="Chest") return new Vector3(1.8f*wave,0,.9f*wave);
                    if(joint=="Head") return new Vector3(.8f*wave,3.5f*wave,1.2f*wave);
                    if(joint.EndsWith("UpperArm")) return new Vector3(.8f*wave,0,side*1.8f*wave);
                    if(joint.EndsWith("LowerArm")) return new Vector3(1.3f*wave,0,0);
                    break;
            }
            return Vector3.zero;
        }

        public static Vector3 Position(string joint,BossReaction reaction,float seconds,float height)
        {
            if(joint!="Root") return Vector3.zero;
            float t=Loops(reaction) ? Mathf.Repeat(seconds/Duration(reaction),1):Mathf.Clamp01(seconds/Duration(reaction));
            if(reaction==BossReaction.Entrance) return Vector3.up*(-.045f*height*(1-Smooth(t/.42f)));
            if(reaction==BossReaction.Defeat) return Vector3.up*(-.045f*height*Smooth(t/.7f));
            if(reaction==BossReaction.Hurt) return Vector3.back*(.025f*height*Smooth(t/.12f)*(1-Smooth((t-.22f)/.78f)));
            return Vector3.zero;
        }
    }
}
