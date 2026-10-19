using CircuiTrain.Training;

namespace CircuiTrain.UI.Data
{
    public interface ITrainingWorkflowProvider
    {
        string StartupError { get; }
        IHubTrainingSession Training { get; }
        LocalAccount Account { get; } bool HasAccounts { get; } bool AccountExists(string identity);
        LocalAccount RegisterAccount(string first,string last,string username,string email,string password);
        bool LoginAccount(string identity,string password);
        /// <summary>True when students sign in with the account their teacher made (Supabase), not a device registration.</summary>
        bool CloudAccounts { get; }
        /// <summary>Signs a student in through Supabase (falling back to this device when offline); reports success and a message.</summary>
        void LoginCloud(string email,string password,System.Action<bool,string> done);
        /// <summary>The student signed in with a temporary password from their teacher and must choose a new one.</summary>
        bool PasswordChangeRequired { get; }
        /// <summary>Sets the new password online, then finishes signing in on this device with it.</summary>
        void ChangeCloudPassword(string password,System.Action<bool,string> done);
        /// <summary>An account registered on this device itself (not a class-list student's): it always signs in here, as before class accounts.</summary>
        bool DeviceAccount(string identity);
        LocalProfile[] Profiles(); LocalProfile CreateLearner(string alias); AttemptRecord[] History();
        string Export(); void LogReview(string attemptId,string ruleId,string level);
        bool InstructorConfigured { get; } bool InstructorUnlocked { get; }
        void SetupInstructor(string code,string pin); bool LoginInstructor(string pin); void LogoutInstructor();
        RosterStudent[] Roster(); RosterStudent AddStudent(string alias,bool consent); AttemptRecord[] StudentHistory(string id);
        ReviewRecord[] StudentReviews(string id);
        LearningRecord[] LearningHistory(); LearningRecord[] StudentLearning(string id);
        ImportPreview Preview(string json); ImportPreview Import(string json,string studentId);
    }
}
