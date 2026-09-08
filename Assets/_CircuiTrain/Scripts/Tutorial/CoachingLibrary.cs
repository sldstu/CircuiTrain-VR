using CircuiTrain.Graph;
using CircuiTrain.Validation;

namespace CircuiTrain.Tutorial
{
    /// <summary>One piece of coaching, ready for the screen.</summary>
    public struct CoachingCard
    {
        /// <summary>Short headline in learner language, e.g. "Wrong screw".</summary>
        public string Title;

        /// <summary>The explanation. Plain words, no engine vocabulary, no rule codes.</summary>
        public string Body;

        /// <summary>What the "Why?" button expands to: the electrical reason, mechanism first.</summary>
        public string Why;

        /// <summary>Engine-side detail. Goes to the console only — never to the screen.</summary>
        public string LogLine;

        public bool IsEmpty => string.IsNullOrEmpty(Title);
    }

    /// <summary>
    /// Turns everything the engine says into something a learner who has never wired anything can
    /// act on. This is the only place engine vocabulary is allowed to cross into words — and even
    /// here the rule codes go to <see cref="CoachingCard.LogLine"/>, never to the objective or the
    /// coaching body.
    ///
    /// <para>
    /// <see cref="CoachingCard.Why"/> explains the electrical reason and nothing else: what
    /// physically happens, why that is dangerous, and what the correct practice is, optionally
    /// closing with the PEC article. It never sends the learner away to look something up.
    /// </para>
    /// </summary>
    public static class CoachingLibrary
    {

        // -- Engine violations ------------------------------------------------------------------

        /// <summary>
        /// Translates a PEC rule violation. <paramref name="conductor"/> and
        /// <paramref name="wireLabel"/> describe the conductor the learner just landed, so the
        /// wording names the actual wire in their hand.
        /// </summary>
        public static CoachingCard ForViolation(PECViolation violation, ConductorType conductor, string wireLabel)
        {
            var card = new CoachingCard
            {
                LogLine = violation.ToString(),
                Why = WhyForViolation(violation, conductor)
            };

            switch (violation.ViolationType)
            {
                case PecViolationType.ReversePolarity:
                    card.Title = "Wrong screw — that is dangerous";
                    card.Body = ReversePolarityBody(violation, conductor, wireLabel);
                    break;

                case PecViolationType.MissingGround:
                    card.Title = "No ground connected";
                    card.Body =
                        "No ground wire connected. If the metal box goes live, there's nothing to trip the breaker — " +
                        "the box just sits there waiting for someone to touch it.";
                    break;

                case PecViolationType.UnprotectedCircuit:
                    card.Title = "Nothing protecting this circuit";
                    card.Body =
                        "This circuit has no breaker protecting it. If anything goes wrong there is nothing to cut the power.";
                    break;

                case PecViolationType.OversizedBreaker:
                    card.Title = "Breaker too big for this wire";
                    card.Body =
                        "A 30A breaker on 14 AWG wire — the wire will overheat before the breaker ever trips. " +
                        "The breaker has to protect the wire, not the other way round.";
                    break;

                case PecViolationType.OverloadedConductor:
                    card.Title = "Wire too thin for this load";
                    card.Body =
                        "This wire is too thin for what it has to carry. It will get hot inside the wall long before " +
                        "anything switches off.";
                    break;

                case PecViolationType.OpenNeutral:
                    card.Title = "The current has no way back";
                    card.Body =
                        "The white wire isn't carrying current back to the panel yet. Electricity has to make a full " +
                        "loop — out on the black, back on the white — or the light will never come on.";
                    break;

                default:
                    card.Title = "Something is wired wrong";
                    card.Body = "Check the connections against the step above.";
                    break;
            }

            return card;
        }

        /// <summary>The electrical reason behind a rule violation. Mechanism, danger, correct practice.</summary>
        private static string WhyForViolation(PECViolation violation, ConductorType conductor)
        {
            switch (violation.ViolationType)
            {
                case PecViolationType.ReversePolarity:
                    return ReversePolarityWhy(violation, conductor);

                case PecViolationType.MissingGround:
                    return "A fault inside a fitting puts the hot conductor onto whatever metal it touches — the box, " +
                           "the yoke, the fixture body. With no equipment grounding conductor that metal simply sits at " +
                           "line voltage, waiting for a person to become the path to earth. The grounding conductor " +
                           "gives the fault a low-impedance route back to the source instead, so the current spikes and " +
                           "the breaker opens in a fraction of a second. Every branch circuit carries one.\n\n" +
                           "(PEC Art. 2.50)";

                case PecViolationType.UnprotectedCircuit:
                    return "Every conductor has a current it can carry before its insulation begins to break down. The " +
                           "overcurrent device is the only thing guaranteeing that limit is never crossed: without one, " +
                           "a short or a sustained overload just keeps heating the wire inside the wall until it fails. " +
                           "A branch circuit starts at a breaker or a fuse, and the rating of that device is chosen for " +
                           "the wire behind it.\n\n(PEC Art. 2.30)";

                case PecViolationType.OversizedBreaker:
                    return "A breaker protects the conductor, not the appliance. 14 AWG carries 15 A; a 30 A device will " +
                           "let twice that flow indefinitely without ever seeing anything abnormal, so the wire reaches " +
                           "its ignition temperature while the breaker sits there reading a normal load. The device " +
                           "rating must not exceed the ampacity of the smallest conductor it protects.\n\n(PEC Art. 2.30)";

                case PecViolationType.OverloadedConductor:
                    return "Heating in a conductor rises with the square of the current. Push more through it than its " +
                           "ampacity allows and the insulation cooks from the inside out — the failure happens buried in " +
                           "the wall long before anything outside it looks wrong. Size the conductor to the load first, " +
                           "then size the overcurrent device to the conductor.\n\n(PEC Art. 2.20)";

                case PecViolationType.OpenNeutral:
                    return "Current has to return to its source or it does not flow at all. With the grounded conductor " +
                           "open the loop is incomplete and the load stays dead — and on a shared neutral an open return " +
                           "lets the voltage between the two hot legs appear across a single appliance. The neutral must " +
                           "run unbroken from the load back to the neutral bar in the panel.\n\n(PEC Art. 3.0)";

                default:
                    return "This connection does not match how current is meant to move through the circuit. Trace the " +
                           "path from the panel, through the switch, through the load and back to the neutral bar, and " +
                           "check each conductor lands on the terminal made for it.";
            }
        }

        private static string ReversePolarityWhy(PECViolation violation, ConductorType conductor)
        {
            var expected = violation.FaultyNode != null
                ? violation.FaultyNode.ExpectedPolarity
                : TerminalPolarity.Unspecified;

            if (expected == TerminalPolarity.Neutral && conductor == ConductorType.Phase)
            {
                return "The silver screw is the neutral terminal: it ties to the grounded conductor and back to the " +
                       "neutral bar in the panel. Landing the hot conductor there energises everything on the neutral " +
                       "side, so the fitting and its metal shell can be live even with the switch off — and the switch " +
                       "no longer interrupts the dangerous conductor at all. Hot always goes to brass.\n\n(PEC Art. 2.00)";
            }

            if (expected == TerminalPolarity.Phase && conductor == ConductorType.Neutral)
            {
                return "Brass terminals carry the ungrounded conductor through the switch contacts. Putting the neutral " +
                       "there routes the return path through the switch, so opening it breaks the return while the " +
                       "fitting stays tied to the hot side: the lamp goes dark but its socket is still live. The neutral " +
                       "bypasses the switch entirely and runs straight to the light.\n\n(PEC Art. 2.00)";
            }

            if (expected == TerminalPolarity.Phase && conductor == ConductorType.Ground)
            {
                return "A brass terminal is live whenever the breaker is closed. Landing the grounding conductor on it " +
                       "energises every metal part bonded to that conductor — the box, the yoke, the fixture body — and " +
                       "turns the one path meant to protect people into the thing that hurts them. Ground lands on the " +
                       "green terminal and nowhere else.\n\n(PEC Art. 2.50)";
            }

            return "Each terminal is made for one conductor: brass for the hot, silver for the neutral, green for the " +
                   "ground. Landing a conductor on the wrong one energises parts of the circuit that are supposed to " +
                   "stay at earth potential.\n\n(PEC Art. 2.00)";
        }

        private static string ReversePolarityBody(PECViolation violation, ConductorType conductor, string wireLabel)
        {
            var expected = violation.FaultyNode != null
                ? violation.FaultyNode.ExpectedPolarity
                : TerminalPolarity.Unspecified;

            if (expected == TerminalPolarity.Neutral && conductor == ConductorType.Phase)
            {
                // The case the mission is built around: hot landed on the silver screw.
                return $"The {wireLabel} wire is on the silver screw. Hot must go to brass — silver is for neutral. " +
                       "Wired this way the switch feeds power backwards, and the fitting stays live even with the switch off.";
            }

            if (expected == TerminalPolarity.Phase && conductor == ConductorType.Neutral)
            {
                return $"The {wireLabel} wire is on a brass screw. Brass is for the hot conductor. " +
                       "The neutral never lands on a switch — it runs straight through to the light.";
            }

            if (expected == TerminalPolarity.Phase && conductor == ConductorType.Ground)
            {
                return $"The {wireLabel} wire is on a brass screw. Ground goes on the green screw only — " +
                       "putting it on a live terminal makes every metal part in reach dangerous.";
            }

            return $"The {wireLabel} wire is on the wrong screw for what it carries.";
        }

        // -- Topology faults the graph traversal catches on its own --------------------------------

        /// <summary>Translates a short circuit or a ground fault found by the traversal itself.</summary>
        public static CoachingCard ForTopologyFault(string engineMessage)
        {
            var card = new CoachingCard { LogLine = engineMessage };

            if (!string.IsNullOrEmpty(engineMessage) && engineMessage.Contains("Short circuit"))
            {
                card.Title = "Dead short";
                card.Body =
                    "Hot is connected straight to neutral with nothing in between. That is a dead short — " +
                    "the breaker will slam off, and if it doesn't, something melts.";
                card.Why = "With hot tied straight to neutral and no load in between, the only thing limiting the " +
                           "current is the resistance of the conductors themselves — a few hundredths of an ohm. " +
                           "Current climbs into the hundreds of amps within milliseconds. That is exactly what a " +
                           "breaker's magnetic trip is built to catch; if it does not open, the conductors heat fast " +
                           "enough to vaporise and throw an arc. Every path from hot to neutral must pass through a load.";
                return card;
            }

            card.Title = "Current on the ground wire";
            card.Body =
                "Current is flowing through the ground wire. Ground is only there for faults — if it is carrying " +
                "current in normal use, something live is touching metal.";
            card.Why = "The grounding conductor carries no current at all in normal operation — it exists purely so " +
                       "that a fault has somewhere to go. Current on it means an energised conductor is touching " +
                       "bonded metal somewhere, and every metal part tied to that conductor is live until the breaker " +
                       "opens.\n\n(PEC Art. 2.50)";
            return card;
        }

        // -- Coaching that has nothing to do with the engine ---------------------------------------

        /// <summary>Touching a conductor before proving the circuit dead.</summary>
        public static CoachingCard SafetyLiveWork(bool breakerStillOn)
        {
            return new CoachingCard
            {
                Title = "Stop — those wires may still be live",
                Body = breakerStillOn
                    ? "The breaker is still on. Switch it off first, then prove the wires are dead with the multimeter. " +
                      "You cannot tell a live wire from a dead one by looking at it."
                    : "You switched the breaker off, but you haven't proved the wires are dead yet. Test them with the " +
                      "multimeter first — breakers get mislabelled, and the wrong one gets switched off all the time.",
                Why = "Voltage is invisible. A conductor sitting at 230 V looks exactly like a dead one, feels like a " +
                      "dead one, and gives no warning until it is carrying current through you. Panel labels are wrong " +
                      "often enough that they cannot be trusted on their own. Opening the breaker removes the source; " +
                      "testing at the conductor is what proves the source is actually gone. Switch off, then prove " +
                      "dead, then work.",
                LogLine = "[Safety] Conductor touched before isolation was proven."
            };
        }

        /// <summary>The hook was wrapped the wrong way round the screw.</summary>
        public static CoachingCard CounterClockwiseWrap()
        {
            return new CoachingCard
            {
                Title = "Wrap it the other way",
                Body =
                    "You wrapped the hook counter-clockwise. The screw turns clockwise as you tighten it, so it pushes " +
                    "the wire back out from under the head. Wrap it clockwise and tightening pulls the wire in.",
                Why = "A terminal screw tightens clockwise. A hook wrapped the same way is dragged in under the screw " +
                      "head and clamped flat; wrapped the other way, the turning head pushes the strand back out, " +
                      "leaving a joint that feels tight but touches over a shrinking area. That contact heats, " +
                      "oxidises, and eventually arcs behind a wall plate where nobody can see it.\n\n(PEC Art. 3.0)",
                LogLine = "[Technique] Counter-clockwise hook rejected."
            };
        }

        /// <summary>Trying to land a wire that still has insulation on it.</summary>
        public static CoachingCard NotStripped(string wireLabel)
        {
            return new CoachingCard
            {
                Title = "Strip it first",
                Body = $"The {wireLabel} wire still has insulation on the end. Copper has to touch the screw — " +
                       "insulation under a terminal makes a connection that looks fine and carries nothing.",
                Why = "Insulation is there to stop current crossing — that is its entire job, and it does it just as " +
                      "well under a screw as it does in the wall. Clamped in a terminal it holds the copper off the " +
                      "metal, so the joint carries little or no current, and whatever does cross squeezes through a " +
                      "high-resistance point that heats. Strip back enough bare copper to wrap the screw, and no more.\n\n" +
                      "(PEC Art. 3.0)",
                LogLine = "[Technique] Landing refused: conductor not stripped."
            };
        }

        /// <summary>The right kind of screw, but the wrong one of the pair.</summary>
        public static CoachingCard WrongBrassScrew(bool wantedLineScrew)
        {
            return new CoachingCard
            {
                Title = "Right colour, wrong screw",
                Body = wantedLineScrew
                    ? "That brass screw is the one that feeds the light. The hot wire coming in from the panel goes on " +
                      "the other brass screw — the LINE side."
                    : "That brass screw is the LINE side, where the panel feeds in. The wire that runs on to the light " +
                      "goes on the other brass screw.",
                Why = "Both screws are brass because both carry the ungrounded conductor: one is the supply arriving " +
                      "from the panel, the other is the switched output heading to the fixture. A single-pole switch " +
                      "interrupts whichever conductor passes through it, so the lamp will still work either way — but " +
                      "the next person to open this box, trace the circuit or swap the device will read the LINE " +
                      "terminal as the incoming feed. Keep the supply on LINE.\n\n(PEC Art. 2.00)",
                LogLine = "[Technique] Correct polarity, wrong terminal of the pair."
            };
        }

        /// <summary>Something that is not the ground conductor landed on the green screw.</summary>
        public static CoachingCard OnlyGroundOnGreen(string wireLabel)
        {
            return new CoachingCard
            {
                Title = "The green screw is for ground only",
                Body = $"That is the {wireLabel} wire. Only the ground conductor goes on the green screw — it is the " +
                       "wire that gives a fault somewhere to go instead of through the next person who touches the box.",
                Why = "The green terminal bonds this device to the equipment grounding conductor, and through it to " +
                      "every other metal part on the circuit — the box, the conduit, the fixture body. Anything landed " +
                      "there is connected to all of that metal at once, so a live conductor on the green screw " +
                      "energises the lot.\n\n(PEC Art. 2.50)",
                LogLine = "[Technique] Non-ground conductor landed on the grounding terminal."
            };
        }

        /// <summary>The neutral belongs at the light, not on the switch.</summary>
        public static CoachingCard NeutralOnSwitch()
        {
            return new CoachingCard
            {
                Title = "The neutral doesn't stop here",
                Body =
                    "A switch only interrupts the hot wire. The white neutral runs straight past the switch to the " +
                    "light — that's what completes the loop back to the panel.",
                Why = "A switch interrupts the ungrounded conductor only. Run the neutral through it instead and " +
                      "opening the switch breaks the return path while the fixture stays connected to the hot side: " +
                      "the lamp goes out, but the socket and the shell remain live. Somebody changing that bulb with " +
                      "the switch off gets a shock from a light they believe is dead. The neutral runs past the switch " +
                      "and straight to the fixture.\n\n(PEC Art. 3.0)",
                LogLine = "[Technique] Neutral landed on a switch terminal."
            };
        }

        /// <summary>The multimeter reading, framed as coaching when it finds the circuit still live.</summary>
        public static CoachingCard MeterReadsLive()
        {
            return new CoachingCard
            {
                Title = "230 V — these wires are LIVE",
                Body =
                    "Good — that is exactly what the multimeter is for. It is reading full mains voltage, so do not " +
                    "touch anything yet. Go and switch the breaker off, then test again.",
                Why = "The meter is reading potential between this conductor and the neutral, which means the circuit " +
                      "is still tied to the supply. Nothing about the wire's appearance would have told you that. Open " +
                      "the breaker feeding this circuit, then test the same point again and expect a reading of zero " +
                      "before anything else happens.",
                LogLine = "[Safety] Meter read live: breaker still closed."
            };
        }
    }
}
