using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Roguelike.EditorTools
{
    /// <summary>
    /// 一键构建 WebGL 试玩版到 Builds/WebGL，供 GitHub Pages 托管。
    /// </summary>
    public static class WebGLBuilder
    {
        private const string OutputDirectory = "Builds/WebGL";

        [MenuItem("Tools/Roguelike/构建 WebGL 试玩版")]
        public static void BuildFromMenu()
        {
            Build();
        }

        /// <summary>批处理入口：-executeMethod Roguelike.EditorTools.WebGLBuilder.Build。</summary>
        public static void Build()
        {
            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            string output = Path.Combine(projectRoot, OutputDirectory);
            Directory.CreateDirectory(output);

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.runInBackground = true;

            string[] scenes = { "Assets/Scenes/SampleScene.unity" };
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[WebGL] 构建结束：{summary.result}，大小 {summary.totalSize / (1024f * 1024f):0.0} MB，输出 {output}");

            if (summary.result != BuildResult.Succeeded)
                throw new Exception($"[WebGL] 构建失败：{summary.result}");
        }
    }
}
