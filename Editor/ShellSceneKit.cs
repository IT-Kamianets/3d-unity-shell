using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ITKamianets.Engine.Shell.Editor
{
	/// <summary>
	/// What a game's scene builder calls to get the shell scenes and the build settings, so every game is assembled the same way:
	/// <c>Boot</c> (splash), <c>Menu</c> (landing, onboarding, lobby, profile), then the game's own scenes; and the same Android
	/// and iOS settings.
	/// </summary>
	public static class ShellSceneKit
	{
		public const string BootPath = "Assets/Scenes/Boot.unity";
		public const string MenuPath = "Assets/Scenes/Menu.unity";

		/// <summary>Writes <c>Assets/Scenes/Boot.unity</c>. Opens a new scene, so call it after the game scene is saved and copy out anything the builder still needs from the old one.: a camera and the <see cref="ShellBoot"/> object.</summary>
		public static void BuildBoot(string path = BootPath)
		{
			if (!MayReplaceOpenScenes()) return;
			EnsureOauthFile();
			var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
			new GameObject("Boot", typeof(ShellBoot));
			Save(scene, path);
			_bootPath = path;
		}

		static string _bootPath = BootPath;
		static string _menuPath = MenuPath;

		/// <summary>
		/// A new scene replaces the open ones: in the editor the player is asked to save changes first, and a "Cancel" stops the build.
		/// In batch mode there is nobody to ask, so it goes ahead.
		/// </summary>
		static bool MayReplaceOpenScenes()
		{
			if (Application.isBatchMode) return true;
			if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return true;
			Debug.LogWarning("[Shell] Scene build cancelled: the open scene has unsaved changes.");
			return false;
		}

		/// <summary>
		/// Where this machine keeps the Google Desktop OAuth client file, outside any repository. <c>~/.itkp/google-oauth-desktop.json</c>
		/// unless a game's editor setup sets another path (Temnorid games use <c>~/.temnorid/</c>).
		/// </summary>
		public static string OauthSourcePath { get; set; } =
			Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), ".itkp", "google-oauth-desktop.json");

		/// <summary>
		/// Copies the Google Desktop OAuth client file from <see cref="OauthSourcePath"/> to <c>Assets/Resources/account-oauth.json</c>,
		/// which every game keeps out of git, so the builds made on this machine carry it. Does nothing when the source file is not there.
		/// </summary>
		public static void EnsureOauthFile(bool overwrite = false)
		{
			const string target = "Assets/Resources/account-oauth.json";
			var source = OauthSourcePath;
			if (string.IsNullOrEmpty(source) || !File.Exists(source)) return;

			// The file holds the client secret: only copy it where git will not pick it up.
			if (!IsGitIgnored(target))
			{
				Debug.LogWarning("[Shell] Not copying the Google OAuth file: add '" + target + "' to the game's .gitignore first.");
				return;
			}

			if (File.Exists(target) && !overwrite)
			{
				if (File.ReadAllText(target) != File.ReadAllText(source))
					Debug.LogWarning("[Shell] " + target + " differs from " + source + " and was left as it is. Call EnsureOauthFile(overwrite: true) to replace it.");
				return;
			}

			Directory.CreateDirectory("Assets/Resources");
			File.Copy(source, target, true);
			AssetDatabase.ImportAsset(target);
		}

		/// <summary>True when the project's .gitignore has a line for <paramref name="assetPath"/> (exactly, or with a leading slash or a <c>**/</c>).</summary>
		static bool IsGitIgnored(string assetPath)
		{
			const string file = ".gitignore";
			if (!File.Exists(file)) return false;
			var name = Path.GetFileName(assetPath);
			foreach (var raw in File.ReadAllLines(file))
			{
				var line = raw.Trim();
				if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("!")) continue;
				line = line.TrimStart('/');
				if (line == assetPath || line == "**/" + name || line == name || line == "**/" + assetPath) return true;
			}
			return false;
		}

		/// <summary>Writes <c>Assets/Scenes/Menu.unity</c>: the <see cref="ShellMenu"/> object, which makes its own camera and canvas.</summary>
		public static void BuildMenu(string path = MenuPath)
		{
			if (!MayReplaceOpenScenes()) return;
			var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
			new GameObject("Menu", typeof(ShellMenu));
			Save(scene, path);
			_menuPath = path;
		}

		static void Save(Scene scene, string path)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			EditorSceneManager.SaveScene(scene, path);
		}

		/// <summary>
		/// Boot first, then Menu, then the game's scenes in the order given. Boot and Menu are the scenes <see cref="BuildBoot"/> and
		/// <see cref="BuildMenu"/> last wrote (their default paths otherwise). The Boot and Menu scenes must exist.
		/// </summary>
		public static void SetBuildOrder(params string[] gameScenes)
		{
			SetBuildOrder(_bootPath, _menuPath, gameScenes);
		}

		/// <summary>Like <see cref="SetBuildOrder(string[])"/> with the Boot and Menu scenes at the paths given.</summary>
		public static void SetBuildOrder(string bootPath, string menuPath, params string[] gameScenes)
		{
			var scenes = new List<EditorBuildSettingsScene>
			{
				new EditorBuildSettingsScene(bootPath, true),
				new EditorBuildSettingsScene(menuPath, true),
			};
			foreach (var path in gameScenes) scenes.Add(new EditorBuildSettingsScene(path, true));
			EditorBuildSettings.scenes = scenes.ToArray();
		}

		/// <summary>
		/// Names the game and sets what Android and iOS need: the application id, version, landscape, 64-bit IL2CPP, Android 8 and iOS 15
		/// or newer, and the internet permission that online play and updates use. <paramref name="applicationId"/> looks like
		/// <c>com.temnorid.hippodrome</c>.
		/// </summary>
		public static void ApplyPlatformSettings(string company, string productName, string applicationId, string version)
		{
			ApplyPlatformSettings(company, productName, applicationId, version, landscape: true, AndroidArchitecture.ARM64);
		}

		/// <summary>
		/// Like <see cref="ApplyPlatformSettings(string, string, string, string)"/>, with the orientation (landscape, or portrait for
		/// phone-first games) and the Android architectures chosen by the game.
		/// </summary>
		public static void ApplyPlatformSettings(string company, string productName, string applicationId, string version, bool landscape, AndroidArchitecture architectures)
		{
			PlayerSettings.companyName = company;
			PlayerSettings.productName = productName;
			PlayerSettings.bundleVersion = version;

			PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, applicationId);
			PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, applicationId);

			PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
			PlayerSettings.Android.targetArchitectures = architectures == AndroidArchitecture.None ? AndroidArchitecture.ARM64 : architectures;
			PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
			PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
			PlayerSettings.Android.forceInternetPermission = true;
			PlayerSettings.Android.bundleVersionCode = VersionCode(version);

			PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
			PlayerSettings.iOS.targetOSVersionString = "15.0";
			PlayerSettings.iOS.buildNumber = VersionCode(version).ToString();

			PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
			PlayerSettings.allowedAutorotateToPortrait = !landscape;
			PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
			PlayerSettings.allowedAutorotateToLandscapeLeft = landscape;
			PlayerSettings.allowedAutorotateToLandscapeRight = landscape;
		}

		/// <summary>
		/// 1.2.3 becomes 1002003, so each release has a higher version code than the one before, also when a part passes 99
		/// (0.100.0 is above 0.99.0). Minor and patch go up to 999. Codes are higher than the old 10203 scheme for every version.
		/// </summary>
		public static int VersionCode(string version)
		{
			var text = (version ?? "0.0.0").Trim().TrimStart('v', 'V');
			var cut = text.IndexOfAny(new[] { '-', '+', ' ' });
			if (cut >= 0) text = text.Substring(0, cut);
			var parts = text.Split('.');
			int Part(int i, int max) => i < parts.Length && int.TryParse(parts[i], out var n) ? UnityEngine.Mathf.Clamp(n, 0, max) : 0;
			return Part(0, 2099) * 1000000 + Part(1, 999) * 1000 + Part(2, 999);
		}

		/// <summary>Builds an Android package. <paramref name="bundle"/> makes an .aab for Google Play instead of an .apk.</summary>
		public static bool BuildAndroid(string outputPath, bool bundle = false)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
			EditorUserBuildSettings.buildAppBundle = bundle;
			var options = new BuildPlayerOptions
			{
				scenes = EnabledScenes(),
				locationPathName = outputPath,
				target = BuildTarget.Android,
				options = BuildOptions.None,
			};
			var report = BuildPipeline.BuildPlayer(options);
			Debug.Log("[Shell] Android build " + report.summary.result + ", " + report.summary.totalSize / (1024 * 1024) + " MB, " + report.summary.totalErrors + " errors");
			return report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
		}

		/// <summary>Exports an Xcode project to open on a Mac. Only possible where the editor has iOS build support.</summary>
		public static bool ExportIos(string outputFolder)
		{
			Directory.CreateDirectory(outputFolder);
			var options = new BuildPlayerOptions
			{
				scenes = EnabledScenes(),
				locationPathName = outputFolder,
				target = BuildTarget.iOS,
				options = BuildOptions.None,
			};
			var report = BuildPipeline.BuildPlayer(options);
			Debug.Log("[Shell] iOS export " + report.summary.result);
			return report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
		}

		static string[] EnabledScenes()
		{
			var list = new List<string>();
			foreach (var scene in EditorBuildSettings.scenes)
				if (scene.enabled) list.Add(scene.path);
			return list.ToArray();
		}
	}
}
