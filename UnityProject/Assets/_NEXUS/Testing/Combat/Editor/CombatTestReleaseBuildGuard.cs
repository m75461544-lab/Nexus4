using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace NEXUS.Testing.Combat.Editor
{
    /// <summary>
    /// Prevents the combat sandbox scene from being included in non-development builds.
    /// </summary>
    public sealed class CombatTestReleaseBuildGuard : IPreprocessBuildWithReport
    {
        private const string CombatTestScenePath = "Assets/Scenes/NEXUS_Combat_Test.unity";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report == null)
                throw new BuildFailedException("NEXUS build validation received a null BuildReport.");

            bool isDevelopmentBuild =
                (report.summary.options & BuildOptions.Development) == BuildOptions.Development;

            if (isDevelopmentBuild)
                return;

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes == null)
                return;

            for (int i = 0; i < scenes.Length; i++)
            {
                EditorBuildSettingsScene scene = scenes[i];
                if (scene != null && scene.enabled &&
                    string.Equals(scene.path, CombatTestScenePath, StringComparison.Ordinal))
                {
                    throw new BuildFailedException(
                        "NEXUS_Combat_Test is a development sandbox and cannot be included in a Release build. " +
                        "Remove it from the enabled Build Settings scenes, or use a Development Build.");
                }
            }
        }
    }
}
