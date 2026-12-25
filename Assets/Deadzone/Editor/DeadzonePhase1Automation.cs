using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Phase 1 project setup and verification entry point.
/// Run with -executeMethod DeadzonePhase1Automation.Run.
/// </summary>
public static class DeadzonePhase1Automation
{
    [MenuItem("DeadZone/Run Phase 1 Setup and Verify")]
    public static void Run()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Editor did not open with Android as the active build target.");

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeRight;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        var projectSettings = System.IO.File.ReadAllText("ProjectSettings/ProjectSettings.asset");
        if (!projectSettings.Contains("activeInputHandler: 2"))
            throw new InvalidOperationException("Project Settings must enable both input backends (activeInputHandler: 2).");
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        var mobileQualityIndex = Array.FindIndex(QualitySettings.names, name => name == "Mobile");
        if (mobileQualityIndex < 0)
            throw new InvalidOperationException("The project does not have a Mobile quality level.");

        QualitySettings.SetQualityLevel(mobileQualityIndex, false);
        QualitySettings.shadows = ShadowQuality.HardOnly;
        QualitySettings.shadowDistance = 25f;
        QualitySettings.shadowCascades = 1;
        QualitySettings.antiAliasing = 2;
        QualitySettings.vSyncCount = 0;

        var packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
        VerifyPackage(packages, "com.unity.cinemachine", "6.7.0");
        VerifyPackage(packages, "com.unity.ai.navigation", "2.0.17");
        VerifyPackage(packages, "com.unity.render-pipelines.universal", "17.7.0");
        VerifyPackage(packages, "com.unity.inputsystem", "6.7.0");

        AssetDatabase.SaveAssets();
        Debug.Log("PHASE1_AUTOMATION_OK " +
                  "target=" + EditorUserBuildSettings.activeBuildTarget +
                  " quality=Mobile shadows=HardOnly shadowDistance=25 cascades=1 msaa=2 " +
                  "orientation=LandscapeRight input=Both androidArch=ARM64");
    }

    private static void VerifyPackage(UnityEditor.PackageManager.PackageInfo[] packages, string packageName, string expectedVersion)
    {
        var package = packages.FirstOrDefault(item => item.name == packageName);
        if (package == null)
            throw new InvalidOperationException("Required package is not installed: " + packageName);
        if (package.version != expectedVersion)
            throw new InvalidOperationException("Unexpected " + packageName + " version: " + package.version);

        Debug.Log("PHASE1_PACKAGE_OK " + package.name + "@" + package.version);
    }
}
