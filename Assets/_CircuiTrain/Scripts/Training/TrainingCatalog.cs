using System;
using UnityEngine;

namespace CircuiTrain.Training
{
    [Serializable] public sealed class TrainingMissionDefinition
    {
        public string id, title, briefing, moduleId, moduleTitle, competency, nextMission;
        public string bossId, bossName;
        public string[] objectives=Array.Empty<string>();
        public bool implemented, scored;
    }
    [CreateAssetMenu(menuName="CircuiTrain/Training Catalog")]
    public sealed class TrainingCatalog : ScriptableObject
    {
        public string designVersion="GDD-0.10";
        public TrainingMissionDefinition[] missions=Array.Empty<TrainingMissionDefinition>();
        [Tooltip("Hash of a development-only instructor setup code. Not a server credential.")]
        public string instructorSetupCodeHash;

        // Retain the map's authored module IDs. Location 1 teaches the tools first, so it has four
        // missions; every later location has an introduction, a solo job and its boss.
        public static TrainingMissionDefinition[] CreateReducedCampaign()
        {
            var prefixes=new[]{"HUB","RES","SCH","FAC","PWR"};
            var moduleIds=new[]{"HUB-TOOLS","RES-TERM","SCH-ROUGH","FAC-LIGHT","PWR-PROT"};
            var titles=new[]{"Tools and symbols","Wire termination","Conduit and grounding","Lighting circuits","Protective devices"};
            var units=new[]{"ELC311205 / ELC311202","ELC311206","ELC741301","ELC741303","ELC741302"};
            var bosses=new[]{"Madame Short","Revvy","The Floater","Lord Overload","Archibald the Arc"};
            var bossIds=new[]{"madame-short","revvy","the-floater","lord-overload","archibald-the-arc"};
            var parts=new TrainingMissionDefinition[16];
            TrainingMissionDefinition Hub(string id,string title,string next,bool scored,string briefing,params string[] objectives) => new TrainingMissionDefinition {
                id=id,title=title,moduleId=moduleIds[0],moduleTitle="Ohmar's workshop",competency=units[0],nextMission=next,implemented=true,scored=scored,
                briefing=briefing,objectives=objectives };
            parts[0]=Hub("HUB-BASICS-01","Tool basics","HUB-CONNECT-01",false,
                "Ohmar shows you each tool on the trainer board. Watch him use it, then try it yourself on your end.",
                "Strip a wire end about 2 cm","Hook it clockwise around the screw","Tighten the screw","Test the circuit with the meter");
            parts[1]=Hub("HUB-CONNECT-01","First connection","HUB-MADAME-01",false,
                "Meet the 230 V trainer board. Learn its symbols, wire the lamp with Ohmar, and see what one bad connection does.",
                "Find the four symbols on the board","Wire, test and light the lamp","Watch the short circuit","Fix the bad connection");
            parts[2]=Hub("HUB-MADAME-01","Madame Short","HUB-MADAME-02",true,
                "Madame Short got to the trainer board. Make it safe, fix the wiring and light the lamp. You're on your own now.",
                "Make the board safe","Fix the wiring","Light the lamp");
            parts[2].bossId=bossIds[0]; parts[2].bossName=bosses[0];
            parts[3]=Hub("HUB-MADAME-02","Madame Short's revenge","RES-INTRO-01",true,
                "She's back, and she hid more than one fault. Every mistake costs you. Make it safe, fix everything and light the lamp.",
                "Make the board safe","Fix every bad connection","Light the lamp");
            parts[3].bossId=bossIds[0]; parts[3].bossName=bosses[0];
            // Location 2, Aling Kuryenta's house: the outlet, step by step from the trainer board to the wall.
            TrainingMissionDefinition House(string id,string title,string next,bool scored,bool implemented,string briefing,params string[] objectives) => new TrainingMissionDefinition {
                id=id,title=title,moduleId=moduleIds[1],moduleTitle=titles[1],competency=units[1],nextMission=next,implemented=implemented,scored=scored,
                briefing=briefing,objectives=objectives };
            parts[4]=House("RES-INTRO-01","Outlet basics","RES-SOLO-01",false,true,
                "In Aling Kuryenta's sala, take an old outlet out of its box on a trainer board, rewire it step by step and check it live.",
                "Make it safe and take the outlet out","Watch the ground go on","Wire, fit and check the outlet","See reversed polarity on the meter");
            parts[5]=House("RES-SOLO-01","The sala outlet","RES-BOSS-01",true,true,
                "The sala outlet sparks: its old copper is burnt. Take it out of the wall, redo every connection and put it back yourself. Every mistake costs HP.",
                "Make it safe","Wire every screw right","Fit and check the outlet");
            parts[6]=House("RES-BOSS-01",bosses[1],"SCH-INTRO-01",true,true,
                "Revvy reverses things. Find every fault in the house's outlets, fix it and check every outlet.",
                "Make it safe","Fix every outlet","Check every outlet live");
            parts[6].bossId=bossIds[1]; parts[6].bossName=bosses[1];
            // Location 3, the school's computer lab: bonding the metal along an EMT conduit run.
            TrainingMissionDefinition School(string id,string title,string next,bool scored,string briefing,params string[] objectives) => new TrainingMissionDefinition {
                id=id,title=title,moduleId=moduleIds[2],moduleTitle=titles[2],competency=units[2],nextMission=next,implemented=true,scored=scored,
                briefing=briefing,objectives=objectives };
            parts[7]=School("SCH-INTRO-01","Bonding the lab box","SCH-SOLO-01",false,
                "In the school's computer lab a metal box floats: nothing joins it to ground. See how the conduit carries the ground, then bond the box and prove it with the meter.",
                "Make it safe","Watch the bond test","Fasten, land the jumper, fit the outlet","Prove every bond and power the lab");
            parts[8]=School("SCH-SOLO-01","The lab outlet","SCH-BOSS-01",true,
                "The inspector tagged the lab's outlet box: not grounded. Find what floats with the meter, bond it, prove it and power the lab. Every mistake costs HP.",
                "Make it safe","Bond every metal part","Prove every bond and power the lab");
            parts[9]=School("SCH-BOSS-01",bosses[2],"FAC-INTRO-01",true,
                "The Floater hides where metal only looks joined. Trace every break with the meter, restore every bond and prove it.",
                "Make it safe","Trace and restore every bond","Prove it and power the lab");
            parts[9].bossId=bossIds[2]; parts[9].bossName=bosses[2];
            // Location 4, the factory's maintenance bay: a lighting branch, lockout/tagout and the clamp meter.
            TrainingMissionDefinition Factory(string id,string title,string next,bool scored,string briefing,params string[] objectives) => new TrainingMissionDefinition {
                id=id,title=title,moduleId=moduleIds[3],moduleTitle=titles[3],competency=units[3],nextMission=next,implemented=true,scored=scored,
                briefing=briefing,objectives=objectives };
            parts[10]=Factory("FAC-INTRO-01","The new light","FAC-SOLO-01",false,
                "In the factory's maintenance bay a new LED light hangs unwired over the machine table. Watch the clamp meter read the row, then lock out the circuit and wire the light into it.",
                "Watch the clamp read the row","Switch off, lock and tag, prove it dead","Wire, test, close and power the light","Prove it with the clamp");
            parts[11]=Factory("FAC-SOLO-01","The flickering row","FAC-BOSS-01",true,
                "Two lights over the machine table misbehave: one flickers, one never lit. Lock out, find what is wrong in each, fix it and prove it. Every mistake costs HP.",
                "Lock out and prove it dead","Fix both lights","Power up and prove it with the clamp");
            parts[12]=Factory("FAC-BOSS-01",bosses[3],"PWR-INTRO-01",true,
                "Lord Overload loads circuits past what they can carry. Find the overload with the clamp, give the machines their own circuit, fix what else he left and prove it.",
                "Find the overload with the clamp","Move the machines to circuit 9","Fix light B and prove the row");
            parts[12].bossId=bossIds[3]; parts[12].bossName=bosses[3];
            // Location 5, the power plant's distribution room: a panel's breakers sized to their wire, the bond and the clamp.
            TrainingMissionDefinition Power(string id,string title,string next,bool scored,string briefing,params string[] objectives) => new TrainingMissionDefinition {
                id=id,title=title,moduleId=moduleIds[4],moduleTitle=titles[4],competency=units[4],nextMission=next,implemented=true,scored=scored,
                briefing=briefing,objectives=objectives };
            parts[13]=Power("PWR-INTRO-01","The new circuit","PWR-SOLO-01",false,
                "In the power plant's distribution room, a new exhaust fan waits for its circuit in panel DP-1. Watch the clamp read a circuit at its breaker, then lock out the main, open the panel, fit the right breaker and wire the fan to it.",
                "Watch the clamp read a circuit at its breaker","Main off, lock and tag, prove the panel dead","Fit the 20 A breaker and wire the fan","Test, close, power and prove it with the clamp");
            parts[14]=Power("PWR-SOLO-01","The breaker that never trips","PWR-BOSS-01",true,
                "Outlet C's circuit runs hot and its breaker never trips. Lock out the main, open the panel, find what is wrong, fix it and prove it. Every mistake costs HP.",
                "Lock out and prove the panel dead","Fix circuit 3's breaker and wires","Power up and prove it with the clamp");
            parts[15]=Power("PWR-BOSS-01",bosses[4],null,true,
                "Archibald the Arc has hidden every trick you have beaten inside one panel. Never work inside it live: one arc and it is over. Find each fault, fix it and prove the panel.",
                "Find the overload with the clamp","Lock out before you open the panel","Fix every trick and prove both circuits");
            parts[15].bossId=bossIds[4]; parts[15].bossName=bosses[4];
            return parts;
        }
    }
}
