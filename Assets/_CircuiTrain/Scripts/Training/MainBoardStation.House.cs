using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 2 on the same station: the house's outlets instead of the lamp board. Each outlet
    /// is worked from its brass side (L screw) and its silver side (N and ground screws) while it
    /// hangs out of its box, and checked through its slots from the front once it is fitted. With
    /// the pliers the learner first picks up a wire end, then circles the screw it goes on: which
    /// screw is the lesson. Fitting or unscrewing an outlet is three turns of the screwdriver on it.
    /// </summary>
    public sealed partial class MainBoardStation
    {
        /// <summary>The wire end held in the pliers, waiting to be hooked onto a screw.</summary>
        public BoardPoint? Carried { get; private set; }
        char mountOutlet;
        static readonly BoardRole[] HouseRoles={BoardRole.Line,BoardRole.Neutral,BoardRole.Ground};

        void EnsureHouse()
        {
            if(session==null || !(session.IsResidentialMission || session.IsSchoolMission || session.IsFactoryMission || session.IsPowerMission) || house==null) return;
            var layout=BoardScenarios.LayoutOf(BoardAssessment.Scenario(session.MissionId));
            bool trainer=session.IsResidentialIntro;
            string key=layout+"|"+trainer+"|"+house.GetInstanceID();
            if(houseFixture!=null && key==houseKey) return;
            if(houseFixture!=null) Destroy(houseFixture.gameObject);
            var go=new GameObject(session.IsPowerMission ? "Location 5 panel wall":session.IsFactoryMission ? "Location 4 bay wall":session.IsSchoolMission ? "Location 3 lab wall":"Location 2 outlets"); go.transform.SetParent(root,false);
            houseFixture=go.AddComponent<HouseOutletFixture>(); houseFixture.Build(house,layout,trainer); houseKey=key;
            Carried=null; HeldBreaker=0;
        }
        /// <summary>The wire end a point stands for: an outlet screw stands for the tail landed on it.</summary>
        BoardPoint EndAt(BoardPoint point) => WiringBoard.IsLandingScrew(point) && state!=null ? state.Board.TailAt(point) ?? point:point;
        /// <summary>Every point the learner can target on the current fixture.</summary>
        IEnumerable<BoardPoint> TargetPoints => OnHouse && state!=null ? state.Board.Screws.Concat(state.Board.Ends).Concat(state.Board.Metal).Concat(state.Board.ClampTargets).Distinct():WiringBoard.Points;
        /// <summary>A point of the lab's metal: a fitting, the box's green screw, the ground bar or a box.</summary>
        static bool IsLabPoint(BoardPoint point) => point>=BoardPoint.GroundBar && point<=BoardPoint.Box2 && point!=BoardPoint.BondJumper;
        static bool IsLabZone(BoardZone zone) => zone==BoardZone.LabRunPanel || zone==BoardZone.LabRunOutlet || zone==BoardZone.LabBox;

        // ---------------------------------------------------------------- zones and framing
        static BoardZone FrontZone(char outlet) => outlet=='B' ? BoardZone.OutletB:BoardZone.OutletA;
        BoardZone SideZone(char outlet,BoardRole role) => role==BoardRole.Line ? outlet=='B' ? BoardZone.OutletBLine:BoardZone.OutletALine
            : role==BoardRole.Ground ? GroundZone(outlet)
            : outlet=='B' ? BoardZone.OutletBNeutral:BoardZone.OutletANeutral;
        /// <summary>The green screw's view; in the lab, the open box with both green screws and the jumper between them.</summary>
        BoardZone GroundZone(char outlet) => OnLab ? BoardZone.LabBox:outlet=='B' ? BoardZone.OutletBGround:BoardZone.OutletAGround;
        static bool IsGround(BoardZone zone) => zone==BoardZone.OutletAGround || zone==BoardZone.OutletBGround;
        /// <summary>Set by the experience: Aling Kuryenta is speaking, so the camera turns to her; the guide's lines show the work wall.</summary>
        public bool HomeownerSpeaking { get; set; }
        bool MeterInHand => SelectedTool==(int)BoardTool.Meter || BlackProbe!=null || RedProbe!=null;

        // ---------------------------------------------------------------- the guide's explanations: fan, hand, cutaway, labels
        public bool ApplianceShown => houseFixture!=null && houseFixture.ApplianceShown;
        public bool FanRunning => houseFixture!=null && houseFixture.FanRunning;
        public void ShowAppliance(char outlet) { if(houseFixture!=null) houseFixture.ShowAppliance(outlet); }
        public void HideAppliance() { if(houseFixture!=null) houseFixture.HideAppliance(); }
        bool explainHeld; Vector3 explainPosition; Quaternion explainRotation; float explainField=32;
        /// <summary>The part an explanation shot is on, for the see-through close-up; none for a wide shot.</summary>
        Vector3? explainFocus;
        /// <summary>
        /// Holds the camera on <paramref name="focus"/> seen from the outlet's <paramref name="side"/> (+1 the
        /// brass side, -1 the silver side) and a little in front, for an explanation.
        /// </summary>
        public void FrameScrew(char outlet,Vector3 focus,float side)
        {
            if(houseFixture==null) return;
            explainHeld=true; explainField=30; explainFocus=focus;
            explainPosition=focus+houseFixture.OutletRight(outlet)*(.13f*side)+houseFixture.OutletOut(outlet)*.17f+Vector3.up*.05f;
            // Aimed a little below the screw, so it sits above the dialogue.
            explainRotation=Quaternion.LookRotation((focus-explainPosition).normalized,Vector3.up)*Quaternion.Euler(7,0,0);
        }
        /// <summary>Holds the camera close on one part of the lab wall (a coupling, a screw), from the room and a little above.</summary>
        public void FramePart(Vector3 focus,float distance=.22f)
        {
            if(houseFixture==null || !houseFixture.IsLab) return;
            explainHeld=true; explainField=30; explainFocus=focus;
            explainPosition=focus+houseFixture.WallOut*distance+houseFixture.RunRight*(distance*.25f)+Vector3.up*(distance*.3f);
            // Aimed a little below the part, so it sits above the dialogue.
            explainRotation=Quaternion.LookRotation((focus-explainPosition).normalized,Vector3.up)*Quaternion.Euler(7,0,0);
        }
        /// <summary>
        /// Holds the camera on the plugged-in fan and its outlet together (and the hand's reach to the
        /// fan's side), from in front and a little to the right, all of it above the dialogue.
        /// </summary>
        public void FrameAppliance()
        {
            if(houseFixture==null || !houseFixture.ApplianceShown) return;
            char outlet=houseFixture.ApplianceOutlet;
            var right=houseFixture.OutletRight(outlet); var wallOut=houseFixture.OutletOut(outlet);
            var points=new List<Vector3>();
            var b=houseFixture.ApplianceBounds;
            for(int c=0;c<8;c++) points.Add(b.center+Vector3.Scale(b.extents*.85f,new Vector3((c&1)==0 ? -1:1,(c&2)==0 ? -1:1,(c&4)==0 ? -1:1)));
            var socket=houseFixture.OutletCentre(outlet);
            foreach(var corner in new[]{new Vector2(-.05f,-.07f),new Vector2(.05f,.07f)}) points.Add(socket+right*corner.x+Vector3.up*corner.y);
            // Room on the fan's far side for a hand coming in.
            points.Add(houseFixture.FanCasePoint-right*.26f);
            explainField=36;
            explainRotation=Quaternion.LookRotation(-(wallOut+right*.22f).normalized,Vector3.up)*Quaternion.Euler(12,0,0);
            FitView(points,explainRotation,explainField,new Rect(.06f,.24f,.86f,.62f),out explainPosition);
            explainHeld=true; explainFocus=null;
        }
        public void ClearFrame() { explainHeld=false; }
        public void SetFanSwitch(bool on) { if(houseFixture!=null) houseFixture.SetFanSwitch(on); }
        public void SetCutaway(char outlet,bool on) { if(houseFixture!=null) houseFixture.SetCutaway(outlet,on); }
        /// <summary>A hand reaching in from the lower right of the picture toward <paramref name="target"/> (reach 0..1).</summary>
        public void ShowHand(Vector3 target,float reach) => ShowHand(target,reach,false);
        /// <summary>The same hand, from the right of the picture (<paramref name="fromRight"/>), clear of a conduit coming from the left.</summary>
        public void ShowHand(Vector3 target,float reach,bool fromRight)
        {
            if(houseFixture==null) return;
            // In from the side along the wall, at about the height of what it touches.
            char outlet=houseFixture.ApplianceOutlet;
            houseFixture.ShowHand(target,target+houseFixture.OutletRight(outlet)*(fromRight ? .5f:-.5f)+houseFixture.OutletOut(outlet)*.16f+Vector3.up*.04f,reach);
        }
        public void HideHand() { if(houseFixture!=null) houseFixture.HideHand(); }
        bool pointerExplain;
        /// <summary>The guide's arrow and label on a part during an explanation (null hides it).</summary>
        public void PointOut(Vector3? world,string label) { PointAt(world,PointerKind.Tool,label); pointerExplain=world!=null; }
        /// <summary>Everything an explanation put out is put away.</summary>
        void ResetExplanationProps()
        {
            if(pointerExplain) PointOut(null,"");
            explainHeld=false;
            if(houseFixture==null) return;
            houseFixture.HideAppliance(); houseFixture.SetCutaway('A',false); houseFixture.SetCutaway('B',false);
            houseFixture.Plan?.Highlight(null);
        }
        /// <summary>The fan (and the hand) in the picture with its outlet.</summary>
        void AddApplianceRoom(List<Vector3> points,char outlet)
        {
            if(houseFixture==null || !houseFixture.ApplianceShown || houseFixture.ApplianceOutlet!=outlet) return;
            var b=houseFixture.ApplianceBounds;
            points.Add(b.min); points.Add(b.max); points.Add(new Vector3(b.min.x,b.max.y,b.min.z)); points.Add(new Vector3(b.max.x,b.min.y,b.max.z));
        }

        // ---------------------------------------------------------------- the meter close-up
        // In the house the meter is shown big on screen while it is in use: a live close-up of the
        // real meter (its display, its dial, the leads leaving its jacks) on the left, where the
        // reading is always readable and never behind the dialogue. Clicking it turns the dial.
        /// <summary>The meter body's own render layer (otherwise unused), so its close-up camera sees nothing else.</summary>
        const int MeterLayer=30;
        RectTransform meterInset;
        RawImage meterInsetImage;
        Text meterHint, meterTitle;
        Camera meterCamera;
        RenderTexture meterTexture;
        public bool MeterInsetVisible => meterInset!=null && meterInset.gameObject.activeSelf;
        /// <summary>
        /// Set by the experience while the meter itself is being explained: the close-up shows it
        /// on any location, with this note under it (the setting being explained).
        /// </summary>
        public string MeterCloseUp { get; set; }
        void EnsureMeterInset()
        {
            if(meterInset!=null) return;
            meterInset=Node("Meter close-up",overlayRoot);
            meterInset.anchorMin=meterInset.anchorMax=new Vector2(0,.5f); meterInset.pivot=new Vector2(0,.5f);
            meterInset.anchoredPosition=new Vector2(24,52); meterInset.sizeDelta=new Vector2(440,640);
            Panel(meterInset,new Color(.03f,.07f,.09f,.94f));
            var title=Label(meterInset,20); meterTitle=title; title.text="MULTIMETER"; title.fontStyle=FontStyle.Bold; title.alignment=TextAnchor.MiddleLeft;
            title.color=new Color(1f,.78f,.25f);
            title.rectTransform.anchorMin=new Vector2(0,1); title.rectTransform.anchorMax=new Vector2(1,1); title.rectTransform.pivot=new Vector2(.5f,1);
            title.rectTransform.offsetMin=new Vector2(16,-40); title.rectTransform.offsetMax=new Vector2(-16,-8);
            var picture=Node("Live meter",meterInset);
            picture.anchorMin=Vector2.zero; picture.anchorMax=Vector2.one; picture.offsetMin=new Vector2(10,44); picture.offsetMax=new Vector2(-10,-44);
            meterInsetImage=picture.gameObject.AddComponent<RawImage>(); meterInsetImage.raycastTarget=false;
            meterHint=Label(meterInset,17); var hint=meterHint; hint.alignment=TextAnchor.MiddleCenter; hint.color=new Color(.85f,.9f,.92f);
            hint.rectTransform.anchorMin=Vector2.zero; hint.rectTransform.anchorMax=new Vector2(1,0); hint.rectTransform.pivot=new Vector2(.5f,0);
            hint.rectTransform.offsetMin=new Vector2(10,8); hint.rectTransform.offsetMax=new Vector2(-10,40);
            meterTexture=new RenderTexture(840,1100,16,RenderTextureFormat.ARGB32) {name="Meter close-up"}; meterTexture.Create();
            meterInsetImage.texture=meterTexture;
            var go=new GameObject("Meter close-up camera"); go.transform.SetParent(root,false);
            meterCamera=go.AddComponent<Camera>(); meterCamera.targetTexture=meterTexture; meterCamera.clearFlags=CameraClearFlags.SolidColor;
            // It sees only the meter's own layer: never a wall or anything else around it.
            meterCamera.backgroundColor=new Color(.07f,.10f,.12f); meterCamera.cullingMask=1<<MeterLayer;
            meterCamera.nearClipPlane=.02f; meterCamera.farClipPlane=2; meterCamera.fieldOfView=34; meterCamera.enabled=false;
            Meter.SetBodyLayer(MeterLayer);
            meterInset.gameObject.SetActive(false);
            // On a phone (bigger text) the close-up reaches down to the dialogue box: the box moves right of it.
            CircuiTrain.UI.HUD.KeepClearOfController.Avoid(meterInset);
        }
        void UpdateMeterInset()
        {
            bool closeUp=!string.IsNullOrEmpty(MeterCloseUp);
            bool show=Active && !CinematicOwned && (closeUp || OnHouse && MeterInHand) && Meter!=null && Meter.gameObject.activeInHierarchy;
            if(show) EnsureMeterInset();
            if(meterInset==null) return;
            // In the house the meter body is drawn only in its close-up; on the Location 1 bench it is part of the scene.
            int mask=OnHouse ? view.cullingMask & ~(1<<MeterLayer):view.cullingMask | (1<<MeterLayer);
            if(view.cullingMask!=mask) view.cullingMask=mask;
            if(meterInset.gameObject.activeSelf!=show) meterInset.gameObject.SetActive(show);
            meterCamera.enabled=show;
            if(!show) return;
            // Square on to the meter's face, from its display down to the COM and VΩ labels under the jacks.
            var meter=Meter.transform;
            var face=meter.TransformPoint(new Vector3(0,WorkshopMultimeter.Thickness,-.002f));
            meterCamera.transform.SetPositionAndRotation(face+meter.up*.28f,Quaternion.LookRotation(-meter.up,meter.forward));
            meterHint.text=closeUp ? MeterCloseUp:padMode ? "□: turn the dial":"Click here or Q / E: turn the dial";
            // In the factory the meter has its clamp: it is the clamp meter.
            if(meterTitle!=null) meterTitle.text=HasClamp ? "CLAMP METER":"MULTIMETER";
        }
        /// <summary>Is the pointer over the meter close-up?</summary>
        bool OverMeterInset(Vector2 cursor) => MeterInsetVisible && RectTransformUtility.RectangleContainsScreenPoint(meterInset,cursor,null);
        void DisposeMeterInset() { if(meterTexture!=null) { meterTexture.Release(); Destroy(meterTexture); } }
        /// <summary>The outlet a zone works on; in the power room the outlet zones are outlet C's and the panel's zones have none.</summary>
        char ZoneOutlet(BoardZone zone) => OnPower ? PowerZoneOutlet(zone)
            : zone==BoardZone.OutletB || zone==BoardZone.OutletBLine || zone==BoardZone.OutletBNeutral || zone==BoardZone.OutletBGround ? 'B':'A';
        /// <summary>The lab zone a point of the lab's metal is worked from.</summary>
        BoardZone LabZoneOf(BoardPoint point) => point switch {
            BoardPoint.GroundBar => BoardZone.Panel,
            BoardPoint.Coupling1 or BoardPoint.Strap1 or BoardPoint.Box1 => BoardZone.LabRunPanel,
            BoardPoint.Coupling2 or BoardPoint.Strap2 => BoardZone.LabRunOutlet,
            BoardPoint.Box2 => Fitted('A') ? BoardZone.LabRunOutlet:BoardZone.LabBox,
            _ => BoardZone.LabBox };
        static bool IsSide(BoardZone zone) => zone==BoardZone.OutletALine || zone==BoardZone.OutletANeutral || zone==BoardZone.OutletBLine || zone==BoardZone.OutletBNeutral;
        static bool IsLineSide(BoardZone zone) => zone==BoardZone.OutletALine || zone==BoardZone.OutletBLine;
        bool Fitted(char outlet) => state!=null && state.Board.Fitted(outlet);
        BoardZone HouseZoneOf(BoardPoint point)
        {
            if(OnFactory) return FactoryZoneOf(point);
            if(OnPower && InPanel(point)) return PowerZoneOf(point);
            if(IsLabPoint(point)) return LabZoneOf(point);
            if(WiringBoard.IsJumper(point)) return Fitted('A') ? BoardZone.OutletA:BoardZone.LabBox;
            char outlet=WiringBoard.OutletOf(point);
            if(Fitted(outlet)) return FrontZone(outlet);
            if(WiringBoard.IsTail(point)) {
                // A tail is worked from the side its own screw is on.
                var end=state.Board.End(point);
                var at=end.Seated ? end.Terminal:WiringBoard.HomeScrew(point);
                return SideZone(outlet,WiringBoard.RoleOf(at));
            }
            return SideZone(outlet,WiringBoard.RoleOf(point));
        }
        bool HousePointInZone(BoardPoint point)
        {
            if(OnFactory) return FactoryPointInZone(point);
            if(OnPower && (InPanel(point) || ClampInHand)) return PowerPointInZone(point);
            if(OnPower && IsPanelZone(Zone)) return false;
            if(Zone==BoardZone.Overview) return true;
            if(Zone==BoardZone.Plan) return false;
            if(Zone==BoardZone.Panel) return point==BoardPoint.GroundBar;
            if(Zone==BoardZone.LabRunPanel) return point==BoardPoint.Coupling1 || point==BoardPoint.Strap1 || point==BoardPoint.Box1;
            if(Zone==BoardZone.LabRunOutlet) return point==BoardPoint.Coupling2 || point==BoardPoint.Strap2 || point==BoardPoint.Box2 || point==BoardPoint.Box1;
            if(Zone==BoardZone.LabBox)
                // The open box: both green screws, the jumper, the box itself, and every wire end in it.
                return !Fitted('A') && (WiringBoard.Lands(point) || point==BoardPoint.AG || point==BoardPoint.BondScrew || point==BoardPoint.Box2);
            if(IsLabPoint(point)) return Zone==BoardZone.OutletA && point==BoardPoint.Box2;
            char outlet=WiringBoard.OutletOf(point);
            if(outlet!=ZoneOutlet(Zone)) return false;
            // The green wire's view: every tail, and the green screw.
            if(IsGround(Zone)) return !Fitted(outlet) && (WiringBoard.IsTail(point) || WiringBoard.RoleOf(point)==BoardRole.Ground);
            if(!IsSide(Zone)) return Fitted(outlet) && WiringBoard.IsOutletScrew(point);
            if(Fitted(outlet)) return false;
            // From either side every tail can be reached; screws only on their own side.
            if(WiringBoard.IsTail(point)) return true;
            var role=WiringBoard.RoleOf(point);
            return IsLineSide(Zone) ? role==BoardRole.Line:role!=BoardRole.Line;
        }
        IEnumerable<BoardZone> HouseZones()
        {
            if(OnFactory) { foreach(var zone in FactoryZones()) yield return zone; yield break; }
            if(OnPower) { foreach(var zone in PowerZones()) yield return zone; yield break; }
            if(houseFixture!=null && houseFixture.Plan!=null) yield return BoardZone.Plan;
            yield return BoardZone.Panel;
            if(OnLab) { yield return BoardZone.LabRunPanel; yield return BoardZone.LabRunOutlet; }
            foreach(var outlet in state?.Board.Outlets ?? new[]{'A'}) {
                if(Fitted(outlet)) yield return FrontZone(outlet);
                else { yield return SideZone(outlet,BoardRole.Line); yield return SideZone(outlet,BoardRole.Neutral); yield return GroundZone(outlet); }
            }
        }
        Vector3 HouseZoneCentre(BoardZone zone)
        {
            if(zone==BoardZone.Plan && houseFixture.Plan!=null) return houseFixture.Plan.Centre;
            if(OnFactory) return FactoryZoneCentre(zone);
            if(OnPower && PowerZoneCentre(zone) is Vector3 powerCentre) return powerCentre;
            if(zone==BoardZone.Panel) return OnLab ? Vector3.Lerp(houseFixture.BreakerPosition,houseFixture.GroundBarCentre,.5f):houseFixture.BreakerPosition;
            if(zone==BoardZone.LabRunPanel) return Vector3.Lerp(houseFixture.ConduitMiddle(0),houseFixture.JunctionCentre,.5f);
            if(zone==BoardZone.LabRunOutlet) return houseFixture.ConduitMiddle(3);
            if(zone==BoardZone.LabBox) return Vector3.Lerp(houseFixture.ScrewPosition(BoardPoint.BondScrew),houseFixture.ScrewPosition(BoardPoint.AG),.5f);
            if(zone==BoardZone.Overview) return house.WorkWall.position+Vector3.up*.9f;
            char outlet=ZoneOutlet(zone);
            var centre=houseFixture.OutletCentre(outlet);
            if(IsGround(zone)) return houseFixture.TerminalPosition(WiringBoard.Screw(outlet,BoardRole.Ground));
            if(!IsSide(zone)) return centre;
            var side=houseFixture.SideNormal(WiringBoard.Screw(outlet,IsLineSide(zone) ? BoardRole.Line:BoardRole.Neutral));
            return centre+side*.022f;
        }
        BoardZone HouseZoneAt(Vector2 cursor)
        {
            float best=170*170*ScreenScale; var found=BoardZone.Overview;
            foreach(var zone in HouseZones()) {
                var screen=view.WorldToScreenPoint(HouseZoneCentre(zone)); if(screen.z<=0) continue;
                float d=((Vector2)screen-cursor).sqrMagnitude; if(d<best) { best=d; found=zone; }
            }
            return found;
        }
        /// <summary>Camera framing in the house: the work wall, the panel, a fitted outlet's face or one side of a hanging outlet.</summary>
        void HouseFrame(BoardZone zone,out Vector3 position,out Quaternion rotation,out float field)
        {
            if(zone==BoardZone.Plan && houseFixture.Plan!=null) {
                // The whole plan square on, between the mission header and the dialogue: a little above the middle of the screen.
                var sheet=houseFixture.Plan; field=30;
                float distance=sheet.Size.y*.5f/Mathf.Tan(field*.5f*Mathf.Deg2Rad)/.58f;
                position=sheet.Centre+sheet.Out*distance; rotation=Quaternion.LookRotation(-sheet.Out,Vector3.up)*Quaternion.Euler(2,0,0);
                return;
            }
            if(OnLab && LabFrame(zone,out position,out rotation,out field)) return;
            if(OnFactory && FactoryFrame(zone,out position,out rotation,out field)) return;
            if(OnPower && PowerFrame(zone,out position,out rotation,out field)) return;
            var wallOut=house.WorkWall.up;
            if(zone==BoardZone.Overview || zone==BoardZone.Supply || zone==BoardZone.Switch || zone==BoardZone.Lamp) {
                if(!Interactive && HomeownerSpeaking && house.GuidePose!=null && (session.Stage==TrainingStage.Orientation || session.Stage==TrainingStage.Ready)) {
                    // Aling Kuryenta speaking: her and the work wall, seen from across the sala.
                    var speaker=house.GuidePose.position+Vector3.up*1.15f;
                    var wall=Vector3.Lerp(speaker,houseFixture.BreakerPosition,.55f);
                    position=house.transform.TransformPoint(new Vector3(.95f,1.55f,.35f)); rotation=Quaternion.LookRotation(wall-position); field=50; return;
                }
                // Standing back from the wall, looking a little down and in from the side: just far
                // enough that every outlet and the panel's breaker fit inside the safe part of the screen.
                var outlets=state?.Board.Outlets ?? new[]{'A'};
                var points=new List<Vector3>();
                foreach(var o in outlets) {
                    var c=houseFixture.OutletCentre(o);
                    foreach(var corner in new[]{new Vector2(-.05f,-.08f),new Vector2(.05f,-.08f),new Vector2(-.05f,.07f),new Vector2(.05f,.07f)})
                        points.Add(c+house.WorkWall.right*corner.x+Vector3.up*corner.y);
                }
                // Revvy, when he is in the sala, is in the picture too, hops and all.
                if(house.Boss!=null && house.Boss.activeInHierarchy && house.BossPose!=null)
                    foreach(var corner in new[]{new Vector2(-.38f,.05f),new Vector2(.38f,.05f),new Vector2(-.38f,1.0f),new Vector2(.38f,1.0f)})
                        points.Add(house.BossPose.position+house.WorkWall.right*corner.x*house.Boss.transform.localScale.x+Vector3.up*corner.y*house.Boss.transform.localScale.y/.75f);
                var breaker=houseFixture.BreakerPosition;
                foreach(var corner in new[]{new Vector2(-.06f,-.07f),new Vector2(.06f,-.07f),new Vector2(-.06f,.08f),new Vector2(.06f,.08f)})
                    points.Add(breaker+house.WorkWall.right*corner.x+Vector3.up*corner.y);
                // The job's plan on the wall is in the picture too.
                if(houseFixture.Plan!=null)
                    foreach(var corner in new[]{new Vector2(-.5f,-.5f),new Vector2(.5f,-.5f),new Vector2(-.5f,.5f),new Vector2(.5f,.5f)})
                        points.Add(houseFixture.Plan.Centre+house.WorkWall.right*corner.x*houseFixture.Plan.Size.x+Vector3.up*corner.y*houseFixture.Plan.Size.y);
                field=52; rotation=Quaternion.LookRotation(Quaternion.AngleAxis(-12,Vector3.up)*-wallOut)*Quaternion.Euler(22,0,0);
                FitView(points,rotation,field,new Rect(.04f,.16f,.82f,.72f),out position); return;
            }
            if(zone==BoardZone.Panel) {
                var focus=houseFixture.BreakerPosition;
                position=focus+wallOut*.42f+Vector3.up*.08f+house.WorkWall.right*.06f; rotation=Quaternion.LookRotation(focus-position); field=36; return;
            }
            char outlet=ZoneOutlet(zone);
            var centre=houseFixture.OutletCentre(outlet);
            if(!IsSide(zone) && MeterInHand) {
                // Meter work: the whole outlet (and its loose tails), square on and a little from above,
                // with room round it, right of the meter close-up and clear above the dialogue.
                var points=new List<Vector3>();
                foreach(var corner in new[]{new Vector2(-.06f,-.09f),new Vector2(.06f,-.09f),new Vector2(-.06f,.09f),new Vector2(.06f,.09f)})
                    points.Add(centre+house.WorkWall.right*corner.x+Vector3.up*corner.y);
                if(!Fitted(outlet)) foreach(var role in new[]{BoardRole.Line,BoardRole.Neutral,BoardRole.Ground}) points.Add(houseFixture.TerminalPosition(WiringBoard.Tail(outlet,role)));
                field=36; rotation=Quaternion.LookRotation(-wallOut)*Quaternion.Euler(10,0,0);
                FitView(points,rotation,field,new Rect(.28f,.22f,.57f,.64f),out position); return;
            }
            if(IsGround(zone)) {
                // The green screw sits low on the face of a hanging outlet: seen from in front and a little
                // below, looking slightly up, with the green wire coming up to it. Never from under the outlet.
                var greenScrew=houseFixture.TerminalPosition(WiringBoard.Screw(outlet,BoardRole.Ground));
                var greenTail=WiringBoard.Tail(outlet,BoardRole.Ground);
                var along=houseFixture.OutletRight(outlet);
                var ground=new List<Vector3>{greenScrew+Vector3.up*.035f,greenScrew-Vector3.up*.02f,greenScrew+along*.03f,greenScrew-along*.03f,houseFixture.TerminalPosition(greenTail)};
                if(SelectedTool==(int)BoardTool.Stripper && state!=null && !state.Board.End(greenTail).Seated) ground.Add(houseFixture.WireEndPosition(greenTail)+houseFixture.WireDirection(greenTail)*.05f);
                field=34; rotation=Quaternion.LookRotation(-houseFixture.OutletOut(outlet),Vector3.up)*Quaternion.Euler(-8,0,0);
                FitView(ground,rotation,field,new Rect(.14f,.24f,.70f,.62f),out position);
                return;
            }
            if(!IsSide(zone)) {
                // The outlet's face (and, while it hangs out, its tails), a little from above, all of it
                // between the header and the dialogue.
                var front=new List<Vector3>();
                foreach(var corner in new[]{new Vector2(-.06f,-.09f),new Vector2(.06f,-.09f),new Vector2(-.06f,.09f),new Vector2(.06f,.09f)})
                    front.Add(centre+house.WorkWall.right*corner.x+Vector3.up*corner.y);
                if(!Fitted(outlet)) foreach(var role in new[]{BoardRole.Line,BoardRole.Neutral,BoardRole.Ground}) front.Add(houseFixture.TerminalPosition(WiringBoard.Tail(outlet,role)));
                AddStripRoom(front,outlet);
                AddApplianceRoom(front,outlet);
                field=36; rotation=Quaternion.LookRotation(-wallOut)*Quaternion.Euler(16,0,0);
                FitView(front,rotation,field,new Rect(.08f,.22f,.76f,.64f),out position); return;
            }
            var screw=WiringBoard.Screw(outlet,IsLineSide(zone) ? BoardRole.Line:BoardRole.Neutral);
            var side=houseFixture.SideNormal(screw);
            // From the side and a little in front and above: the screw, the whole height of the
            // receptacle and the tail coming up to it, all above the dialogue.
            var look=-(side*.20f+wallOut*.13f+Vector3.up*.07f).normalized;
            var sideView=new List<Vector3>();
            var head=houseFixture.TerminalPosition(screw);
            foreach(var dy in new[]{-.03f,.02f}) sideView.Add(head+Vector3.up*dy);
            foreach(var dy in new[]{-.065f,.065f}) sideView.Add(centre+Vector3.up*dy);
            sideView.Add(houseFixture.TerminalPosition(WiringBoard.Tail(outlet,IsLineSide(zone) ? BoardRole.Line:BoardRole.Neutral)));
            AddStripRoom(sideView,outlet);
            field=36; rotation=Quaternion.LookRotation(look);
            FitView(sideView,rotation,field,new Rect(.10f,.22f,.72f,.64f),out position);
        }
        /// <summary>With the stripper in hand, room below each loose tail for the pull, so the drag stays above the dialogue.</summary>
        void AddStripRoom(List<Vector3> points,char outlet)
        {
            if(SelectedTool!=(int)BoardTool.Stripper || state==null) return;
            foreach(var role in new[]{BoardRole.Line,BoardRole.Neutral,BoardRole.Ground}) {
                var tail=WiringBoard.Tail(outlet,role);
                if(state.Board.End(tail).Seated) continue;
                points.Add(houseFixture.WireEndPosition(tail)+houseFixture.WireDirection(tail)*.05f);
            }
        }
        /// <summary>
        /// Places a camera of this orientation and field as close as it can be while every point
        /// stays inside <paramref name="safe"/> (viewport units, clear of the HUD), centred on them.
        /// </summary>
        void FitView(List<Vector3> points,Quaternion rotation,float field,Rect safe,out Vector3 position)
        {
            var forward=rotation*Vector3.forward; var right=rotation*Vector3.right; var up=rotation*Vector3.up;
            float tanV=Mathf.Tan(field*Mathf.Deg2Rad*.5f), tanH=tanV*Mathf.Max(.6f,view.aspect);
            // Screen-space offsets of the safe rectangle's edges from the image centre.
            float left=(safe.xMin-.5f)*2*tanH, rightEdge=(safe.xMax-.5f)*2*tanH, bottom=(safe.yMin-.5f)*2*tanV, top=(safe.yMax-.5f)*2*tanV;
            var centre=points.Aggregate(Vector3.zero,(s,p)=>s+p)/points.Count;
            // Centre the points in the safe rectangle: shift the aim so its middle lands on them.
            float midX=(left+rightEdge)*.5f, midY=(bottom+top)*.5f, halfX=(rightEdge-left)*.5f, halfY=(top-bottom)*.5f;
            float distance=.3f;
            foreach(var p in points) {
                var r=p-centre; float x=Vector3.Dot(r,right), y=Vector3.Dot(r,up), z=Vector3.Dot(r,forward);
                distance=Mathf.Max(distance,Mathf.Abs(x-midX*z)/halfX-z,Mathf.Abs(y-midY*z)/halfY-z);
            }
            position=centre-forward*distance-right*midX*distance-up*midY*distance;
        }
        void HouseCloseLook(BoardPoint point,out Vector3 position,out Quaternion rotation,out float field)
        {
            var focus=Fixture.TerminalPosition(point);
            if(OnPower && InPanel(point)) {
                // Inside the panel: square on from the room, a little above.
                position=focus+house.WorkWall.up*.12f+Vector3.up*.03f; rotation=Quaternion.LookRotation(focus-position); field=30; return;
            }
            var normal=WiringBoard.IsOutletScrew(point) && !Fitted(WiringBoard.OutletOf(point)) || IsLabPoint(point) ? houseFixture.SideNormal(point):house.WorkWall.up;
            position=focus+normal*.11f+house.WorkWall.up*.04f+Vector3.up*.03f; rotation=Quaternion.LookRotation(focus-position); field=30;
        }
        Plane HousePlane()
        {
            if(OnPower) return PowerPlane();
            if(OnLab && (Zone==BoardZone.LabRunPanel || Zone==BoardZone.LabRunOutlet || Zone==BoardZone.Panel))
                return new Plane(house.WorkWall.up,houseFixture.ConduitMiddle(Zone==BoardZone.LabRunOutlet ? 3:1));
            char outlet=OnFactory && Zone==BoardZone.MachineBox ? 'M':Zone==BoardZone.Overview || Zone==BoardZone.Panel ? 'A':ZoneOutlet(Zone);
            var normal=IsSide(Zone) ? houseFixture.SideNormal(WiringBoard.Screw(outlet,IsLineSide(Zone) ? BoardRole.Line:BoardRole.Neutral)):house.WorkWall.up;
            return new Plane(normal,houseFixture.OutletCentre(outlet));
        }
        /// <summary>The outlet whose receptacle body is under the pointer, if any.</summary>
        char HouseDeviceAt(Vector2 cursor)
        {
            foreach(var outlet in state.Board.Outlets) {
                var device=houseFixture.DeviceTarget(outlet);
                if(device==null) continue;
                var plate=houseFixture.PlateTarget(outlet);
                foreach(var hit in Physics.RaycastAll(view.ScreenPointToRay(cursor),6f))
                    if(hit.collider.transform.IsChildOf(device) || plate!=null && plate.gameObject.activeInHierarchy && hit.collider.transform.IsChildOf(plate)) return outlet;
                var screen=view.WorldToScreenPoint(device.position);
                if(screen.z>0 && ((Vector2)screen-cursor).sqrMagnitude<38*38*ScreenScale) return outlet;
            }
            return '\0';
        }
        /// <summary>The outlet whose mounting screw (the plate's top screw, or the receptacle's when it hangs out) is under the pointer, if any.</summary>
        char MountScrewAt(Vector2 cursor)
        {
            foreach(var outlet in state.Board.Outlets) {
                if(!houseFixture.HasOutlet(outlet)) continue;
                var screen=view.WorldToScreenPoint(houseFixture.MountScrew(outlet));
                if(screen.z>0 && ((Vector2)screen-cursor).sqrMagnitude<44*44*ScreenScale) return outlet;
            }
            return '\0';
        }
        /// <summary>The hint shown with the screwdriver over an outlet's mounting screw or its fitted plate.</summary>
        string HouseMountTip(Vector2 cursor)
        {
            if(!OnHouse || SelectedTool!=(int)BoardTool.Screwdriver || Zone==BoardZone.Overview || state==null) return "";
            char outlet=MountScrewAt(cursor);
            if(outlet=='\0' && HoveredPoint==null) outlet=HouseDeviceAt(cursor);
            if(outlet=='\0') return "";
            if(OnFactory) return Fitted(outlet) ? "Circle counter-clockwise to open the cover":"Circle clockwise to screw the cover shut";
            if(OnPower && outlet!='C') return Fitted(outlet) ? "Circle counter-clockwise to take the dead-front off":"Circle clockwise to screw the dead-front on";
            return Fitted(outlet) ? "Circle counter-clockwise to unscrew the outlet":"Circle clockwise to screw it into its box";
        }

        // ---------------------------------------------------------------- actions
        string WireName(BoardPoint tail) => WiringBoard.IsTap(tail) ? WiringBoard.Name(tail) : WiringBoard.IsJumper(tail) || OnLab && WiringBoard.RoleOf(tail)==BoardRole.Ground ? "green jumper"
            : WiringBoard.RoleOf(tail) switch { BoardRole.Line=>"red line wire", BoardRole.Neutral=>"white neutral wire", _=>"green ground wire" };
        static string ScrewName(BoardPoint screw) => screw==BoardPoint.BondScrew ? "box's green screw" : WiringBoard.RoleOf(screw) switch { BoardRole.Line=>"brass screw", BoardRole.Neutral=>"silver screw", _=>"green screw" };
        /// <summary>The outlet a point is part of, for taking it out of its box: none for the lab's metal.</summary>
        static char MountOutletOf(BoardPoint point) => IsLabPoint(point) ? '\0':WiringBoard.OutletOf(point);
        void BeginHouse(BoardPoint point,Vector2 cursor)
        {
            var board=state.Board;
            if(point==BoardPoint.HomeRun && SelectedTool!=(int)BoardTool.Meter) { Refuse("That is the home run. The clamp meter on A~ reads it.",point); return; }
            if(OnPower && IsPanelMetal(point) && SelectedTool>=0 && SelectedTool!=(int)BoardTool.Meter) { Refuse("That is for the meter's probe.",point); return; }
            bool tail=WiringBoard.Lands(point);
            if(IsLabPoint(point) && SelectedTool>=0 && SelectedTool!=(int)BoardTool.Meter) {
                bool screw=WiringBoard.IsFitting(point) || point==BoardPoint.BondScrew;
                if(!screw) { Refuse(point==BoardPoint.GroundBar ? "The ground bar is for the meter's probe.":"Nothing to turn on the box. Probe it with the meter.",point); return; }
                if(WiringBoard.IsFitting(point) && SelectedTool!=(int)BoardTool.Screwdriver) { Refuse("That screw is turned with the screwdriver.",point); return; }
            }
            switch((BoardTool?)(SelectedTool<0 ? null:(BoardTool?)SelectedTool)) {
                case null:
                    if(Inspecting!=point) Inspect(point);
                    Zone=HouseZoneOf(point); Inspecting=point; WorkshopSoundPlayer.Play(WorkshopCue.Select); return;
                case BoardTool.Meter:
                    if(HasClamp && MeterMode==MeterMode.Amps) { PlaceClamp(point); return; }
                    PlaceProbe(nextProbeRed,point); nextProbeRed=!nextProbeRed; return;
                case BoardTool.Screwdriver:
                    if(tail) {
                        // A wire hooked on a screw: the screwdriver goes to that screw.
                        var hooked=board.End(point);
                        if(!hooked.Seated) { Refuse("Turn a screw, not the wire.",point); return; }
                        point=hooked.Terminal;
                    }
                    // On a fitted outlet the screwdriver can only take it out: anywhere on it starts that.
                    if(MountOutletOf(point)!='\0' && Fitted(MountOutletOf(point))) { BeginMount(MountOutletOf(point),cursor); return; }
                    if(!Touch(BoardTool.Screwdriver,point)) return;
                    StartGesture(Gesture.Turn,point,cursor); return;
                case BoardTool.Pliers: {
                    if(tail) {
                        var end=board.End(point);
                        if(end.Seated) {
                            if(board.Tight(end.Terminal)) { Refuse("That screw is tight. Loosen it first.",point); return; }
                            if(!Touch(BoardTool.Pliers,point)) return;
                            StartGesture(Gesture.Unhook,point,cursor); return;
                        }
                        if(end.Strip==StripLength.None) { Refuse("Strip the insulation off first.",point); return; }
                        if(!Touch(BoardTool.Pliers,point)) return;
                        Carried=point; WorkshopSoundPlayer.Play(WorkshopCue.Grip);
                        Say("Holding the "+WireName(point)+". Now circle the screw it goes on.",Tone.Plain,point);
                        return;
                    }
                    var on=board.TailAt(point);
                    if(on!=null) {
                        if(board.Tight(point)) { Refuse("That screw is tight. Loosen it first.",point); return; }
                        if(!Touch(BoardTool.Pliers,point)) return;
                        StartGesture(Gesture.Unhook,on.Value,cursor); return;
                    }
                    if(Carried==null) { Refuse("Pick up a wire end with the pliers first.",point); return; }
                    if(WiringBoard.OutletOf(Carried.Value)!=WiringBoard.OutletOf(point)) { Refuse("That wire cannot reach the other box.",point); return; }
                    if(board.Tight(point)) { Refuse("The screw is tight. Loosen it so the hook fits.",point); return; }
                    if(!Touch(BoardTool.Pliers,point)) return;
                    StartGesture(Gesture.Hook,point,cursor); gestureEnd=Carried.Value;
                    return;
                }
                case BoardTool.Stripper:
                    if(!tail) { Refuse("Strip a wire end, not a screw.",point); return; }
                    if(board.End(point).Seated) { Refuse("Take the wire off the screw before stripping it.",point); return; }
                    if(!Touch(BoardTool.Stripper,point)) return;
                    StartGesture(Gesture.Strip,point,cursor); return;
            }
        }
        /// <summary>Three full turns of the screwdriver on the receptacle: clockwise fits it in its box, counter-clockwise takes it out.</summary>
        void BeginMount(char outlet,Vector2 cursor)
        {
            mountOutlet=outlet;
            StartGesture(Gesture.Mount,WiringBoard.Screw(outlet,BoardRole.Line),cursor);
        }
        Vector3 GestureCentre => gesture==Gesture.Mount && houseFixture!=null ? houseFixture.MountScrew(mountOutlet):Fixture.TerminalPosition(gesturePoint);
        public bool Gesturing => gesture!=Gesture.None;
        bool MountOutlet(char outlet,bool fit)
        {
            bool accepted=Act(TrainingAction.BoardMount,outlet.ToString(),fit ? "fit":"remove");
            WorkshopSoundPlayer.Play(accepted ? WorkshopCue.Done:WorkshopCue.Error);
            var at=OnPower && outlet!='C' ? houseFixture.MountScrew(outlet):houseFixture.OutletCentre(outlet);
            bool panel=OnPower && outlet!='C';
            if(accepted) Say(panel ? fit ? "Dead-front on and screwed shut":"Dead-front off: the panel is open"
                : OnFactory ? fit ? "Cover closed and screwed shut":"Cover open":fit ? "Outlet fitted in its box":"Outlet out of its box",Tone.Plain,at);
            else if(state.Board.Energized && !HideMistakes) Say((OnFactory ? "Zap! The light is live. ":"Zap! The outlet is live. ")+BreakerOffLine,Tone.Bad,at);
            if(accepted) { Zone=panel ? BoardZone.Panel:fit ? FrontZone(outlet):SideZone(outlet,BoardRole.Line); Carried=null; }
            return accepted;
        }
        public bool Mount(char outlet,bool fit) => MountOutlet(outlet,fit);
        string HouseToolTip(BoardTool tool,BoardPoint point,bool pad)
        {
            var board=state.Board; bool tail=WiringBoard.Lands(point);
            string hold=pad ? "Hold ✕, ":"";
            if(IsLabPoint(point) && !WiringBoard.IsFitting(point) && point!=BoardPoint.BondScrew) return "";
            if(WiringBoard.IsFitting(point)) return tool!=BoardTool.Screwdriver ? "":board.Tight(point) ? hold+"circle counter-clockwise to loosen":hold+"circle clockwise to tighten";
            switch(tool) {
                case BoardTool.Stripper: return tail && !board.End(point).Seated ? (pad ? "Hold ✕, push up to strip":"Drag to strip"):"";
                case BoardTool.Pliers:
                    if(tail) {
                        var end=board.End(point);
                        if(end.Seated) return board.Tight(end.Terminal) ? "":pad ? "Hold ✕, push to unhook":"Drag away to unhook";
                        return end.Strip==StripLength.None ? "":(pad ? "✕: pick it up":"Click: pick it up");
                    }
                    if(board.TailAt(point)!=null) return board.Tight(point) ? "":pad ? "Hold ✕, push to unhook":"Drag away to unhook";
                    return Carried!=null && !board.Tight(point) ? hold+(pad ? "circle the stick to hook the ":"circle to hook the ")+WireName(Carried.Value):"";
                case BoardTool.Screwdriver:
                    if(tail && !board.End(point).Seated) return "";
                    if(tail) point=board.End(point).Terminal;
                    if(MountOutletOf(point)!='\0' && Fitted(MountOutletOf(point))) return hold+"circle counter-clockwise to unscrew the outlet";
                    return board.Tight(point) ? hold+"circle counter-clockwise to loosen":hold+"circle clockwise to tighten";
                default: return "";
            }
        }

        /// <summary>Keyboard fallback in the house: arrows circle a screw, W strips a tail or pulls a loose hook off.</summary>
        bool StartHouseKeyboardGesture(BoardPoint point)
        {
            var move=rotate.ReadValue<Vector2>();
            var board=state.Board; bool tail=WiringBoard.Lands(point);
            if(IsLabPoint(point) && !WiringBoard.IsFitting(point) && point!=BoardPoint.BondScrew) return false;
            if(WiringBoard.IsFitting(point) && SelectedTool!=(int)BoardTool.Screwdriver) return false;
            if(SelectedTool==(int)BoardTool.Pliers && pullUp.WasPressedThisFrame()) {
                var end=EndAt(point);
                if(WiringBoard.Lands(end) && board.End(end).Seated && !board.Tight(board.End(end).Terminal)) { Unhook(point); return true; }
            }
            bool wantsTurn=move.sqrMagnitude>.25f && !tail && (SelectedTool==(int)BoardTool.Screwdriver || SelectedTool==(int)BoardTool.Pliers && Carried!=null);
            bool wantsStrip=SelectedTool==(int)BoardTool.Stripper && tail && pullUp.WasPressedThisFrame() && !board.End(point).Seated;
            if(!wantsTurn && !wantsStrip) return false;
            if(SelectedTool==(int)BoardTool.Pliers && (board.Tight(point) || board.TailAt(point)!=null || Fitted(WiringBoard.OutletOf(point)))) return false;
            if(SelectedTool==(int)BoardTool.Screwdriver && MountOutletOf(point)!='\0' && Fitted(MountOutletOf(point))) return false;
            var tool=(BoardTool)SelectedTool;
            if(!Touch(tool,point)) return true;
            StartGesture(tool==BoardTool.Screwdriver ? Gesture.Turn:tool==BoardTool.Pliers ? Gesture.Hook:Gesture.Strip,point,Vector2.zero);
            if(tool==BoardTool.Pliers) gestureEnd=Carried.Value;
            keyboardGesture=true; lastQuadrant=-1;
            if(wantsStrip) SetStripPull(.1f);
            return true;
        }

        // ---------------------------------------------------------------- guidance (the introduction)
        void PresentHouseGuidance()
        {
            var step=BoardCoach.Next(state);
            // A meter step moves on to the red probe's place once the black one is on.
            string key=step.ToString()+(step.Measures ? "|"+(BlackProbe==step.Point):"");
            if(key!=lastStepKey) {
                bool first=lastStepKey=="";
                lastStepKey=key;
                GuideZone(OnPower && PowerStepZone(step) is BoardZone powerZone ? powerZone
                    : OnFactory && FactoryStepZone(step)==BoardZone.Panel ? BoardZone.Panel
                    : step.UsesPoint ? HouseZoneOf(step.Kind==BoardStepKind.Hook ? step.Other:step.Point)
                    : step.Measures ? HouseZoneOf(BlackProbe==step.Point ? step.Other:step.Point)
                    : step.Kind==BoardStepKind.FitOutlet || step.Kind==BoardStepKind.RemoveOutlet ? FrontZone(step.Outlet)
                    : step.Kind==BoardStepKind.BreakerOff || step.Kind==BoardStepKind.BreakerOn ? BoardZone.Panel:BoardZone.Overview,first);
            }
            UpdateGuideZone();
            string line=BoardCoach.Say(step,state);
            Transform target=null; var tool=step.Tool;
            practice.BoardRailHint=tool!=null && SelectedTool!=(int)tool.Value ? (int)tool.Value:-1;
            guidance.NoMovement();
            BoardPoint? point=null;
            if(!(OnFactory && PresentFactoryStep(step,ref line,ref target,ref point)) && !(OnPower && PresentPowerStep(step,ref line,ref target,ref point)))
            switch(step.Kind) {
                case BoardStepKind.BreakerOn when MeterMode==MeterMode.Ohms && (BlackProbe!=null || RedProbe!=null):
                    target=Meter.transform; line="Put the meter down before the power goes back on. (Right click)"; break;
                case BoardStepKind.BreakerOff: case BoardStepKind.BreakerOn:
                    target=houseFixture.BreakerTarget; PointAt(houseFixture.BreakerPosition,PointerKind.Tool,step.Kind==BoardStepKind.BreakerOff ? "BREAKER OFF":"BREAKER ON"); break;
                case BoardStepKind.FitOutlet: case BoardStepKind.RemoveOutlet:
                    target=houseFixture.DeviceTarget(step.Outlet);
                    // The arrow shows the screw straight away, so the learner sees where before picking up the tool.
                    PointAt(houseFixture.MountScrew(step.Outlet),PointerKind.Tool,step.Kind==BoardStepKind.FitOutlet ? "SCREW IN HERE":"UNSCREW HERE");
                    if(SelectedTool!=(int)BoardTool.Screwdriver) line+="\nPick up the screwdriver (1).";
                    else if(OnFactory) line+=step.Kind==BoardStepKind.FitOutlet ? "\nPut it on the cover's screw and circle clockwise." : "\nPut it on the cover's screw and circle counter-clockwise.";
                    else line+=step.Kind==BoardStepKind.FitOutlet ? "\nPut it on the top screw and circle clockwise."
                        : "\nTwo screws hold the plate to the box. Put the screwdriver on the top one and circle counter-clockwise.";
                    break;
                case BoardStepKind.ProveDead: case BoardStepKind.TestCircuit: case BoardStepKind.CheckOutlet: case BoardStepKind.TestBond: {
                    var wanted=step.Kind==BoardStepKind.TestCircuit || step.Kind==BoardStepKind.TestBond ? MeterMode.Ohms:MeterMode.AcVolts;
                    if(SelectedTool!=(int)BoardTool.Meter) line+="\nPick up the meter (2).";
                    else if(MeterMode!=wanted) { target=Meter.Dial; line=DialLine(wanted); }
                    else if(BlackProbe!=step.Point) {
                        point=step.Point;
                        line=step.Kind==BoardStepKind.TestBond ? "Black probe on the ground bar: ground itself, the reference every bond is measured from." : BlackLine("the "+ProbeName(step.Point));
                        PointAt(Fixture.TerminalPosition(step.Point),PointerKind.BlackProbe,"BLACK PROBE · "+ProbeTag(step.Point));
                    }
                    else if(RedProbe!=step.Other) {
                        point=step.Other;
                        line=step.Kind==BoardStepKind.TestBond ? "Red probe on the "+BoardCoach.PartName(step.Other)+": the metal being tested. If it is bonded, the meter beeps." : RedLine("the "+ProbeName(step.Other));
                        PointAt(Fixture.TerminalPosition(step.Other),PointerKind.RedProbe,"RED PROBE · "+ProbeTag(step.Other));
                    }
                    else line=step.Kind==BoardStepKind.ProveDead ? "Read the meter. It must say 0.0 V."
                        : step.Kind==BoardStepKind.TestCircuit && (OnFactory || OnPower) ? MeterDisplay==WiringBoard.OpenDisplay ? "OL: open. A wire is not making contact."
                            : MeterDisplay.StartsWith("0") ? "About 0 Ω: a short. Find it before power."
                            : "Read it: "+MeterDisplay+" Ω. "+(OnPower ? WiringBoard.OutletOf(step.Other)=='A' ? "The fan's motor is there, and no short.":"The dehumidifier is there, and no short.":"The light's driver is there, and no short.")
                        : step.Kind==BoardStepKind.TestCircuit ? MeterDisplay==WiringBoard.OpenDisplay ? "OL: no short between line and neutral." : "A beep means a short. Find it before power."
                        : step.Kind==BoardStepKind.TestBond ? MeterDisplay==WiringBoard.OpenDisplay ? "OL: the "+BoardCoach.PartName(step.Other)+" floats. Nothing joins it to the ground bar."
                            : "A beep and about 0 Ω: the "+BoardCoach.PartName(step.Other)+" is bonded to ground."
                        : "Read it: "+ExpectedReading(step)+".";
                    if(point!=null) target=Fixture.PointTarget(point.Value);
                    break;
                }
                case BoardStepKind.Hook:
                    if(SelectedTool!=(int)BoardTool.Pliers) { line+="\nPick up the pliers (3)."; point=step.Point; }
                    else if(Carried!=step.Point) { line="Pick up the "+WireName(step.Point)+" with the pliers."; point=step.Point; PointAt(Fixture.WireEndPosition(step.Point),PointerKind.Tool,"PICK UP THIS WIRE"); }
                    else { point=step.Other; PointAt(Fixture.TerminalPosition(step.Other),PointerKind.Tool,"HOOK IT HERE, CLOCKWISE"); }
                    target=Fixture.PointTarget(point.Value);
                    break;
                default:
                    if(step.UsesPoint) {
                        point=step.Point; target=Fixture.PointTarget(step.Point);
                        if(tool!=null && SelectedTool!=(int)tool.Value) line+="\nPick up the "+ToolName(tool.Value)+" ("+((int)tool.Value+1)+").";
                        else PointAt(step.Kind==BoardStepKind.Strip || step.Kind==BoardStepKind.Unhook ? Fixture.WireEndPosition(step.Point):Fixture.TerminalPosition(step.Point),PointerKind.Tool,PointerLabel(step.Kind));
                    }
                    break;
            }
            if(target!=null) guidance.Highlight(target,Vector3.zero); else guidance.Highlight(null,Vector3.zero);
            guideTarget=point;
            GuideLine=line;
        }
        string ProbeName(BoardPoint point) => OnPower && PowerProbeName(point) is string panelName ? panelName
            : WiringBoard.Lands(point) ? WireName(point)
            : point==BoardPoint.GroundBar ? "ground bar in the lab panel" : point==BoardPoint.Box1 ? "junction box's cover" : point==BoardPoint.Box2 ? "outlet box's bare metal"
            : point==BoardPoint.BondScrew ? "box's green screw"
            : OnFactory ? WiringBoard.RoleOf(point) switch { BoardRole.Line=>"L terminal (brass screw)", BoardRole.Neutral=>"N terminal (silver screw)", _=>"ground terminal (green screw)" }
            : WiringBoard.RoleOf(point) switch { BoardRole.Line=>"L (narrow slot, brass screw)", BoardRole.Neutral=>"N (wide slot, silver screw)", _=>"ground (round hole, green screw)" };
        static string ExpectedReading(BoardStep step)
        {
            var roles=new[]{WiringBoard.RoleOf(step.Point),WiringBoard.RoleOf(step.Other)};
            if(!roles.Contains(BoardRole.Line)) return "0 V means right: neutral and ground are joined at the panel, so there is no voltage between them";
            return roles.Contains(BoardRole.Neutral) ? "230 V means right: power reaches the outlet"
                :"230 V means right: line is on the narrow slot and the ground is connected";
        }
        static string ProbeTag(BoardPoint point) => WiringBoard.Lands(point) ? WiringBoard.RoleOf(point) switch { BoardRole.Line=>"RED WIRE", BoardRole.Neutral=>"WHITE WIRE", _=>"GREEN WIRE" }
            : point==BoardPoint.GroundBar ? "GROUND BAR" : point==BoardPoint.Box1 ? "JUNCTION BOX" : point==BoardPoint.Box2 ? "OUTLET BOX" : point==BoardPoint.BondScrew ? "BOX GREEN SCREW"
            : WiringBoard.RoleOf(point) switch { BoardRole.Line=>"L", BoardRole.Neutral=>"N", _=>"GROUND" };
    }
}
