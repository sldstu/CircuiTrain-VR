using System;
using CircuiTrain.Session;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>Links the original login/register forms to each account's durable learner record.</summary>
    public partial class LoginScreen
    {
        const string LastUsernameKey="CircuiTrain.LastAccountUsername";
        void ShowProductionAccess()
        {
            // Preserve every authored field, label, password control and registration handoff.
            profile=PlayerProfileStore.Load();
            ClearForm(loginIdField,loginPasswordField,firstNameField,lastNameField,usernameField,emailField,passwordField,confirmPasswordField);
            loginStatus?.Clear(); registerStatus?.Clear();
            var provider=Services.Training;
            bool ready=string.IsNullOrEmpty(provider.StartupError);
            loginSubmit.interactable=ready; registerSubmit.interactable=ready;
            loginIdField?.SetValue(PlayerPrefs.GetString(LastUsernameKey,profile?.username ?? ""));
            // The teacher creates every student's login in the dashboard: the game offers no registering and no instructor entrance.
            bool cloud=provider.CloudAccounts;
            if(toRegisterLink!=null) {
                var row=toRegisterLink.transform.parent;
                if(row!=null && row.Find("Prompt")!=null) row.gameObject.SetActive(false); else toRegisterLink.gameObject.SetActive(false);
            }
            AttachPasswordReveals();
            ShowView(register:!cloud && ready && !provider.HasAccounts && profile==null);
            if(!ready) Report(loginStatus,false,provider.StartupError);
        }
        void LoginProduction()
        {
            ClearErrors(loginIdField,loginPasswordField);
            var provider=Services.Training;
            try {
                if(!string.IsNullOrEmpty(provider.StartupError)) throw new InvalidOperationException(provider.StartupError);
                string identity=Value(loginIdField),password=Raw(loginPasswordField);
                // Class-list students sign in through Supabase; accounts registered on this device keep signing in here.
                if(provider.CloudAccounts && !provider.DeviceAccount(identity)) { LoginWithClass(identity,password); return; }
                // Preserve the pre-adapter local account. Migration requires its original password;
                // matching a training alias or generated code can never claim a learner record.
                var legacy=PlayerProfileStore.Load();
                if(!provider.AccountExists(identity) && PlayerProfileStore.MatchesIdentity(legacy,identity) && legacy.pw==password)
                    provider.RegisterAccount(legacy.first,legacy.last,legacy.username,legacy.email,password);
                if(!provider.AccountExists(identity)) {
                    loginIdField?.SetError(true); Report(loginStatus,false,"No trainee found with that email or username."); return;
                }
                if(!provider.LoginAccount(identity,password)) {
                    loginPasswordField?.SetError(true); Report(loginStatus,false,"Incorrect password."); return;
                }
                PlayerPrefs.SetString(LastUsernameKey,provider.Account.username); PlayerPrefs.Save();
                Report(loginStatus,true,"Access granted. Welcome back, "+provider.Account.first+".");
                handoff=StartCoroutine(AfterDelay(Proceed));
            } catch(Exception ex) { Report(loginStatus,false,ex.Message); }
        }
        /// <summary>The account the teacher made in the dashboard: email and password, checked online.</summary>
        void LoginWithClass(string email,string password)
        {
            if(string.IsNullOrEmpty(email) || !email.Contains("@")) { loginIdField?.SetError(true); Report(loginStatus,false,"No account with that username on this device. Class accounts sign in with the email your teacher gave you."); return; }
            if(string.IsNullOrEmpty(password)) { loginPasswordField?.SetError(true); Report(loginStatus,false,"Enter your password."); return; }
            loginSubmit.interactable=false;
            Report(loginStatus,true,"Signing in...");
            Services.Training.LoginCloud(email,password,(ok,message)=> {
                if(this==null) return;
                loginSubmit.interactable=true;
                if(!ok) {
                    if(message.StartsWith("Incorrect")) loginPasswordField?.SetError(true);
                    Report(loginStatus,false,message); return;
                }
                PlayerPrefs.SetString(LastUsernameKey,email.Trim().ToLowerInvariant()); PlayerPrefs.Save();
                Report(loginStatus,true,message);
                if(Services.Training.PasswordChangeRequired) { ShowNewPassword(); return; }
                handoff=StartCoroutine(AfterDelay(Proceed));
            });
        }
    }
}
