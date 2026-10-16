using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// Location 4's factory maintenance bay in Main: a steel-roofed bay with a machine table under a
    /// row of LED battens, beside the computer lab. The room is authored by
    /// <c>CircuiTrain/Location 4/Build Factory Bay</c>; this component, beside the room's
    /// <see cref="ResidentialHouse"/> anchors, names what only the bay has. On the work wall the
    /// lighting panel feeds the row through a cable tray: lights A and B on the wall over the machine
    /// table (the fixture builds them at their anchors), four more battens hung from the roof, the
    /// row's wall switch, circuit 9's terminal box for the machines and the lockout station. Kuya
    /// Jouel runs the bay: he only says what is wrong in plain words; the instructions come from the
    /// game's guide. Presentation only: what is live comes from the replayed board.
    /// </summary>
    public sealed class FactoryBay : MonoBehaviour
    {
        [SerializeField] ResidentialHouse room;
        [SerializeField] Transform machineBox;
        [SerializeField] Transform wallSwitch;
        [SerializeField] Transform lockoutStation;
        [SerializeField] Transform machineFeed;
        [SerializeField] Renderer[] rowTubes=new Renderer[0];
        [SerializeField] Light[] rowLamps=new Light[0];
        [SerializeField] Transform[] spinners=new Transform[0];
        [SerializeField] Renderer[] machineLights=new Renderer[0];
        [SerializeField] Material tubeOn, tubeOff, pilotOn, pilotOff;
        [SerializeField] Transform trayStart, trayEnd;
        [SerializeField] Vector3[] rowFeed=new Vector3[0];
        bool rowLit=true, running=true;
        float spin;

        /// <summary>The room's shared anchors: camera, work wall, panel, lights A and B (outlets A and B), people.</summary>
        public ResidentialHouse Room => room;
        /// <summary>Circuit 9's terminal box on the wall beside light A, where the machines belong (+Z up the wall, +Y out).</summary>
        public Transform MachineBox => machineBox;
        /// <summary>The row's wall switch, beside the panel.</summary>
        public Transform WallSwitch => wallSwitch;
        /// <summary>The red lockout station on the wall: the learner's padlock and tag come from here.</summary>
        public Transform LockoutStation => lockoutStation;
        /// <summary>Where the machines' cable leaves the machine table and goes up the wall.</summary>
        public Transform MachineFeed => machineFeed;
        /// <summary>The cable tray's centre line along the work wall, from the panel's end to the far end (world).</summary>
        public Vector3 TrayStart => trayStart!=null ? trayStart.position:transform.position;
        public Vector3 TrayEnd => trayEnd!=null ? trayEnd.position:transform.position;
        /// <summary>The row's feed cord, bay space: up the wall from the tray, along the truss to the first hung batten and on along the row.</summary>
        public Vector3[] RowFeed => rowFeed;
        /// <summary>The four hung battens' tubes, for drawing the current into each.</summary>
        public Renderer[] RowTubes => rowTubes;
        public bool RowLit => rowLit;
        public bool MachinesRunning => running;

        public void Configure(ResidentialHouse anchors,Transform box9,Transform switchAt,Transform lockout,Transform feed,Transform trayFrom,Transform trayTo,Vector3[] rowCord,
            Renderer[] tubes,Light[] lamps,Transform[] wheels,Renderer[] pilots,Material on,Material off,Material pilotLit,Material pilotDark)
        {
            room=anchors; machineBox=box9; wallSwitch=switchAt; lockoutStation=lockout; machineFeed=feed; trayStart=trayFrom; trayEnd=trayTo; rowFeed=rowCord;
            rowTubes=tubes; rowLamps=lamps; spinners=wheels; machineLights=pilots; tubeOn=on; tubeOff=off; pilotOn=pilotLit; pilotOff=pilotDark;
            ShowRow(true); RunMachines(true);
        }
        /// <summary>The four hung battens: lit while the lighting circuit and the switch are on.</summary>
        public void ShowRow(bool lit)
        {
            rowLit=lit;
            foreach(var tube in rowTubes) if(tube!=null) tube.sharedMaterial=lit ? tubeOn:tubeOff;
            foreach(var lamp in rowLamps) if(lamp!=null) lamp.enabled=lit;
        }
        /// <summary>The grinder's wheels and the drill's chuck turn, and their pilot lights glow, while the machines have power.</summary>
        public void RunMachines(bool on)
        {
            running=on;
            foreach(var pilot in machineLights) if(pilot!=null) pilot.sharedMaterial=on ? pilotOn:pilotOff;
        }
        void Update()
        {
            // Spin up quickly, run down slowly, as real motors do.
            spin=Mathf.MoveTowards(spin,running ? 1:0,Time.deltaTime*(running ? 1.5f:.35f));
            if(spin<=0) return;
            foreach(var wheel in spinners) if(wheel!=null) wheel.Rotate(0,spin*1440*Time.deltaTime,0,Space.Self);
        }
    }
}
