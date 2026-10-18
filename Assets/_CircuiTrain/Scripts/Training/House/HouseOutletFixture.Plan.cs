using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The job's wiring plan on the work wall, where the overview sees it: in the sala above the second
    /// outlet, between the trainer board and the calendar; in the lab above the run, between the panel
    /// and the outlet box; in the bay in the panel corner, above the lockout station. A sheet taped on a
    /// thin card, drawn by <see cref="WiringPlan"/>.
    /// </summary>
    public sealed partial class HouseOutletFixture
    {
        WiringPlan plan;
        public WiringPlan Plan => plan;

        void BuildPlan()
        {
            if(house==null || house.WorkWall==null) return;
            var wall=house.WorkWall; var wallOut=wall.up;
            var size=power ? new Vector2(.56f,.38f):school || factory ? new Vector2(.52f,.36f):new Vector2(.46f,.32f);
            // In the power room, above the lockout station, left of the panel.
            var centre=wall.position+wall.right*(power ? -2.02f:factory ? -2.7f:school ? -.75f:1.0f)+Vector3.up*(power ? 1.95f:factory ? 2.36f:school ? 1.64f:1.56f);
            var root=new GameObject("Wiring plan").transform; root.SetParent(transform,true);
            // +Z into the wall, so the sheet faces the room.
            root.SetPositionAndRotation(centre+wallOut*.0045f,Quaternion.LookRotation(-wallOut,Vector3.up));
            Box(root,"Card",new Vector3(0,0,.0025f),new Vector3(size.x+.014f,size.y+.014f,.003f),Lit("Plan card",new Color(.42f,.36f,.28f),.2f));
            var tape=Lit("Plan tape",new Color(.86f,.80f,.62f),.3f);
            foreach(float side in new[]{-1f,1f})
                Box(root,"Tape",new Vector3(side*(size.x*.5f-.012f),size.y*.5f,-.0012f),new Vector3(.05f,.02f,.0008f),tape).localRotation=Quaternion.Euler(0,0,side*-12);
            plan=root.gameObject.AddComponent<WiringPlan>(); plan.Draw(school,size,factory,power);
        }
    }
}
