// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.Archangels.Editor
{
    /// <summary>Explicit no-code Windows task setup and read-only machine status, separate from role generation.</summary>
    public static class ArchangelsQueueWorkerEditor
    {
        /// <summary>Starts one explicitly selected setup action in Windows PowerShell; it never installs GitFlow or runs on window opening.</summary>
        public static string LaunchSetup(string projectRoot, string action)
        {
            if (Array.IndexOf(new[] { "Install", "Update", "Enable", "Disable", "ConfigureCredentials" }, action) < 0) throw new ArgumentException("Unsupported queue setup action.", nameof(action));
            if (Application.platform != RuntimePlatform.WindowsEditor) throw new InvalidOperationException("The boot worker requires Windows.");
            if ((action == "Install" || action == "Enable") && !ArchangelsQueueSupport.Installed) throw new InvalidOperationException(ArchangelsQueueSupport.Status);
            var package = PackageInfo.FindForAssembly(typeof(ArchangelsWindow).Assembly);
            if (package == null) throw new InvalidOperationException("Resolve Archangels as a package before using its setup controls.");
            string script = Path.Combine(package.resolvedPath, "Tools~", "QueueWorker", "Setup-QueueWorker.ps1");
            if (!File.Exists(script)) throw new FileNotFoundException("The owning queue setup script is unavailable.", script);
            string shell = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe");
            var launch = new ProcessStartInfo(shell, "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\" -Action " + action + " -ProjectRoot \"" + Path.GetFullPath(projectRoot) + "\"")
            { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = package.resolvedPath };
            using (var process = Process.Start(launch))
                return "Setup requested (" + action + "), process " + process.Id + ". Refresh worker status to inspect the actual result. Administrator access is required for boot setup. Credential configuration uses Windows' protected prompt; never enter a password in chat.";
        }

        /// <summary>Reads bounded recorded heartbeat/setup data without querying a queue or claiming current process liveness.</summary>
        public static string ReadStatus(string projectRoot)
        {
            try { return ReadStatusCore(projectRoot); }
            catch (Exception error) { return "Unavailable: machine worker status was preserved. " + error.Message; }
        }

        /// <summary>Validates this game's machine-record identity before reading its recorded status.</summary>
        private static string ReadStatusCore(string projectRoot)
        {
            string leaf = new DirectoryInfo(Path.GetFullPath(projectRoot)).Name;
            string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "GeurtsGameForge", "Archangels", leaf);
            string config = Path.Combine(directory, "config.json");
            if (!File.Exists(config)) return "Not configured for this project. Saving/generating roles does not install a worker. Explicit Install and Start requires an already configured supported game runner and installed GitFlow.";
            string configuration = ReadBounded(config);
            var identity = JsonUtility.FromJson<MachineConfiguration>(configuration);
            if (identity == null || !string.Equals(Path.GetFullPath(identity.repo), Path.GetFullPath(projectRoot), StringComparison.OrdinalIgnoreCase)) return "Machine configuration belongs to another project; preserved.";
            string status = Path.Combine(directory, "status.json");
            string result = File.Exists(status) ? "Recorded worker status (heartbeat time matters; process liveness is not independently checked here):\n" + ReadBounded(status) : "Configured; no worker heartbeat recorded.";
            string setup = Path.Combine(directory, "setup-result.json");
            if (File.Exists(setup)) result += "\nLast setup action:\n" + ReadBounded(setup);
            return result;
        }

        /// <summary>Reads only small local JSON status files with strict UTF-8 and no credentials.</summary>
        private static string ReadBounded(string path)
        {
            if (new FileInfo(path).Length > 128 * 1024) throw new IOException("Machine status file exceeds its supported size: " + path);
            return File.ReadAllText(path, new System.Text.UTF8Encoding(false, true));
        }

        /// <summary>Minimal read-only identity projection; unknown configuration fields are never rewritten.</summary>
        [Serializable]
        private sealed class MachineConfiguration
        {
            public string repo = "";
        }
    }
}
