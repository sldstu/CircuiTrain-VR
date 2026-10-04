using System;
using System.IO;
using CircuiTrain.Training;
using NUnit.Framework;
using UnityEngine;

namespace CircuiTrain.Tests
{
    public sealed class TrainingAccountsTests
    {
        string directory;
        TrainingRepository repository;
        [SetUp] public void Setup()
        {
            directory=Path.Combine(Application.temporaryCachePath,"TrainingAccountsTests",Guid.NewGuid().ToString("N"));
            repository=new TrainingRepository(Path.Combine(directory,"accounts.db"));
        }
        [TearDown] public void Cleanup() { repository?.Dispose(); if(Directory.Exists(directory)) Directory.Delete(directory,true); }
        LocalAccount Register()=>repository.RegisterAccount("First","Last","account-one","account-one@example.invalid","test-password");
        [Test] public void AccountGetsGeneratedIdentifiersAndLoginUsesCredentials()
        {
            var account=Register(); var learner=repository.Profile(account.learnerId);
            Assert.IsTrue(learner.alias.StartsWith("LRN-")); Assert.AreNotEqual(account.username,learner.alias); Assert.IsNotEmpty(learner.transferId);
            Assert.AreEqual(account.learnerId,repository.LoginAccount("ACCOUNT-ONE","test-password").learnerId);
            Assert.AreEqual(account.learnerId,repository.LoginAccount(" account-one@example.invalid ","test-password").learnerId);
            Assert.IsNull(repository.LoginAccount("account-one","wrong-password"));
            Assert.IsNull(repository.LoginAccount(learner.alias,"test-password")); Assert.IsNull(repository.LoginAccount(learner.id,"test-password"));
        }
        [TestCase("ACCOUNT-ONE","new@example.invalid")] [TestCase("other","ACCOUNT-ONE@EXAMPLE.INVALID")]
        [TestCase("account-one@example.invalid","new@example.invalid")]
        public void DuplicateOrAmbiguousIdentitiesCannotCreateAnotherLearner(string username,string email)
        {
            Register(); Assert.Throws<ArgumentException>(()=>repository.RegisterAccount("Other","User",username,email,"password-two"));
            Assert.AreEqual(1,repository.Profiles().Length);
        }
        [Test] public void SeparateAccountsKeepTheirLinkedProgressAfterRestart()
        {
            var a=Register(); var b=repository.RegisterAccount("Second","User","account-two","two@example.invalid","second-password");
            repository.CompleteOrientation(a.learnerId);
            repository.Dispose(); repository=new TrainingRepository(Path.Combine(directory,"accounts.db"));
            var first=repository.LoginAccount("account-one","test-password"); var second=repository.LoginAccount("account-two","second-password");
            Assert.AreEqual(a.learnerId,first.learnerId); Assert.AreEqual(b.learnerId,second.learnerId);
            Assert.IsTrue(repository.Profile(first.learnerId).orientationComplete); Assert.IsFalse(repository.Profile(second.learnerId).orientationComplete);
            Assert.AreEqual(2,repository.Profiles().Length);
        }
        [Test] public void FailedAccountSaveCannotLeaveAnOrphanLearner()
        {
            using(var raw=new SQLite.SQLiteConnection(repository.DatabasePath)) raw.Execute("CREATE TRIGGER RejectAccount BEFORE INSERT ON LocalAccounts BEGIN SELECT RAISE(ABORT,'simulated failure'); END");
            Assert.Throws<SQLite.SQLiteException>(()=>Register()); Assert.IsEmpty(repository.Profiles()); Assert.IsFalse(repository.HasAccounts);
        }
        [Test] public void AccountCredentialsAreHashedAndExcludedFromProgressTransfer()
        {
            var a=Register(); string transfer=repository.Export(a.learnerId);
            Assert.IsFalse(transfer.Contains(a.email)); Assert.IsFalse(transfer.Contains(a.username)); Assert.IsFalse(transfer.Contains("test-password"));
            using(var raw=new SQLite.SQLiteConnection(repository.DatabasePath)) {
                string credential=raw.ExecuteScalar<string>("SELECT Credential FROM LocalAccounts");
                Assert.IsFalse(credential.Contains("test-password")); Assert.IsTrue(credential.Contains(":"));
                Assert.IsFalse(raw.ExecuteScalar<string>("SELECT Json FROM LocalAccounts").Contains("test-password"));
            }
        }
        [Test] public void ExistingTrainingProfilesArePreservedWithoutBeingClaimedByUsername()
        {
            var old=repository.CreateLearner("account-one"); repository.CompleteOrientation(old.id);
            var account=Register(); Assert.AreNotEqual(old.id,account.learnerId);
            Assert.IsTrue(repository.Profile(old.id).orientationComplete); Assert.IsFalse(repository.Profile(account.learnerId).orientationComplete);
        }
    }
}
