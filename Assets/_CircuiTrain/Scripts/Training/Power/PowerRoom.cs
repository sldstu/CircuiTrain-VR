using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 5's low-voltage distribution room in the power plant, in Main: a block-walled room with
    /// distribution panel DP-1 on the work wall, its wireway beside it, the exhaust fan high on the wall
    /// (circuit 5) and outlet C with the room's dehumidifier plugged in (circuit 3); through the barred
    /// window, the plant's transformer yard behind its fence. The room is authored by
    /// <c>CircuiTrain/Location 5/Build Power Room</c>; this component, beside the room's
    /// <see cref="ResidentialHouse"/> anchors, names what only this room has. Engr. Volt runs it: he only
    /// says what is wrong in plain words; the instructions come from the game's guide. Presentation
    /// only: what is live comes from the replayed board.
    /// </summary>
    public sealed class PowerRoom : MonoBehaviour
    {
        [SerializeField] ResidentialHouse room;
        [SerializeField] Transform outletC, tray, lockoutStation, fanBox, fanRotor, dehumidifier, plugRest;
        [SerializeField] Vector3[] fanRun=new Vector3[0], outletRun=new Vector3[0];
        [SerializeField] Renderer[] roomTubes=new Renderer[0];
        [SerializeField] Light[] roomLamps=new Light[0];
        [SerializeField] Light emergencyLamp;
        [SerializeField] Renderer emergencyLens, dehumidifierPilot;
        [SerializeField] Material tubeOn, tubeOff, pilotOn, pilotOff;
        bool lit=true, fanOn=true, dryerOn=true;
        float spin;

        /// <summary>The room's shared anchors: camera, work wall, panel DP-1, outlet C (as outlet A), the tray (as the trainer board), people.</summary>
        public ResidentialHouse Room => room;
        /// <summary>Outlet C's surface box on the work wall (+Z up the wall, +Y out).</summary>
        public Transform OutletC => outletC;
        /// <summary>The parts tray's shelf beside the panel: the spare breakers stand on it.</summary>
        public Transform Tray => tray;
        /// <summary>The red lockout station on the wall: the learner's padlock and tag come from here.</summary>
        public Transform LockoutStation => lockoutStation;
        /// <summary>The exhaust fan's own terminal box, where its conduit from the panel ends.</summary>
        public Transform FanBox => fanBox;
        /// <summary>The dehumidifier on the floor under outlet C.</summary>
        public Transform Dehumidifier => dehumidifier;
        /// <summary>Where the dehumidifier's plug lies while outlet C is out of its box (on top of the unit).</summary>
        public Transform PlugRest => plugRest;
        /// <summary>Circuit 5's conduit, room space: from the wireway's top up the wall and along to the fan's box.</summary>
        public Vector3[] FanRun => fanRun;
        /// <summary>Circuit 3's conduit, room space: from the wireway's bottom down, along the wall and up into outlet C's box.</summary>
        public Vector3[] OutletRun => outletRun;
        /// <summary>The fan's rotor, at the fan's centre.</summary>
        public Transform FanRotor => fanRotor;
        /// <summary>Circuit 1's ceiling battens' tubes, for drawing the current into them.</summary>
        public Renderer[] RoomTubes => roomTubes;
        public bool LightsOn => lit;
        public bool FanRunning => fanOn;
        public bool DehumidifierRunning => dryerOn;

        public void Configure(ResidentialHouse anchors,Transform outlet,Transform parts,Transform lockout,Transform box,Transform rotor,Transform dryer,Transform rest,
            Vector3[] fanConduit,Vector3[] outletConduit,Renderer[] tubes,Light[] lamps,Light emergency,Renderer emergencyGlass,Renderer pilot,
            Material on,Material off,Material pilotLit,Material pilotDark)
        {
            room=anchors; outletC=outlet; tray=parts; lockoutStation=lockout; fanBox=box; fanRotor=rotor; dehumidifier=dryer; plugRest=rest;
            fanRun=fanConduit; outletRun=outletConduit; roomTubes=tubes; roomLamps=lamps; emergencyLamp=emergency; emergencyLens=emergencyGlass;
            dehumidifierPilot=pilot; tubeOn=on; tubeOff=off; pilotOn=pilotLit; pilotOff=pilotDark;
            ShowLights(true); RunFan(true); RunDehumidifier(true);
        }
        /// <summary>Circuit 1's ceiling battens: lit while the main is on. With them off, the battery emergency light comes on.</summary>
        public void ShowLights(bool on)
        {
            lit=on;
            foreach(var tube in roomTubes) if(tube!=null) tube.sharedMaterial=on ? tubeOn:tubeOff;
            foreach(var lamp in roomLamps) if(lamp!=null) lamp.enabled=on;
            if(emergencyLamp!=null) emergencyLamp.enabled=!on;
            if(emergencyLens!=null) emergencyLens.sharedMaterial=on ? tubeOff:tubeOn;
        }
        /// <summary>The exhaust fan turns while it has power (circuit 5).</summary>
        public void RunFan(bool on) { fanOn=on; }
        /// <summary>The dehumidifier's pilot glows while outlet C feeds it (circuit 3).</summary>
        public void RunDehumidifier(bool on)
        {
            dryerOn=on;
            if(dehumidifierPilot!=null) dehumidifierPilot.sharedMaterial=on ? pilotOn:pilotOff;
        }
        void Update()
        {
            // A fan spins up over a second and coasts down over several, as a real one does.
            spin=Mathf.MoveTowards(spin,fanOn ? 1:0,Time.deltaTime*(fanOn ? 1.2f:.25f));
            if(spin>0 && fanRotor!=null) fanRotor.Rotate(0,spin*900*Time.deltaTime,0,Space.Self);
        }
    }
}
