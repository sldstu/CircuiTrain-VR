using System;
using System.Linq;

namespace CircuiTrain.Training
{
    public enum BoardStepKind { None, BreakerOff, ProveDead, Strip, Hook, Tighten, Loosen, Unhook, SwitchOn, TestCircuit, BreakerOn, Done,
        // Location 2 outlets (appended).
        RemoveOutlet, FitOutlet, CheckOutlet,
        // Location 3: continuity on Ω from the ground bar (Point) to a part that must be bonded (Other).
        TestBond,
        // Location 4: the worker's lock on the breaker, circuit 9's breaker, and the clamp round a conductor (Point).
        Lock, Unlock, MachineOn, MachineOff, Clamp }

    /// <summary>
    /// One recommended next action on the board, with the tool and terminal it needs. For a hook,
    /// <see cref="Other"/> is the screw the wire goes onto; for a meter step, <see cref="Point"/>
    /// takes the black probe and <see cref="Other"/> the red one.
    /// </summary>
    public readonly struct BoardStep
    {
        public readonly BoardStepKind Kind;
        public readonly BoardPoint Point;
        public readonly BoardPoint Other;
        public BoardStep(BoardStepKind kind,BoardPoint point=default,BoardPoint other=default) { Kind=kind; Point=point; Other=other; }
        public BoardTool? Tool => Kind switch {
            BoardStepKind.Strip => BoardTool.Stripper,
            BoardStepKind.Hook or BoardStepKind.Unhook => BoardTool.Pliers,
            BoardStepKind.Tighten or BoardStepKind.Loosen or BoardStepKind.RemoveOutlet or BoardStepKind.FitOutlet => BoardTool.Screwdriver,
            BoardStepKind.ProveDead or BoardStepKind.TestCircuit or BoardStepKind.CheckOutlet or BoardStepKind.TestBond or BoardStepKind.Clamp => BoardTool.Meter,
            _ => (BoardTool?)null };
        public bool UsesPoint => Kind==BoardStepKind.Strip || Kind==BoardStepKind.Hook || Kind==BoardStepKind.Tighten || Kind==BoardStepKind.Loosen || Kind==BoardStepKind.Unhook;
        public bool Measures => Kind==BoardStepKind.ProveDead || Kind==BoardStepKind.TestCircuit || Kind==BoardStepKind.CheckOutlet || Kind==BoardStepKind.TestBond || Kind==BoardStepKind.Clamp;
        /// <summary>The outlet a fit, remove or check step is about.</summary>
        public char Outlet => WiringBoard.OutletOf(Point);
        public override string ToString() => UsesPoint ? Kind+":"+Point+(Kind==BoardStepKind.Hook && WiringBoard.Lands(Point) ? ">"+Other:"")
            : Kind==BoardStepKind.Clamp ? Kind+":"+Point : Measures ? Kind+":"+Point+"-"+Other : Kind==BoardStepKind.FitOutlet || Kind==BoardStepKind.RemoveOutlet ? Kind+":"+Outlet : Kind.ToString();
    }

    /// <summary>
    /// Ohmar's next-step advice, derived only from the replayed board and its graph analysis.
    /// The guided lesson shows it; the bosses never do. Any order the learner chooses still works:
    /// the advice is recomputed from whatever state their actions produced.
    /// </summary>
    public static class BoardCoach
    {
        static readonly BoardPoint[] WorkOrder={BoardPoint.OutL,BoardPoint.OutN,BoardPoint.SwIn,BoardPoint.SwOut,BoardPoint.LampL,BoardPoint.LampN};

        /// <summary>An end that conducts to its own screw and nowhere else.</summary>
        public static bool GoodEnd(WiringBoard board,BoardPoint point) => board.Contact(point) && !board.BridgesNeighbour(point);

        public static BoardStep Next(BoardMissionState state)
        {
            if(state.IsOutletJob) return NextOutlet(state);
            var board=state.Board;
            if(state.Complete) return new BoardStep(BoardStepKind.Done);
            bool wiringDone=WorkOrder.All(p=>GoodEnd(board,p));
            if(board.BreakerState==BreakerState.Tripped) return new BoardStep(BoardStepKind.BreakerOff);
            if(!wiringDone) {
                if(board.BreakerState==BreakerState.On) return new BoardStep(BoardStepKind.BreakerOff);
                if(!state.IsolationVerified) return new BoardStep(BoardStepKind.ProveDead,BoardPoint.OutN,BoardPoint.OutL);
                foreach(var point in WorkOrder) {
                    if(GoodEnd(board,point)) continue;
                    var end=board.End(point);
                    if(end.Seated) {
                        bool faulty=end.Wrap!=WireWrap.Clockwise || end.Strip!=StripLength.Good || end.StrayStrands;
                        if(!faulty) return new BoardStep(BoardStepKind.Tighten,point);
                        return new BoardStep(board.Tight(point) ? BoardStepKind.Loosen:BoardStepKind.Unhook,point);
                    }
                    if(end.Strip!=StripLength.Good || end.StrayStrands) return new BoardStep(BoardStepKind.Strip,point);
                    // A tight screw has no room for the hook: back it out with the screwdriver first.
                    if(board.Tight(point)) return new BoardStep(BoardStepKind.Loosen,point);
                    return new BoardStep(BoardStepKind.Hook,point);
                }
            }
            if(board.BreakerState==BreakerState.Off) {
                if(!board.SwitchOn) return new BoardStep(BoardStepKind.SwitchOn);
                if(!state.TestedSinceChange || !state.LastTestSwitchOn || !state.LastTest.IsLamp) return new BoardStep(BoardStepKind.TestCircuit,BoardPoint.OutN,BoardPoint.OutL);
                return new BoardStep(BoardStepKind.BreakerOn);
            }
            if(!board.SwitchOn) return new BoardStep(BoardStepKind.SwitchOn);
            return new BoardStep(BoardStepKind.Done);
        }

        // ---------------------------------------------------------------- Location 2 outlets
        /// <summary>This tail is landed on its own screw, prepared well, hooked clockwise and tight, touching nothing else.</summary>
        static bool GoodTail(WiringBoard board,BoardPoint tail) => board.Contact(tail) && !board.BridgesNeighbour(tail)
            && board.End(tail).Terminal==WiringBoard.HomeScrew(tail) && board.End(tail).Strip==StripLength.Good && !board.End(tail).Old;
        public static bool OutletWired(WiringBoard board,char outlet) => WiringBoard.TailsOf(outlet).All(t=>GoodTail(board,t));
        /// <summary>The wire ends worked in an outlet's box: its tails, and on the lab wall the bonding jumper.</summary>
        static BoardPoint[] BoxEnds(WiringBoard board,char outlet) => board.Layout==BoardLayout.SchoolBond ? board.Ends:WiringBoard.TailsOf(outlet);
        static BoardPoint[] BoxScrews(WiringBoard board,char outlet) => board.Layout==BoardLayout.SchoolBond ? board.Screws.Where(WiringBoard.IsLandingScrew).ToArray():WiringBoard.ScrewsOf(outlet);
        /// <summary>Every wire in the outlet's box is on its own screw, made well and tight (the jumper too, on the lab wall).</summary>
        public static bool BoxWired(WiringBoard board,char outlet) => BoxEnds(board,outlet).All(t=>GoodTail(board,t));

        /// <summary>
        /// Outlet work: isolate and prove dead, pull the outlet out, take off every wrong or bad
        /// end, then strip and land each tail on its own screw, test, fit, power and check it live.
        /// </summary>
        static BoardStep NextOutlet(BoardMissionState state)
        {
            if(state.IsBondJob) return NextBond(state);
            if(state.IsLightingJob) return NextLighting(state);
            var board=state.Board;
            if(state.Complete) return new BoardStep(BoardStepKind.Done);
            if(board.BreakerState==BreakerState.Tripped) return new BoardStep(BoardStepKind.BreakerOff);
            bool wiringDone=board.Outlets.All(o=>OutletWired(board,o));
            bool fittedAll=board.Outlets.All(board.Fitted);
            if(!wiringDone || !fittedAll && board.Energized) {
                if(board.Energized) return new BoardStep(BoardStepKind.BreakerOff);
                if(!state.IsolationVerified) {
                    foreach(var o in board.Outlets) { var pair=board.SpanningPair(o); if(pair!=null) return new BoardStep(BoardStepKind.ProveDead,pair.Value.black,pair.Value.red); }
                    return new BoardStep(BoardStepKind.ProveDead,WiringBoard.Screw(board.Outlets[0],BoardRole.Neutral),WiringBoard.Screw(board.Outlets[0],BoardRole.Line));
                }
            }
            foreach(var outlet in board.Outlets) {
                if(OutletWired(board,outlet)) continue;
                var step=BoxWork(board,outlet);
                if(step.Kind!=BoardStepKind.None) return step;
            }
            if(!board.Energized) {
                var first=board.Outlets[0];
                if(!state.TestedSinceChange || state.LastTest.IsShort)
                    return new BoardStep(BoardStepKind.TestCircuit,WiringBoard.Screw(first,BoardRole.Neutral),WiringBoard.Screw(first,BoardRole.Line));
                foreach(var outlet in board.Outlets) if(!board.Fitted(outlet)) return new BoardStep(BoardStepKind.FitOutlet,WiringBoard.Screw(outlet,BoardRole.Line));
                return new BoardStep(BoardStepKind.BreakerOn);
            }
            foreach(var outlet in board.Outlets)
                foreach(var (black,red) in new[]{(BoardRole.Neutral,BoardRole.Line),(BoardRole.Ground,BoardRole.Line),(BoardRole.Ground,BoardRole.Neutral)})
                    if(!state.Checked(outlet,BoardMissionState.CheckKey(black,red)))
                        return new BoardStep(BoardStepKind.CheckOutlet,WiringBoard.Screw(outlet,black),WiringBoard.Screw(outlet,red));
            return new BoardStep(BoardStepKind.Done);
        }
        /// <summary>
        /// The work inside an outlet's box: pull the outlet out, take off every end that is on the
        /// wrong screw or badly made, tighten good ones, then strip and land each loose end on its own
        /// screw. None when the box needs nothing.
        /// </summary>
        static BoardStep BoxWork(WiringBoard board,char outlet)
        {
            if(board.Fitted(outlet)) return new BoardStep(BoardStepKind.RemoveOutlet,WiringBoard.Screw(outlet,BoardRole.Line));
            // Off with every end that is on the wrong screw or badly made.
            foreach(var screw in BoxScrews(board,outlet)) {
                var at=board.EndsAt(screw).ToArray();
                foreach(var tail in at) {
                    var end=board.End(tail);
                    bool wrongScrew=WiringBoard.HomeScrew(tail)!=screw;
                    bool faulty=end.Wrap!=WireWrap.Clockwise || end.Strip!=StripLength.Good || end.StrayStrands || end.Old;
                    if(wrongScrew || faulty) return new BoardStep(board.Tight(screw) ? BoardStepKind.Loosen:BoardStepKind.Unhook,board.Tight(screw) ? screw:tail);
                }
                // Only once nothing wrong is left under it does a screw go tight again.
                if(at.Length>0 && !board.Tight(screw)) return new BoardStep(BoardStepKind.Tighten,screw);
            }
            // Then each loose end onto its own screw.
            foreach(var tail in BoxEnds(board,outlet)) {
                var end=board.End(tail);
                if(end.Seated) continue;
                if(end.Strip!=StripLength.Good || end.StrayStrands) return new BoardStep(BoardStepKind.Strip,tail);
                var home=WiringBoard.HomeScrew(tail);
                // A tight screw has no room for the hook: back it out with the screwdriver first.
                if(board.Tight(home)) return new BoardStep(BoardStepKind.Loosen,home);
                return new BoardStep(BoardStepKind.Hook,tail,home);
            }
            return default;
        }

        /// <summary>
        /// Location 3's bonding job: isolate and prove dead, fasten every strap and coupling (the
        /// conduit is the ground path), pull the outlet out and land the green jumper on the box's
        /// green screw (and fix whatever else is wrong in the box), fit the outlet, prove every bond
        /// with Ω from the ground bar, then power the lab.
        /// </summary>
        static BoardStep NextBond(BoardMissionState state)
        {
            var board=state.Board; var analysis=state.Analysis;
            if(state.Complete) return new BoardStep(BoardStepKind.Done);
            if(board.BreakerState==BreakerState.Tripped) return new BoardStep(BoardStepKind.BreakerOff);
            bool boxDone=BoxWired(board,'A');
            bool work=!boxDone || analysis.LooseFittings.Count>0 || !board.Fitted('A');
            if(work) {
                if(board.Energized) return new BoardStep(BoardStepKind.BreakerOff);
                if(!state.IsolationVerified) {
                    var pair=board.SpanningPair('A');
                    return pair!=null ? new BoardStep(BoardStepKind.ProveDead,pair.Value.black,pair.Value.red)
                        : new BoardStep(BoardStepKind.ProveDead,BoardPoint.AN,BoardPoint.AL);
                }
                // Trace first: the meter finds what floats before anything is repaired.
                if(!state.FoundBreak && analysis.Unbonded.Count>0) {
                    var floating=board.BondTargets.FirstOrDefault(p=>analysis.Unbonded.Contains(WiringBoard.NodeId(p)));
                    if(analysis.Unbonded.Contains(WiringBoard.NodeId(floating))) return new BoardStep(BoardStepKind.TestBond,BoardPoint.GroundBar,floating);
                }
                foreach(var fitting in board.Fittings) if(!board.Tight(fitting)) return new BoardStep(BoardStepKind.Tighten,fitting);
                if(!boxDone) { var step=BoxWork(board,'A'); if(step.Kind!=BoardStepKind.None) return step; }
                if(!board.Fitted('A')) return new BoardStep(BoardStepKind.FitOutlet,BoardPoint.AL);
            }
            if(!board.Energized) {
                foreach(var part in board.BondTargets) if(!state.BondTested(part)) return new BoardStep(BoardStepKind.TestBond,BoardPoint.GroundBar,part);
                return new BoardStep(BoardStepKind.BreakerOn);
            }
            return new BoardStep(BoardStepKind.Done);
        }

        /// <summary>
        /// Location 4's lighting job: with the machines still on the lights, the clamp round the live home run
        /// finds the overload first. Then breaker OFF and lock it, prove the light dead, open each light, take
        /// the machines' cable off it, make every light's three wires good, land the machines on circuit 9 (its
        /// breaker OFF meanwhile), test, close the covers, unlock and power, circuit 9 ON, and prove it all
        /// with the clamp round the home run.
        /// </summary>
        static BoardStep NextLighting(BoardMissionState state)
        {
            var board=state.Board;
            if(state.Complete) return new BoardStep(BoardStepKind.Done);
            if(board.BreakerState==BreakerState.Tripped) return new BoardStep(BoardStepKind.BreakerOff);
            if(board.MachinesOnLighting && !state.FoundOverload && board.Energized && board.SwitchOn) return new BoardStep(BoardStepKind.Clamp,BoardPoint.HomeRun);
            bool lights=board.Outlets.All(o=>OutletWired(board,o)) && !board.MachinesOnLighting;
            bool machines=WiringBoard.TailsOf('M').All(t=>GoodTail(board,t));
            bool covers=board.Outlets.All(board.Fitted);
            if(!lights || !machines || !covers && board.Energized) {
                if(board.Energized) return new BoardStep(BoardStepKind.BreakerOff);
                if(!board.LockedOut) return new BoardStep(BoardStepKind.Lock);
                if(!state.IsolationVerified) {
                    foreach(var o in board.Outlets) { var pair=board.SpanningPair(o); if(pair!=null) return new BoardStep(BoardStepKind.ProveDead,pair.Value.black,pair.Value.red); }
                    return new BoardStep(BoardStepKind.ProveDead,BoardPoint.AN,BoardPoint.AL);
                }
                // Each light's box first: that is where a machine tail sits on the wrong screw.
                foreach(var unit in board.Outlets) {
                    bool tapHere=WiringBoard.ScrewsOf(unit).Any(s=>board.EndsAt(s).Any(WiringBoard.IsTap));
                    if(OutletWired(board,unit) && !tapHere) continue;
                    var step=BoxWork(board,unit);
                    if(step.Kind!=BoardStepKind.None) return step;
                }
                if(!machines) {
                    if(board.MachineBreakerOn) return new BoardStep(BoardStepKind.MachineOff);
                    var step=BoxWork(board,'M');
                    if(step.Kind!=BoardStepKind.None) return step;
                }
            }
            if(!board.Energized) {
                if(!state.TestedSinceChange || !state.LastTest.IsLamp) return new BoardStep(BoardStepKind.TestCircuit,BoardPoint.AN,BoardPoint.AL);
                foreach(var unit in board.Outlets) if(!board.Fitted(unit)) return new BoardStep(BoardStepKind.FitOutlet,WiringBoard.Screw(unit,BoardRole.Line));
                if(board.LockedOut) return new BoardStep(BoardStepKind.Unlock);
                return new BoardStep(BoardStepKind.BreakerOn);
            }
            if(!board.SwitchOn) return new BoardStep(BoardStepKind.SwitchOn);
            if(!board.MachineBreakerOn) return new BoardStep(BoardStepKind.MachineOn);
            if(!state.ClampVerified) return new BoardStep(BoardStepKind.Clamp,BoardPoint.HomeRun);
            return new BoardStep(BoardStepKind.Done);
        }

        public static string Say(BoardStep step) => step.Kind switch {
            BoardStepKind.BreakerOff => "Breaker OFF first. Never work on a live board.",
            BoardStepKind.ProveDead => "Prove it dead before you touch anything: a breaker can be the wrong one or faulty, and only the meter shows the power is really gone. Meter on V~, probe N and L. 0 V means safe.",
            BoardStepKind.Strip => "Strip about 2 cm of insulation off this end.",
            BoardStepKind.Hook => "Hook the copper clockwise around the screw.",
            BoardStepKind.Tighten => "Tighten the screw clockwise.",
            BoardStepKind.Loosen => "Loosen this screw.",
            BoardStepKind.Unhook => "Pull the bad hook off the screw.",
            BoardStepKind.SwitchOn => "Switch the lamp ON.",
            BoardStepKind.TestCircuit => "Test before power. With the power off, Ω checks the wiring itself: about 176 Ω is the lamp (complete), 0 is a short, OL is an open. Meter on Ω, probe N and L.",
            BoardStepKind.BreakerOn => "Tested. Breaker ON.",
            BoardStepKind.Done => "The lamp works.",
            BoardStepKind.RemoveOutlet => "Unscrew the outlet and pull it out of the box.",
            BoardStepKind.FitOutlet => "Fold the wires in and screw the outlet into its box.",
            BoardStepKind.CheckOutlet => "Check the outlet live, meter on V~.",
            BoardStepKind.TestBond => "Prove the bond: meter on Ω, black on the ground bar, red on the part. About 0 Ω is bonded; OL is floating.",
            BoardStepKind.Lock => "Lock it out: your own lock and tag on the breaker, so nobody can switch it on while you work.",
            BoardStepKind.Unlock => "Done and tested. Take your lock and tag off the breaker.",
            BoardStepKind.MachineOn => "Circuit 9 ON: the machines run on their own circuit now.",
            BoardStepKind.MachineOff => "Circuit 9's breaker OFF before you touch its terminals.",
            BoardStepKind.Clamp => "Clamp meter on A~, round the lighting circuit's red home run at the panel. Read the current.",
            _ => "" };

        /// <summary>The same advice, worded for what is wrong with this end right now.</summary>
        public static string Say(BoardStep step,BoardMissionState state)
        {
            if(state!=null && state.IsOutletJob) return SayOutlet(step,state);
            if(state==null || !step.UsesPoint) return Say(step);
            var board=state.Board; var end=board.End(step.Point);
            switch(step.Kind) {
                case BoardStepKind.Strip:
                    if(end.Strip==StripLength.Long) return "Too much bare copper. Strip it again, shorter: about 2 cm.";
                    if(end.StrayStrands) return "Loose strands on this end. Strip it again for a clean end.";
                    break;
                case BoardStepKind.Unhook:
                    if(end.Wrap==WireWrap.CounterClockwise) return "This hook goes the wrong way. Pull it off the screw.";
                    if(end.Strip==StripLength.Long) return "Too much bare copper here. Pull the hook off the screw.";
                    if(end.StrayStrands) return "Loose strands here. Pull the hook off the screw.";
                    break;
                case BoardStepKind.Loosen:
                    if(end.Seated) return "This connection is bad. Loosen the screw first.";
                    return "Loosen this screw so the hook fits under it.";
            }
            return Say(step);
        }

        /// <summary>Location 2 wording: the screws and wires by colour, as Aling Kuryenta says them.</summary>
        static string SayOutlet(BoardStep step,BoardMissionState state)
        {
            var board=state.Board;
            bool lab=state.IsBondJob, bay=state.IsLightingJob;
            string Wire(BoardPoint tail) => WiringBoard.IsJumper(tail) ? "green jumper" : WiringBoard.IsTap(tail) ? WiringBoard.Name(tail)
                : (WiringBoard.RoleOf(tail) switch { BoardRole.Line=>"red line wire", BoardRole.Neutral=>"white neutral wire", _=>lab ? "green jumper":"green ground wire" })
                    +(bay ? " of light "+WiringBoard.OutletOf(tail):"");
            string ScrewName(BoardPoint screw) => screw==BoardPoint.BondScrew ? "box's green screw" : WiringBoard.IsFitting(screw) ? FittingName(screw)
                : WiringBoard.IsMachineScrew(screw) ? WiringBoard.Name(screw)
                : bay ? (WiringBoard.RoleOf(screw) switch { BoardRole.Line=>"L terminal", BoardRole.Neutral=>"N terminal", _=>"green ground screw" })+" of light "+WiringBoard.OutletOf(screw)
                : WiringBoard.RoleOf(screw) switch { BoardRole.Line=>"brass L screw", BoardRole.Neutral=>"silver N screw", _=>"outlet's green screw" };
            string Probes(BoardStep s) => (WiringBoard.IsTail(s.Point) ? "the "+Wire(s.Point):WiringBoard.RoleOf(s.Point).ToString()[0]+"")
                +" and "+(WiringBoard.IsTail(s.Other) ? "the "+Wire(s.Other):WiringBoard.RoleOf(s.Other).ToString()[0]+"");
            switch(step.Kind) {
                case BoardStepKind.BreakerOff: return bay ? "Lighting breaker OFF first. Never work on a live circuit."
                    : lab ? "Lab breaker OFF first. Never work on a live circuit.":"House breaker OFF first. Never work on a live outlet.";
                case BoardStepKind.ProveDead: return "Prove it dead before you touch anything: the breaker could be the wrong one, so only the meter shows there is no power. Meter on V~, probe "+Probes(step)+". 0 V means safe.";
                case BoardStepKind.Strip:
                    return board.End(step.Point).StrayStrands ? "This end is frayed. Strip the "+Wire(step.Point)+" again for a clean end."
                        : board.End(step.Point).Strip==StripLength.Long ? "Too much bare copper. Strip the "+Wire(step.Point)+" again, shorter."
                        : "Strip about 2 cm off the "+Wire(step.Point)+".";
                case BoardStepKind.Hook: return "Hook the "+Wire(step.Point)+" clockwise onto the "+ScrewName(step.Other)+".";
                case BoardStepKind.Tighten:
                    if(WiringBoard.IsCoupling(step.Point)) return "The "+ScrewName(step.Point)+" is loose, so the conduit after it carries no ground. Tighten its setscrew.";
                    if(WiringBoard.IsFitting(step.Point)) return "The "+ScrewName(step.Point)+" hangs loose. Tighten it so the conduit holds firm.";
                    return "Tighten the "+ScrewName(step.Point)+".";
                case BoardStepKind.Loosen: {
                    var wrong=board.EndsAt(step.Point).Where(t=>WiringBoard.HomeScrew(t)!=step.Point).Select(t=>(BoardPoint?)t).FirstOrDefault();
                    if(wrong!=null) return "The "+Wire(wrong.Value)+" is on the wrong screw. Loosen the "+ScrewName(step.Point)+".";
                    var tail=board.TailAt(step.Point);
                    if(tail!=null && WiringBoard.HomeScrew(tail.Value)!=step.Point) return "The "+Wire(tail.Value)+" is on the wrong screw. Loosen the "+ScrewName(step.Point)+".";
                    if(tail!=null && board.End(tail.Value).Old) return "Old, heat-blackened copper on the "+ScrewName(step.Point)+". Loosen it to take the wire off.";
                    return tail!=null ? "This connection is bad. Loosen the "+ScrewName(step.Point)+"." : "Loosen the "+ScrewName(step.Point)+" so the hook fits under it.";
                }
                case BoardStepKind.Unhook: return WiringBoard.HomeScrew(step.Point)!=board.End(step.Point).Terminal
                    ? "Take the "+Wire(step.Point)+" off the wrong screw." : "Pull the bad hook of the "+Wire(step.Point)+" off its screw.";
                case BoardStepKind.TestCircuit when bay: return "Test before power. With the power off, Ω across the light's N and L reads its driver (about 176 Ω): complete, no short. Meter on Ω.";
                case BoardStepKind.RemoveOutlet when bay: return "Open the light: unscrew its cover to reach the terminal block.";
                case BoardStepKind.FitOutlet when bay: return "Close the light's cover and screw it shut.";
                case BoardStepKind.BreakerOn when bay: return "Tested and closed. Lighting breaker ON.";
                case BoardStepKind.Done when bay: return "Every light works and the circuit carries its own load. Safe.";
                case BoardStepKind.TestCircuit: return "Test before power. With the power off, Ω looks for a short between line and neutral: an outlet with nothing plugged in must read OL (open). Meter on Ω, probe N and L.";
                case BoardStepKind.BreakerOn: return lab ? "Every bond proved. Lab breaker ON.":"Tested and fitted. House breaker ON.";
                case BoardStepKind.TestBond: return "Prove the bond with the meter on Ω: black on the ground bar, red on the "+PartName(step.Other)+". About 0 Ω means bonded; OL means it floats.";
                case BoardStepKind.FitOutlet when lab: return "Fold the wires in and screw the outlet back into its box.";
                case BoardStepKind.CheckOutlet: return "Check it live. Three readings prove each wire is on the right screw, which no lamp can show. Meter on V~, probe "+Probes(step)+".";
                case BoardStepKind.Done: return lab ? "Every metal part is bonded. The lab is safe to use.":"The outlet is safe to use.";
                default: return Say(step);
            }
        }
        static string FittingName(BoardPoint fitting) => fitting switch {
            BoardPoint.Coupling1 => "coupling nearest the panel", BoardPoint.Coupling2 => "coupling nearest the outlet",
            BoardPoint.Strap1 => "strap nearest the panel", _ => "strap nearest the outlet" };
        /// <summary>A part a bond test touches, as the guide names it.</summary>
        public static string PartName(BoardPoint part) => part switch {
            BoardPoint.Box1 => "junction box", BoardPoint.Box2 => "outlet box", BoardPoint.AG => "outlet's ground hole", BoardPoint.GroundBar => "ground bar",
            _ => WiringBoard.Name(part) };
    }

    /// <summary>
    /// Mission 2, "First connection": symbols, a guided build, Ohmar's short-circuit
    /// demonstration and a guided fix. Recorded as unscored learning evidence and replayed.
    /// </summary>
    public sealed class BoardGuidedProgress
    {
        public bool Started { get; internal set; }
        public int SymbolIndex { get; private set; }
        public bool SymbolDemonstrated { get; private set; }
        public BoardMissionState Build { get; private set; } = new BoardMissionState(BoardScenario.GuidedBuild);
        public bool Demonstrated { get; private set; }
        public BoardMissionState Fix { get; private set; } = new BoardMissionState(BoardScenario.GuidedFix);
        public bool SymbolsDone => SymbolIndex>=BoardAssessment.SymbolIds.Length;
        public bool Complete => Started && SymbolsDone && Build.Complete && Demonstrated && Fix.Complete;
        public BoardMissionState Current => Build.Complete && Demonstrated ? Fix:Build;
        public BoardGuidedProgress Copy() => new BoardGuidedProgress {Started=Started,SymbolIndex=SymbolIndex,SymbolDemonstrated=SymbolDemonstrated,
            Build=Build.Copy(),Demonstrated=Demonstrated,Fix=Fix.Copy()};

        internal bool Apply(TrainingAction action,string target,string value)
        {
            if(!Started || Complete || !BoardAssessment.Valid(action,target,value)) return false;
            if(action==TrainingAction.BoardSymbolShow) {
                if(SymbolsDone || SymbolDemonstrated || target!=BoardAssessment.SymbolIds[SymbolIndex]) return false;
                SymbolDemonstrated=true; return true;
            }
            if(action==TrainingAction.BoardSymbolMatch) {
                if(SymbolsDone || !SymbolDemonstrated || target!=BoardAssessment.SymbolIds[SymbolIndex]) return false;
                if(value!=target) return false;
                SymbolIndex++; SymbolDemonstrated=false; return true;
            }
            if(!SymbolsDone) return false;
            if(action==TrainingAction.BoardDemonstration) {
                if(!Build.Complete || Demonstrated) return false;
                Demonstrated=true; return true;
            }
            if(!Build.Complete) return Build.Apply(action,target,value,Build.Events);
            if(!Demonstrated) return false;
            return Fix.Apply(action,target,value,Fix.Events);
        }
    }

    /// <summary>
    /// Location 3's introduction in the school's computer lab, on the lab wall's EMT run. The learner
    /// isolates and proves the outlet dead; the guide's meter then shows the bond test (junction box
    /// about 0 Ω, outlet box OL: it floats); the learner fastens the strap and coupling, lands the
    /// green jumper on the box's green screw, fits the outlet, proves every bond and powers the lab.
    /// Recorded as unscored learning evidence and replayed.
    /// </summary>
    public sealed class BondLessonProgress
    {
        public bool Started { get; internal set; }
        /// <summary>The guide has tested both boxes from the ground bar: one bonded, one floating.</summary>
        public bool BondShown { get; private set; }
        public BoardMissionState Build { get; private set; } = new BoardMissionState(BoardScenario.SchoolIntro);
        public bool Complete => Started && BondShown && Build.Complete;
        /// <summary>Isolated and proven dead: the bond test can be shown.</summary>
        public bool ReadyForBond => Started && !BondShown && Build.Board.BreakerState==BreakerState.Off && Build.IsolationVerified;
        public BondLessonProgress Copy() => new BondLessonProgress {Started=Started,BondShown=BondShown,Build=Build.Copy()};
        /// <summary>A fresh, unrecorded run of the same lesson, for practising again.</summary>
        public static BondLessonProgress Practice() => new BondLessonProgress {Started=true};

        /// <summary>The guide's two readings: the junction box (bonded) and the outlet box (floating).</summary>
        public static (TrainingAction action,string target,string value)[] BondActions() => new[]{
            (TrainingAction.BoardMeasure,BoardAssessment.Pair(BoardPoint.GroundBar,BoardPoint.Box1),"Ohms"),
            (TrainingAction.BoardMeasure,BoardAssessment.Pair(BoardPoint.GroundBar,BoardPoint.Box2),"Ohms")};

        internal bool Apply(TrainingAction action,string target,string value)
        {
            if(!Started || Complete || !BoardAssessment.Valid(action,target,value,BoardLayout.SchoolBond)) return false;
            if(action==TrainingAction.BoardDemonstration) {
                if(!ReadyForBond) return false;
                foreach(var (a,t,v) in BondActions()) if(!Build.Apply(a,t,v,Build.Events)) return false;
                BondShown=true; return true;
            }
            // Before the demonstration the learner only makes it safe: breaker, meter and a look.
            if(!BondShown && action!=TrainingAction.BoardBreaker && action!=TrainingAction.BoardMeasure && action!=TrainingAction.BoardInspect) return false;
            if(Build.Complete) return false;
            return Build.Apply(action,target,value,Build.Events);
        }
    }

    /// <summary>
    /// Location 4's introduction in the factory bay. While the row is live, the guide's clamp meter
    /// reads the lighting circuit's home run (the current of every light on it) and one light's own
    /// feed; then the learner switches the breaker off, locks it out, proves the new light's
    /// neighbour dead, wires the new light A, tests, closes it, unlocks, powers the row and proves
    /// the circuit with the clamp. Recorded as unscored learning evidence and replayed.
    /// </summary>
    public sealed class LightLessonProgress
    {
        public bool Started { get; internal set; }
        /// <summary>The guide has clamped the live home run and one light's feed.</summary>
        public bool ClampShown { get; private set; }
        public BoardMissionState Build { get; private set; } = new BoardMissionState(BoardScenario.FactoryIntro);
        public bool Complete => Started && ClampShown && Build.Complete;
        /// <summary>Straight after the orientation, while the row is still live: the clamp can be shown.</summary>
        public bool ReadyForClamp => Started && !ClampShown && Build.Board.Energized && Build.Board.SwitchOn;
        public LightLessonProgress Copy() => new LightLessonProgress {Started=Started,ClampShown=ClampShown,Build=Build.Copy()};
        /// <summary>A fresh, unrecorded run of the same lesson, for practising again.</summary>
        public static LightLessonProgress Practice() => new LightLessonProgress {Started=true};

        /// <summary>The guide's two clamp readings: the whole lighting circuit, then one working light's feed.</summary>
        public static (TrainingAction action,string target,string value)[] ClampActions() => new[]{
            (TrainingAction.BoardMeasure,BoardAssessment.Pair(BoardPoint.HomeRun,BoardPoint.HomeRun),"Amps"),
            (TrainingAction.BoardMeasure,BoardAssessment.Pair(BoardPoint.BLine,BoardPoint.BLine),"Amps")};

        internal bool Apply(TrainingAction action,string target,string value)
        {
            if(!Started || Complete || !BoardAssessment.Valid(action,target,value,BoardLayout.FactoryLighting)) return false;
            if(action==TrainingAction.BoardDemonstration) {
                if(!ReadyForClamp) return false;
                foreach(var (a,t,v) in ClampActions()) if(!Build.Apply(a,t,v,Build.Events)) return false;
                ClampShown=true; return true;
            }
            // The learner starts once the guide has shown the clamp.
            if(!ClampShown || Build.Complete) return false;
            return Build.Apply(action,target,value,Build.Events);
        }
    }

    /// <summary>
    /// Location 2's introduction with Aling Kuryenta, on the trainer board mounted on the sala wall
    /// and fed from the house panel. The learner isolates and proves the outlet's tails dead; she
    /// then lands the ground on the green screw herself, explaining the three screws; the learner
    /// lands line and neutral, tests, fits the outlet, powers it and checks it live; last, she
    /// shows on her own outlet that swapped line and neutral still light a lamp but read wrong.
    /// Recorded as unscored learning evidence and replayed.
    /// </summary>
    public sealed class OutletLessonProgress
    {
        public bool Started { get; internal set; }
        /// <summary>Aling Kuryenta has landed the ground and shown the three screws.</summary>
        public bool GroundShown { get; private set; }
        public BoardMissionState Build { get; private set; } = new BoardMissionState(BoardScenario.ResidentialIntro);
        /// <summary>She has shown reversed polarity on her own outlet.</summary>
        public bool PolarityShown { get; private set; }
        public bool Complete => Started && GroundShown && Build.Complete && PolarityShown;
        /// <summary>Isolated, proven dead and the old outlet out of its box: the ground demonstration can start.</summary>
        public bool ReadyForGround => Started && !GroundShown && Build.Board.BreakerState==BreakerState.Off && Build.IsolationVerified && !Build.Board.Fitted('A');
        public OutletLessonProgress Copy() => new OutletLessonProgress {Started=Started,GroundShown=GroundShown,Build=Build.Copy(),PolarityShown=PolarityShown};
        /// <summary>A fresh, unrecorded run of the same lesson, for practising again.</summary>
        public static OutletLessonProgress Practice() => new OutletLessonProgress {Started=true};

        /// <summary>
        /// The ground, redone while the learner watches: the old wrong-way hook comes off the green
        /// screw, the bent copper is stripped fresh, then hooked clockwise and tightened.
        /// </summary>
        public static (TrainingAction action,string target,string value)[] GroundActions()
        {
            string tail=BoardPoint.AGround.ToString(), screw=BoardPoint.AG.ToString();
            return new[]{
                (TrainingAction.BoardWork,BoardAssessment.Work(BoardTool.Screwdriver,BoardPoint.AG),""),(TrainingAction.BoardTurn,screw,"loosen"),
                (TrainingAction.BoardWork,BoardAssessment.Work(BoardTool.Pliers,BoardPoint.AGround),""),(TrainingAction.BoardRemove,tail,""),
                (TrainingAction.BoardWork,BoardAssessment.Work(BoardTool.Stripper,BoardPoint.AGround),""),(TrainingAction.BoardStrip,tail,"0.55"),
                (TrainingAction.BoardWork,BoardAssessment.Work(BoardTool.Pliers,BoardPoint.AGround),""),(TrainingAction.BoardSeat,tail,BoardAssessment.Seat(BoardPoint.AG,true)),
                (TrainingAction.BoardWork,BoardAssessment.Work(BoardTool.Screwdriver,BoardPoint.AG),""),(TrainingAction.BoardTurn,screw,"tighten")};
        }

        internal bool Apply(TrainingAction action,string target,string value)
        {
            if(!Started || Complete || !BoardAssessment.Valid(action,target,value,BoardLayout.Outlet)) return false;
            if(action==TrainingAction.BoardDemonstration) {
                if(ReadyForGround) {
                    foreach(var (a,t,v) in GroundActions()) if(!Build.Apply(a,t,v,Build.Events)) return false;
                    GroundShown=true; return true;
                }
                if(GroundShown && Build.Complete && !PolarityShown) { PolarityShown=true; return true; }
                return false;
            }
            // Before the demonstration the learner only makes it safe and takes the old outlet out:
            // breaker, meter, a look, and unscrewing the outlet from its box.
            if(!GroundShown && action!=TrainingAction.BoardBreaker && action!=TrainingAction.BoardMeasure && action!=TrainingAction.BoardInspect
                && !(action==TrainingAction.BoardMount && value=="remove")) return false;
            if(Build.Complete) return false;
            return Build.Apply(action,target,value,Build.Events);
        }
    }
}
