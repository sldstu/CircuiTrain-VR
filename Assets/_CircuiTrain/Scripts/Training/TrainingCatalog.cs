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
            for(int location=2;location<5;location++) {
                int index=1+location*3;
                TrainingMissionDefinition Part(string suffix,string title,string next,bool scored,string briefing) => new TrainingMissionDefinition {
                    id=prefixes[location]+suffix,title=title,moduleId=moduleIds[location],moduleTitle=titles[location],competency=units[location],
                    nextMission=next,implemented=false,scored=scored,briefing=briefing,objectives=Array.Empty<string>() };
                parts[index]=Part("-INTRO-01","Introduction · "+titles[location],prefixes[location]+"-SOLO-01",false,"This location's introduction is coming soon.");
                parts[index+1]=Part("-SOLO-01","Solo job · "+titles[location],prefixes[location]+"-BOSS-01",true,"This location's solo job is coming soon.");
                parts[index+2]=Part("-BOSS-01",bosses[location],location<4 ? prefixes[location+1]+"-INTRO-01":null,true,"This location's boss mission is coming soon.");
                parts[index+2].bossId=bossIds[location]; parts[index+2].bossName=bosses[location];
            }
            return parts;
        }
    }
}
