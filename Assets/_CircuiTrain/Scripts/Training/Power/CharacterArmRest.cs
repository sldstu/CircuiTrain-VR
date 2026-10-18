using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Lowers a character's arms after its animation each frame. Some models were made with their arms
    /// held out from the body, and their rig keeps that rest pose, so their idle looks stiff; this turns
    /// each upper arm and forearm a set angle further toward straight down. Presentation only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterArmRest : MonoBehaviour
    {
        [SerializeField] float upperArm=14, lowerArm=22;
        Transform[] upper=new Transform[2], lower=new Transform[2], hand=new Transform[2];
        bool found;

        public void Set(float upperDegrees,float lowerDegrees) { upperArm=upperDegrees; lowerArm=lowerDegrees; }

        void Awake() => Find();
        void Find()
        {
            string[] sides={"Left","Right"};
            for(int i=0;i<2;i++) {
                upper[i]=Deep(sides[i]+"UpperArm"); lower[i]=Deep(sides[i]+"LowerArm"); hand[i]=Deep(sides[i]+"Hand");
            }
            found=upper[0]!=null && lower[0]!=null && hand[0]!=null;
        }
        Transform Deep(string name)
        {
            foreach(var t in GetComponentsInChildren<Transform>(true)) if(t.name==name) return t;
            return null;
        }
        void LateUpdate()
        {
            if(!found) return;
            for(int i=0;i<2;i++) {
                if(upper[i]==null || lower[i]==null || hand[i]==null) continue;
                Lower(upper[i],lower[i].position,upperArm);
                Lower(lower[i],hand[i].position,lowerArm);
            }
        }
        /// <summary>Turns <paramref name="bone"/> so the direction to <paramref name="child"/> moves <paramref name="degrees"/> toward straight down.</summary>
        static void Lower(Transform bone,Vector3 child,float degrees)
        {
            var dir=child-bone.position; if(dir.sqrMagnitude<1e-6f) return; dir.Normalize();
            var down=Vector3.RotateTowards(dir,Vector3.down,degrees*Mathf.Deg2Rad,0);
            bone.rotation=Quaternion.FromToRotation(dir,down)*bone.rotation;
        }
    }
}
