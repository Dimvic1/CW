// Модуль збирає окремий Windows-зразок; команда меню робить збірку відтворюваною без зміни налаштувань сцен вручну.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class WindowsTestBuild
{
	[MenuItem("Build/Build Windows Test Sample")]
	public static void BuildWindowsTestSample()
	{
		string projectRoot = Directory.GetParent(Application.dataPath).FullName;
		string[] sceneNames = { "MainMenu", "LevelSelect", "Level01", "Level02" };
		EditorBuildSettings.scenes = sceneNames
			.Select(sceneName => "Assets/" + sceneName + ".unity")
			.Where(scenePath => File.Exists(Path.Combine(projectRoot, scenePath)))
			.Select(scenePath => new EditorBuildSettingsScene(scenePath, true))
			.ToArray();

		string buildDirectory = Path.Combine(projectRoot, "Build", "Windows");
		Directory.CreateDirectory(buildDirectory);
		BuildPlayerOptions buildOptions = new BuildPlayerOptions
		{
			scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
			locationPathName = Path.Combine(buildDirectory, "TowerDefense.exe"),
			target = BuildTarget.StandaloneWindows64,
			options = BuildOptions.None
		};

		BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
		if (report.summary.result == BuildResult.Succeeded)
			Debug.Log("Windows test sample created at " + buildOptions.locationPathName);
		else
			Debug.LogError("Windows test sample build failed: " + report.summary.result);
	}
}
