using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>Unscored, append-only preparation evidence. Legacy UTC is observation time, not completion time.</summary>
    [Serializable] public sealed class LearningRecord
    {
        public string id, learnerId, transferId, installationId, missionId, contentVersion, utc;
        public string kind, target, outcome, attemptId;
        public TrainingAction action;
        public string actionTarget, actionValue;
        public int sequence;
    }

    /// <summary>Replayable physical practice. Choices and legacy completion flags cannot advance it.</summary>
    public sealed class PracticalRefresherProgress
    {
        public string ContentVersion = HubToolsAssessment.Version;
        public int[] Tools = Array.Empty<int>();
        public int Index, Step;
        public readonly int[] Assignments = {-1,-1,-1,-1};
        public bool Started => Tools.Length>0;
        public bool Complete => Started && Step==8;
        public int Tool => Tools.Length==0 ? 0:Tools[Math.Min(Index,Tools.Length-1)];
        public string Key => Step<5 ? HubToolsAssessment.ToolIds[Tool]+":"+Step : "handover:"+Step;
        public bool Matches(TrainingAction action,string target,string value)
        {
            if(!Started || Complete) return false;
            switch(Step) {
                case 0: case 3: return action==TrainingAction.PickUp && target=="" && value==HubToolsAssessment.ToolIds[Tool];
                case 1: case 4: return action==TrainingAction.Place && target==Tool.ToString() && value==HubToolsAssessment.ToolIds[Tool];
                case 2: return action==TrainingAction.ReturnTool && target==Tool.ToString() && value=="";
                case 5: return action==HubToolsAssessment.UnknownStateAction(ContentVersion) && target=="unknown-fixture" && value=="";
                case 6: return action==TrainingAction.ReviewTray && target=="" && value=="";
                case 7: return action==TrainingAction.ReportUnknownState && target=="ohmar" && value=="";
                default: return false;
            }
        }
        public void Advance()
        {
            if(Step==1 || Step==4) Assignments[Tool]=Tool;
            if(Step==2) Assignments[Tool]=-1;
            if(Step==4 && ++Index<Tools.Length) Step=0;
            else Step++;
        }
    }

    public sealed partial class TrainingRepository
    {
        void InitializeLearningStorage() => db.Execute("CREATE TABLE IF NOT EXISTS LearningEvidence (Id TEXT PRIMARY KEY, LearnerId TEXT NOT NULL, TransferId TEXT NOT NULL, Source TEXT NOT NULL, Seq INTEGER NOT NULL, Json TEXT NOT NULL, UNIQUE(LearnerId,Source,Seq))");

        void ObserveLegacyPreparation()
        {
            // Earlier builds recorded flags but no completion time/content version. Do not invent them.
            foreach(var p in Profiles()) {
                if(p.orientationComplete) AppendLearning(p,"legacy-orientation");
                if(p.teachingComplete) AppendLearning(p,"legacy-teaching");
                if(db.ExecuteScalar<int>("SELECT COUNT(*) FROM RefresherGrants WHERE Id=?",p.id)>0) AppendLearning(p,"legacy-retry-permission");
                else if(HistorySummary.NeedsRefresher(Records("SELECT Id,Json FROM Attempts WHERE LearnerId=? AND Source=? ORDER BY Seq",p.id,Setting("installation")))) AppendLearning(p,"legacy-refresher-required");
            }
        }
        void AppendLearning(LocalProfile p,string kind,string target="",string outcome="",string attemptId="", TrainingAction action=default, string actionTarget=null, string actionValue=null,string missionId=HubToolsAssessment.MissionId,string contentVersion=null)
        {
            var source=InstallationId ?? Setting("installation");
            var record=new LearningRecord {
                id=Guid.NewGuid().ToString("N"),learnerId=p.id,transferId=p.transferId,installationId=source,
                missionId=missionId,contentVersion=contentVersion ?? (missionId==ToolSafetyAssessment.MissionId ? ToolSafetyAssessment.Version : kind.StartsWith("practical-refresher-",StringComparison.Ordinal) ? HubToolsAssessment.Version : kind.StartsWith("hands-on-",StringComparison.Ordinal) ? ToolUsePractice.Version : kind.StartsWith("workshop-",StringComparison.Ordinal) ? WorkshopRehearsal.Version : kind.StartsWith("legacy-",StringComparison.Ordinal) ? "legacy-unknown" : "hub-tools-01.1"),
                utc=DateTime.UtcNow.ToString("O"),kind=kind,target=target,outcome=outcome,attemptId=attemptId,
                action=action,actionTarget=actionTarget,actionValue=actionValue,
                sequence=db.ExecuteScalar<int>("SELECT COALESCE(MAX(Seq),0)+1 FROM LearningEvidence WHERE LearnerId=? AND Source=?",p.id,source)
            };
            ValidateLearning(record,new TransferPayload { learnerId=p.id,transferId=p.transferId,sourceInstallationId=source });
            InsertLearning(JsonUtility.ToJson(record));
        }
        void InsertLearning(string json)
        {
            var r=JsonUtility.FromJson<LearningRecord>(json);
            db.Execute("INSERT INTO LearningEvidence VALUES(?,?,?,?,?,?)",r.id,r.learnerId,r.transferId,r.installationId,r.sequence,json);
        }
        public void LogDemonstration(string learnerId) => LogHandsOnDemonstration(learnerId);
        public void PracticeTeaching(string learnerId,bool success)
        {
            var progress=CurrentToolTeaching(learnerId);
            if(progress.Complete) throw new InvalidOperationException("No teaching lesson is active.");
            SelectPracticeTool(learnerId,success ? progress.Lesson : (progress.Lesson+1)%4);
        }
        public void LogRefresherStarted(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            db.RunInTransaction(()=>AppendLearning(p,"refresher-started"));
        }
        public PracticalRefresherProgress PracticalRefresher(string learnerId) => ReplayPracticalRefresher(LearningHistory(learnerId));
        public void StartPracticalRefresher(string learnerId)
        {
            var p=RequiredProfile(learnerId);
            if(Active(learnerId)!=null || !HasCurrentToolTeaching(learnerId)) throw new InvalidOperationException("Finish preparation and the active attempt first.");
            var state=PracticalRefresher(learnerId);
            if(state.Started && !state.Complete) return;
            var last=History(learnerId).LastOrDefault(r=>r.IsValid && r.missionId==HubToolsAssessment.MissionId);
            var tools=last==null ? new[]{0,1,2,3}:Enumerable.Range(0,4).Where(i=>last.items.Any(x=>x.id.EndsWith("-A"+(i+1)) && x.points<5)).ToArray();
            if(tools.Length==0) tools=new[]{0};
            db.RunInTransaction(()=>AppendLearning(p,"practical-refresher-started",string.Join(",",tools.Select(i=>HubToolsAssessment.ToolIds[i]))));
        }
        public bool PracticeRefresher(string learnerId,TrainingAction action,string target="",string value="")
        {
            var p=RequiredProfile(learnerId);
            if(Active(learnerId)!=null) return false;
            var state=PracticalRefresher(learnerId);
            if(!state.Started || state.Complete) return false;
            if(!WorkshopRehearsal.ValidAction(action,target,value,false,state.ContentVersion==HubToolsAssessment.Version)) return false;
            bool correct=state.Matches(action,target,value);
            db.RunInTransaction(()=> {
                AppendLearning(p,"practical-refresher-action",state.Key,correct ? "correct":"retry",action:action,actionTarget:target,actionValue:value,contentVersion:state.ContentVersion);
                if(correct && state.Step==7) {
                    AppendLearning(p,"practical-refresher-completed",contentVersion:state.ContentVersion);
                    db.Execute("INSERT OR REPLACE INTO RefresherGrants VALUES(?,?)",RefresherKey(learnerId,HubToolsAssessment.MissionId),DateTime.UtcNow.ToString("O"));
                    AppendLearning(p,"retry-granted");
                }
            });
            return correct;
        }
        static int[] RefresherTargets(string target)
        {
            if(string.IsNullOrEmpty(target)) throw new InvalidDataException("Missing practical refresher tools.");
            var result=target.Split(',').Select(t=>Array.IndexOf(HubToolsAssessment.ToolIds,t)).ToArray();
            if(result.Length>4 || result.Any(t=>t<0) || result.Distinct().Count()!=result.Length) throw new InvalidDataException("Invalid practical refresher tools.");
            return result;
        }
        static void ValidatePracticalRefresher(LearningRecord r)
        {
            if(!HubToolsAssessment.IsPracticalVersion(r.contentVersion) || !string.IsNullOrEmpty(r.attemptId)) throw new InvalidDataException("Unsupported practical refresher.");
            if(r.kind=="practical-refresher-started") {
                RefresherTargets(r.target);
                if(!string.IsNullOrEmpty(r.outcome) || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue)) throw new InvalidDataException("Invalid practical refresher start.");
            } else if(r.kind=="practical-refresher-action") {
                if(string.IsNullOrEmpty(r.target) || (r.outcome!="correct" && r.outcome!="retry") || !WorkshopRehearsal.ValidAction(r.action,r.actionTarget,r.actionValue,false,r.contentVersion==HubToolsAssessment.Version)) throw new InvalidDataException("Invalid practical refresher action.");
            } else if(r.kind!="practical-refresher-completed" || !string.IsNullOrEmpty(r.target) || !string.IsNullOrEmpty(r.outcome) || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue)) throw new InvalidDataException("Invalid practical refresher milestone.");
        }
        static PracticalRefresherProgress ReplayPracticalRefresher(IEnumerable<LearningRecord> records)
        {
            var state=new PracticalRefresherProgress();
            bool completed=false;
            foreach(var r in records.Where(r=>r.kind.StartsWith("practical-refresher-",StringComparison.Ordinal)).OrderBy(r=>r.sequence)) {
                ValidatePracticalRefresher(r);
                if(r.kind=="practical-refresher-started") {
                    if(state.Started && !completed) throw new InvalidDataException("Incomplete practical refresher was replaced.");
                    state=new PracticalRefresherProgress {Tools=RefresherTargets(r.target),ContentVersion=r.contentVersion}; completed=false;
                } else if(r.kind=="practical-refresher-action") {
                    if(!state.Started || state.Complete || r.contentVersion!=state.ContentVersion || r.target!=state.Key || r.outcome!=(state.Matches(r.action,r.actionTarget,r.actionValue) ? "correct":"retry")) throw new InvalidDataException("Practical refresher sequence does not match its observations.");
                    if(r.outcome=="correct") state.Advance();
                } else {
                    if(!state.Complete || completed || r.contentVersion!=state.ContentVersion) throw new InvalidDataException("Practical refresher completion requires the full action sequence.");
                    completed=true;
                }
            }
            return state;
        }
        public int RehearsalStep(string learnerId)
        {
            int step=0;
            string version=RehearsalVersion(learnerId);
            var steps=WorkshopRehearsal.ForVersion(version);
            foreach(var record in LearningHistory(learnerId))
                if(record.contentVersion==version && record.kind=="workshop-action" && record.outcome=="correct"
                    && step<steps.Length && record.target==steps[step].Id) step++;
            return step;
        }
        public string RehearsalVersion(string learnerId) => LearningHistory(learnerId).LastOrDefault(r=>
            (r.kind=="workshop-action" || r.kind=="workshop-completed") &&
            (r.contentVersion==WorkshopRehearsal.Version || r.contentVersion==WorkshopRehearsal.TagVersion))?.contentVersion ?? WorkshopRehearsal.Version;
        public bool PracticeWorkstation(string learnerId, TrainingAction action, string target="", string value="")
        {
            var p=RequiredProfile(learnerId);
            if(!p.orientationComplete || !HasCurrentToolTeaching(learnerId) || Active(learnerId)!=null)
                throw new InvalidOperationException("Complete tool introductions before rehearsing the workstation.");
            string version=RehearsalVersion(learnerId);
            if(!WorkshopRehearsal.ValidAction(action,target,value,false,version==WorkshopRehearsal.Version)) return false;
            int index=RehearsalStep(learnerId);
            var steps=WorkshopRehearsal.ForVersion(version);
            if(index>=steps.Length) return false;
            var step=steps[index];
            bool correct=step.Matches(action,target,value);
            db.RunInTransaction(()=> {
                AppendLearning(p,"workshop-action",step.Id,correct ? "correct" : "retry",action:action,actionTarget:target,actionValue:value,contentVersion:version);
                if(correct && index==steps.Length-1) AppendLearning(p,"workshop-completed",contentVersion:version);
            });
            return correct;
        }
        JsonRow[] LocalLearningRows(string learnerId) => db.Query<JsonRow>("SELECT Id,Json FROM LearningEvidence WHERE LearnerId=? AND Source=? ORDER BY Seq",learnerId,InstallationId).ToArray();
        public LearningRecord[] LearningHistory(string learnerId)
        {
            RequiredProfile(learnerId);
            return LocalLearningRows(learnerId).Select(r=>JsonUtility.FromJson<LearningRecord>(r.Json)).ToArray();
        }
        public LearningRecord[] StudentLearning(string studentId)
        {
            var student=Roster().SingleOrDefault(s=>s.id==studentId) ?? throw new ArgumentException("Unknown roster student.");
            return db.Query<JsonRow>("SELECT Id,Json FROM LearningEvidence WHERE TransferId=? ORDER BY Source,Seq",student.transferId ?? "")
                .Select(r=>JsonUtility.FromJson<LearningRecord>(r.Json)).ToArray();
        }
        static void ValidateLearning(LearningRecord r,TransferPayload p)
        {
            if(r==null || !Id(r.id) || r.learnerId!=p.learnerId || r.transferId!=p.transferId || r.installationId!=p.sourceInstallationId
                || (r.missionId!=HubToolsAssessment.MissionId && r.missionId!=ToolSafetyAssessment.MissionId && r.missionId!=LocationOneAssessment.IntroMissionId && r.missionId!=LocationOneAssessment.BossMissionId && r.missionId!=ShortCircuitAssessment.MissionId && r.missionId!=BoardAssessment.ConnectMissionId && r.missionId!=BoardAssessment.BasicsMissionId && r.missionId!=BoardAssessment.ResIntroMissionId && r.missionId!=BoardAssessment.SchIntroMissionId && r.missionId!=BoardAssessment.FacIntroMissionId && r.missionId!=BoardAssessment.PwrIntroMissionId) || r.sequence<1 || r.kind==null
                || !DateTimeOffset.TryParseExact(r.utc,"O",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out _))
                throw new InvalidDataException("Invalid learning identity, order or time.");
            if(r.missionId==BoardAssessment.ConnectMissionId) { ValidateBoardLearning(r); return; }
            if(r.missionId==BoardAssessment.ResIntroMissionId) { ValidateOutletLearning(r); return; }
            if(r.missionId==BoardAssessment.SchIntroMissionId) { ValidateBondLearning(r); return; }
            if(r.missionId==BoardAssessment.FacIntroMissionId) { ValidateLightLearning(r); return; }
            if(r.missionId==BoardAssessment.PwrIntroMissionId) { ValidatePanelLearning(r); return; }
            if(r.missionId==BoardAssessment.BasicsMissionId) { if(BasicsBoardRecord(r)) ValidateBasicsBoardLearning(r); else ValidateToolBasicsLearning(r); return; }
            if(r.missionId==ShortCircuitAssessment.MissionId || r.missionId==LocationOneAssessment.IntroMissionId && r.contentVersion==LocationOneAssessment.CurrentIntroVersion) { ValidateCurrentLocationLearning(r); return; }
            if(r.missionId==LocationOneAssessment.IntroMissionId || r.missionId==LocationOneAssessment.BossMissionId) { ValidateLocationLearning(r); return; }
            if(r.missionId==ToolSafetyAssessment.MissionId) {
                if(r.contentVersion==LampAssemblyAssessment.Version) { ValidateLampLearning(r); return; }
                if(r.contentVersion!=ToolSafetyAssessment.Version) throw new InvalidDataException("Unsupported safety lesson version.");
                if(r.kind=="safety-teaching-action" || r.kind=="safety-refresher-action") {
                    var step=ToolSafetyLearning.Steps.SingleOrDefault(s=>s.Id==r.target);
                    if(step==null || !string.IsNullOrEmpty(r.attemptId) || !ToolSafetyAssessment.Valid(r.action,r.actionTarget,r.actionValue)
                        || r.outcome!=(step.Matches(r.action,r.actionTarget,r.actionValue) ? "correct":"retry")) throw new InvalidDataException("Invalid safety practice action.");
                } else {
                    bool safetyParent=r.kind=="retry-consumed" || r.kind=="refresher-required";
                    if((!safetyParent && r.kind!="retry-granted" && r.kind!="safety-teaching-completed" && r.kind!="safety-refresher-completed" && r.kind!="safety-refresher-start")
                        || !string.IsNullOrEmpty(r.target) || !string.IsNullOrEmpty(r.outcome) || (safetyParent ? !Id(r.attemptId):!string.IsNullOrEmpty(r.attemptId))) throw new InvalidDataException("Invalid safety learning milestone.");
                }
                return;
            }
            bool legacy=r.kind.StartsWith("legacy-",StringComparison.Ordinal);
            if(r.kind.StartsWith("practical-refresher-",StringComparison.Ordinal)) { ValidatePracticalRefresher(r); return; }
            if(IsHandsOn(r)) { ValidateHandsOnRecord(r); return; }
            if(r.kind=="workshop-action" || r.kind=="workshop-completed") {
                if(WorkshopRehearsal.ForVersion(r.contentVersion)==null || !string.IsNullOrEmpty(r.attemptId)) throw new InvalidDataException("Unsupported workstation preparation version or reference.");
                if(r.kind=="workshop-completed") {
                    if(!string.IsNullOrEmpty(r.target) || !string.IsNullOrEmpty(r.outcome) || !string.IsNullOrEmpty(r.actionTarget) || !string.IsNullOrEmpty(r.actionValue))
                        throw new InvalidDataException("Invalid workstation completion.");
                } else {
                    var step=WorkshopRehearsal.ForVersion(r.contentVersion).SingleOrDefault(s=>s.Id==r.target);
                    if(step==null || !WorkshopRehearsal.ValidAction(r.action,r.actionTarget,r.actionValue,r.contentVersion==WorkshopRehearsal.LegacyVersion,r.contentVersion==WorkshopRehearsal.Version)
                        || r.outcome!=(step.Matches(r.action,r.actionTarget,r.actionValue) ? "correct" : "retry"))
                        throw new InvalidDataException("Invalid workstation practice evidence.");
                }
                return;
            }
            if(r.contentVersion!=(legacy ? "legacy-unknown" : "hub-tools-01.1")) throw new InvalidDataException("Unsupported learning content version.");
            bool practice=r.kind=="practice" || r.kind=="teaching-practice" || r.kind=="refresher-purpose" || r.kind=="refresher-transfer" || r.kind=="refresher-safety";
            bool tool= r.kind=="teaching-demonstration" || r.kind=="teaching-practice" || r.kind=="refresher-purpose" || r.kind=="refresher-transfer";
            bool parent=r.kind=="retry-consumed" || r.kind=="refresher-required";
            bool milestone=parent || r.kind=="orientation-completed" || r.kind=="teaching-completed" || r.kind=="refresher-started" || r.kind=="refresher-completed" || r.kind=="retry-granted"
                || r.kind=="legacy-orientation" || r.kind=="legacy-teaching" || r.kind=="legacy-retry-permission" || r.kind=="legacy-refresher-required";
            if((!practice && !tool && !milestone) || (practice ? r.outcome!="correct" && r.outcome!="retry" : !string.IsNullOrEmpty(r.outcome))
                || (tool && !HubToolsAssessment.ToolIds.Contains(r.target)) || (milestone && !string.IsNullOrEmpty(r.target))
                || (r.kind=="refresher-safety" && r.target!="SAFE.HAZARD") || (r.kind=="practice" && (string.IsNullOrEmpty(r.target) || r.target.Length>128))
                || (parent ? !Id(r.attemptId) : !string.IsNullOrEmpty(r.attemptId)))
                throw new InvalidDataException("Invalid learning activity, outcome or reference.");
        }
        int LearningImportState(LearningRecord r,string row,ImportPreview preview)
        {
            if(!string.IsNullOrEmpty(r.attemptId)) {
                var hash=db.ExecuteScalar<string>("SELECT Hash FROM Attempts WHERE Id=?",r.attemptId);
                if(hash!=null && hash!=preview.attemptHashes[r.attemptId]) return 2;
            }
            var matches=db.Query<JsonRow>("SELECT Id,Json FROM LearningEvidence WHERE Id=? OR (LearnerId=? AND Source=? AND Seq=?)",r.id,r.learnerId,r.installationId,r.sequence);
            return matches.Count==0 ? 0 : matches.Count==1 && matches[0].Json==row ? 1 : 2;
        }
        void PreviewLearning(ImportPreview preview)
        {
            var ids=new HashSet<string>(); var seqs=new HashSet<int>();
            foreach(var row in preview.payload.learning ?? Array.Empty<string>()) {
                LearningRecord r;
                try { r=JsonUtility.FromJson<LearningRecord>(row); }
                catch(ArgumentException ex) { throw new InvalidDataException("Unreadable learning evidence.",ex); }
                ValidateLearning(r,preview.payload);
                if(!ids.Add(r.id) || !seqs.Add(r.sequence)) throw new InvalidDataException("Duplicate learning ID or sequence.");
                if(!string.IsNullOrEmpty(r.attemptId) && (!preview.attempts.TryGetValue(r.attemptId,out var a) || !a.IsValid || a.missionId!=r.missionId
                    || r.contentVersion==LampAssemblyAssessment.Version && a.contentVersion!=LampAssemblyAssessment.Version
                    || r.contentVersion==LocationOneAssessment.Version && a.contentVersion!=LocationOneAssessment.Version
                    || r.contentVersion==ShortCircuitAssessment.Version && a.contentVersion!=ShortCircuitAssessment.Version))
                    throw new InvalidDataException("Learning evidence refers to a missing or incompatible attempt.");
                switch(LearningImportState(r,row,preview)) {
                    case 0: preview.learningAdded++; break;
                    case 1: preview.learningUnchanged++; break;
                    case 2: preview.learningConflicting++; break;
                }
            }
            var learning=(preview.payload.learning ?? Array.Empty<string>()).Select(row=>JsonUtility.FromJson<LearningRecord>(row)).ToArray();
            ReplayToolTeaching(learning);
            ReplayPracticalRefresher(learning);
            ReplayLampRefresher(learning);
            var locationIntroduction=ReplayLocationLearning(learning,false);
            ReplayLocationLearning(learning,true);
            var currentIntroduction=ReplayCurrentLocationLearning(learning);
            ReplayShortRefresher(learning);
            PreviewBoardLearning(preview,learning);
            PreviewResidentialLearning(preview,learning);
            PreviewSchoolLearning(preview,learning);
            PreviewFactoryLearning(preview,learning);
            PreviewPowerLearning(preview,learning);
            var firstLocationAction=learning.Where(r=>r.kind=="location-intro-action").OrderBy(r=>r.sequence).FirstOrDefault();
            if(firstLocationAction!=null && !ReplayToolTeaching(learning.Where(r=>r.sequence<firstLocationAction.sequence)).ManualPrepared)
                throw new InvalidDataException("Location symbols and trainer practice require completed hands-on tool lessons.");
            if(preview.attempts.Values.Any(a=>a.missionId==LocationOneAssessment.BossMissionId)
                && (!locationIntroduction.Complete || !ReplayToolTeaching(learning).ManualPrepared))
                throw new InvalidDataException("Madame Short evidence requires the observed tools and location introduction.");
            var currentStart=learning.SingleOrDefault(r=>r.kind=="current-location-started");
            if(currentStart!=null && !preview.attempts.Values.Any(a=>CompletedFirstLamp(a) && DateTimeOffset.Parse(a.endedUtc)<=DateTimeOffset.Parse(currentStart.utc)))
                throw new InvalidDataException("Tools and circuit basics require the earlier completed workshop lamp.");
            var currentFirstAction=learning.Where(r=>r.kind=="current-location-action").OrderBy(r=>r.sequence).FirstOrDefault();
            if(currentFirstAction!=null && !ReplayToolTeaching(learning.Where(r=>r.sequence<currentFirstAction.sequence)).ManualPrepared)
                throw new InvalidDataException("Circuit symbols and guided assembly require observed manual tool lessons.");
            if(preview.attempts.Values.Any(a=>a.missionId==ShortCircuitAssessment.MissionId)
                && (!currentIntroduction.Complete || !ReplayToolTeaching(learning).ManualPrepared))
                throw new InvalidDataException("The final Madame Short challenge requires the revised observed lessons and fault practice.");
            var currentCompletion=learning.SingleOrDefault(r=>r.kind=="current-location-completed");
            if(currentCompletion!=null && preview.attempts.Values.Any(a=>a.missionId==ShortCircuitAssessment.MissionId && DateTimeOffset.Parse(a.startedUtc)<DateTimeOffset.Parse(currentCompletion.utc)))
                throw new InvalidDataException("Madame Short cannot start before the observed circuit lessons are completed.");
        }
        void ImportLearning(ImportPreview preview)
        {
            foreach(var row in preview.payload.learning ?? Array.Empty<string>()) {
                var r=JsonUtility.FromJson<LearningRecord>(row);
                switch(LearningImportState(r,row,preview)) {
                    case 0: InsertLearning(row); break;
                    case 2: db.Execute("INSERT OR IGNORE INTO Quarantine VALUES(?,?)",preview.payload.exportId+":learning:"+r.id,row); break;
                }
            }
        }
    }
}
