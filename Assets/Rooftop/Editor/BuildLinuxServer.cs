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
        const string OutputPath = "Builds/PR7_LinuxServer/Rooftop.x86_64";

        public static void BuildServer()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { VentRoofScene },
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneLinux64,
                subtarget = (int)StandaloneBuildSubtarget.Server,
                options = BuildOptions.Development
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Linux Dedicated Server build {report.summary.result} ({report.summary.totalErrors} errors).");

            Debug.Log("BUILD SUCCESS");
        }
    }
}
