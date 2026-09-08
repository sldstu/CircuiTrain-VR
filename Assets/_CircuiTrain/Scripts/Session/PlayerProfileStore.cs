using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CircuiTrain.Session
{
    /// <summary>
    /// The one local profile this device holds. Shaped exactly like the object the approved
    /// Login / Register reference writes to <c>localStorage</c> — first, last, username, email,
    /// password — so the Unity screen and the reference prototype agree field for field.
    /// </summary>
    [Serializable]
    public class PlayerProfile
    {
        public string first;
        public string last;
        public string username;
        public string email;

        /// <summary>
        /// Stored as typed. This is a local match string, not a credential: nothing is sent
        /// anywhere, nothing is checked against a server, and there is no security here to weaken.
        /// </summary>
        public string pw;

        /// <summary>First and last name as one display string.</summary>
        public string FullName => $"{first} {last}".Trim();
    }

    /// <summary>
    /// Reads and writes the local profile.
    ///
    /// <para>
    /// <b>PlayerPrefs, as one JSON blob.</b> The project already leans on PlayerPrefs rather than
    /// files under <c>Application.persistentDataPath</c>, and the reference keeps the whole profile
    /// under a single <c>localStorage</c> key; serialising the object into one preference key is
    /// the closest thing to both. There is no account server, no network call, and no hashing
    /// anywhere in this path.
    /// </para>
    /// </summary>
    public static class PlayerProfileStore
    {
        /// <summary>Matches the reference's <c>STORE_KEY</c>, so the two prototypes stay recognisably the same store.</summary>
        public const string StoreKey = "circuitrain_prototype_profile_v2";

        /// <summary>Reference rule: <c>username.length &lt; 3</c> is rejected.</summary>
        public const int MinUsernameLength = 3;

        /// <summary>Reference rule: <c>pw.length &lt; 6</c> is rejected.</summary>
        public const int MinPasswordLength = 6;

        /// <summary>The reference's <c>emailPattern</c>, unchanged.</summary>
        private static readonly Regex EmailPattern = new Regex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$");

        /// <summary>Keys written by the earlier name-only build of this screen, cleared on the way past.</summary>
        private static readonly string[] LegacyKeys =
        {
            "CircuiTrain.Profile.FirstName",
            "CircuiTrain.Profile.LastName",
            "CircuiTrain.Profile.CreatedUtc",
            "CircuiTrain.Profile.LastLoginUtc"
        };

        /// <summary>True when this device already holds a profile.</summary>
        public static bool HasProfile => Load() != null;

        /// <summary>The stored profile, or null when there is none or the stored text is unreadable.</summary>
        public static PlayerProfile Load()
        {
            string raw = PlayerPrefs.GetString(StoreKey, string.Empty);
            if (string.IsNullOrEmpty(raw))
            {
                return null;
            }

            try
            {
                var profile = JsonUtility.FromJson<PlayerProfile>(raw);
                return string.IsNullOrEmpty(profile?.username) ? null : profile;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PlayerProfileStore] Stored profile could not be read ({e.Message}). Treating this device as having none.");
                return null;
            }
        }

        /// <summary>Writes the profile, replacing whatever was stored before.</summary>
        public static void Save(PlayerProfile profile)
        {
            if (profile == null)
            {
                return;
            }

            PlayerPrefs.SetString(StoreKey, JsonUtility.ToJson(profile));
            PlayerPrefs.Save();
        }

        /// <summary>Builds and stores a profile from validated field values.</summary>
        public static PlayerProfile Create(string first, string last, string username, string email, string password)
        {
            var profile = new PlayerProfile
            {
                first = first,
                last = last,
                username = username,
                email = email,
                pw = password
            };

            Save(profile);
            return profile;
        }

        /// <summary>Forgets the profile. Used by the build tooling to get back to a first-run device.</summary>
        public static void Clear()
        {
            PlayerPrefs.DeleteKey(StoreKey);

            foreach (string key in LegacyKeys)
            {
                PlayerPrefs.DeleteKey(key);
            }

            PlayerPrefs.Save();
        }

        /// <summary>The reference's email test, applied to an already-trimmed value.</summary>
        public static bool IsValidEmail(string email)
        {
            return !string.IsNullOrEmpty(email) && EmailPattern.IsMatch(email);
        }

        /// <summary>
        /// The reference's log-in identity test: the typed value, lower-cased, against either the
        /// stored username or the stored email.
        /// </summary>
        public static bool MatchesIdentity(PlayerProfile profile, string typed)
        {
            if (profile == null || string.IsNullOrEmpty(typed))
            {
                return false;
            }

            string id = typed.Trim().ToLowerInvariant();
            return id == (profile.username ?? string.Empty).ToLowerInvariant()
                   || id == (profile.email ?? string.Empty).ToLowerInvariant();
        }
    }
}
