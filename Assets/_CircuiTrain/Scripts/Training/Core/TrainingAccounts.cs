using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CircuiTrain.Training
{
    [Serializable] public sealed class LocalAccount
    {
        public string learnerId,first,last,username,email;
        public string FullName => (first+" "+last).Trim();
    }

    public sealed partial class TrainingRepository
    {
        void InitializeAccounts() => db.Execute("CREATE TABLE IF NOT EXISTS LocalAccounts (LearnerId TEXT PRIMARY KEY REFERENCES Learners(Id), Username TEXT UNIQUE NOT NULL, Email TEXT UNIQUE NOT NULL, Json TEXT NOT NULL, Credential TEXT NOT NULL)");
        public bool HasAccounts => db.ExecuteScalar<int>("SELECT COUNT(*) FROM LocalAccounts")>0;
        static string Identity(string value)=>(value ?? "").Trim().ToLowerInvariant();
        public bool AccountExists(string identity) => db.ExecuteScalar<int>("SELECT COUNT(*) FROM LocalAccounts WHERE Username=? OR Email=?",Identity(identity),Identity(identity))>0;
        public LocalAccount RegisterAccount(string first,string last,string username,string email,string password)
        {
            first=(first ?? "").Trim(); last=(last ?? "").Trim(); username=(username ?? "").Trim(); email=(email ?? "").Trim();
            if(first.Length==0 || last.Length==0 || username.Length<3 || !Regex.IsMatch(email,@"^[^\s@]+@[^\s@]+\.[^\s@]+$") || (password ?? "").Length<6)
                throw new ArgumentException("Complete the name, username, email and password fields.");
            if(AccountExists(username) || AccountExists(email)) throw new ArgumentException("That username or email is already registered. Log in to your account.");
            var salt=new byte[16]; using(var rng=RandomNumberGenerator.Create()) rng.GetBytes(salt);
            string credential=Convert.ToBase64String(salt)+":"+PinHash(password,salt);
            LocalAccount account=null;
            db.RunInTransaction(()=> {
                // Codes belong to accounts and progress records; learners never choose one to log in.
                var learner=CreateLearner("LRN-"+Guid.NewGuid().ToString("N").Substring(0,12).ToUpperInvariant());
                account=new LocalAccount {learnerId=learner.id,first=first,last=last,username=username,email=email};
                db.Execute("INSERT INTO LocalAccounts VALUES(?,?,?,?,?)",learner.id,Identity(username),Identity(email),JsonUtility.ToJson(account),credential);
            });
            return account;
        }
        public LocalAccount LoginAccount(string identity,string password)
        {
            string normalized=Identity(identity);
            string credential=db.ExecuteScalar<string>("SELECT Credential FROM LocalAccounts WHERE Username=? OR Email=?",normalized,normalized);
            if(credential==null) return null;
            var parts=credential.Split(':'); string actual=PinHash(password ?? "",Convert.FromBase64String(parts[0]));
            int diff=actual.Length^parts[1].Length;
            for(int i=0;i<Math.Min(actual.Length,parts[1].Length);i++) diff|=actual[i]^parts[1][i];
            if(diff!=0) return null;
            return JsonUtility.FromJson<LocalAccount>(db.ExecuteScalar<string>("SELECT Json FROM LocalAccounts WHERE Username=? OR Email=?",normalized,normalized));
        }
    }
}
