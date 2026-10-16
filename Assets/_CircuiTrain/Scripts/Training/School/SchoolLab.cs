using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 3's computer lab in Main: a Filipino public-school lab with rows of student PCs and
    /// the teacher's unit, beside Aling Kuryenta's house. The room is authored by
    /// <c>CircuiTrain/Location 3/Build School Lab</c>; this component, beside the room's
    /// <see cref="ResidentialHouse"/> anchors, names what only the lab has. On the work wall an EMT
    /// conduit runs from the lab panel, through a junction box, to the teacher's outlet box; the
    /// fixture builds the run between these anchors. Ma'am Amparo is the teacher: she only says
    /// what is wrong in plain words; the instructions come from the game's guide.
    /// </summary>
    public sealed class SchoolLab : MonoBehaviour
    {
        [SerializeField] ResidentialHouse room;
        [SerializeField] Transform junctionBox;
        [SerializeField] Transform teacherPc;
        [SerializeField] LabComputers computers;

        /// <summary>The room's shared anchors: camera, work wall, panel, the outlet box (outlet A), people.</summary>
        public ResidentialHouse Room => room;
        /// <summary>Junction box 1 on the conduit run, between the panel and the outlet box (+Z up the wall, +Y out).</summary>
        public Transform JunctionBox => junctionBox;
        /// <summary>The teacher's PC tower, plugged into the outlet being worked on.</summary>
        public Transform TeacherPc => teacherPc;
        /// <summary>Every PC in the lab: they run while the lab breaker is on.</summary>
        public LabComputers Computers => computers;

        public void Configure(ResidentialHouse anchors,Transform box1,Transform teacher,LabComputers pcs)
        {
            room=anchors; junctionBox=box1; teacherPc=teacher; computers=pcs;
        }
    }
}
