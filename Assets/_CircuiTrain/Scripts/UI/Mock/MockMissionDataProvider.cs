using System.Collections.Generic;
using CircuiTrain.Graph;
using CircuiTrain.UI.Data;
using UnityEngine;

namespace CircuiTrain.UI.Mock
{
    /// <summary>
    /// Hardcoded training catalog for the UI shell: modules (competency groups, each closed by a
    /// checkpoint boss) and the missions inside them. Content for the Hub (Basic Tools, Electrical
    /// Symbols) is authored to the locked design docs; the four area modules are still single-mission
    /// placeholders pending their own 3-mission split.
    ///
    /// <para>
    /// No UI script references this class directly; they all go through
    /// <see cref="IMissionDataProvider"/>. Replacing it means assigning a different component to
    /// <see cref="UiServices"/> (e.g. a ScriptableObject-backed catalog later).
    /// </para>
    /// </summary>
    public class MockMissionDataProvider : MonoBehaviour, IMissionDataProvider
    {
        private readonly List<MissionInfo> missions = new List<MissionInfo>();
        private readonly Dictionary<string, MissionInfo> missionsById = new Dictionary<string, MissionInfo>();
        private readonly List<ModuleInfo> modules = new List<ModuleInfo>();
        private readonly Dictionary<string, ModuleInfo> modulesById = new Dictionary<string, ModuleInfo>();

        private void Awake()
        {
            BuildCatalog();
        }

        /// <inheritdoc />
        public IReadOnlyList<MissionInfo> GetAllMissions()
        {
            EnsureBuilt();
            return missions;
        }

        /// <inheritdoc />
        public MissionInfo GetMission(string missionId)
        {
            EnsureBuilt();
            if (string.IsNullOrEmpty(missionId))
            {
                return null;
            }

            return missionsById.TryGetValue(missionId, out MissionInfo mission) ? mission : null;
        }

        /// <inheritdoc />
        public IReadOnlyList<ModuleInfo> GetAllModules()
        {
            EnsureBuilt();
            return modules;
        }

        /// <inheritdoc />
        public ModuleInfo GetModule(string moduleId)
        {
            EnsureBuilt();
            if (string.IsNullOrEmpty(moduleId))
            {
                return null;
            }

            return modulesById.TryGetValue(moduleId, out ModuleInfo module) ? module : null;
        }

        private void EnsureBuilt()
        {
            if (missions.Count == 0)
            {
                BuildCatalog();
            }
        }

        private void BuildCatalog()
        {
            missions.Clear();
            missionsById.Clear();
            modules.Clear();
            modulesById.Clear();

            // ======================= HUB MODULE 1, BASIC TOOLS =======================
            // ELC311205 Use Hand Tools. Closes with Madame Short (short circuit).
            const string btBoss = ""; // Hub is tutorial-only; Madame Short moved to Residential House
            const string btBossName = "";
            const string btUnit = "Common Competency, Use Hand Tools";

            Add(new MissionInfo
            {
                MissionId = "msn-basic-tools-01",
                Title = "Tool Identification & Selection",
                CompetencyUnit = btUnit,
                BriefingText =
                    "Before any wiring, you choose the right tool for the task. Identify each hand tool " +
                    "on Manong Ohmar's pegboard and pick the correct one for the job in front of you. " +
                    "Choosing the right tool is the first habit that keeps every job after it safe.",
                DifficultyStars = 1,
                TimeLimitSeconds = 0f,
                MaxAllowedHazardIncidents = 2,
                BossId = btBoss,
                BossDisplayName = btBossName,
                Objectives = new List<ObjectiveInfo>
                {
                    Objective("obj-bt1-1", "Identify each hand tool on the pegboard by name.", CircuitState.PowerOff, false),
                    Objective("obj-bt1-2", "Select the insulated screwdriver rated for the terminal work.", CircuitState.PowerOff, false),
                    Objective("obj-bt1-3", "Match each remaining tool to the task it belongs to.", CircuitState.PowerOff, false)
                },
                RequiredPpe = new List<ChecklistItemInfo> { Item("ppe-goggles", "Safety Goggles") },
                RequiredTools = new List<ChecklistItemInfo>
                {
                    Item("tool-screwdrivers", "Insulated Screwdriver Set"),
                    Item("tool-pliers", "Lineman's Pliers"),
                    Item("tool-stripper", "Wire Stripper"),
                    Item("tool-tester", "Voltage Tester")
                }
            });

            Add(new MissionInfo
            {
                MissionId = "msn-basic-tools-02",
                Title = "Tool Safety Check",
                CompetencyUnit = btUnit,
                BriefingText =
                    "A good tool used badly is still a hazard, a cracked handle or worn insulation can " +
                    "put current where it doesn't belong. Inspect each tool and set aside any that fails a " +
                    "safety check before it ever touches a circuit.",
                DifficultyStars = 1,
                TimeLimitSeconds = 0f,
                MaxAllowedHazardIncidents = 2,
                BossId = btBoss,
                BossDisplayName = btBossName,
                Objectives = new List<ObjectiveInfo>
                {
                    Objective("obj-bt2-1", "Inspect each tool's insulation and handle for damage.", CircuitState.PowerOff, false),
                    Objective("obj-bt2-2", "Reject the screwdriver with cracked insulation.", CircuitState.PowerOff, false),
                    Objective("obj-bt2-3", "Confirm the voltage tester reads correctly on a known source before trusting it.", CircuitState.PowerOff, false)
                },
                RequiredPpe = new List<ChecklistItemInfo> { Item("ppe-goggles", "Safety Goggles") },
                RequiredTools = new List<ChecklistItemInfo>
                {
                    Item("tool-screwdrivers", "Insulated Screwdriver Set"),
                    Item("tool-tester", "Voltage Tester"),
                    Item("tool-pliers", "Lineman's Pliers")
                }
            });

            Add(new MissionInfo
            {
                MissionId = "msn-basic-tools-03",
                Title = "Tool Use & Maintenance",
                CompetencyUnit = btUnit,
                BriefingText =
                    "Hold it right, use it right, put it back right. Practise the correct grip and motion " +
                    "for each tool on the de-energised board, then clean and return each one to the pegboard " +
                    "the way a professional leaves a workspace.",
                DifficultyStars = 1,
                TimeLimitSeconds = 0f,
                MaxAllowedHazardIncidents = 2,
                BossId = btBoss,
                BossDisplayName = btBossName,
                Objectives = new List<ObjectiveInfo>
                {
                    Objective("obj-bt3-1", "Demonstrate the correct grip and motion for the screwdriver and pliers.", CircuitState.PowerOff, false),
                    Objective("obj-bt3-2", "Strip a practice conductor to the marked length without nicking the copper.", CircuitState.PowerOff, false),
                    Objective("obj-bt3-3", "Clean and return each tool to its place on the pegboard.", CircuitState.PowerOff, false)
                },
                RequiredPpe = new List<ChecklistItemInfo> { Item("ppe-goggles", "Safety Goggles") },
                RequiredTools = new List<ChecklistItemInfo>
                {
                    Item("tool-screwdrivers", "Insulated Screwdriver Set"),
                    Item("tool-pliers", "Lineman's Pliers"),
                    Item("tool-stripper", "Wire Stripper")
                }
            });

            AddModule(new ModuleInfo
            {
                ModuleId = "mod-basic-tools",
                Title = "Basic Tools",
                CompetencyUnit = btUnit,
                CompetencyCode = "ELC311205",
                BossId = btBoss,
                BossDisplayName = btBossName,
                BossFaultTheme = "",
                MissionIds = new List<string> { "msn-basic-tools-01", "msn-basic-tools-02", "msn-basic-tools-03" }
            });

            // ==================== HUB MODULE 2, ELECTRICAL SYMBOLS ====================
            // ELC311202 Prepare and Interpret Technical Drawing. Closes with The Phantom Phase (open neutral).
            const string esBoss = ""; // Hub is tutorial-only; The Phantom Phase moved to School Building
            const string esBossName = "";
            const string esUnit = "Common Competency, Prepare and Interpret Technical Drawing";

            Add(new MissionInfo
            {
                MissionId = "msn-electrical-symbols-01",
                Title = "Symbol Identification",
                CompetencyUnit = esUnit,
                BriefingText =
                    "Every plan is written in symbols before it's built in copper. Learn the standard " +
                    "electrical symbols, outlets, switches, protective devices, grounding, and match each " +
                    "one to the real device it stands for.",
                DifficultyStars = 1,
                TimeLimitSeconds = 0f,
                MaxAllowedHazardIncidents = 0,
                BossId = esBoss,
                BossDisplayName = esBossName,
                Objectives = new List<ObjectiveInfo>
                {
                    Objective("obj-es1-1", "Identify the overcurrent protective device symbol.", CircuitState.PowerOff, false),
                    Objective("obj-es1-2", "Match the duplex convenience outlet symbol to its device.", CircuitState.PowerOff, false),
                    Objective("obj-es1-3", "Identify the equipment grounding symbol.", CircuitState.PowerOff, false)
                },
                RequiredPpe = new List<ChecklistItemInfo>(),
                RequiredTools = new List<ChecklistItemInfo>
                {
                    Item("tool-plans", "Single-Line Diagram"),
                    Item("tool-symbol-chart", "Symbol Reference Chart")
                }
            });

            Add(new MissionInfo
            {
                MissionId = "msn-electrical-symbols-02",
                Title = "Diagram Interpretation",
                CompetencyUnit = esUnit,
                BriefingText =
                    "A single-line diagram tells you how a circuit is meant to flow before you touch it. " +
                    "Read the drawing and trace each path, source, protection, load, and the ground that " +
                    "protects the person using it.",
                DifficultyStars = 1,
                TimeLimitSeconds = 0f,
                MaxAllowedHazardIncidents = 0,
                BossId = esBoss,
                BossDisplayName = esBossName,
                Objectives = new List<ObjectiveInfo>
                {
                    Objective("obj-es2-1", "Trace the branch circuit from the panel to the outlet on the single-line diagram.", CircuitState.PowerOff, false),
                    Objective("obj-es2-2", "Identify which device protects the circuit.", CircuitState.PowerOff, false),
                    Objective("obj-es2-3", "Trace the equipment grounding conductor through the drawing.", CircuitState.PowerOff, false)
                },
                RequiredPpe = new List<ChecklistItemInfo>(),
                RequiredTools = new List<ChecklistItemInfo>
                {
                    Item("tool-plans", "Single-Line Diagram"),
                    Item("tool-scale", "Engineer's Scale")
                }
            });

            Add(new MissionInfo
            {
                MissionId = "msn-electrical-symbols-03",
                Title = "Schematic Sketch",
                CompetencyUnit = esUnit,
                BriefingText =
                    "Now you draw it. Sketch a simple branch circuit from Manong Ohmar's spoken description " +
                    "using the correct symbols, the same reading skill in reverse. If you can draw it " +
                    "correctly, you can read anyone else's plan.",
                DifficultyStars = 1,
                TimeLimitSeconds = 0f,
                MaxAllowedHazardIncidents = 0,
                BossId = esBoss,
                BossDisplayName = esBossName,
                Objectives = new List<ObjectiveInfo>
                {
                    Objective("obj-es3-1", "Sketch the source and its overcurrent protective device with correct symbols.", CircuitState.PowerOff, false),
                    Objective("obj-es3-2", "Add the outlet and switch in the correct positions.", CircuitState.PowerOff, false),
                    Objective("obj-es3-3", "Complete the grounding path in the sketch.", CircuitState.PowerOff, false)
                },
                RequiredPpe = new List<ChecklistItemInfo>(),
                RequiredTools = new List<ChecklistItemInfo>
                {
                    Item("tool-drafting", "Drafting Sheet"),
                    Item("tool-symbol-chart", "Symbol Reference Chart"),
                    Item("tool-scale", "Engineer's Scale")
                }
            });

            AddModule(new ModuleInfo
            {
                ModuleId = "mod-electrical-symbols",
                Title = "Electrical Symbols",
                CompetencyUnit = esUnit,
                CompetencyCode = "ELC311202",
                BossId = esBoss,
                BossDisplayName = esBossName,
                BossFaultTheme = "",
                MissionIds = new List<string> { "msn-electrical-symbols-01", "msn-electrical-symbols-02", "msn-electrical-symbols-03" }
            });

            // ============ AREA MODULES (single-mission placeholders for now) ============
            // Boss names corrected to the locked roster; 3-mission split is future work.

            Add(new MissionInfo
            {
                MissionId = "msn-wire-termination-01",
                Title = "Wire Termination",
                CompetencyUnit = "Core Competency, Terminate and Connect Electrical Wiring",
                BriefingText =
                    "Strip, form, and terminate conductors at a breaker and a receptacle without nicking the " +
                    "copper or reversing polarity. Terminate to the correct torque, then prove the circuit safe " +
                    "before energising.",
                DifficultyStars = 2,
                TimeLimitSeconds = 600f,
                MaxAllowedHazardIncidents = 1,
                BossId = "boss-revvy",
                BossDisplayName = "Revvy",
                Objectives = new List<ObjectiveInfo>
                {
                    Objective("obj-wt-1", "Isolate the circuit and verify zero potential at the terminals.", CircuitState.PowerOff, false),
                    Objective("obj-wt-2", "Strip the phase conductor without nicking the copper.", CircuitState.PowerOff, false),
                    Objective("obj-wt-3", "Terminate line, neutral, and ground to the correct terminals.", CircuitState.PowerOff, true),
                    Objective("obj-wt-4", "Energise the circuit and confirm it is live and PEC-compliant.", CircuitState.LiveSafe, true)
                },
                RequiredPpe = new List<ChecklistItemInfo>
                {
                    Item("ppe-gloves", "Insulated Gloves (Class 0)"),
                    Item("ppe-goggles", "Safety Goggles"),
                    Item("ppe-footwear", "Insulated Footwear")
                },
                RequiredTools = new List<ChecklistItemInfo>
                {
                    Item("tool-stripper", "Wire Stripper"),
                    Item("tool-pliers", "Lineman's Pliers"),
                    Item("tool-torque", "Torque Screwdriver"),
                    Item("tool-multimeter", "Digital Multimeter")
                }
            });

            AddModule(new ModuleInfo
            {
                ModuleId = "mod-wire-termination",
                Title = "Wire Termination",
                CompetencyUnit = "Core Competency, Terminate and Connect Electrical Wiring",
                CompetencyCode = "ELC311206",
                BossId = "boss-revvy",
                BossDisplayName = "Revvy",
                BossFaultTheme = "Reverse polarity",
                MissionIds = new List<string> { "msn-wire-termination-01" }
            });

            Add(new MissionInfo
            {
                MissionId = "msn-conduit-installation-01",
                Title = "Conduit Installation",
                CompetencyUnit = "Core Competency, Install Electrical Conduit",
                BriefingText =
                    "Measure, cut, ream, and bend PVC conduit to route a branch circuit between boxes, staying " +
                    "inside the allowable bend count and box fill for the conductors you are pulling.",
                DifficultyStars = 3,
                TimeLimitSeconds = 900f,
                MaxAllowedHazardIncidents = 1,
                BossId = "boss-the-floater",
                BossDisplayName = "The Floater",
                Objectives = new List<ObjectiveInfo>
                {
                    Objective("obj-ci-1", "Confirm the run is de-energised before roughing in.", CircuitState.PowerOff, false),
                    Objective("obj-ci-2", "Cut and ream the conduit to the measured length.", CircuitState.PowerOff, false),
                    Objective("obj-ci-3", "Form the offset bend without kinking the conduit.", CircuitState.PowerOff, false),
                    Objective("obj-ci-4", "Pull conductors without exceeding box fill.", CircuitState.PowerOff, true),
                    Objective("obj-ci-5", "Energise and confirm the run is live and compliant.", CircuitState.LiveSafe, true)
                },
                RequiredPpe = new List<ChecklistItemInfo>
                {
                    Item("ppe-gloves", "Insulated Gloves (Class 0)"),
                    Item("ppe-goggles", "Safety Goggles"),
                    Item("ppe-hardhat", "Hard Hat")
                },
                RequiredTools = new List<ChecklistItemInfo>
                {
                    Item("tool-bender", "Conduit Bender"),
                    Item("tool-hacksaw", "Hacksaw"),
                    Item("tool-fishtape", "Fish Tape"),
                    Item("tool-tape", "Measuring Tape")
                }
            });

            AddModule(new ModuleInfo
            {
                ModuleId = "mod-conduit-installation",
                Title = "Conduit Installation",
                CompetencyUnit = "Core Competency, Install Electrical Conduit",
                CompetencyCode = "ELC741301",
                BossId = "boss-the-floater",
                BossDisplayName = "The Floater",
                BossFaultTheme = "Missing ground",
                MissionIds = new List<string> { "msn-conduit-installation-01" }
            });

            Add(new MissionInfo
            {
                MissionId = "msn-lighting-circuit-01",
                Title = "Lighting Circuit",
                CompetencyUnit = "Core Competency, Install Wiring Devices and Lighting Fixtures",
                BriefingText =
                    "Wire a three-way switched lighting circuit and its fixture. Switch the ungrounded conductor, " +
                    "never the neutral, a switched neutral leaves the fixture live with the switch off.",
                DifficultyStars = 4,
                TimeLimitSeconds = 900f,
                MaxAllowedHazardIncidents = 1,
                BossId = "boss-lord-overload",
                BossDisplayName = "Lord Overload",
                Objectives = new List<ObjectiveInfo>
                {
                    Objective("obj-lc-1", "Isolate the lighting branch and verify zero potential.", CircuitState.PowerOff, false),
                    Objective("obj-lc-2", "Wire the travellers between both three-way switches.", CircuitState.PowerOff, false),
                    Objective("obj-lc-3", "Switch the ungrounded conductor, not the neutral.", CircuitState.PowerOff, true),
                    Objective("obj-lc-4", "Bond the fixture housing to the equipment grounding conductor.", CircuitState.PowerOff, true),
                    Objective("obj-lc-5", "Energise and confirm correct switching from both locations.", CircuitState.LiveSafe, true)
                },
                RequiredPpe = new List<ChecklistItemInfo>
                {
                    Item("ppe-gloves", "Insulated Gloves (Class 0)"),
                    Item("ppe-goggles", "Safety Goggles"),
                    Item("ppe-footwear", "Insulated Footwear")
                },
                RequiredTools = new List<ChecklistItemInfo>
                {
                    Item("tool-stripper", "Wire Stripper"),
                    Item("tool-screwdrivers", "Insulated Screwdriver Set"),
                    Item("tool-multimeter", "Digital Multimeter"),
                    Item("tool-tester", "Voltage Tester")
                }
            });

            AddModule(new ModuleInfo
            {
                ModuleId = "mod-lighting-circuit",
                Title = "Lighting Circuit",
                CompetencyUnit = "Core Competency, Install Wiring Devices and Lighting Fixtures",
                CompetencyCode = "ELC741303",
                BossId = "boss-lord-overload",
                BossDisplayName = "Lord Overload",
                BossFaultTheme = "Overloaded circuits",
                MissionIds = new List<string> { "msn-lighting-circuit-01" }
            });

            Add(new MissionInfo
            {
                MissionId = "msn-protective-devices-01",
                Title = "Protective Devices",
                CompetencyUnit = "Core Competency, Install Electrical Protective Devices",
                BriefingText =
                    "Select and install overcurrent protection matched to the conductor it protects, then prove " +
                    "the grounding path. Assessed to practical exam conditions: a single live hazard ends the attempt.",
                DifficultyStars = 5,
                TimeLimitSeconds = 1200f,
                MaxAllowedHazardIncidents = 0,
                BossId = "boss-archibald-the-arc",
                BossDisplayName = "Archibald the Arc",
                Objectives = new List<ObjectiveInfo>
                {
                    Objective("obj-pd-1", "Isolate the panel and apply lockout/tagout.", CircuitState.PowerOff, false),
                    Objective("obj-pd-2", "Select a breaker rating within the conductor's ampacity.", CircuitState.PowerOff, true),
                    Objective("obj-pd-3", "Install the equipment grounding conductor to the ground bus.", CircuitState.PowerOff, true),
                    Objective("obj-pd-4", "Verify continuity of the grounded conductor to the neutral busbar.", CircuitState.PowerOff, true),
                    Objective("obj-pd-5", "Energise and confirm the circuit is live, safe, and PEC-compliant.", CircuitState.LiveSafe, true)
                },
                RequiredPpe = new List<ChecklistItemInfo>
                {
                    Item("ppe-gloves", "Insulated Gloves (Class 0)"),
                    Item("ppe-faceshield", "Arc-Flash Face Shield"),
                    Item("ppe-coveralls", "Flame-Resistant Coveralls"),
                    Item("ppe-footwear", "Insulated Footwear")
                },
                RequiredTools = new List<ChecklistItemInfo>
                {
                    Item("tool-torque", "Torque Screwdriver"),
                    Item("tool-multimeter", "Digital Multimeter"),
                    Item("tool-clamp", "Clamp Meter"),
                    Item("tool-lockout", "Lockout/Tagout Kit")
                }
            });

            AddModule(new ModuleInfo
            {
                ModuleId = "mod-protective-devices",
                Title = "Protective Devices",
                CompetencyUnit = "Core Competency, Install Electrical Protective Devices",
                CompetencyCode = "ELC741302",
                BossId = "boss-archibald-the-arc",
                BossDisplayName = "Archibald the Arc",
                BossFaultTheme = "Arc flash",
                MissionIds = new List<string> { "msn-protective-devices-01" }
            });

            Debug.Log($"[MockMissionDataProvider] Built catalog: {modules.Count} module(s), {missions.Count} mission(s).");
        }

        private void Add(MissionInfo mission)
        {
            missions.Add(mission);
            missionsById[mission.MissionId] = mission;
        }

        private void AddModule(ModuleInfo module)
        {
            modules.Add(module);
            modulesById[module.ModuleId] = module;
        }

        private static ObjectiveInfo Objective(string id, string description, CircuitState requiredState, bool requirePec)
        {
            return new ObjectiveInfo
            {
                Id = id,
                Description = description,
                RequiredState = requiredState,
                RequirePecCompliance = requirePec
            };
        }

        private static ChecklistItemInfo Item(string id, string displayName)
        {
            return new ChecklistItemInfo { Id = id, DisplayName = displayName, Icon = null };
        }
    }
}
