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

        // ---------------------------------------------------------------- Supabase
        CloudSync cloud;
        public CloudSync Cloud => cloud;
        /// <summary>Sets the missions the teacher opened for the current learner, as the dashboard's sync would (for checks).</summary>
        public void SetTeacherUnlocks(params string[] missionIds) { if(training?.LearnerId!=null) repository.SetTeacherUnlocks(training.LearnerId,missionIds); }
        public bool CloudAccounts => cloud!=null && !CloudSettings.LocalOnly;
        public bool DeviceAccount(string identity) => repository.AccountExists(identity) && !repository.IsClassAccount(identity);
        (string first,string last,string email)? pendingCloud;
        public bool PasswordChangeRequired => pendingCloud!=null && cloud!=null && cloud.MustChangePassword;
        public async void ChangeCloudPassword(string password,Action<bool,string> done)
        {
            try {
                if(pendingCloud==null) { done(false,"Sign in again first."); return; }
                string error=await cloud.ChangePassword(password);
                if(error!=null) { done(false,error); return; }
                var (first,last,email)=pendingCloud.Value; pendingCloud=null;
                repository.UpsertCloudAccount(first,last,email,password);
                if(!LoginAccount(email,password)) { done(false,"Password saved, but this device could not open your progress."); return; }
                await cloud.Bind(Account.learnerId);
                done(true,"Password saved. Welcome, "+Account.first+".");
            } catch(Exception ex) { Debug.LogException(ex); done(false,"The password was not changed: "+ex.Message); }
        }
        public async void LoginCloud(string email,string password,Action<bool,string> done)
        {
            try {
                var (result,first,last)=await cloud.SignIn(email,password);
                switch(result) {
                    case CloudSignIn.SignedIn when cloud.MustChangePassword:
                        // A temporary password from the teacher: the student chooses their own before anything is opened.
                        pendingCloud=(first,last,email);
                        done(true,"Choose your own password to continue.");
                        return;
                    case CloudSignIn.SignedIn:
                        // The device keeps its own copy of the account, so this student can sign in offline next time.
                        repository.UpsertCloudAccount(first,last,email,password);
                        if(!LoginAccount(email,password)) { done(false,"Signed in, but this device could not open your progress."); return; }
                        await cloud.Bind(Account.learnerId);
                        done(true,"Access granted. Welcome back, "+Account.first+".");
                        return;
                    case CloudSignIn.WrongPassword: done(false,"Incorrect email or password."); return;
                    case CloudSignIn.NotAStudent: done(false,"This account is not on a class list. Ask your teacher."); return;
                    default:
                        // No connection: a student who signed in here before can keep playing; results upload later.
                        if(repository.AccountExists(email) && LoginAccount(email,password)) {
                            cloud.ResumeOffline(Account.learnerId);
                            done(true,"Offline. Signed in on this device; your results will upload when you are back online.");
                        } else done(false,result==CloudSignIn.Offline ? "Can't reach the server. Connect to the internet to sign in for the first time."
                            :"Sign-in failed. Try again in a moment.");
                        return;
                }
            } catch(Exception ex) { Debug.LogException(ex); done(false,"Sign-in failed: "+ex.Message); }
        }
        void Awake()
        {
            try {
                if(catalog==null) throw new InvalidOperationException("Training catalog is not assigned.");
                repository=new TrainingRepository(Path.Combine(Application.persistentDataPath,"InternalDevelopment","circuitrain-v1.sqlite3"));
                training=new HubTrainingSession(repository);
                training.EnableBoardCampaign();
                missions=catalog.missions.Select(m=>new MissionInfo {MissionId=m.id,Title=m.title,BriefingText=m.briefing,CompetencyUnit=m.competency,DifficultyStars=0,
                    BossId=m.bossId,BossDisplayName=m.bossName,
                    Objectives=(m.objectives ?? Array.Empty<string>()).Select((description,i)=>new ObjectiveInfo {Id=m.id+"-O"+(i+1),Description=description,RequiredState=CircuitState.PowerOff}).ToArray(),
                    RequiredTools=tools.Select(t=>new ChecklistItemInfo {Id=t.ToolId,DisplayName=t.DisplayName}).ToArray(),
                    RequiredPpe=Array.Empty<ChecklistItemInfo>()}).ToArray();
                modules=catalog.missions.GroupBy(m=>m.moduleId).Select(g=>new ModuleInfo {ModuleId=g.Key,Title=g.First().moduleTitle,CompetencyUnit=g.First().competency,
                    BossId=g.Last().bossId,BossDisplayName=g.Last().bossName,MissionIds=g.Select(m=>m.id).ToArray()}).ToArray();
                training.Finished+=OnFinished;
                training.Changed+=ProgressChanged;
                var settings=CloudSettings.Load();
                if(settings!=null) { cloud=gameObject.AddComponent<CloudSync>(); cloud.Initialize(repository,training,settings); cloud.ProgressDownloaded += NotifyCloudProgress; }
            } catch(Exception ex) { StartupError="Training storage could not start. No progress was reset. "+ex.Message; Debug.LogException(ex); }
        }
        void NotifyCloudProgress() => OnProgressChanged?.Invoke();
        void Update() { training?.Tick(Time.unscaledDeltaTime); }
        void OnApplicationPause(bool paused) { if(paused && training?.Stage==TrainingStage.Assessment) training.SetPaused(true); }
        void OnApplicationFocus(bool focused) { if(!focused && training?.Stage==TrainingStage.Assessment) training.SetPaused(true); }
        void OnDestroy()
        {
            if(training!=null) { training.Finished-=OnFinished; training.Changed-=ProgressChanged; training.SaveCheckpoint(); }
            if (cloud != null) { cloud.ProgressDownloaded -= NotifyCloudProgress; cloud.SignOut(); }
            repository?.Dispose();
        }
        // Every change may be a new result or tutorial step for the class's records.
        // Every accepted action changes progress: those are batched; a finished attempt goes up at once.
        void ProgressChanged() { OnProgressChanged?.Invoke(); if(cloud!=null && cloud.SignedIn) cloud.Soon(); }
        void OnFinished(AttemptRecord a) { OnProgressChanged?.Invoke(); OnSessionEnded?.Invoke(Result); if(cloud!=null && cloud.SignedIn) cloud.Kick(); }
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
        static bool Unscored(string id)=>id.EndsWith("-INTRO-01",StringComparison.Ordinal) || id==BoardAssessment.BasicsMissionId || id==BoardAssessment.ConnectMissionId;
        public int GetStars(string id)=>Unscored(id) ? 0:History().Where(a=>a.missionId==id).Select(Stars).DefaultIfEmpty(0).Max();
        public CompetencyRating? GetRating(string id) { if(Unscored(id)) return null; var rows=History().Where(a=>a.missionId==id && a.IsValid).ToArray(); return rows.Length==0 ? (CompetencyRating?)null : rows.Any(a=>a.outcome==AttemptOutcome.Passed) ? CompetencyRating.Competent : CompetencyRating.NotYetCompetent; }
        public MissionLockState GetLockState(string id)
        {
            var definition=catalog?.missions.FirstOrDefault(m=>m.id==id);
            if(definition==null || !definition.implemented) return MissionLockState.Locked;
            if(BoardAssessment.IsBoardCampaign(id) && training?.LearnerId!=null && training.BoardMissionCleared(id)) return MissionLockState.Completed;
            if(id==LocationOneAssessment.IntroMissionId && training?.LearnerId!=null && repository.CurrentLocationIntroductionComplete(training.LearnerId))
                return MissionLockState.Completed;
            if(id==LocationOneAssessment.FirstMissionId && training?.LearnerId!=null && repository.FirstLampComplete(training.LearnerId))
                return MissionLockState.Completed;
            return GetRating(id)==CompetencyRating.Competent ? MissionLockState.Completed : GetUnlockRequirement(id)!=null ? MissionLockState.Locked : MissionLockState.Unlocked;
        }
        public string GetUnlockRequirement(string id)
        {
            var definition=catalog?.missions.FirstOrDefault(m=>m.id==id);
            if(definition==null) return "This mission is not on the current route.";
            if(!definition.implemented) return "This location is coming soon.";
            if(training?.Learner==null) return "Select a learner profile.";
            if (BoardAssessment.IsBoardCampaign(id)) {
                string missing = repository.MissingBoardPrerequisite(training.LearnerId, id);
                if (missing == null) return null;
                var previous = catalog.missions.First(m => m.id == missing);
                return previous.scored ? "Pass "+previous.title+" first (60 or more)." : "Finish "+previous.title+" first.";
            }
            if(id==LocationOneAssessment.IntroMissionId && !repository.FirstLampComplete(training.LearnerId)) return "Finish Workshop lamp first.";
            if(id==ShortCircuitAssessment.MissionId && !repository.CurrentLocationIntroductionComplete(training.LearnerId)) return "Finish Tools and circuit basics first.";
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
        public int HazardIncidentCount=>training?.IsScoredBoard==true ? training.BoardState.Mistakes.Count:training?.IsShortCircuitMission==true ? training.ShortState.SafetyViolations+training.ShortState.FaultsCreated:training?.Result?.failedGates.Length ?? 0;
        public ViolationInfo ActiveViolation=>null;
        public float ElectricalIntegrity01=>training?.IsScoredBoard==true ? training.BoardState.HP01:training?.IsShortCircuitMission==true ? 1-training.ShortState.BossHealth01:1;
        public float BossHealth01=>training?.IsScoredBoard==true ? training.BoardState.BossHealth01:training?.IsShortCircuitMission==true ? training.ShortState.BossHealth01:0;
        public string BossDisplayName=>training?.IsScoredBoard==true ? BoardAssessment.BossName(training.MissionId):training?.IsShortCircuitMission==true ? "Madame Short":null;
        public IReadOnlyList<ObjectiveStatus> Objectives {
            get {
                if(training?.IsBoardMission==true || training?.IsBasicsMission==true) {
                    var definition=GetMission(training.MissionId);
                    if(definition==null) return Array.Empty<ObjectiveStatus>();
                    bool[] complete;
                    if(training.IsBasicsMission) complete=Enumerable.Range(0,4).Select(i=>training.BasicsComplete && !training.ReplayingBasics || training.BasicsLesson.Lesson>i).ToArray();
                    else if(training.IsConnectMission) {
                        var lesson=training.BoardLesson;
                        complete=new[]{lesson.SymbolsDone,lesson.Build.Complete,lesson.Demonstrated,lesson.Complete};
                    } else if(training.IsResidentialIntro) {
                        var lesson=training.OutletLesson;
                        complete=new[]{lesson.Build.EverIsolated,lesson.GroundShown,lesson.Build.Complete,lesson.Complete};
                    } else if(training.IsSchoolIntro) {
                        var lesson=training.BondLesson;
                        complete=new[]{lesson.Build.EverIsolated,lesson.BondShown,lesson.Build.Analysis.BondingClean && lesson.Build.Board.Fitted('A'),lesson.Complete};
                    } else if(training.IsFactoryIntro) {
                        var lesson=training.LightLesson;
                        complete=new[]{lesson.ClampShown,lesson.Build.EverIsolated && lesson.Build.EverLocked,
                            lesson.Build.Analysis.DarkLights.Count==0 && lesson.Build.Board.Fitted('A'),lesson.Complete};
                    } else if(training.IsPowerIntro) {
                        var lesson=training.PanelLesson;
                        complete=new[]{lesson.ClampShown,lesson.Build.EverIsolated && lesson.Build.EverLocked,
                            lesson.Build.Board.SlotRating('A')==WiringBoard.ScheduleAmps && lesson.Build.Analysis.DarkLoads.Count==0 && lesson.Build.Board.DeadFrontOn,lesson.Complete};
                    } else {
                        var state=training.BoardState; var milestones=state.Milestones;
                        complete=new[]{state.EverIsolated,milestones.Length>1 && milestones[milestones.Length-2],state.Complete};
                    }
                    int current=Array.FindIndex(complete,x=>!x);
                    return definition.Objectives.Select((o,i)=>new ObjectiveStatus {Info=o,IsComplete=i<complete.Length && complete[i],IsCurrent=i==current}).ToArray();
                }
                if(training?.IsShortCircuitMission==true) {
                    var state=training.ShortState;
                    bool[] complete={state.SourceDisconnected || state.Complete,state.IsolationVerified,state.FaultIdentified,state.Repaired || state.Complete,state.Checked,state.Complete};
                    int current=Array.FindIndex(complete,x=>!x);
                    return GetMission(training.MissionId)?.Objectives.Select((o,i)=>new ObjectiveStatus {Info=o,IsComplete=complete[i],IsCurrent=i==current}).ToArray() ?? Array.Empty<ObjectiveStatus>();
                }
                if(training?.IsLocationOne==true) {
                    var state=training.LocationState;
                    bool[] complete=training.MissionId==LocationOneAssessment.IntroMissionId
                        ? new[]{training.Learner.teachingComplete,state.SymbolIndex>=4,state.Complete,training.IntroductionComplete}
                        : new[]{state.BridgeComplete,state.Lamp.Step>=1,state.Lamp.Step>=4,state.Lamp.Step>=6,state.Lamp.Lit};
                    int current=Array.FindIndex(complete,x=>!x);
                    return GetMission(training.MissionId)?.Objectives.Select((o,i)=>new ObjectiveStatus {Info=o,IsComplete=complete[i],IsCurrent=i==current}).ToArray() ?? Array.Empty<ObjectiveStatus>();
                }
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
            get { var a=training?.Result; if(a==null) return null;
                if(BoardAssessment.IsScored(a.missionId) && a.contentVersion==BoardAssessment.Version(a.missionId)) {
                    var board=BoardAssessment.State(a.missionId,a.events); var milestones=board.Milestones;
                    return new MissionResultInfo {MissionId=a.missionId,Rating=a.outcome==AttemptOutcome.Passed ? CompetencyRating.Competent:CompetencyRating.NotYetCompetent,
                        Reason=a.IsValid ? a.outcome+" · "+a.score.ToString("0.#")+" / 100":"Invalid technical interruption · not scored",StarsEarned=Stars(a),XpEarned=0,
                        FinalIntegrity01=board.HP01,ElapsedSeconds=a.activeSeconds,HazardIncidentCount=board.Mistakes.Count,
                        ObjectivesCompleted=milestones.Count(x=>x),ObjectivesTotal=milestones.Length};
                }
                bool bridgeLamp=(a.missionId==LocationOneAssessment.BossMissionId && a.contentVersion==LocationOneAssessment.Version)
                    || (a.missionId==LocationOneAssessment.FirstMissionId && a.contentVersion==LocationOneAssessment.FirstVersion);
                var location=bridgeLamp ? LocationOneAssessment.State(a.events):null;
                var fault=a.missionId==ShortCircuitAssessment.MissionId && a.contentVersion==ShortCircuitAssessment.Version ? ShortCircuitAssessment.State(a.events):null;
                int faultObjectives=fault==null ? 0:(fault.SourceDisconnected || fault.Complete ? 1:0)+(fault.IsolationVerified ? 1:0)+(fault.FaultIdentified ? 1:0)+(fault.Repaired || fault.Complete ? 1:0)+(fault.Checked ? 1:0)+(fault.Complete ? 1:0);
                return new MissionResultInfo {MissionId=a.missionId,Rating=a.outcome==AttemptOutcome.Passed ? CompetencyRating.Competent : CompetencyRating.NotYetCompetent,
                Reason=a.IsValid ? a.outcome+" · "+a.score.ToString("0.#")+" / 100" : "Invalid technical interruption · not scored",StarsEarned=Stars(a),XpEarned=0,
                FinalIntegrity01=fault!=null ? 1-fault.BossHealth01:location==null ? 1:1-location.BossHealth01,ElapsedSeconds=a.activeSeconds,
                HazardIncidentCount=fault!=null ? fault.SafetyViolations+fault.FaultsCreated:a.failedGates.Length,
                ObjectivesCompleted=fault!=null ? faultObjectives:location==null ? a.items.Count(x=>x.id.Contains("-T") && x.points==5):location.ObjectivesCompleted,
                ObjectivesTotal=fault!=null ? 6:location==null ? 5:9}; }
        }
        public void BeginSession(string id) { training.SelectMission(id); if(!training.IsFirstLampMission && !training.IsShortCircuitMission && !training.IsBoardCampaign) training.Begin(); }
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
