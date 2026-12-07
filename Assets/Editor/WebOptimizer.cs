using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class WebOptimizer : IPostprocessBuildWithReport
{
    private static readonly string[] RequiredWebGLDefines =
    {
        "UNITY_POST_PROCESSING_STACK_V2",
        "MODULE_INPUT_SYSTEM",
        "MODULE_TMP",
        "MODULE_MONETIZATION",
        "MODULE_HAPTIC",
        "MODULE_CURVE",
    };

    public int callbackOrder => 100;

    [MenuItem("Tools/Apply Web Release Settings")]
    public static void Optimize()
    {
        var target = NamedBuildTarget.WebGL;

        PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Medium);
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.stripUnusedMeshComponents = true;

        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
        PlayerSettings.WebGL.template = "APPLICATION:Default";
        PlayerSettings.WebGL.initialMemorySize = 128;
        PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
        PlayerSettings.WebGL.maximumMemorySize = 2048;

        string currentDefines = PlayerSettings.GetScriptingDefineSymbols(target);
        List<string> defines = currentDefines
            .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(d => d.Trim())
            .Where(d => !string.IsNullOrEmpty(d))
            .ToList();

        foreach (string required in RequiredWebGLDefines)
        {
            if (!defines.Contains(required))
            {
                defines.Add(required);
            }
        }

        PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));

        UnityEditor.WebGL.UserBuildSettings.codeOptimization =
            UnityEditor.WebGL.WasmCodeOptimization.DiskSizeLTO;

        AssetDatabase.SaveAssets();

        Debug.Log(
            "Web release settings applied and saved:\n"
            + $"  il2cppCodeGeneration = {PlayerSettings.GetIl2CppCodeGeneration(target)}\n"
            + $"  managedStrippingLevel = {PlayerSettings.GetManagedStrippingLevel(target)}\n"
            + $"  stripEngineCode = {PlayerSettings.stripEngineCode}\n"
            + $"  stripUnusedMeshComponents = {PlayerSettings.stripUnusedMeshComponents}\n"
            + $"  dataCaching = {PlayerSettings.WebGL.dataCaching}\n"
            + $"  compressionFormat = {PlayerSettings.WebGL.compressionFormat}\n"
            + $"  decompressionFallback = {PlayerSettings.WebGL.decompressionFallback}\n"
            + $"  exceptionSupport = {PlayerSettings.WebGL.exceptionSupport}\n"
            + $"  debugSymbolMode = {PlayerSettings.WebGL.debugSymbolMode}\n"
            + $"  template = {PlayerSettings.WebGL.template}\n"
            + $"  initialMemorySize = {PlayerSettings.WebGL.initialMemorySize}\n"
            + $"  memoryGrowthMode = {PlayerSettings.WebGL.memoryGrowthMode}\n"
            + $"  maximumMemorySize = {PlayerSettings.WebGL.maximumMemorySize}\n"
            + $"  defines = {PlayerSettings.GetScriptingDefineSymbols(target)}\n"
            + $"  codeOptimization = {UnityEditor.WebGL.UserBuildSettings.codeOptimization}"
        );
    }

    [MenuItem("Tools/Build WebGL Portfolio Demo")]
    public static void BuildWebGLPortfolioDemo()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        }

        Optimize();

        string outputPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "build", "webgl"));
        Directory.CreateDirectory(outputPath);

        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log(
                $"WebGL Portfolio Demo build succeeded at {outputPath} "
                + $"({report.summary.totalSize / (1024f * 1024f):F2} MB, {report.summary.totalTime.TotalSeconds:F1}s)."
            );
        }
        else
        {
            Debug.LogError($"WebGL Portfolio Demo build failed: {report.summary.result}");
        }
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.WebGL)
        {
            return;
        }

        string indexPath = Path.Combine(report.summary.outputPath, "index.html");
        if (!File.Exists(indexPath))
        {
            return;
        }

        string html = File.ReadAllText(indexPath);
        string updated = html.Replace(
            "// config.autoSyncPersistentDataPath = true;",
            "config.autoSyncPersistentDataPath = true;"
        );
        updated = updated.Replace(
            "fullscreenContainer.style.width = \"600px\";\n        fullscreenContainer.style.height = \"760px\";",
            "var maxH = Math.max(360, window.innerHeight - 50);\n        var h = Math.min(760, maxH);\n        var w = Math.round(h * (600 / 760));\n        fullscreenContainer.style.width = w + \"px\";\n        fullscreenContainer.style.height = h + \"px\";"
        );
        updated = updated.Replace(
            "fullscreenContainer.style.width = \"600px\";\r\n        fullscreenContainer.style.height = \"760px\";",
            "var maxH = Math.max(360, window.innerHeight - 50);\r\n        var h = Math.min(760, maxH);\r\n        var w = Math.round(h * (600 / 760));\r\n        fullscreenContainer.style.width = w + \"px\";\r\n        fullscreenContainer.style.height = h + \"px\";"
        );

        if (updated != html)
        {
            File.WriteAllText(indexPath, updated);
            Debug.Log("Updated WebGL index.html with autoSyncPersistentDataPath and responsive container sizing.");
        }
    }
}
