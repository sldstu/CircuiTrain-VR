using CircuiTrain.Vr;

namespace CircuiTrain.UI.Screens
{
    /// <summary>
    /// The login is typed on the flat screen. A successful login opens the card that asks how to
    /// play: on the phone, or with the VR glasses (which turns on the glasses view and fits the
    /// picture first). The game moves on once the player has picked. Coming back to this screen
    /// (logging out) leaves VR.
    /// </summary>
    public partial class LoginScreen
    {
        private void ShowVrSetup()
        {
            VrSetupPanel.Show(() => Flow.GoTo(nextScreen), StayOnLogin);
        }

        /// <summary>BACK on the card: the player is not ready yet and can log in again when they are.</summary>
        private void StayOnLogin()
        {
            loginStatus?.Clear();
            Relayout();
        }

        private void LeaveVr()
        {
            VrSetupPanel.Hide();
            VrSession.Exit();
        }
    }
}
