using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 2's house in Main: Aling Kuryenta's sala, beside Ohmar's workshop. The room itself
    /// is authored by <c>CircuiTrain/Location 2/Build Residential House</c>; this component only
    /// names the places the missions use. The back wall is the work wall: the house panel, the
    /// sala outlet box, a second outlet box for Revvy's house, and the trainer board for the
    /// introduction. Every anchor's local +Z points up the wall and +Y out into the room.
    /// Aling Kuryenta is the homeowner, not an electrician: she only says what is wrong. The
    /// instructions come from the game's guide, not from a character.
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

        public void Configure(Transform camera,Transform wall,Transform panelAnchor,Transform a,Transform b,Transform board,Transform guideAt,Transform bossAt,GameObject guideCharacter,GameObject bossCharacter)
        {
            cameraPose=camera; workWall=wall; panel=panelAnchor; outletA=a; outletB=b; trainerBoard=board; guidePose=guideAt; bossPose=bossAt;
            guide=guideCharacter; boss=bossCharacter;
        }
    }
}
