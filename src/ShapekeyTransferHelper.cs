using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using ShapekeyTransferHelper.Gui;

namespace ShapekeyTransferHelper;

[BepInPlugin("dev.meido.com3d2.shapekeytransferhelper", MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public partial class ShapekeyTransferHelper : BaseUnityPlugin {
	private const string DefaultBlenderPath = @"C:\Program Files\Blender Foundation\Blender 3.3\blender.exe";
	private static readonly string PluginPath = Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME);
	private static readonly string ScriptPath = Path.Combine(PluginPath, "shapekey_transfer.py");
	private static readonly string ConfigDirectory = Path.Combine(Paths.ConfigPath, MyPluginInfo.PLUGIN_NAME);
	private static readonly string SourceBodyBasePath = Path.Combine(ConfigDirectory, "source_body.model");

	private static readonly HashSet<string> BaseShapekeys = new() {
		"arml",
		"hara",
		"munel",
		"munes",
		"munetare",
		"regfat",
		"regmeet",
	};

	private readonly ConfigEntry<string> _configBlenderPath;
	private readonly ConfigEntry<string> _configExportDirectory;
	private readonly ConfigEntry<bool> _configUseBlendFile;

	private bool _hasBlenderExecutable;
	private bool _hasSourceBody;

	private ShapekeyTransferHelper() {
		_configBlenderPath = Config.Bind("General", "BlenderPath", DefaultBlenderPath, "Path to Blender executable");
		_configExportDirectory = Config.Bind("General", "ExportDirectory", "exports", "Path relative to the game directory where shaped models will be exported");
		_configUseBlendFile = Config.Bind("General", "UseBlendFile", true, "Save source body as .blend instead of exporting as .model");

		_configBlenderPath.SettingChanged += (o, e) => CheckPaths();
		_configUseBlendFile.SettingChanged += (o, e) => CheckPaths();

		_window = new GuiWindow(MyPluginInfo.PLUGIN_NAME.GetHashCode(), WindowFunction, 550, 500, "Shapekey Transfer Helper");

		for (var i = 0; TBody.m_strDefSlotName[i] != "end"; i += TBody.strSlotNameItemCnt) {
			BodySlots.Add(TBody.m_strDefSlotName[i]);
		}
	}

	private string BlenderPath => _configBlenderPath.Value;
	private string ExportDirectory => _configExportDirectory.Value;
	private string SourceBodyPath => _configUseBlendFile.Value ? Path.ChangeExtension(SourceBodyBasePath, ".blend") : SourceBodyBasePath;

	private void CheckPaths() {
		_hasBlenderExecutable = !BlenderPath.IsNullOrWhiteSpace() && File.Exists(BlenderPath);
		_hasSourceBody = File.Exists(SourceBodyPath);
	}

	private void TransferShapekeys(string targetFileName) {
		ExportModel(targetFileName);
		Logger.LogDebug($"Transferring shapekeys from source body to {targetFileName}...");
		StartShapekeyTransfer("transfer", SourceBodyPath, Path.Combine(ExportDirectory, targetFileName));
	}

	private void CreateSourceBody(string sourceModel, string[] shapekeys) {
		if (!Directory.Exists(ConfigDirectory)) {
			Directory.CreateDirectory(ConfigDirectory);
		}
		ExportModel(sourceModel, SourceBodyBasePath);
		var process = StartCreateSourceBody(SourceBodyBasePath, shapekeys, false, !_configUseBlendFile.Value);
		if (_configUseBlendFile.Value) {
			// save .blend in a separate step to work around Blender including lots of garbage data
			process.Exited += (o, e) => {
				var exitCode = process.ExitCode;
				process.Dispose();
				if (exitCode == 0) {
					var process2 = StartCreateSourceBody(SourceBodyBasePath);
					process2.Exited += (o, e) => {
						File.Delete(SourceBodyBasePath);
					};
				}
			};
		} else {
			// delete blend file if using model file, avoiding confusion when switching back to blend file
			File.Delete(Path.ChangeExtension(SourceBodyBasePath, ".blend"));
		}
	}

	private void ExportModel(string filename, string destinationPath = null) {
		if (destinationPath == null && !Directory.Exists(ExportDirectory)) {
			Directory.CreateDirectory(ExportDirectory);
		}
		destinationPath ??= Path.Combine(ExportDirectory, filename);
		Logger.LogDebug($"Exporting {filename} to {destinationPath}...");
		using var file = GameUty.FileOpen(filename);
		File.WriteAllBytes(destinationPath, file.ReadAll());
	}

	private Process StartCreateSourceBody(string sourcePath, string[] shapekeys = null, bool asBlend = true, bool dispose = false) {
		var targetPath = sourcePath;
		if (asBlend) {
			targetPath = Path.ChangeExtension(targetPath, ".blend");
		}
		Logger.LogDebug($"Saving source body to {targetPath}...");
		return StartShapekeyTransfer("export", sourcePath, targetPath, shapekeys, dispose);
	}

	private Process StartShapekeyTransfer(string command, string sourcePath, string targetPath, string[] shapekeys = null, bool dispose = true) {
		var args = new string[] {
			"--background",
			"--python-exit-code 1",
			$"--python \"{ScriptPath}\"",
			"--",
			command,
			shapekeys != null ? string.Join(" ", shapekeys.Select(e => $"--shapekeys {e}").ToArray()) : string.Empty,
			$"\"{sourcePath}\"",
			$"\"{targetPath}\"",
		};

		var process = new Process {
			EnableRaisingEvents = true,
			StartInfo = new() {
				FileName = BlenderPath,
				Arguments = string.Join(" ", args),
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
			},
		};

		process.OutputDataReceived += (o, e) => Logger.LogWarning(e.Data);
		process.ErrorDataReceived += (o, e) => {
			if (e.Data != null) {
				Logger.LogError(e.Data);
			}
		};
		process.Exited += (o, e) => {
			_isProcessing = false;
			// dispose before MessageBox, since that blocks execution
			var exitCode = process.ExitCode;
			if (dispose) {
				process.Dispose();
			}
			if (exitCode != 0) {
				ErrorMessageBox("Blender script terminated unexpectedly. Check log for detailed information.");
			}
			CheckPaths();
		};

		process.Start();
		process.BeginOutputReadLine();
		process.BeginErrorReadLine();

		if (!process.HasExited) {
			_isProcessing = true;
		}

		return process;
	}

	private void ErrorMessageBox(string message) {
		NUty.WinMessageBox(NUty.GetWindowHandle(), message, MyPluginInfo.PLUGIN_NAME, 0x0010);
	}
}
