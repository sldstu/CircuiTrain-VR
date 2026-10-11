using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Revvy's body performance on his generic rig: a jittery wire gremlin on coiled-spring legs.
    /// He never stands still: he bobs on his springs, hops left, hops right, spins round in a hop,
    /// and laughs spinning. Every rotation here is in the model's own axes (x his right, y up, z the
    /// way he faces), so it reads the same whatever the bones' local axes are. Joints on his right
    /// get <c>side</c> +1, on his left -1, the middle 0.
    /// </summary>
    public static class RevvyMotion
    {
        public static readonly string[] JointNames={
            "Root","Hips","Spine","Chest","Neck","Head",
            "LeftShoulder","LeftUpperArm","LeftLowerArm","LeftHand",
            "RightShoulder","RightUpperArm","RightLowerArm","RightHand",
            "LeftUpperLeg","LeftLowerLeg","LeftFoot","RightUpperLeg","RightLowerLeg","RightFoot"
        };
        /// <summary>Thigh plus shin, as a fraction of his height (hips at .30, knee .17, ankle .05).</summary>
        const float Leg=.25f;

        public static float Duration(BossReaction reaction)
        {
            switch(reaction) {
                case BossReaction.Entrance: return 3.4f;
                case BossReaction.Laugh: return 2.2f;
                case BossReaction.Hurt: return 1.0f;
                case BossReaction.Angry: return 1.4f;
                case BossReaction.Defeat: return 3.8f;
                default: return 6.4f;
            }
        }
        public static bool Loops(BossReaction reaction)=>reaction==BossReaction.Idle || reaction==BossReaction.Angry;
        static float Smooth(float value)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(value));
        static float Time01(BossReaction reaction,float seconds)=>Loops(reaction) ? Mathf.Repeat(seconds,Duration(reaction)):Mathf.Min(seconds,Duration(reaction));

        // ---------------------------------------------------------------- the idle hop pattern
        /// <summary>His idle loop's hops: start, end, where he lands (fraction of height, sideways) and whether he spins.</summary>
        static readonly (float start,float end,float to,bool spin)[] IdleHops={(1.1f,1.65f,-.18f,false),(2.5f,3.15f,.18f,false),(3.9f,4.75f,0,true)};
        /// <summary>The idle seconds at which a hop leaves the floor, for its boing.</summary>
        public static float[] HopStarts(BossReaction reaction)=>reaction==BossReaction.Idle ? new[]{1.1f,2.5f,3.9f}:reaction==BossReaction.Laugh ? new[]{.15f,.6f,1.05f,1.5f}:new float[0];
        /// <summary>True for the idle hop that spins him round, so it can whoop.</summary>
        public static bool SpinsAt(BossReaction reaction,float start)=>reaction==BossReaction.Idle && Mathf.Approximately(start,3.9f);

        /// <summary>Where he is in his idle loop: sideways place, how high in a hop (0..1), yaw, and the hop's direction.</summary>
        static void Idle(float t,out float x,out float air,out float yaw,out float travel,out float crouch)
        {
            x=0; air=0; yaw=0; travel=0;
            float landed=99, before=99, from=0;
            foreach(var hop in IdleHops) {
                if(t>=hop.start && t<hop.end) {
                    float s=(t-hop.start)/(hop.end-hop.start);
                    x=Mathf.Lerp(from,hop.to,Smooth(s)); air=Mathf.Sin(s*Mathf.PI)*(hop.spin ? 1.4f:1f);
                    yaw=hop.spin ? 360*Smooth(s):0; travel=Mathf.Sign(hop.to-from);
                    crouch=0; return;
                }
                if(t>=hop.end) { x=hop.to; landed=t-hop.end; }
                else before=Mathf.Min(before,hop.start-t);
                from=hop.to;
            }
            // On the floor he bobs on his springs, gathers before a hop and squashes when he lands.
            float bob=8+7*(1-Mathf.Cos(t*Mathf.PI*2*1.7f))*.5f;
            float gather=before<.22f ? 30*Smooth(1-before/.22f):0;
            float land=landed<.3f ? 32*(1-Smooth(landed/.3f)):0;
            crouch=Mathf.Max(bob,Mathf.Max(gather,land));
        }

        // ---------------------------------------------------------------- pose
        /// <summary>His knees bend by <paramref name="crouch"/> degrees with his feet kept flat where they are.</summary>
        static Vector3 Legs(string joint,float crouch,float tuck,float side,float splay)
        {
            float a=crouch+35*tuck;
            if(joint.EndsWith("UpperLeg")) return new Vector3(-a,0,side*splay);
            if(joint.EndsWith("LowerLeg")) return new Vector3(2*a+25*tuck,0,0);
            if(joint.EndsWith("Foot")) return new Vector3(-a+10*tuck,0,0);
            return Vector3.zero;
        }
        /// <summary>How far his hips drop for a knee bend, as a fraction of his height.</summary>
        public static float HipDrop(float crouch)=>Leg*(1-Mathf.Cos(crouch*Mathf.Deg2Rad));

        public static Vector3 Rotation(string joint,float side,BossReaction reaction,float seconds)
        {
            float t=Time01(reaction,seconds);
            bool leg=joint.EndsWith("Leg") || joint.EndsWith("Foot");
            bool shoulder=joint.EndsWith("Shoulder"), upper=joint.EndsWith("UpperArm"), lower=joint.EndsWith("LowerArm"), hand=joint.EndsWith("Hand");
            switch(reaction) {
                case BossReaction.Entrance: {
                    // Out of the outlet curled in a ball, unfurls just before he lands, squashes, then ta-da.
                    float ball=1-Smooth((t-.75f)/.25f), land=t>1f && t<1.35f ? 1-Smooth((t-1f)/.35f):0;
                    float tada=Smooth((t-1.2f)/.3f)*(1-Smooth((t-2.6f)/.6f)), shimmy=Mathf.Sin(t*38)*Smooth((t-1.4f)/.2f)*(1-Smooth((t-2.4f)/.3f));
                    if(joint=="Root") return new Vector3(0,14*shimmy,0);
                    if(joint=="Spine") return new Vector3(28*ball-6*tada,0,0);
                    if(joint=="Chest") return new Vector3(22*ball-8*tada,8*shimmy,0);
                    if(joint=="Head") return new Vector3(30*ball-12*tada,10*shimmy,-8*shimmy);
                    if(leg) return Legs(joint,34*land,ball,side,0);
                    if(upper) return new Vector3(0,side*-30*ball,side*(-35*ball+60*tada));
                    if(lower) return new Vector3(0,-side*(70*ball+10*tada),0);
                    if(hand) return new Vector3(0,0,side*(20*tada+15*shimmy));
                    break;
                }
                case BossReaction.Laugh: {
                    // A quick spin on the spot, then he cackles at you, bouncing, holding his middle.
                    float envelope=Smooth(t/.15f)*(1-Smooth((t-1.9f)/.3f)), chuckle=Mathf.Sin(t*30)*envelope;
                    float hop=Mathf.Abs(Mathf.Sin(t*Mathf.PI/.45f))*envelope, spin=360*Smooth((t-.1f)/.6f);
                    if(joint=="Root") return new Vector3(0,spin,0);
                    if(joint=="Spine") return new Vector3(-10*envelope,0,4*chuckle);
                    if(joint=="Chest") return new Vector3(-12*envelope+5*chuckle,0,0);
                    if(joint=="Head") return new Vector3(-20*envelope+8*chuckle,6*chuckle,5*chuckle);
                    if(leg) return Legs(joint,14*(1-hop)*envelope,hop*.6f,side,0);
                    if(upper) return new Vector3(0,0,side*-28*envelope);
                    if(lower) return new Vector3(0,-side*72*envelope,0);
                    if(hand) return new Vector3(4*chuckle,0,0);
                    break;
                }
                case BossReaction.Hurt: {
                    // Zapped: thrown back stiff, arms flung out, head shaking.
                    float recoil=Smooth(t/.08f)*(1-Smooth((t-.3f)/.7f)), shake=Mathf.Sin(t*55)*recoil;
                    if(joint=="Spine") return new Vector3(-14*recoil,0,0);
                    if(joint=="Chest") return new Vector3(-12*recoil,8*shake,0);
                    if(joint=="Head") return new Vector3(-10*recoil,22*shake,10*shake);
                    if(leg) return Legs(joint,0,.25f*recoil,side,14*recoil);
                    if(shoulder) return new Vector3(0,0,side*8*recoil);
                    if(upper) return new Vector3(0,0,side*48*recoil);
                    if(lower) return new Vector3(0,0,side*10*recoil);
                    if(hand) return new Vector3(0,0,side*25*recoil);
                    break;
                }
                case BossReaction.Angry: {
                    // Stamping on the spot, fists pumping, leaning in.
                    float pulse=Mathf.Abs(Mathf.Sin(t*Mathf.PI/.7f)), beat=Mathf.Sin(t*Mathf.PI*2/1.4f);
                    if(joint=="Spine") return new Vector3(10,0,0);
                    if(joint=="Chest") return new Vector3(8,6*beat,0);
                    if(joint=="Head") return new Vector3(8,-8*beat,0);
                    if(leg) return Legs(joint,12+14*(1-pulse),0,side,0);
                    if(upper) return new Vector3(0,-side*20-25*beat,side*-10);
                    if(lower) return new Vector3(0,-side*(60+20*pulse),0);
                    break;
                }
                case BossReaction.Defeat: {
                    // Dizzy, spinning down to a stop facing you again, then his springs give out and he slumps.
                    float dizzy=1-Smooth((t-1.2f)/.6f), buckle=Smooth((t-1.4f)/.8f), twitch=t>2.4f ? Mathf.Sin(t*47)*Mathf.Max(0,Mathf.Sin(t*5.3f))*(1-Smooth((t-3.4f)/.4f)):0;
                    float spin=720*(1-Mathf.Pow(1-Mathf.Clamp01(t/1.6f),2.2f));
                    if(joint=="Root") return new Vector3(0,spin,12*Mathf.Sin(t*6)*dizzy);
                    // He sags but his face stays up to you, his head lolling to one side.
                    if(joint=="Spine") return new Vector3(14*buckle,0,6*Mathf.Sin(t*5)*dizzy);
                    if(joint=="Chest") return new Vector3(8*buckle+4*twitch,0,0);
                    if(joint=="Neck") return new Vector3(4*buckle,0,0);
                    if(joint=="Head") return new Vector3(10*buckle,14*Mathf.Sin(t*4)*dizzy,-20*buckle+6*twitch);
                    if(leg) return Legs(joint,8+70*buckle,0,side,4*buckle);
                    if(upper) return new Vector3(0,0,side*(-52*buckle+20*dizzy*Mathf.Sin(t*7+side)));
                    if(lower) return new Vector3(0,-side*20*buckle,0);
                    if(hand) return new Vector3(0,0,side*-15*buckle+10*twitch);
                    break;
                }
                default: {
                    Idle(t,out _,out float air,out float yaw,out float travel,out float crouch);
                    float tuck=Mathf.Clamp01(air);
                    if(joint=="Root") return new Vector3(0,yaw,-travel*9*tuck);
                    if(joint=="Spine") return new Vector3(3*Mathf.Sin(t*3.4f),0,2*Mathf.Sin(t*2.2f));
                    if(joint=="Chest") return new Vector3(-6*tuck,6*Mathf.Sin(t*2.3f+.6f),0);
                    if(joint=="Neck") return new Vector3(0,4*Mathf.Sin(t*2.3f),0);
                    if(joint=="Head") return new Vector3(6*Mathf.Sin(t*3.3f)-4-8*tuck,14*Mathf.Sin(t*2.3f)+5*Mathf.Sin(t*7.1f),8*Mathf.Sin(t*1.9f));
                    if(leg) return Legs(joint,crouch,tuck,side,0);
                    if(upper) return new Vector3(0,0,side*(10+30*tuck+7*Mathf.Sin(t*5.2f+side)));
                    if(lower) return new Vector3(0,-side*(18+8*Mathf.Sin(t*4.1f+side)),0);
                    if(hand) return new Vector3(0,0,side*16*Mathf.Sin(t*9+side));
                    break;
                }
            }
            return Vector3.zero;
        }

        /// <summary>
        /// Model-space offsets: the whole body (Root) for hops, and the hips for the knee bend so his
        /// feet stay on the floor. <paramref name="inPlace"/> keeps him on his spot (the HUD portrait).
        /// </summary>
        public static Vector3 Position(string joint,BossReaction reaction,float seconds,float height,bool inPlace)
        {
            float t=Time01(reaction,seconds);
            if(joint=="Hips") {
                float crouch=reaction switch {
                    BossReaction.Idle => IdleCrouch(t),
                    BossReaction.Entrance => t>1f && t<1.35f ? 34*(1-Smooth((t-1f)/.35f)):0,
                    BossReaction.Laugh => 14*(1-Mathf.Abs(Mathf.Sin(t*Mathf.PI/.45f)))*Smooth(t/.15f)*(1-Smooth((t-1.9f)/.3f)),
                    BossReaction.Angry => 12+14*(1-Mathf.Abs(Mathf.Sin(t*Mathf.PI/.7f))),
                    BossReaction.Defeat => 8+70*Smooth((t-1.4f)/.8f),
                    _ => 0 };
                return Vector3.down*HipDrop(crouch)*height;
            }
            if(joint!="Root") return Vector3.zero;
            switch(reaction) {
                case BossReaction.Laugh: {
                    float envelope=Smooth(t/.15f)*(1-Smooth((t-1.9f)/.3f));
                    return Vector3.up*.05f*height*Mathf.Abs(Mathf.Sin(t*Mathf.PI/.45f))*envelope;
                }
                case BossReaction.Hurt: {
                    float recoil=Smooth(t/.08f)*(1-Smooth((t-.3f)/.7f));
                    return (Vector3.back*.07f+Vector3.up*.05f)*height*recoil;
                }
                case BossReaction.Angry: return Vector3.up*.04f*height*Mathf.Abs(Mathf.Sin(t*Mathf.PI/.7f));
                case BossReaction.Idle: {
                    Idle(t,out float x,out float air,out _,out _,out _);
                    return new Vector3(inPlace ? 0:x*height,.15f*height*air,0);
                }
            }
            return Vector3.zero;
        }
        static float IdleCrouch(float t) { Idle(t,out _,out _,out _,out _,out float crouch); return crouch; }
    }
}
