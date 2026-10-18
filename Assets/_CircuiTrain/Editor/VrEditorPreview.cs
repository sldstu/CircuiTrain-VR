using CircuiTrain.Vr;
using UnityEditor;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Lets Play mode in the Editor show the VR glasses view after the login, the way the phone does.
    /// Off by default, so the Editor normally plays flat.
    /// </summary>
    public static class VrEditorPreview
    {
        const string MenuPath = "CircuiTrain/VR/Show VR Glasses View In Editor";

        static bool Enabled => PlayerPrefs.GetInt(VrSession.EditorPreviewKey, 0) == 1;

        [MenuItem(MenuPath)]
        static void Toggle()
        {
            PlayerPrefs.SetInt(VrSession.EditorPreviewKey, Enabled ? 0 : 1);
            PlayerPrefs.Save();
        }

        [MenuItem(MenuPath, true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }
    }
}
