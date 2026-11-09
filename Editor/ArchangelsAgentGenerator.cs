// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Geurts.GameForge.Archangels.Editor
{
    /// <summary>Read-only actual generation state, never a claim that an agent has started.</summary>
    public sealed class ArchangelsGenerationStatus
    {
        public int EnabledRoles { get; internal set; }
        public int ReadyRoles { get; internal set; }
        public int PendingChanges { get; internal set; }
        public int Conflicts { get; internal set; }
        public string[] Findings { get; internal set; } = Array.Empty<string>();
        public bool Ready => EnabledRoles > 0 && PendingChanges == 0 && Conflicts == 0 && ReadyRoles == EnabledRoles;
    }

    /// <summary>Generates bounded native Codex files while preserving unrelated routes and custom definitions.</summary>
    public static class ArchangelsAgentGenerator
    {
        private const string OwnershipPrefix = "# GEURTS-ARCHANGELS format=1 sha256=";
        private static readonly UTF8Encoding Encoding = new UTF8Encoding(false, true);

        /// <summary>Renders one deterministic TOML definition with JSON-compatible escaped basic strings.</summary>
        public static string Render(ArchangelsSettings settings, ArchangelsRoleSettings role, string commonInstructions, string roleInstructions)
        {
            string failure = settings.ValidateSettings();
            if (failure != null) throw new InvalidDataException(failure);
            if (!settings.roles.Contains(role)) throw new ArgumentException("The role must belong to this settings draft.", nameof(role));
            string instructions = commonInstructions + "\n\n" + roleInstructions + "\n\nProject configuration (project-specific data):\n" +
                "Project name: " + settings.projectName + "\nNotion GDD: " + (settings.notionGameDesignLink == "" ? "Not configured" : settings.notionGameDesignLink) +
                "\nNotion task board: " + (settings.notionTaskBoardLink == "" ? "Not configured" : settings.notionTaskBoardLink) +
                "\nProject rules:\n" + settings.projectRules + "\nAdditional role direction:\n" + role.additionalInstructions;
            string payload = "name = " + Quote("geurts_" + role.identifier) + "\r\n" +
                "description = " + Quote(Description(role.identifier)) + "\r\n" +
                "developer_instructions = " + Quote(Normalize(instructions)) + "\r\n";
            return OwnershipPrefix + Fingerprint(Encoding.GetBytes(payload)) + "\r\n" + payload;
        }

        /// <summary>Preflights all six exact targets, then writes changed owned files; never changes native routes or Codex configuration.</summary>
        /// <remarks>A late I/O failure can leave earlier files changed. The exception names completed paths; a rerun recognizes intact managed files.</remarks>
        public static string Generate(string projectRoot, ArchangelsSettings settings, string definitionRoot)
        {
            string root = Path.GetFullPath(projectRoot);
            string failure = settings.ValidateSettings();
            if (failure != null) throw new InvalidDataException(failure);
            ArchangelsQueueSupport.RequireInstalledIfSelected(settings);
            foreach (string required in new[] { "Assets", "Packages", "ProjectSettings" })
                if (!Directory.Exists(Path.Combine(root, required))) throw new InvalidDataException("Select a Unity project containing Assets, Packages and ProjectSettings: " + root);
            string destination = Path.Combine(root, ".codex", "agents");
            CheckedPath(root, destination);
            string common = File.ReadAllText(Path.Combine(definitionRoot, "Common.md"), Encoding);
            var changes = new List<GeneratedChange>();
            // Inspect every owned target before making any mutation, including disabled definitions.
            foreach (var role in settings.roles)
            {
                string path = Path.Combine(destination, "geurts_" + role.identifier + ".toml");
                CheckedPath(root, path);
                if (role.enabled) CheckedPath(root, path + "." + new string('0', 32) + ".tmp");
                byte[] original = ReadExisting(path);
                if (original != null && !Owned(original)) throw new IOException("Custom, modified or unsupported file preserved: " + path + ". Move your custom definition to another name, or preserve it elsewhere and explicitly remove this conflicting file before generating.");
                byte[] replacement = role.enabled ? Encoding.GetBytes(Render(settings, role, common,
                    File.ReadAllText(Path.Combine(definitionRoot, role.identifier + ".md"), Encoding))) : null;
                changes.Add(new GeneratedChange { Path = path, Original = original, Replacement = replacement });
            }
            int written = 0, removed = 0, unchanged = 0;
            var completed = new List<string>();
            try
            {
                if (changes.Any(change => change.Replacement != null)) { CheckedPath(root, destination); Directory.CreateDirectory(destination); }
                foreach (var change in changes)
                {
                    if (Equal(change.Original, change.Replacement)) { unchanged++; continue; }
                    CheckedPath(root, change.Path);
                    if (!Equal(ReadExisting(change.Path), change.Original)) throw new IOException("File changed after preflight: " + change.Path);
                    if (change.Replacement == null) { File.Delete(change.Path); removed++; }
                    else { Promote(root, change); written++; }
                    completed.Add(change.Path);
                }
            }
            catch (Exception error)
            {
                throw new IOException("Generation did not complete. Earlier changed targets: " + (completed.Count == 0 ? "none" : string.Join(", ", completed)) + ". " + error.Message, error);
            }
            return "Complete: " + written + " written, " + removed + " unchanged owned disabled definitions removed, " + unchanged + " unchanged. No agents started; no Notion connection made.";
        }

        /// <summary>Reads every fixed owned target and compares actual bytes with the current saved definitions without creating files.</summary>
        public static ArchangelsGenerationStatus Inspect(string projectRoot, ArchangelsSettings settings, string definitionRoot)
        {
            var status = new ArchangelsGenerationStatus(); var findings = new List<string>();
            try
            {
                string failure = settings.ValidateSettings(); if (failure != null) throw new InvalidDataException(failure);
                string root = Path.GetFullPath(projectRoot), destination = Path.Combine(root, ".codex", "agents"); CheckedPath(root, destination);
                string common = File.ReadAllText(Path.Combine(definitionRoot, "Common.md"), Encoding);
                foreach (var role in settings.roles)
                {
                    string path = Path.Combine(destination, "geurts_" + role.identifier + ".toml"); CheckedPath(root, path);
                    if (role.enabled) CheckedPath(root, path + "." + new string('0', 32) + ".tmp");
                    if (role.enabled) status.EnabledRoles++;
                    byte[] original = ReadExisting(path);
                    if (original != null && !Owned(original)) { status.Conflicts++; findings.Add("Custom/modified file preserved: " + Path.GetFileName(path)); continue; }
                    byte[] expected = role.enabled ? Encoding.GetBytes(Render(settings, role, common, File.ReadAllText(Path.Combine(definitionRoot, role.identifier + ".md"), Encoding))) : null;
                    if (!Equal(original, expected)) { status.PendingChanges++; findings.Add(role.enabled ? "Generate/update " + Path.GetFileName(path) : "Remove unchanged disabled " + Path.GetFileName(path)); }
                    else if (role.enabled) status.ReadyRoles++;
                }
            }
            catch (Exception error) { status.Conflicts++; findings.Add(error.Message); }
            status.Findings = findings.ToArray(); return status;
        }

        /// <summary>Creates a same-directory temporary file and rechecks expected bytes and path ownership before promotion.</summary>
        private static void Promote(string root, GeneratedChange change)
        {
            string temporary = change.Path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            CheckedPath(root, temporary);
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { stream.Write(change.Replacement, 0, change.Replacement.Length); stream.Flush(true); }
                CheckedPath(root, change.Path); CheckedPath(root, temporary);
                if (!Equal(ReadExisting(change.Path), change.Original)) throw new IOException("File changed while generating: " + change.Path);
                if (change.Original == null) File.Move(temporary, change.Path);
                else File.Replace(temporary, change.Path, null);
                if (!Equal(ReadExisting(change.Path), change.Replacement)) throw new IOException("Generated file verification failed: " + change.Path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        /// <summary>Rejects overlong paths, escaped destinations, linked ancestors and directory collisions.</summary>
        private static void CheckedPath(string root, string path)
        {
            string fullPath = Path.GetFullPath(path);
            string fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (fullPath.Length > 259) throw new IOException("Path exceeds 259 characters (" + fullPath.Length + "): " + fullPath);
            if (!fullPath.Equals(fullRoot, StringComparison.OrdinalIgnoreCase) && !fullPath.StartsWith(fullRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Target is outside the selected project: " + fullPath);
            for (string current = fullPath; current != null; current = Path.GetDirectoryName(current))
            {
                try
                {
                    if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) throw new IOException("Linked path preserved: " + current);
                }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
            }
        }

        /// <summary>Reads a supported bounded file, distinguishing missing files from conflicting directories.</summary>
        private static byte[] ReadExisting(string path)
        {
            if (Directory.Exists(path)) throw new IOException("A directory occupies the role file: " + path);
            if (!File.Exists(path)) return null;
            if (new FileInfo(path).Length > 1024 * 1024) throw new IOException("Role file exceeds 1 MiB: " + path);
            return File.ReadAllBytes(path);
        }

        /// <summary>Accepts only format-one files whose full payload still matches their own generation fingerprint.</summary>
        private static bool Owned(byte[] bytes)
        {
            string content;
            try { content = Encoding.GetString(bytes); } catch (DecoderFallbackException) { return false; }
            int boundary = content.IndexOf("\r\n", StringComparison.Ordinal);
            if (boundary < 0 || !content.StartsWith(OwnershipPrefix, StringComparison.Ordinal)) return false;
            string fingerprint = content.Substring(OwnershipPrefix.Length, boundary - OwnershipPrefix.Length);
            return Regex.IsMatch(fingerprint, "^[a-f0-9]{64}$") && fingerprint == Fingerprint(Encoding.GetBytes(content.Substring(boundary + 2)));
        }

        /// <summary>Compares complete byte arrays, retaining null as an expected absent state.</summary>
        private static bool Equal(byte[] first, byte[] second) => first == null ? second == null : second != null && first.SequenceEqual(second);

        /// <summary>Computes a stable lowercase SHA-256 for preservation checks.</summary>
        private static string Fingerprint(byte[] bytes)
        {
            using (var algorithm = SHA256.Create()) return BitConverter.ToString(algorithm.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        /// <summary>Normalizes instruction newlines before escaping them into a TOML basic string.</summary>
        private static string Normalize(string value) => value.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd();

        /// <summary>Escapes quotes, backslashes, newlines and all control characters without multiline-delimiter injection.</summary>
        private static string Quote(string value)
        {
            var output = new StringBuilder("\"");
            foreach (char character in value)
            {
                if (character == '"') output.Append("\\\"");
                else if (character == '\\') output.Append("\\\\");
                else if (character < 32 || character == 127) output.Append("\\u" + ((int)character).ToString("X4"));
                else output.Append(character);
            }
            return output.Append('"').ToString();
        }

        /// <summary>Supplies short role selection hints for Codex without assigning models or permissions.</summary>
        private static string Description(string identifier)
        {
            switch (identifier)
            {
                case "lead_developer": return "Interview the human coordinator, maintain Notion design and tasks, and coordinate ready work.";
                case "programmer": return "Implement one bounded approved task while preserving design and existing work.";
                case "forge_specialist": return "Inspect current Forge documentation, reuse, dependencies and compliance before, during and after coding.";
                case "tester": return "Verify task requirements and regressions, report bugs and unverified gameplay.";
                case "reviewer": return "Review a concrete candidate against requirements, design, Forge guidance and test evidence.";
                case "gitflow_queue_steward": return "Optional queue diagnosis and authorized bounded recovery; continuous operation requires a separately configured running host.";
                default: throw new ArgumentException("Unsupported role: " + identifier);
            }
        }

        /// <summary>One exact target's expected original and requested replacement bytes; null means absent.</summary>
        private sealed class GeneratedChange
        {
            public string Path;
            public byte[] Original;
            public byte[] Replacement;
        }
    }
}
