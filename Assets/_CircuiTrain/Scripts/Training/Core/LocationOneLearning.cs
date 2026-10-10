using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CircuiTrain.Training
{
    public sealed partial class TrainingRepository
    {
        readonly Dictionary<string,LocationOneState> locationIntroductions=new Dictionary<string,LocationOneState>();
        readonly Dictionary<string,LocationOneState> locationRefreshers=new Dictionary<string,LocationOneState>();
        public LocationOneState LocationIntroduction(string learnerId)
        {
            RequiredProfile(learnerId);
            if(!locationIntroductions.TryGetValue(learnerId,out var state)) locationIntroductions[learnerId]=state=ReplayLocationLearning(LearningHistory(learnerId),false);
            return state.Copy();
        }
        public bool LocationIntroductionComplete(string learnerId) => LocationIntroduction(learnerId).Complete;
        public LocationOneState LocationRefresher(string learnerId)
        {
            RequiredProfile(learnerId);
            if(!locationRefreshers.TryGetValue(learnerId,out var state)) locationRefreshers[learnerId]=state=ReplayLocationLearning(LearningHistory(learnerId),true);
            return state.Copy();
        }
        public void StartLocationIntroduction(string learnerId)
        {
            var p=RequiredProfile(learnerId); var state=LocationIntroduction(learnerId);
            if(Active(learnerId)!=null) throw new InvalidOperationException("Finish the active attempt first.");
            RequireManualLocationTools(learnerId);
            if(state.Started) return;
            db.RunInTransaction(()=>AppendLocationLearning(p,"location-intro-started",false));
            state.Started=true; locationIntroductions[learnerId]=state;
        }
        public void StartLocationRefresher(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            if(Active(learnerId)!=null || !LocationIntroductionComplete(learnerId)) throw new InvalidOperationException("Finish the introduction and active attempt first.");
            var state=LocationRefresher(learnerId); if(state.Started && !state.Complete) return;
            db.RunInTransaction(()=>AppendLocationLearning(p,"location-refresher-started",true));
            locationRefreshers[learnerId]=new LocationOneState(true) {Started=true};
        }
        public bool PracticeLocation(string learnerId,TrainingAction action,string target,string value,bool refresher=false)
        {
            var p=RequiredProfile(learnerId);
            if(Active(learnerId)!=null || !CurrentToolTeaching(learnerId).ManualPrepared || !LocationOneAssessment.Valid(action,target,value)) return false;
            var state=refresher ? LocationRefresher(learnerId):LocationIntroduction(learnerId);
            if(!state.Started || state.Complete) return false;
            bool accepted=state.Apply(action,target,value);
            db.RunInTransaction(()=> {
                AppendLocationLearning(p,refresher ? "location-refresher-action":"location-intro-action",refresher,accepted ? "correct":"retry",action,target,value);
                if(state.Complete) {
                    AppendLocationLearning(p,refresher ? "location-refresher-completed":"location-intro-completed",refresher);
                    if(refresher) {
                        db.Execute("INSERT OR REPLACE INTO RefresherGrants VALUES(?,?)",RefresherKey(learnerId,LocationOneAssessment.BossMissionId),DateTime.UtcNow.ToString("O"));
                        AppendLocationLearning(p,"retry-granted",true);
                    }
                }
            });
            if(refresher) locationRefreshers[learnerId]=state; else locationIntroductions[learnerId]=state;
            return accepted;
        }
        void AppendLocationLearning(LocalProfile p,string kind,bool refresher,string outcome="",TrainingAction action=default,string target=null,string value=null)
            => AppendLearning(p,kind,outcome:outcome,action:action,actionTarget:target,actionValue:value,
                missionId:refresher ? LocationOneAssessment.BossMissionId:LocationOneAssessment.IntroMissionId,
                contentVersion:refresher ? LocationOneAssessment.Version:LocationOneAssessment.IntroVersion);
        static void ValidateLocationLearning(LearningRecord r)
        {
            bool boss=r.missionId==LocationOneAssessment.BossMissionId;
            if((r.missionId!=LocationOneAssessment.IntroMissionId && !boss) || r.contentVersion!=(boss ? LocationOneAssessment.Version:LocationOneAssessment.IntroVersion)
                || !string.IsNullOrEmpty(r.target)) throw new InvalidDataException("Invalid location-one lesson version.");
            var prefix=boss ? "location-refresher-":"location-intro-";
            if(r.kind==prefix+"action") {
                if(!string.IsNullOrEmpty(r.attemptId) || (r.outcome!="correct" && r.outcome!="retry") || !LocationOneAssessment.Valid(r.action,r.actionTarget,r.actionValue)
                    || boss && (r.action==TrainingAction.LocationSymbolShow || r.action==TrainingAction.LocationSymbolMatch || r.action==TrainingAction.LocationBridgeDemo))
                    throw new InvalidDataException("Invalid location-one practice input.");
            } else {
                bool parent=boss && (r.kind=="retry-consumed" || r.kind=="refresher-required");
                if((r.kind!=prefix+"started" && r.kind!=prefix+"completed" && !(boss && r.kind=="retry-granted") && !parent)
                    || r.action!=default || !string.IsNullOrEmpty(r.outcome) || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue)
                    || (parent ? !Id(r.attemptId):!string.IsNullOrEmpty(r.attemptId))) throw new InvalidDataException("Invalid location-one milestone.");
            }
        }
        static LocationOneState ReplayLocationLearning(IEnumerable<LearningRecord> records,bool refresher)
        {
            var state=new LocationOneState(refresher); bool completed=false,granted=false;
            string mission=refresher ? LocationOneAssessment.BossMissionId:LocationOneAssessment.IntroMissionId;
            string prefix=refresher ? "location-refresher-":"location-intro-";
            foreach(var r in records.Where(r=>r.missionId==mission && r.contentVersion==(refresher ? LocationOneAssessment.Version:LocationOneAssessment.IntroVersion)).OrderBy(r=>r.sequence)) {
                ValidateLocationLearning(r);
                if(r.kind==prefix+"started") {
                    if(state.Started && (!refresher || !completed)) throw new InvalidDataException("Incomplete location practice was replaced.");
                    state=new LocationOneState(refresher) {Started=true}; completed=false; granted=false;
                } else if(r.kind==prefix+"action") {
                    if(!state.Started || state.Complete || r.outcome!=(state.Apply(r.action,r.actionTarget,r.actionValue) ? "correct":"retry"))
                        throw new InvalidDataException("Location practice does not match its observed controls.");
                } else if(r.kind==prefix+"completed") {
                    if(!state.Complete || completed) throw new InvalidDataException("Location completion requires symbols, bridge correction and a working checked lamp.");
                    completed=true;
                } else if(r.kind=="retry-granted") {
                    if(!completed || granted) throw new InvalidDataException("Retry permission requires completed physical practice.");
                    granted=true;
                }
            }
            if(state.Complete && !completed) throw new InvalidDataException("Location practice lacks its completion observation.");
            return state;
        }
    }
}
