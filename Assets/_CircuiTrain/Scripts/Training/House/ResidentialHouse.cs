using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// A work room in Main and the places its missions use. Location 2's house (Aling Kuryenta's
    /// sala, beside Ohmar's workshop, authored by <c>CircuiTrain/Location 2/Build Residential House</c>):
    /// the house panel, the sala outlet box, a second outlet box for Revvy's house, and the trainer
    /// board for the introduction. Location 3's computer lab uses the same anchors, with a
    /// <see cref="SchoolLab"/> beside this component for its conduit run. The back wall is the work
    /// wall; every anchor's local +Z points up the wall and +Y out into the room. The people there
    /// only say what is wrong; the instructions come from the game's guide, not from a character.
    /// </summary>
    public sealed class ResidentialHouse : MonoBehaviour
    {
        [SerializeField] Transform cameraPose;
        [SerializeField] Transform workWall;
        [SerializeField] Transform panel;
        [SerializeField] Transform outletA;
        [SerializeField] Transform outletB;
        [SerializeField] Transform trainerBoard;
        [SerializeField] Transform guidePose;
        [SerializeField] Transform bossPose;
        [SerializeField] GameObject guide;
        [SerializeField] GameObject boss;

        /// <summary>The room's resting view, looking at the work wall.</summary>
        public Transform CameraPose => cameraPose;
        /// <summary>The work wall's surface frame, at floor level and centred on the work.</summary>
        public Transform WorkWall => workWall;
        /// <summary>The house breaker panel on the work wall.</summary>
        public Transform Panel => panel;
        /// <summary>The sala outlet's wall box (outlet A).</summary>
        public Transform OutletA => outletA;
        /// <summary>The second outlet's wall box (outlet B, Revvy's house only).</summary>
        public Transform OutletB => outletB;
        /// <summary>Where the trainer board hangs during Aling Kuryenta's introduction.</summary>
        public Transform TrainerBoard => trainerBoard;
        /// <summary>Where Aling Kuryenta, the homeowner, stands.</summary>
        public Transform GuidePose => guidePose;

        /// <summary>Where Revvy appears.</summary>
        public Transform BossPose => bossPose;
        /// <summary>Aling Kuryenta herself, standing at her pose.</summary>
        public GameObject Guide => guide;
        /// <summary>Revvy, put away until his mission.</summary>
        public GameObject Boss => boss;

        /// <summary>Location 3's computer lab, rather than Location 2's house.</summary>
        public bool IsLab => GetComponent<SchoolLab>()!=null;
        /// <summary>Location 4's factory bay, rather than the house or the lab.</summary>
        public bool IsFactory => GetComponent<FactoryBay>()!=null;
        /// <summary>Location 5's power plant distribution room.</summary>
        public bool IsPower => GetComponent<PowerRoom>()!=null;
        /// <summary>The house (<paramref name="lab"/> false) or the computer lab in the open scene, inactive ones included.</summary>
        public static ResidentialHouse Find(bool lab)
        {
            foreach(var room in FindObjectsByType<ResidentialHouse>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if(room.IsLab==lab && !room.IsFactory && !room.IsPower) return room;
            return null;
        }
        /// <summary>The factory bay in the open scene, inactive included.</summary>
        public static ResidentialHouse FindFactory()
        {
            foreach(var room in FindObjectsByType<ResidentialHouse>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if(room.IsFactory) return room;
            return null;
        }

        /// <summary>The power plant's distribution room in the open scene, inactive included.</summary>
        public static ResidentialHouse FindPower()
        {
            foreach(var room in FindObjectsByType<ResidentialHouse>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if(room.IsPower) return room;
            return null;
        }

        public void Configure(Transform camera,Transform wall,Transform panelAnchor,Transform a,Transform b,Transform board,Transform guideAt,Transform bossAt,GameObject guideCharacter,GameObject bossCharacter)
        {
            cameraPose=camera; workWall=wall; panel=panelAnchor; outletA=a; outletB=b; trainerBoard=board; guidePose=guideAt; bossPose=bossAt;
            guide=guideCharacter; boss=bossCharacter;
        }
    }
}
