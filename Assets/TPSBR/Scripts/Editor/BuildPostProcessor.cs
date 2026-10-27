using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TPSBR.Editor
{
    public class BuildPostProcessor : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.StandaloneWindows64 || report.summary.platform == BuildTarget.StandaloneWindows)
            {
                string buildDir = Path.GetDirectoryName(report.summary.outputPath);
                string exeName = Path.GetFileNameWithoutExtension(report.summary.outputPath);
                string managedDir = Path.Combine(buildDir, $"{exeName}_Data", "Managed");

                if (Directory.Exists(managedDir))
                {
                    // 1. Ensure netstandard.dll exists for Mono runtime
                    string targetNetStandard = Path.Combine(managedDir, "netstandard.dll");
                    if (!File.Exists(targetNetStandard))
                    {
                        string sourceNetStandard = Path.Combine(EditorApplication.applicationContentsPath, "MonoBleedingEdge", "lib", "mono", "unityjit-win32", "Facades", "netstandard.dll");
                        if (File.Exists(sourceNetStandard))
                        {
                            File.Copy(sourceNetStandard, targetNetStandard, true);
                            Debug.Log($"[BuildPostProcessor] Copied netstandard.dll to {targetNetStandard}");
                        }
                    }

                    // 2. Ensure patched Fusion.Runtime.dll is in Managed
                    string patchedFusion = Path.GetFullPath("Assets/Photon/Fusion/Assemblies/Fusion.Runtime.dll");
                    string targetFusion = Path.Combine(managedDir, "Fusion.Runtime.dll");
                    if (File.Exists(patchedFusion))
                    {
                        File.Copy(patchedFusion, targetFusion, true);
                        Debug.Log($"[BuildPostProcessor] Verified and copied patched Fusion.Runtime.dll to {targetFusion}");
                    }
                }
            }
        }
    }
}
