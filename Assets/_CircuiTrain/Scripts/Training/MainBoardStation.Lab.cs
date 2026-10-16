using System.Collections.Generic;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 3's views of the lab wall: the whole run from the panel to the outlet box, the open
    /// panel with its breaker and ground bar, each half of the run with its coupling, strap and box,
    /// and the open outlet box with its two green screws and the jumper between them. The outlet's
    /// own face and sides are framed as in the house.
    /// </summary>
    public sealed partial class MainBoardStation
    {
        bool LabFrame(BoardZone zone,out Vector3 position,out Quaternion rotation,out float field)
        {
            var wallOut=house.WorkWall.up; var right=house.WorkWall.right;
            var points=new List<Vector3>();
            void Around(Vector3 centre,float half,float halfUp) { foreach(var c in new[]{new Vector2(-1,-1),new Vector2(1,-1),new Vector2(-1,1),new Vector2(1,1)}) points.Add(centre+right*c.x*half+Vector3.up*c.y*halfUp); }
            switch(zone) {
                case BoardZone.Overview: case BoardZone.Supply: case BoardZone.Switch: case BoardZone.Lamp:
                    if(!Interactive && HomeownerSpeaking && house.GuidePose!=null && (session.Stage==TrainingStage.Orientation || session.Stage==TrainingStage.Ready || session.Stage==TrainingStage.IntroductionComplete)) {
                        // Ma'am Amparo speaking: her and the work wall behind her lab, seen from among the desks.
                        var speaker=house.GuidePose.position+Vector3.up*1.2f;
                        var look=Vector3.Lerp(speaker,houseFixture.OutletBoxCentre,.5f);
                        position=house.transform.TransformPoint(new Vector3(-.4f,1.6f,1.5f)); rotation=Quaternion.LookRotation(look-position); field=52; return true;
                    }
                    // Standing back among the desks: the panel, the whole run and the outlet box, all in the safe part of the screen.
                    Around(houseFixture.BreakerPosition,.10f,.14f); points.Add(houseFixture.GroundBarCentre);
                    for(int i=0;i<4;i++) points.Add(houseFixture.ConduitMiddle(i));
                    Around(houseFixture.JunctionCentre,.06f,.06f); Around(houseFixture.OutletBoxCentre,.05f,.08f);
                    if(houseFixture.Plan!=null) Around(houseFixture.Plan.Centre,houseFixture.Plan.Size.x*.5f,houseFixture.Plan.Size.y*.5f);
                    // The Floater, when it is here, is in the picture too.
                    if(house.Boss!=null && house.Boss.activeInHierarchy && house.BossPose!=null) Around(house.BossPose.position+Vector3.up*.85f,.25f,.45f);
                    field=50; rotation=Quaternion.LookRotation(Quaternion.AngleAxis(8,Vector3.up)*-wallOut)*Quaternion.Euler(14,0,0);
                    FitView(points,rotation,field,new Rect(.05f,.16f,.84f,.72f),out position); return true;
                case BoardZone.Panel:
                    // Into the open panel from the right of its door: the lab outlets' breaker and the ground bar below it.
                    Around(houseFixture.BreakerPosition,.035f,.05f); Around(houseFixture.GroundBarCentre,.10f,.02f);
                    field=34; rotation=Quaternion.LookRotation(-(wallOut-right*.18f).normalized)*Quaternion.Euler(10,0,0);
                    FitView(points,rotation,field,new Rect(.12f,.22f,.72f,.64f),out position); return true;
                case BoardZone.LabRunPanel:
                    points.Add(houseFixture.ConduitMiddle(0)); Around(Fixture.TerminalPosition(BoardPoint.Coupling1),.03f,.025f);
                    Around(Fixture.TerminalPosition(BoardPoint.Strap1),.02f,.03f); Around(houseFixture.JunctionCentre,.06f,.06f);
                    field=36; rotation=Quaternion.LookRotation(-wallOut)*Quaternion.Euler(12,0,0);
                    FitView(points,rotation,field,new Rect(.08f,.22f,.80f,.64f),out position); return true;
                case BoardZone.LabRunOutlet:
                    Around(Fixture.TerminalPosition(BoardPoint.Coupling2),.03f,.025f); Around(Fixture.TerminalPosition(BoardPoint.Strap2),.02f,.03f);
                    Around(houseFixture.OutletBoxCentre,.045f,.06f); points.Add(houseFixture.JunctionCentre+right*.06f);
                    if(MeterInHand) points.Add(Fixture.TerminalPosition(BoardPoint.Box2)+Vector3.up*.03f);
                    field=36; rotation=Quaternion.LookRotation(-wallOut)*Quaternion.Euler(12,0,0);
                    FitView(points,rotation,field,new Rect(.08f,.22f,.80f,.64f),out position); return true;
                case BoardZone.LabBox: {
                    // Into the open box from in front and above: its green screw at the back, the hanging
                    // outlet's green screw below, and the green jumper between them.
                    var bond=houseFixture.ScrewPosition(BoardPoint.BondScrew); var green=houseFixture.ScrewPosition(BoardPoint.AG);
                    Around(bond,.025f,.02f); Around(green,.02f,.02f);
                    if(state!=null && !state.Board.End(BoardPoint.BondJumper).Seated) {
                        points.Add(Fixture.WireEndPosition(BoardPoint.BondJumper));
                        if(SelectedTool==(int)BoardTool.Stripper) points.Add(Fixture.WireEndPosition(BoardPoint.BondJumper)+Fixture.WireDirection(BoardPoint.BondJumper)*.05f);
                    }
                    field=34; rotation=Quaternion.LookRotation(-(wallOut+right*.12f).normalized)*Quaternion.Euler(18,0,0);
                    FitView(points,rotation,field,new Rect(.14f,.24f,.70f,.62f),out position); return true;
                }
            }
            position=default; rotation=default; field=36;
            return false;
        }
    }
}
