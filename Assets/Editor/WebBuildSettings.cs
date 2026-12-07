using System.Globalization;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Keeps the web build's settings in one place, and its name in step with
/// GameInfo.Title, so the browser tab and loading screen never need editing by hand.
/// </summary>
public class WebBuildSettings : IPreprocessBuildWithReport
{
    public int callbackOrder { get { return 0; } }

    public void OnPreprocessBuild(BuildReport report)
    {
        SyncProductName();
    }

    static void SyncProductName()
    {
        string name = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(GameInfo.Title.ToLowerInvariant());
        if (PlayerSettings.productName != name) PlayerSettings.productName = name;
    }

    /// <summary>
    /// The release settings for the web player. Compression is gzip with the
    /// decompression fallback on, because GitHub Pages cannot be told to send a
    /// Content-Encoding header for Unity's files.
    /// </summary>
    [MenuItem("Tools/Game/Apply Web Build Settings")]
    public static void Apply()
    {
        NamedBuildTarget target = NamedBuildTarget.WebGL;
        SyncProductName();
        PlayerSettings.WebGL.template = "PROJECT:Game";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.High);
        PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.stripUnusedMeshComponents = true;
        // The game has its own loading screen and title; the engine splash only adds download and delay.
        PlayerSettings.SplashScreen.show = false;
        AssetDatabase.SaveAssets();

        Debug.Log("Web build settings applied and saved:\n"
            + "  productName = " + PlayerSettings.productName + "\n"
            + "  template = " + PlayerSettings.WebGL.template + "\n"
            + "  compressionFormat = " + PlayerSettings.WebGL.compressionFormat + "\n"
            + "  decompressionFallback = " + PlayerSettings.WebGL.decompressionFallback + "\n"
            + "  managedStrippingLevel = " + PlayerSettings.GetManagedStrippingLevel(target) + "\n"
            + "  il2cppCodeGeneration = " + PlayerSettings.GetIl2CppCodeGeneration(target));
    }
}
