using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SlimeHunter.EditorTools
{
    /// <summary>
    /// Build do jogo para Windows (64 bits) em Builds/Windows/SlimeSlimeHunter.exe.
    /// Menu: Slime Hunter > Build > Windows. O resumo vai para Builds/build_report.txt.
    /// </summary>
    public static class BuildTools
    {
        public const string ExePath = "Builds/Windows/SlimeSlimeHunter.exe";

        [MenuItem("Slime Hunter/Build/Windows")]
        public static void BuildWindows()
        {
            HudSetup.Balloon();
            AssetDatabase.SaveAssets();
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = ExePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });

            var sb = new StringBuilder();
            sb.Append("resultado=").Append(report.summary.result)
              .Append(" erros=").Append(report.summary.totalErrors)
              .Append(" avisos=").Append(report.summary.totalWarnings)
              .Append(" tamanho=").Append(report.summary.totalSize / (1024 * 1024)).Append("MB")
              .Append(" tempo=").Append(report.summary.totalTime.TotalSeconds.ToString("0")).Append("s")
              .Append(" cenas=").Append(string.Join(",", scenes)).Append('\n');
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception) sb.Append("ERRO: ").Append(m.content).Append('\n');
            Directory.CreateDirectory("Builds");
            File.WriteAllText("Builds/build_report.txt", sb.ToString());
            Debug.Log("[BuildTools] " + sb);
        }
    }
}
