using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AMI.EditorTools
{
    /// <summary>After every Windows build, removes the local db_config.json so no password is shipped.</summary>
    public class RemoveSecretsFromBuild : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            string exePath = report.summary.outputPath;
            if (string.IsNullOrEmpty(exePath)) return;

            string buildFolder = Path.GetDirectoryName(exePath);
            string dataFolder = Path.Combine(buildFolder ?? string.Empty,
                Path.GetFileNameWithoutExtension(exePath) + "_Data", "StreamingAssets");
            string secretFile = Path.Combine(dataFolder, "db_config.json");

            if (File.Exists(secretFile))
            {
                File.Delete(secretFile);
                Debug.Log("[Build] Removed db_config.json from the build output (no password is shipped).");
            }
        }
    }
}