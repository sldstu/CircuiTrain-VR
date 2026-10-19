using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace CircuiTrain.Training
{
    /// <summary>
    /// The Supabase project the game talks to: its URL and publishable key, from
    /// Resources/Supabase/SupabaseSettings.json. Both are public by design (they ship in the APK);
    /// what a signed-in student may read or write is decided by the database's row level security.
    /// The secret key never belongs here.
    /// </summary>
    [Serializable] public sealed class CloudSettings
    {
        public string url, publishableKey;
        /// <summary>
        /// Set by automated validation: accounts stay local and nothing is sent to the real
        /// project. Real play leaves it false.
        /// </summary>
        public static bool LocalOnly;
        public bool Valid => !string.IsNullOrEmpty(url) && url.StartsWith("https://") && !string.IsNullOrEmpty(publishableKey);
        public static CloudSettings Load()
        {
            var file=Resources.Load<TextAsset>("Supabase/SupabaseSettings");
            if(file==null) return null;
            var settings=JsonUtility.FromJson<CloudSettings>(file.text);
            if(settings==null || !settings.Valid) return null;
            settings.url=settings.url.TrimEnd('/');
            return settings;
        }
    }

    /// <summary>A reply from Supabase. <see cref="Offline"/> means it never arrived (no connection, timeout).</summary>
    public sealed class CloudResponse
    {
        public long Code;
        public string Body="";
        public bool Offline;
        public bool Ok => !Offline && Code>=200 && Code<300;
        public override string ToString() => Offline ? "offline":Code+" "+(Body.Length>300 ? Body.Substring(0,300):Body);
    }

    /// <summary>A signed-in student's tokens, kept on the device so results can still upload after an offline sign-in.</summary>
    [Serializable] public sealed class CloudSession
    {
        public string accessToken, refreshToken, userId, email, studentId;
        /// <summary>The teacher reset this account's password: the student must choose a new one before playing.</summary>
        public bool mustChangePassword;
        public long expiresAt;
        public bool Expiring => DateTimeOffset.UtcNow.ToUnixTimeSeconds()>expiresAt-90;
    }

    /// <summary>
    /// Minimal Supabase client over UnityWebRequest (works on Android without plugins): password
    /// sign-in and refresh (Auth), and table reads and writes (PostgREST). Calls never throw for
    /// network trouble; they return a <see cref="CloudResponse"/>.
    /// </summary>
    public sealed class SupabaseClient
    {
        readonly CloudSettings settings;
        const int TimeoutSeconds=20;
        public SupabaseClient(CloudSettings settings) { this.settings=settings ?? throw new ArgumentNullException(nameof(settings)); }

        [Serializable] sealed class PasswordGrant { public string email, password; }
        [Serializable] sealed class RefreshGrant { public string refresh_token; }
        [Serializable] sealed class TokenMeta { public bool must_change_password; }
        [Serializable] sealed class TokenUser { public string id, email; public TokenMeta user_metadata; }
        [Serializable] sealed class PasswordChange { public string password; public TokenMeta data; }
        [Serializable] sealed class TokenReply { public string access_token, refresh_token; public long expires_in, expires_at; public TokenUser user; }

        public async Task<(CloudResponse response,CloudSession session)> SignIn(string email,string password)
        {
            var reply=await Send("POST","/auth/v1/token?grant_type=password",JsonUtility.ToJson(new PasswordGrant {email=email,password=password}),null,null);
            return (reply,reply.Ok ? Session(reply.Body):null);
        }
        public async Task<(CloudResponse response,CloudSession session)> Refresh(string refreshToken)
        {
            var reply=await Send("POST","/auth/v1/token?grant_type=refresh_token",JsonUtility.ToJson(new RefreshGrant {refresh_token=refreshToken}),null,null);
            return (reply,reply.Ok ? Session(reply.Body):null);
        }
        static CloudSession Session(string body)
        {
            var token=JsonUtility.FromJson<TokenReply>(body);
            if(token==null || string.IsNullOrEmpty(token.access_token)) return null;
            long expires=token.expires_at>0 ? token.expires_at:DateTimeOffset.UtcNow.ToUnixTimeSeconds()+Math.Max(60,token.expires_in);
            return new CloudSession {accessToken=token.access_token,refreshToken=token.refresh_token,expiresAt=expires,userId=token.user?.id,email=token.user?.email,
                mustChangePassword=token.user?.user_metadata?.must_change_password ?? false};
        }

        /// <summary>The signed-in user sets their own password, and the temporary-password mark is cleared with it.</summary>
        public Task<CloudResponse> ChangePassword(string accessToken,string password) =>
            Send("PUT","/auth/v1/user",JsonUtility.ToJson(new PasswordChange {password=password,data=new TokenMeta {must_change_password=false}}),accessToken,null);

        /// <summary>GET /rest/v1/{path} as the signed-in user.</summary>
        public Task<CloudResponse> Get(string path,string accessToken) => Send("GET","/rest/v1/"+path,null,accessToken,null);
        /// <summary>POST /rest/v1/{path} as the signed-in user. <paramref name="prefer"/> is PostgREST's Prefer header.</summary>
        public Task<CloudResponse> Post(string path,string json,string accessToken,string prefer) => Send("POST","/rest/v1/"+path,json,accessToken,prefer);

        async Task<CloudResponse> Send(string method,string path,string json,string accessToken,string prefer)
        {
            using var request=new UnityWebRequest(settings.url+path,method) {downloadHandler=new DownloadHandlerBuffer(),timeout=TimeoutSeconds};
            if(json!=null) { request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)); request.SetRequestHeader("Content-Type","application/json"); }
            request.SetRequestHeader("apikey",settings.publishableKey);
            if(!string.IsNullOrEmpty(accessToken)) request.SetRequestHeader("Authorization","Bearer "+accessToken);
            if(!string.IsNullOrEmpty(prefer)) request.SetRequestHeader("Prefer",prefer);
            var done=new TaskCompletionSource<bool>();
            request.SendWebRequest().completed+=_=>done.TrySetResult(true);
            await done.Task;
            bool offline=request.result==UnityWebRequest.Result.ConnectionError || request.responseCode==0;
            return new CloudResponse {Code=request.responseCode,Body=request.downloadHandler?.text ?? "",Offline=offline};
        }
    }
}
