using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Re-reads Packages/manifest.json after it was edited outside the Editor, so new packages are
    /// fetched without waiting for the window to get focus. Request file:
    /// Temp/circuitrain-package-resolve.request.
    /// </summary>
    [InitializeOnLoad]
    public static class PackageResolveRequest
    {
        const string Request="Temp/circuitrain-package-resolve.request";

        static PackageResolveRequest() => EditorApplication.update+=Poll;

        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            Client.Resolve();
        }
    }
}
