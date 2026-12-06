using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Rooftop.Editor
{
    public static class BuildLinuxServer
    {
        const string VentRoofScene = "Assets/Rooftop/VentRoof.unity";
        public static void BuildServer() =>
            Build("Builds/PR7_LinuxServer/Rooftop.x86_64", BuildTarget.StandaloneLinux64, StandaloneBuildSubtarget.Server);

        public static void BuildMacClient() =>
            Build("Builds/PR7_macOS/Rooftop.app", BuildTarget.StandaloneOSX, StandaloneBuildSubtarget.Player);

        public static void BuildWindowsClient() =>
            Build("Builds/PR7_Windows/Rooftop.exe", BuildTarget.StandaloneWindows64, StandaloneBuildSubtarget.Player);

        public static void BuildLinuxClient() =>
            Build("Builds/PR7_LinuxClient/Rooftop.x86_64", BuildTarget.StandaloneLinux64, StandaloneBuildSubtarget.Player);

        static void Build(string outputPath, BuildTarget target, StandaloneBuildSubtarget subtarget)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            int previousMacArchitecture = PlayerSettings.GetArchitecture(NamedBuildTarget.Standalone);
            if (target == BuildTarget.StandaloneOSX)
                PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, 2); // Universal (Intel and Apple silicon).
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { VentRoofScene },
                    locationPathName = outputPath,
                    target = target,
                    subtarget = (int)subtarget,
                    options = BuildOptions.Development
                });

                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"{target}/{subtarget} build {report.summary.result} ({report.summary.totalErrors} errors).");

                Debug.Log($"BUILD SUCCESS {report.summary.outputPath}");
            }
            finally
            {
                if (target == BuildTarget.StandaloneOSX)
                    PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, previousMacArchitecture);
            }
        }
    }
}
