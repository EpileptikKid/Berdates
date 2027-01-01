using System.IO;
using Berdates.Unity;
using Ink.UnityIntegration;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Berdates.Editor
{
    public static class SampleBuild
    {
        private const string Folder = "Assets/Berdates/Sample/";
        private const string Scene = Folder + "FirstEncounter.unity";

        private static T Load<T>(string name) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Folder + name);
            if (asset == null) throw new BuildFailedException("Missing " + name);
            return asset;
        }

        private static void CheckStory(string name)
        {
            var story = Load<InkFile>(name);
            if (!story.isCompiled || story.hasErrors || story.hasUnhandledCompileErrors)
                throw new BuildFailedException("Check Ink compiler output for " + name);
        }

        [MenuItem("Berdates/Build Windows Sample")]
        public static void Windows()
        {
            CheckStory("FirstEncounter.ink");
            CheckStory("Introduction.ink");
            Load<StreetIntroduction>("Introduction.asset").ValidateFor(StreetCrowd.CompanionId, Promenade.LocationId);
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset))
                throw new BuildFailedException("Missing URP settings.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Install Windows build support.");
            string destination = Path.GetFullPath("../Builds/Windows/Berdates.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = destination,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(result.summary.result.ToString());
            Debug.Log("Sample built: " + destination);
        }
    }
}
