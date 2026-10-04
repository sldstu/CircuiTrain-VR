using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CircuiTrain.Graph;
using CircuiTrain.Missions;
using CircuiTrain.UI.Data;
using UnityEngine;

namespace CircuiTrain.Training
{
    [DefaultExecutionOrder(-200)]
    public sealed class ProductionTrainingProvider : MonoBehaviour, IMissionDataProvider, IPlayerProgressProvider, ISessionStateProvider, IDailyDrillProvider, ITrainingWorkflowProvider
    {
        [SerializeField] TrainingCatalog catalog;
        TrainingRepository repository;
        HubTrainingSession training;
        MissionInfo[] missions;
        ModuleInfo[] modules;
        readonly ToolSlotInfo[] tools=Enumerable.Range(0,4).Select(i=>new ToolSlotInfo {ToolId=HubToolsAssessment.ToolIds[i],DisplayName=HubToolsAssessment.ToolNames[i],IsAvailable=true}).ToArray();
        public IHubTrainingSession Training => training;
        public string StartupError { get; private set; }
        public LocalAccount Account { get; private set; }
        public bool HasAccounts=>repository.HasAccounts;
        public bool AccountExists(string identity)=>repository.AccountExists(identity);
        public LocalAccount RegisterAccount(string first,string last,string username,string email,string password)=>repository.RegisterAccount(first,last,username,email,password);
        public bool LoginAccount(string identity,string password)
        {
            var account=repository.LoginAccount(identity,password);
            if(account==null) return false;
            training.SelectProfile(account.learnerId); repository.LogoutInstructor(); Account=account;
            return true;
        }
        void Awake()
        {
            try {
                if(catalog==null) throw new InvalidOperationException("Training catalog is not assigned.");
                repository=new TrainingRepository(Path.Combine(Application.persistentDataPath,"InternalDevelopment","circuitrain-v1.sqlite3"));
                training=new HubTrainingSession(repository);
                missions=catalog.missions.Select(m=>new MissionInfo {MissionId=m.id,Title=m.title,BriefingText=m.briefing,CompetencyUnit=m.competency,DifficultyStars=1,
                    Objectives=(m.id==LampAssemblyAssessment.MissionId ? LampAssemblyAssessment.Descriptions[0]:HubToolsAssessment.Jobs).Select((description,i)=>new ObjectiveInfo {Id=m.id+"-T"+(i+1),Description=description,RequiredState=CircuitState.PowerOff}).ToArray(),
                    RequiredTools=tools.Select(t=>new ChecklistItemInfo {Id=t.ToolId,DisplayName=t.DisplayName}).ToArray(),
                    RequiredPpe=Array.Empty<ChecklistItemInfo>()}).ToArray();
                modules=catalog.missions.GroupBy(m=>m.moduleId).Select(g=>new ModuleInfo {ModuleId=g.Key,Title=g.First().moduleTitle,CompetencyUnit=g.First().competency,MissionIds=g.Select(m=>m.id).ToArray()}).ToArray();
                training.Finished+=OnFinished;
                training.Changed+=ProgressChanged;
            } catch(Exception ex) { StartupError="Training storage could not start. No progress was reset. "+ex.Message; Debug.LogException(ex); }
        }
        void Update() { training?.Tick(Time.unscaledDeltaTime); }
        void OnApplicationPause(bool paused) { if(paused && training?.Stage==TrainingStage.Assessment) training.SetPaused(true); }
        void OnApplicationFocus(bool focused) { if(!focused && training?.Stage==TrainingStage.Assessment) training.SetPaused(true); }
        void OnDestroy()
        {
            if(training!=null) { training.Finished-=OnFinished; training.Changed-=ProgressChanged; training.SaveCheckpoint(); }
            repository?.Dispose();
        }
        void ProgressChanged() => OnProgressChanged?.Invoke();
        void OnFinished(AttemptRecord a) { OnProgressChanged?.Invoke(); OnSessionEnded?.Invoke(Result); }
        public LocalProfile[] Profiles()=>repository.Profiles();
        public LocalProfile CreateLearner(string alias)=>repository.CreateLearner(alias);
        public AttemptRecord[] History()=>training?.LearnerId==null ? Array.Empty<AttemptRecord>() : repository.History(training.LearnerId);
        public string Export()=>repository.Export(training.LearnerId);
        public void LogReview(string attemptId,string ruleId,string level)=>repository.LogReview(training.LearnerId,attemptId,ruleId,level);
        public bool InstructorConfigured=>repository.InstructorConfigured;
        public bool InstructorUnlocked=>repository.IsInstructorAuthenticated;
        public void SetupInstructor(string code,string pin)=>repository.SetupInstructor(code,catalog.instructorSetupCodeHash,pin);
        public bool LoginInstructor(string pin)=>repository.LoginInstructor(pin);
        public void LogoutInstructor()=>repository.LogoutInstructor();
        public RosterStudent[] Roster()=>repository.Roster();
        public RosterStudent AddStudent(string alias,bool consent)=>repository.AddStudent(alias,consent);
        public AttemptRecord[] StudentHistory(string id)=>repository.StudentHistory(id);
        public ReviewRecord[] StudentReviews(string id)=>repository.StudentReviews(id);
        public LearningRecord[] LearningHistory()=>repository.LearningHistory(Training.LearnerId);
        public LearningRecord[] StudentLearning(string id)=>repository.StudentLearning(id);
        public ImportPreview Preview(string json)=>repository.Preview(json);
        public ImportPreview Import(string json,string studentId)=>repository.Import(json,studentId);

        public IReadOnlyList<MissionInfo> GetAllMissions()=>missions ?? Array.Empty<MissionInfo>();
        public MissionInfo GetMission(string id)=>GetAllMissions().FirstOrDefault(m=>m.MissionId==id);
        public IReadOnlyList<ModuleInfo> GetAllModules()=>modules ?? Array.Empty<ModuleInfo>();
        public ModuleInfo GetModule(string id)=>GetAllModules().FirstOrDefault(m=>m.ModuleId==id);
        static int Stars(AttemptRecord a)=>a.outcome!=AttemptOutcome.Passed ? 0 : a.score>=90 ? 3 : a.score>=80 ? 2 : 1;
        public int TotalXp=>History().Where(a=>a.outcome==AttemptOutcome.Passed).GroupBy(a=>a.missionId).Sum(g=>50+100*g.Max(Stars));
        public int RankLevel=>TotalXp>=1500 ? 3 : TotalXp>=800 ? 2 : TotalXp>=300 ? 1 : 0;
        public string RankTitle=>new[]{"Trainee","Apprentice Electrician","Journeyman","Master Electrician"}[RankLevel];
        public float RankProgress01 { get { var levels=new[]{0,300,800,1500}; return RankLevel==3 ? 1 : (TotalXp-levels[RankLevel])/(float)(levels[RankLevel+1]-levels[RankLevel]); } }
        public int GetStars(string id)=>History().Where(a=>a.missionId==id).Select(Stars).DefaultIfEmpty(0).Max();
        public CompetencyRating? GetRating(string id) { var rows=History().Where(a=>a.missionId==id && a.IsValid).ToArray(); return rows.Length==0 ? (CompetencyRating?)null : rows.Any(a=>a.outcome==AttemptOutcome.Passed) ? CompetencyRating.Competent : CompetencyRating.NotYetCompetent; }
        public MissionLockState GetLockState(string id)=>GetRating(id)==CompetencyRating.Competent ? MissionLockState.Completed : GetUnlockRequirement(id)!=null ? MissionLockState.Locked : MissionLockState.Unlocked;
        public string GetUnlockRequirement(string id)
        {
            var definition=catalog?.missions.FirstOrDefault(m=>m.id==id);
            if(definition==null || !definition.implemented) return "This mission is not implemented in this development slice yet.";
            if(training?.Learner==null) return "Select a learner profile.";
            if(id==ToolSafetyAssessment.MissionId && !History().Any(a=>a.missionId==HubToolsAssessment.MissionId && a.IsValid && a.outcome==AttemptOutcome.Passed)) return "Pass Tool Identification and Selection first.";
            // Unlocking a preparation route is not permission to start scoring. The durable
            // session enforces orientation, teaching and any refresher when Ready is confirmed.
            return null;
        }
        // Results are already committed before notification. UI callbacks cannot mint rewards.
        public void RecordResult(MissionResultInfo ignored)=>OnProgressChanged?.Invoke();
        public event Action OnProgressChanged;
        public MissionRunState RunState=>training?.Stage==TrainingStage.Assessment ? MissionRunState.InProgress : training?.Result==null ? MissionRunState.NotStarted : training.Result.outcome==AttemptOutcome.Passed ? MissionRunState.Passed : training.Result.IsValid ? MissionRunState.Failed : MissionRunState.NotStarted;
        public string ActiveMissionId=>training?.LearnerId==null ? null : training.MissionId;
        public float ElapsedSeconds=>training?.Snapshot?.activeSeconds ?? training?.Result?.activeSeconds ?? 0;
        public float TimeLimitSeconds=>0;
        public CircuitState CircuitState=>CircuitState.PowerOff;
        public int HazardIncidentCount=>training?.Result?.failedGates.Length ?? 0;
        public ViolationInfo ActiveViolation=>null;
        public float ElectricalIntegrity01=>1;
        public float BossHealth01=>0;
        public string BossDisplayName=>null;
        public IReadOnlyList<ObjectiveStatus> Objectives {
            get {
                if(training?.MissionId==ToolSafetyAssessment.MissionId) {
                    if(training.IsLampMission) {
                        var lamp=training.LampState;
                        var done=new[]{lamp.Step>=4,lamp.Step>=5,lamp.Step>=6,lamp.ReadyToPower,lamp.Lit};
                        return GetMission(LampAssemblyAssessment.MissionId)?.Objectives.Select((o,i)=>new ObjectiveStatus {Info=o,IsComplete=done[i],IsCurrent=!done[i]}).ToArray() ?? Array.Empty<ObjectiveStatus>();
                    }
                    var state=training.SafetyState;
                    var completed=new[]{state.decisions.All(x=>x!=""),state.tagged.Skip(1).All(x=>x),state.quarantined.Skip(1).All(x=>x),state.replacements.Skip(1).All(x=>x=="inspected-replacement"),state.eyes && state.hands};
                    return GetMission(ToolSafetyAssessment.MissionId)?.Objectives.Select((o,i)=>new ObjectiveStatus {Info=o,IsComplete=completed[i],IsCurrent=!completed[i]}).ToArray() ?? Array.Empty<ObjectiveStatus>();
                }
                var slots=training?.Assignments() ?? new[]{-1,-1,-1,-1};
                return GetMission(HubToolsAssessment.MissionId)?.Objectives.Select((o,i)=>new ObjectiveStatus {Info=o,IsComplete=slots[i]>=0,IsCurrent=slots[i]<0}).ToArray() ?? Array.Empty<ObjectiveStatus>();
            }
        }
        public int CurrentObjectiveIndex=>Objectives.Count(o=>o.IsComplete);
        public IReadOnlyList<ToolSlotInfo> ToolSlots=>tools;
        public int SelectedToolIndex=>training?.SelectedTool ?? -1;
        public MissionResultInfo Result {
            get { var a=training?.Result; return a==null ? null : new MissionResultInfo {MissionId=a.missionId,Rating=a.outcome==AttemptOutcome.Passed ? CompetencyRating.Competent : CompetencyRating.NotYetCompetent,
                Reason=a.IsValid ? a.outcome+" · "+a.score.ToString("0.#")+" / 100" : "Invalid technical interruption — not scored",StarsEarned=Stars(a),XpEarned=0,FinalIntegrity01=1,ElapsedSeconds=a.activeSeconds,HazardIncidentCount=a.failedGates.Length,ObjectivesCompleted=a.items.Count(x=>x.id.Contains("-T") && x.points==5),ObjectivesTotal=5}; }
        }
        public void BeginSession(string id) { training.SelectMission(id); training.Begin(); }
        public void AbortSession()=>training.Submit(EndReason.Abandoned);
        public void SelectTool(int slot) { if(slot>=0 && slot<4) training.Act(TrainingAction.PickUp,value:HubToolsAssessment.ToolIds[slot]); }
        public IReadOnlyList<DailyDrillInfo> GetTodaysDrills()=>Array.Empty<DailyDrillInfo>();
        public string PeriodLabel=>"Targeted unscored practice";
        // This disconnected fixture emits no electrical transition/violation events.
        public event Action OnCircuitStateChanged { add {} remove {} }
        public event Action<ObjectiveStatus> OnObjectiveCompleted { add {} remove {} }
        public event Action<ViolationInfo> OnViolationRaised { add {} remove {} }
        public event Action OnViolationCleared { add {} remove {} }
        public event Action<MissionResultInfo> OnSessionEnded;
    }
}
