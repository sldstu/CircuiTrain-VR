using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CircuiTrain.Training
{
    public sealed class ShortCircuitLessonProgress
    {
        public LocationOneState Location { get; internal set; } = new LocationOneState();
        public ShortCircuitState Short { get; internal set; } = new ShortCircuitState(true);
        public bool Started { get; internal set; }
        public bool Complete => Started && Location.Complete && Short.Demonstrated && Short.Complete;
        public ShortCircuitLessonProgress Copy() => new ShortCircuitLessonProgress {Location=Location.Copy(),Short=Short.Copy(),Started=Started};
    }

    public sealed partial class TrainingRepository
    {
        readonly Dictionary<string,ShortCircuitLessonProgress> currentLocationLessons=new Dictionary<string,ShortCircuitLessonProgress>();
        readonly Dictionary<string,ShortCircuitState> shortRefreshers=new Dictionary<string,ShortCircuitState>();
        public bool FirstLampComplete(string learnerId) => History(learnerId).Any(CompletedFirstLamp);
        static bool CompletedFirstLamp(AttemptRecord a) => a.IsValid && a.reason==EndReason.Submitted && a.missionId==LocationOneAssessment.FirstMissionId
            && a.contentVersion==LocationOneAssessment.FirstVersion && LocationOneAssessment.State(a.events).Complete;
        public ShortCircuitLessonProgress CurrentLocationIntroduction(string learnerId)
        {
            RequiredProfile(learnerId);
            if(!currentLocationLessons.TryGetValue(learnerId,out var state)) currentLocationLessons[learnerId]=state=ReplayCurrentLocationLearning(LearningHistory(learnerId));
            return state.Copy();
        }
        public bool CurrentLocationIntroductionComplete(string learnerId) => CurrentLocationIntroduction(learnerId).Complete;
        public void StartCurrentLocationIntroduction(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            if(Active(learnerId)!=null || !FirstLampComplete(learnerId)) throw new InvalidOperationException("Finish the workshop lamp before tools and circuit basics.");
            RequireManualLocationTools(learnerId);
            var state=CurrentLocationIntroduction(learnerId); if(state.Started) return;
            db.RunInTransaction(()=>AppendLearning(p,"current-location-started",missionId:LocationOneAssessment.IntroMissionId,contentVersion:LocationOneAssessment.CurrentIntroVersion));
            state.Started=true; currentLocationLessons[learnerId]=state;
        }
        public bool PracticeCurrentLocation(string learnerId,TrainingAction action,string target,string value)
        {
            var p=RequiredProfile(learnerId); var state=CurrentLocationIntroduction(learnerId);
            if(Active(learnerId)!=null || !state.Started || state.Location.Complete || !CurrentToolTeaching(learnerId).ManualPrepared || !LocationOneAssessment.Valid(action,target,value)) return false;
            bool accepted=state.Location.Apply(action,target,value);
            db.RunInTransaction(()=>AppendLearning(p,"current-location-action",outcome:accepted ? "correct":"retry",action:action,actionTarget:target,actionValue:value,
                missionId:LocationOneAssessment.IntroMissionId,contentVersion:LocationOneAssessment.CurrentIntroVersion));
            currentLocationLessons[learnerId]=state; return accepted;
        }
        public bool PracticeShortCircuit(string learnerId,TrainingAction action,string target,string value,bool refresher=false)
        {
            var p=RequiredProfile(learnerId);
            if(Active(learnerId)!=null || !ShortCircuitAssessment.Valid(action,target,value)) return false;
            var lesson=refresher ? null:CurrentLocationIntroduction(learnerId);
            var state=refresher ? ShortCircuitRefresher(learnerId):lesson.Short;
            if(refresher ? !state.Started : !lesson.Started || !lesson.Location.Complete) return false;
            if(state.Complete || !state.Demonstrated && action!=TrainingAction.ShortDemonstration) return false;
            bool accepted=state.Apply(action,target,value);
            db.RunInTransaction(()=> {
                string mission=refresher ? ShortCircuitAssessment.MissionId:LocationOneAssessment.IntroMissionId;
                string version=refresher ? ShortCircuitAssessment.Version:LocationOneAssessment.CurrentIntroVersion;
                AppendLearning(p,refresher ? "current-short-refresher-action":"current-short-action",outcome:accepted ? "correct":"retry",action:action,actionTarget:target,actionValue:value,missionId:mission,contentVersion:version);
                if(state.Complete) {
                    AppendLearning(p,refresher ? "current-short-refresher-completed":"current-location-completed",missionId:mission,contentVersion:version);
                    if(refresher) {
                        db.Execute("INSERT OR REPLACE INTO RefresherGrants VALUES(?,?)",RefresherKey(learnerId,ShortCircuitAssessment.MissionId),DateTime.UtcNow.ToString("O"));
                        AppendLearning(p,"retry-granted",missionId:mission,contentVersion:version);
                    }
                }
            });
            if(refresher) shortRefreshers[learnerId]=state;
            else { lesson.Short=state; currentLocationLessons[learnerId]=lesson; }
            return accepted;
        }
        public ShortCircuitState ShortCircuitRefresher(string learnerId)
        {
            RequiredProfile(learnerId);
            if(!shortRefreshers.TryGetValue(learnerId,out var state)) shortRefreshers[learnerId]=state=ReplayShortRefresher(LearningHistory(learnerId));
            return state.Copy();
        }
        public void StartShortCircuitRefresher(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            if(Active(learnerId)!=null || !CurrentLocationIntroductionComplete(learnerId)) throw new InvalidOperationException("Finish circuit basics and the active attempt first.");
            var state=ShortCircuitRefresher(learnerId); if(state.Started && !state.Complete) return;
            db.RunInTransaction(()=>AppendLearning(p,"current-short-refresher-started",missionId:ShortCircuitAssessment.MissionId,contentVersion:ShortCircuitAssessment.Version));
            shortRefreshers[learnerId]=new ShortCircuitState(true) {Started=true,Demonstrated=true};
        }
        static void ValidateCurrentLocationLearning(LearningRecord r)
        {
            bool refresher=r.missionId==ShortCircuitAssessment.MissionId;
            if(r.missionId!=(refresher ? ShortCircuitAssessment.MissionId:LocationOneAssessment.IntroMissionId)
                || r.contentVersion!=(refresher ? ShortCircuitAssessment.Version:LocationOneAssessment.CurrentIntroVersion) || !string.IsNullOrEmpty(r.target))
                throw new InvalidDataException("Invalid current circuit lesson version.");
            bool action=r.kind=="current-location-action" || r.kind=="current-short-action" || r.kind=="current-short-refresher-action";
            if(action) {
                bool valid=r.kind=="current-location-action" ? !refresher && LocationOneAssessment.Valid(r.action,r.actionTarget,r.actionValue)
                    : ShortCircuitAssessment.Valid(r.action,r.actionTarget,r.actionValue) && (!refresher || r.action!=TrainingAction.ShortDemonstration);
                if(!valid || !string.IsNullOrEmpty(r.attemptId) || r.outcome!="correct" && r.outcome!="retry") throw new InvalidDataException("Invalid current lesson control observation.");
            } else {
                bool parent=refresher && (r.kind=="retry-consumed" || r.kind=="refresher-required");
                bool milestone=refresher ? r.kind=="current-short-refresher-started" || r.kind=="current-short-refresher-completed" || r.kind=="retry-granted" || parent
                    : r.kind=="current-location-started" || r.kind=="current-location-completed";
                if(!milestone || r.action!=default || !string.IsNullOrEmpty(r.outcome) || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue)
                    || (parent ? !Id(r.attemptId):!string.IsNullOrEmpty(r.attemptId))) throw new InvalidDataException("Invalid current circuit lesson milestone.");
            }
        }
        static ShortCircuitLessonProgress ReplayCurrentLocationLearning(IEnumerable<LearningRecord> records)
        {
            var state=new ShortCircuitLessonProgress(); bool completed=false;
            foreach(var r in records.Where(r=>r.missionId==LocationOneAssessment.IntroMissionId && r.contentVersion==LocationOneAssessment.CurrentIntroVersion).OrderBy(r=>r.sequence)) {
                ValidateCurrentLocationLearning(r);
                if(r.kind=="current-location-started") { if(state.Started) throw new InvalidDataException("Current circuit lesson was replaced."); state.Started=true; }
                else if(r.kind=="current-location-action") {
                    if(!state.Started || state.Location.Complete || r.outcome!=(state.Location.Apply(r.action,r.actionTarget,r.actionValue) ? "correct":"retry")) throw new InvalidDataException("Current circuit lesson does not match its controls.");
                } else if(r.kind=="current-short-action") {
                    if(!state.Started || !state.Location.Complete || state.Short.Complete || !state.Short.Demonstrated && r.action!=TrainingAction.ShortDemonstration
                        || r.outcome!=(state.Short.Apply(r.action,r.actionTarget,r.actionValue) ? "correct":"retry")) throw new InvalidDataException("Fault practice does not match observed controls.");
                } else if(r.kind=="current-location-completed") {
                    if(!state.Complete || completed) throw new InvalidDataException("Circuit basics require the complete observed short-circuit practice."); completed=true;
                }
            }
            if(state.Complete && !completed) throw new InvalidDataException("Current circuit lesson lacks a completion observation.");
            return state;
        }
        static ShortCircuitState ReplayShortRefresher(IEnumerable<LearningRecord> records)
        {
            var state=new ShortCircuitState(true); bool completed=false,granted=false;
            foreach(var r in records.Where(r=>r.missionId==ShortCircuitAssessment.MissionId).OrderBy(r=>r.sequence)) {
                ValidateCurrentLocationLearning(r);
                if(r.kind=="current-short-refresher-started") {
                    if(state.Started && !completed) throw new InvalidDataException("Unfinished fault practice was replaced.");
                    state=new ShortCircuitState(true) {Started=true,Demonstrated=true}; completed=false; granted=false;
                } else if(r.kind=="current-short-refresher-action") {
                    if(!state.Started || state.Complete || r.outcome!=(state.Apply(r.action,r.actionTarget,r.actionValue) ? "correct":"retry")) throw new InvalidDataException("Fault refresher does not match its controls.");
                } else if(r.kind=="current-short-refresher-completed") {
                    if(!state.Complete || completed) throw new InvalidDataException("Retry practice requires observed safe restoration."); completed=true;
                } else if(r.kind=="retry-granted") { if(!completed || granted) throw new InvalidDataException("Retry permission requires manual fault practice."); granted=true; }
            }
            if(state.Complete && !completed) throw new InvalidDataException("Fault refresher lacks its completion observation."); return state;
        }
    }
}
