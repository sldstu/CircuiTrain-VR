using System.Collections;
using CircuiTrain.Session;
using CircuiTrain.UI.Components;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// The shell's first screen: CircuiTrain Access, built to the approved
    /// <c>login_register_reference.html</c> design. One screen, two views — <b>LOG IN</b> and
    /// <b>REGISTER</b> — with only one shown at a time, exactly as the reference's
    /// <c>[data-view].active</c> rule does it.
    ///
    /// <para>
    /// <b>Local only.</b> Main binds these authored forms to the durable training account
    /// provider, which stores salted password hashes and a linked learner record. The
    /// original <see cref="PlayerProfileStore"/> path remains for older scenes and migration.
    /// </para>
    ///
    /// <para>
    /// Validation follows the reference's rules exactly: every failing field is outlined and given
    /// its message, and the status bar reports the whole attempt. Nothing is disabled ahead of
    /// time — the learner presses the button and is told what is wrong, rather than being left to
    /// guess why a greyed-out button will not move.
    /// </para>
    /// </summary>
    public partial class LoginScreen : UiScreen
    {
        /// <inheritdoc />
        public override ScreenId Id => ScreenId.Login;

        [Header("Views")]
        [SerializeField]
        [Tooltip("The column the two views live in. Rebuilt whenever a view's height changes.")]
        private RectTransform stage;

        [SerializeField]
        [Tooltip("Everything belonging to [data-view=\"login\"].")]
        private GameObject loginView;

        [SerializeField]
        [Tooltip("Everything belonging to [data-view=\"register\"].")]
        private GameObject registerView;

        [Header("Log In")]
        [SerializeField]
        private AccessFieldView loginIdField;

        [SerializeField]
        private AccessFieldView loginPasswordField;

        [SerializeField]
        private Button loginSubmit;

        [SerializeField]
        [Tooltip("The \"Register Here\" link under the log in form.")]
        private Button toRegisterLink;

        [SerializeField]
        private StatusLineView loginStatus;

        [Header("Register")]
        [SerializeField]
        private AccessFieldView firstNameField;

        [SerializeField]
        private AccessFieldView lastNameField;

        [SerializeField]
        private AccessFieldView usernameField;

        [SerializeField]
        private AccessFieldView emailField;

        [SerializeField]
        private AccessFieldView passwordField;

        [SerializeField]
        private AccessFieldView confirmPasswordField;

        [SerializeField]
        private Button registerSubmit;

        [SerializeField]
        [Tooltip("The \"Log In\" link under the register form.")]
        private Button toLoginLink;

        [SerializeField]
        private StatusLineView registerStatus;

        [Header("Navigation")]
        [SerializeField]
        [Tooltip("Where a successful log in goes next.")]
        private ScreenId nextScreen = ScreenId.Dashboard;

        [SerializeField]
        [Tooltip("How long the success message stays up before the screen moves on. The reference waits 900ms.")]
        private float handoffSeconds = 0.9f;

        private PlayerProfile profile;
        private Coroutine handoff;

        /// <inheritdoc />
        protected override void OnInitialize()
        {
            AddClick(loginSubmit, OnLoginSubmit, "log in button");
            AddClick(registerSubmit, OnRegisterSubmit, "create profile button");
            AddClick(toRegisterLink, () => ShowView(register: true), null);
            AddClick(toLoginLink, () => ShowView(register: false), null);
        }

        /// <inheritdoc />
        protected override void OnShow(ScreenContext context)
        {
            LeaveVr();
            if (Services.Training != null) { ShowProductionAccess(); return; }
            profile = PlayerProfileStore.Load();

            ClearForm(loginIdField, loginPasswordField);
            ClearForm(firstNameField, lastNameField, usernameField, emailField, passwordField, confirmPasswordField);

            if (loginStatus != null)
            {
                loginStatus.Clear();
            }

            if (registerStatus != null)
            {
                registerStatus.Clear();
            }

            // The reference opens on the view that has something to do, and drops the stored
            // username into the identity field so a returning learner only types a password.
            if (profile != null && loginIdField != null)
            {
                loginIdField.SetValue(profile.username);
            }

            ShowView(register: profile == null);
        }

        /// <inheritdoc />
        protected override void OnHide()
        {
            if (handoff != null)
            {
                StopCoroutine(handoff);
                handoff = null;
            }
        }

        /// <summary>Switches which view is active, then lets the column resize around it.</summary>
        private void ShowView(bool register)
        {
            if (loginView != null)
            {
                loginView.SetActive(!register);
            }

            if (registerView != null)
            {
                registerView.SetActive(register);
            }

            Relayout();
        }

        // -- Register ------------------------------------------------------------------------------

        /// <summary>
        /// Validates every register field, then stores the profile. Public so the button can also be
        /// wired from the Inspector.
        /// </summary>
        public void OnRegisterSubmit()
        {
            ClearErrors(firstNameField, lastNameField, usernameField, emailField, passwordField, confirmPasswordField);

            string first = Value(firstNameField);
            string last = Value(lastNameField);
            string username = Value(usernameField);
            string email = Value(emailField);
            string password = Raw(passwordField);
            string confirm = Raw(confirmPasswordField);

            bool ok = true;
            ok &= Require(firstNameField, first.Length >= 1);
            ok &= Require(lastNameField, last.Length >= 1);
            ok &= Require(usernameField, username.Length >= PlayerProfileStore.MinUsernameLength);
            ok &= Require(emailField, PlayerProfileStore.IsValidEmail(email));
            ok &= Require(passwordField, password.Length >= PlayerProfileStore.MinPasswordLength);
            ok &= Require(confirmPasswordField, confirm == password && confirm.Length >= PlayerProfileStore.MinPasswordLength);

            if (!ok)
            {
                Report(registerStatus, false, "Fix the highlighted fields and try again.");
                return;
            }

            try {
                if(Services.Training!=null) Services.Training.RegisterAccount(first,last,username,email,password);
                else profile = PlayerProfileStore.Create(first, last, username, email, password);
            } catch(System.Exception ex) { Report(registerStatus,false,ex.Message); return; }
            Report(registerStatus, true, $"Profile created for {first} {last}.");

            ResetForm(firstNameField, lastNameField, usernameField, emailField, passwordField, confirmPasswordField);
            Relayout();

            handoff = StartCoroutine(AfterDelay(() =>
            {
                if (loginIdField != null)
                {
                    loginIdField.SetValue(username);
                }

                ShowView(register: false);
            }));
        }

        // -- Log in --------------------------------------------------------------------------------

        /// <summary>Checks the typed identity and password against the stored profile.</summary>
        public void OnLoginSubmit()
        {
            if (Services.Training != null) { LoginProduction(); return; }
            ClearErrors(loginIdField, loginPasswordField);

            profile = PlayerProfileStore.Load();

            if (profile == null)
            {
                Report(loginStatus, false, "No local profile found — register first.");
                return;
            }

            if (!PlayerProfileStore.MatchesIdentity(profile, Value(loginIdField)))
            {
                loginIdField?.SetError(true);
                Report(loginStatus, false, "No trainee found with that email or username.");
                return;
            }

            if (Raw(loginPasswordField) != profile.pw)
            {
                loginPasswordField?.SetError(true);
                Report(loginStatus, false, "Incorrect password.");
                return;
            }

            Report(loginStatus, true, $"Access granted — welcome back, {profile.first}.");
            handoff = StartCoroutine(AfterDelay(Proceed));
        }

        private void Proceed()
        {
            if (Flow == null)
            {
                Debug.LogError("[LoginScreen] No ScreenFlowController — the profile is stored but the screen cannot advance.");
                return;
            }

            ShowVrSetup();
        }

        // -- Plumbing ------------------------------------------------------------------------------

        /// <summary>Lets the success or failure message be read before the screen acts on it.</summary>
        private IEnumerator AfterDelay(System.Action action)
        {
            yield return new WaitForSecondsRealtime(handoffSeconds);
            handoff = null;
            action();
        }

        private bool Require(AccessFieldView field, bool valid)
        {
            if (!valid)
            {
                field?.SetError(true);
            }

            return valid;
        }

        private void Report(StatusLineView status, bool ok, string message)
        {
            status?.Show(ok, message);
            Relayout();
        }

        /// <summary>
        /// Error rows and the status bar are real layout children, so the panel has to be re-measured
        /// after any of them appears or disappears.
        /// </summary>
        private void Relayout()
        {
            if (stage != null)
            {
                RebuildDepthFirst(stage);
            }
        }

        /// <summary>
        /// Sizes every box under <paramref name="rect"/> before <paramref name="rect"/> itself.
        ///
        /// <para>
        /// uGUI rebuilds layouts parents-first, so a panel measures its form before the form has
        /// resized around a newly revealed error message, and each level ends up one generation
        /// behind the one below it. Going deepest-first settles the whole column in the frame the
        /// message appears rather than over the following few.
        /// </para>
        /// </summary>
        private static void RebuildDepthFirst(RectTransform rect)
        {
            for (int i = 0; i < rect.childCount; i++)
            {
                if (rect.GetChild(i) is RectTransform child && child.gameObject.activeSelf)
                {
                    RebuildDepthFirst(child);
                }
            }

            if (rect.GetComponent<ILayoutController>() != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            }
        }

        private static string Value(AccessFieldView field)
        {
            return field != null ? field.Value : string.Empty;
        }

        private static string Raw(AccessFieldView field)
        {
            return field != null ? field.RawValue : string.Empty;
        }

        private static void ClearErrors(params AccessFieldView[] fields)
        {
            foreach (AccessFieldView field in fields)
            {
                field?.SetError(false);
            }
        }

        private static void ResetForm(params AccessFieldView[] fields)
        {
            foreach (AccessFieldView field in fields)
            {
                field?.ResetField();
            }
        }

        private void ClearForm(params AccessFieldView[] fields)
        {
            ResetForm(fields);
        }

        private void AddClick(Button button, UnityEngine.Events.UnityAction action, string missingDescription)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
                return;
            }

            if (missingDescription != null)
            {
                Debug.LogWarning($"[LoginScreen] No {missingDescription} assigned — the learner cannot get past this screen.");
            }
        }
    }
}
