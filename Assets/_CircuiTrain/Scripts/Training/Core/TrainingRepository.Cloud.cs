using System;
using System.Security.Cryptography;
using UnityEngine;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The device's side of the Supabase link: which learner is which class-list student, the
    /// signed-in session, and what has been uploaded. Results are still committed here first;
    /// the cloud only ever receives copies.
    /// </summary>
    public sealed partial class TrainingRepository
    {
        public string CloudValue(string key) => Setting("cloud:"+key);
        public void SetCloudValue(string key,string value) => SetSetting("cloud:"+key,value);
        /// <summary>Is this account a class-list student's (signed in through Supabase on this device at least once)?</summary>
        public bool IsClassAccount(string identity)
        {
            string learner=db.ExecuteScalar<string>("SELECT LearnerId FROM LocalAccounts WHERE Username=? OR Email=?",Identity(identity),Identity(identity));
            return learner!=null && !string.IsNullOrEmpty(CloudValue("student:"+learner));
        }

        /// <summary>
        /// A student signed in online: their device account is created, or brought up to date with
        /// their class-list name and current password (a teacher may have reset it), so the next
        /// sign-in also works offline. The email is both the username and the email.
        /// </summary>
        public LocalAccount UpsertCloudAccount(string first,string last,string email,string password)
        {
            first=string.IsNullOrWhiteSpace(first) ? "Student":first.Trim(); last=string.IsNullOrWhiteSpace(last) ? "-":last.Trim();
            string identity=Identity(email);
            if(!AccountExists(identity)) return RegisterAccount(first,last,identity,identity,password);
            var salt=new byte[16]; using(var rng=RandomNumberGenerator.Create()) rng.GetBytes(salt);
            string credential=Convert.ToBase64String(salt)+":"+PinHash(password,salt);
            var account=JsonUtility.FromJson<LocalAccount>(db.ExecuteScalar<string>("SELECT Json FROM LocalAccounts WHERE Username=? OR Email=?",identity,identity));
            account.first=first; account.last=last;
            db.Execute("UPDATE LocalAccounts SET Json=?, Credential=? WHERE LearnerId=?",JsonUtility.ToJson(account),credential,account.learnerId);
            return account;
        }
    }
}
