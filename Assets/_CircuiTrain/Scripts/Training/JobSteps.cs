namespace CircuiTrain.Training
{
    /// <summary>
    /// "Now remember": each job of Locations 3 to 5 as a short list of steps, in the order the guide
    /// and the scoring expect them, each with what it is for. Shown on a card after the explanation,
    /// before the work starts, and on the pause menu's mission page.
    /// </summary>
    public static class JobSteps
    {
        public readonly struct Step
        {
            /// <summary>What to do, in a few words.</summary>
            public readonly string Do;
            /// <summary>How, and what it tells you or prevents.</summary>
            public readonly string Why;
            public Step(string what,string why) { Do=what; Why=why; }
        }

        /// <summary>The card's title for a mission, or null when it has no steps card.</summary>
        public static string Title(string missionId) => missionId switch {
            BoardAssessment.SchIntroMissionId or BoardAssessment.SchSoloMissionId => "NOW REMEMBER · BONDING THE LAB",
            BoardAssessment.FloaterMissionId => "NOW REMEMBER · THE FLOATER'S LAB",
            BoardAssessment.FacIntroMissionId => "NOW REMEMBER · WIRING A FACTORY LIGHT",
            BoardAssessment.FacSoloMissionId => "NOW REMEMBER · FIXING THE FLICKERING ROW",
            BoardAssessment.OverloadMissionId => "NOW REMEMBER · LORD OVERLOAD'S ROW",
            BoardAssessment.PwrIntroMissionId => "NOW REMEMBER · A NEW CIRCUIT IN THE PANEL",
            BoardAssessment.PwrSoloMissionId => "NOW REMEMBER · THE BREAKER THAT NEVER TRIPS",
            BoardAssessment.ArchibaldMissionId => "NOW REMEMBER · EVERYTHING YOU KNOW",
            _ => null };

        /// <summary>The steps for a mission, in order, or null when it has none.</summary>
        public static Step[] For(string missionId) => missionId switch {
            BoardAssessment.SchIntroMissionId or BoardAssessment.SchSoloMissionId => Bonding,
            BoardAssessment.FloaterMissionId => Floater,
            BoardAssessment.FacIntroMissionId => FactoryLight,
            BoardAssessment.FacSoloMissionId => FlickeringRow,
            BoardAssessment.OverloadMissionId => Overload,
            BoardAssessment.PwrIntroMissionId => NewCircuit,
            BoardAssessment.PwrSoloMissionId => NeverTrips,
            BoardAssessment.ArchibaldMissionId => Archibald,
            _ => null };

        // ---------------------------------------------------------------- Location 3: the school's computer lab
        static readonly Step SafeLab=new Step("Lab breaker OFF, then prove it dead",
            "Meter on V~, probes on N and L. 0 V means no power, so it is safe to touch.");
        static readonly Step ProveBonds=new Step("Prove every bond",
            "Ω from the ground bar to the junction box, the outlet box and the outlet's round hole: each about 0 Ω.");
        static readonly Step LabOn=new Step("Only then, lab breaker ON",
            "Now a scraped wire trips the breaker at once, and no box is left live.");
        static readonly Step[] Bonding={
            SafeLab,
            new Step("Find what floats","Meter on Ω, black on the ground bar, red on a box. About 0 Ω is bonded; OL means the ground path breaks before it."),
            new Step("Tighten the loose strap and coupling","The steel pipe is the ground wire: every coupling's setscrew must bite the pipe, and the strap holds it still."),
            new Step("Land the green jumper","Unscrew the outlet, strip 2 cm off the jumper, hook it clockwise on the box's green screw, tighten, screw the outlet back."),
            ProveBonds, LabOn };
        static readonly Step[] Floater={
            SafeLab,
            new Step("Find what floats","Meter on Ω from the ground bar to each box. The Floater hides breaks where things look joined: only the meter tells."),
            new Step("Tighten the coupling that only looks tight","OL past a coupling means its setscrew never bit the pipe. Tighten it until it does."),
            new Step("Move the jumper off the neutral","Green on the silver (neutral) screw is wrong: take it off, redo the white wire on silver, land the jumper on the box's green screw."),
            ProveBonds, LabOn };

        // ---------------------------------------------------------------- Location 4: the factory bay
        static readonly Step LightingOff=new Step("Lighting breaker OFF, your lock and tag on it",
            "Your own lock, so nobody can switch it on while your hands are in the light.");
        static readonly Step ProveLight=new Step("Prove it dead",
            "Meter on V~ across N and L: 0 V. The breaker could be the wrong one; only the meter is sure.");
        static readonly Step TestLight=new Step("Test before power",
            "Meter on Ω across N and L: about 176 Ω is the light's driver. 0 Ω is a short, OL is open.");
        static readonly Step LightOn=new Step("Covers shut, your lock off, breaker ON",
            "Only you take your own lock off, and only once the work is closed and tested.");
        static readonly Step ClampRow=new Step("Prove it with the clamp",
            "Clamp on A~ round ONE wire, the red home run: it shows the current the whole row draws.");
        static readonly Step[] FactoryLight={
            LightingOff, ProveLight,
            new Step("Wire the new light","Strip 2 cm, hook clockwise, tighten: red on L, white on N, green on the ground screw."),
            TestLight, LightOn, ClampRow };
        static readonly Step[] FlickeringRow={
            LightingOff, ProveLight,
            new Step("Redo every bad connection","Loosen, take the bad hook off, strip fresh copper if it is burnt or too long, hook clockwise, tighten."),
            TestLight, LightOn, ClampRow };
        static readonly Step[] Overload={
            new Step("Clamp first","On A~ round the red home run: far too much current means something is tapped onto the lights."),
            new Step("Breaker OFF, lock and tag, prove it dead","The same start every time: off, locked, 0 V."),
            new Step("Take the machines' cable off the lights","Loosen each light screw it shares, unhook its wire, tighten the light's own wire again."),
            new Step("Redo light B's bad hooks","Fresh copper, hooked clockwise, tight."),
            new Step("Put the machines on circuit 9","Hook their red, white and green wires onto circuit 9's L, N and ground screws."),
            new Step("Test, close, unlock, power","Ω across the light: about 176 Ω. Covers shut, lock off, lighting breaker ON, then circuit 9 ON."),
            new Step("Clamp again","The home run is back to the lights' own small current.") };

        // ---------------------------------------------------------------- Location 5: the power plant's panel
        static readonly Step MainOff=new Step("Main breaker OFF, your lock and tag on it",
            "Nothing goes inside a live panel. Working in one is how the arc flash happens.");
        static readonly Step ProvePanel=new Step("Dead-front off, then prove it dead",
            "Meter on V~, black on the neutral bar, red on the line bus: 0 V before your hands go in.");
        static readonly Step TestPanel=new Step("Test before power",
            "Meter on Ω across the breaker screw and the neutral bar: it reads the load. 0 Ω is a short.");
        static readonly Step PanelOn=new Step("Dead-front on, lock off, main ON, then its breaker ON",
            "Closed and tested first; your own lock comes off last.");
        static readonly Step ClampPanel=new Step("Prove it with the clamp",
            "A~ round the wire at its breaker: the current must stay under the wire's 20 A.");
        static readonly Step[] NewCircuit={
            MainOff, ProvePanel,
            new Step("Fit the breaker the schedule gives","3.5 mm² wire gets a 20 A breaker. A bigger one never trips before the wire cooks."),
            new Step("Wire it, one wire per screw","Red on the breaker screw, white on the neutral bar, green on the ground bar: 2 cm, clockwise, tight."),
            TestPanel, PanelOn, ClampPanel };
        static readonly Step[] NeverTrips={
            MainOff, ProvePanel,
            new Step("Swap the wrong breaker","A 40 A breaker on 3.5 mm² wire never trips in time: take it out, fit the schedule's 20 A."),
            new Step("Redo the burnt connection","Fresh copper on the breaker screw, hooked clockwise, tight."),
            TestPanel, PanelOn, ClampPanel };
        static readonly Step[] Archibald={
            new Step("Clamp first","Round circuit 3's wire: too much current means something extra is on it."),
            new Step("Main OFF, lock, dead-front off, prove it dead","Inside a live panel is the arc flash. Nothing until 0 V."),
            new Step("One wire per screw, the right breaker for the wire","The fan gets its own 20 A breaker; no 40 A on 3.5 mm²; redo bare copper that reaches the metal."),
            new Step("Bond the panel and prove it","Tighten its bonding screw, then Ω from the ground bar to the panel's metal: about 0 Ω."),
            new Step("Outlet C the right way round","Red on brass (L), white on silver (N), green on green."),
            new Step("Test, close, unlock, power","Ω before power, dead-front on, lock off, main ON, then each breaker ON."),
            new Step("Check and clamp","Outlet C live: L-N, L-G, N-G. Then clamp each circuit: under 20 A.") };
    }
}
