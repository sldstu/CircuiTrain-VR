using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CircuiTrain.Training
{
    public sealed partial class TrainingRepository
    {
        public LampAssemblyState LampRefresher(string learnerId) => ReplayLampRefresher(LearningHistory(learnerId));
        public void StartLampRefresher(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            if(Active(learnerId)!=null || !HasCurrentToolTeaching(learnerId) || !HasPassed(learnerId,HubToolsAssessment.MissionId))
                throw new InvalidOperationException("Finish the active attempt and tool preparation first.");
            var state=LampRefresher(learnerId);
            if(state.Started && !state.Lit) return;
            db.RunInTransaction(()=>AppendLampLearning(p,"lamp-refresher-started"));
        }
        public bool PracticeLamp(string learnerId,TrainingAction action,string target,string value)
        {
            var p=RequiredProfile(learnerId);
            if(Active(learnerId)!=null || !LampAssemblyAssessment.Valid(action,target,value)) return false;
            var state=LampRefresher(learnerId);
            if(!state.Started || state.Lit) return false;
            bool accepted=state.Apply(action,target,value);
            db.RunInTransaction(()=> {
                AppendLampLearning(p,"lamp-refresher-action",accepted ? "correct":"retry",action,target,value);
                if(state.Lit) {
                    AppendLampLearning(p,"lamp-refresher-completed");
                    db.Execute("INSERT OR REPLACE INTO RefresherGrants VALUES(?,?)",RefresherKey(learnerId,LampAssemblyAssessment.MissionId),DateTime.UtcNow.ToString("O"));
                    AppendLampLearning(p,"retry-granted");
                }
            });
            return accepted;
        }
        void AppendLampLearning(LocalProfile p,string kind,string outcome="",TrainingAction action=default,string target=null,string value=null)
            => AppendLearning(p,kind,outcome:outcome,action:action,actionTarget:target,actionValue:value,
                missionId:LampAssemblyAssessment.MissionId,contentVersion:LampAssemblyAssessment.Version);
        static void ValidateLampLearning(LearningRecord r)
        {
            if(r.missionId!=LampAssemblyAssessment.MissionId || r.contentVersion!=LampAssemblyAssessment.Version || !string.IsNullOrEmpty(r.target))
                throw new InvalidDataException("Invalid lamp learning version or target.");
            if(r.kind=="lamp-refresher-action") {
                if(!string.IsNullOrEmpty(r.attemptId) || (r.outcome!="correct" && r.outcome!="retry") || !LampAssemblyAssessment.Valid(r.action,r.actionTarget,r.actionValue))
                    throw new InvalidDataException("Invalid lamp practice action.");
            } else {
                bool parent=r.kind=="retry-consumed" || r.kind=="refresher-required";
                if((!parent && r.kind!="retry-granted" && r.kind!="lamp-refresher-started" && r.kind!="lamp-refresher-completed")
                    || !string.IsNullOrEmpty(r.outcome) || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue)
                    || r.action!=default || (parent ? !Id(r.attemptId):!string.IsNullOrEmpty(r.attemptId)))
                    throw new InvalidDataException("Invalid lamp practice milestone.");
            }
        }
        static LampAssemblyState ReplayLampRefresher(IEnumerable<LearningRecord> records)
        {
            var state=new LampAssemblyState(); bool completed=false, granted=false;
            foreach(var r in records.Where(r=>r.missionId==LampAssemblyAssessment.MissionId && r.contentVersion==LampAssemblyAssessment.Version).OrderBy(r=>r.sequence)) {
                ValidateLampLearning(r);
                if(r.kind=="lamp-refresher-started") {
                    if(state.Started && !completed) throw new InvalidDataException("Incomplete lamp practice was replaced.");
                    state=new LampAssemblyState {Started=true}; completed=false; granted=false;
                } else if(r.kind=="lamp-refresher-action") {
                    if(!state.Started || state.Lit || r.outcome!=(state.Apply(r.action,r.actionTarget,r.actionValue) ? "correct":"retry"))
                        throw new InvalidDataException("Lamp practice input does not match its replay.");
                } else if(r.kind=="lamp-refresher-completed") {
                    if(!state.Lit || completed) throw new InvalidDataException("Lamp practice requires the complete circuit and switch action.");
                    completed=true;
                } else if(r.kind=="retry-granted") {
                    if(!completed || granted) throw new InvalidDataException("Lamp retry permission requires completed circuit practice.");
                    granted=true;
                }
            }
            return state;
        }
    }
}
