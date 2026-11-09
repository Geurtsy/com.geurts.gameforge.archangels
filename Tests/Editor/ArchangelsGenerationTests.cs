// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Text;
using Geurts.GameForge.Archangels.Editor;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.UIElements;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.Archangels.Tests
{
    /// <summary>Focused regression checks for the material data-loss, escaping, persistence and optional-dependency boundaries.</summary>
    public sealed class ArchangelsGenerationTests
    {
        private string _root;
        private string Definitions => Path.Combine(PackageInfo.FindForAssembly(typeof(ArchangelsWindow).Assembly).resolvedPath, "RoleDefinitions~");

        /// <summary>Creates an explicitly disposable fake project for narrow generator/store acceptance.</summary>
        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetFullPath("Temp"), "Archangels_" + Guid.NewGuid().ToString("N"));
            foreach (string child in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(_root, child));
        }

        /// <summary>Removes only this test's verified temporary project after preserving durable validation exports elsewhere.</summary>
        [TearDown]
        public void TearDown()
        {
            string temporary = Path.GetFullPath("Temp") + Path.DirectorySeparatorChar;
            Assert.That(_root.StartsWith(temporary, StringComparison.OrdinalIgnoreCase));
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        /// <summary>Checks actual core file creation, repeatability, unrelated preservation and unchanged-disabled removal.</summary>
        [Test]
        public void GenerationIsIdempotentAndPreservesUnrelatedFiles()
        {
            string agents = Path.Combine(_root, ".codex", "agents"); Directory.CreateDirectory(agents);
            File.WriteAllText(Path.Combine(agents, "my_custom.toml"), "custom");
            File.WriteAllText(Path.Combine(_root, "AGENTS.md"), "native user route");
            var settings = new ArchangelsSettings();
            Assert.That(ArchangelsAgentGenerator.Generate(_root, settings, Definitions), Does.Contain("5 written"));
            string programmer = Path.Combine(agents, "geurts_programmer.toml"); byte[] original = File.ReadAllBytes(programmer);
            Assert.That(ArchangelsAgentGenerator.Generate(_root, settings, Definitions), Does.Contain("0 written"));
            Assert.That(File.ReadAllBytes(programmer), Is.EqualTo(original));
            settings.roles.Single(role => role.identifier == "programmer").enabled = false;
            Assert.That(ArchangelsAgentGenerator.Generate(_root, settings, Definitions), Does.Contain("1 unchanged owned disabled definitions removed"));
            Assert.That(File.Exists(programmer), Is.False);
            Assert.That(File.ReadAllText(Path.Combine(agents, "my_custom.toml")), Is.EqualTo("custom"));
            Assert.That(File.ReadAllText(Path.Combine(_root, "AGENTS.md")), Is.EqualTo("native user route"));
        }

        /// <summary>Proves custom/modified targets prevent all planned writes, including changes to earlier core roles.</summary>
        [Test]
        public void ModifiedRoleConflictsBeforeAnyTargetWrite()
        {
            var settings = new ArchangelsSettings(); ArchangelsAgentGenerator.Generate(_root, settings, Definitions);
            string agents = Path.Combine(_root, ".codex", "agents");
            string lead = Path.Combine(agents, "geurts_lead_developer.toml"); byte[] before = File.ReadAllBytes(lead);
            string reviewer = Path.Combine(agents, "geurts_reviewer.toml"); File.AppendAllText(reviewer, "# custom change\r\n");
            byte[] custom = File.ReadAllBytes(reviewer); settings.projectName = "Changed project";
            Assert.Throws<IOException>(() => ArchangelsAgentGenerator.Generate(_root, settings, Definitions));
            Assert.That(File.ReadAllBytes(lead), Is.EqualTo(before)); Assert.That(File.ReadAllBytes(reviewer), Is.EqualTo(custom));
        }

        /// <summary>Checks create-if-missing collisions and partial-file ownership are refused without replacing content.</summary>
        [Test]
        public void CustomFileAndDirectoryCollisionsArePreserved()
        {
            string agents = Path.Combine(_root, ".codex", "agents"); Directory.CreateDirectory(agents);
            string lead = Path.Combine(agents, "geurts_lead_developer.toml"); File.WriteAllText(lead, "not generated");
            Assert.Throws<IOException>(() => ArchangelsAgentGenerator.Generate(_root, new ArchangelsSettings(), Definitions));
            Assert.That(File.ReadAllText(lead), Is.EqualTo("not generated")); File.Delete(lead); Directory.CreateDirectory(lead);
            Assert.Throws<IOException>(() => ArchangelsAgentGenerator.Generate(_root, new ArchangelsSettings(), Definitions));
            Assert.That(Directory.Exists(lead), Is.True);
        }

        /// <summary>Checks predictable temporary-path overflow before even the output directory can be created.</summary>
        [Test]
        public void OverlongTemporaryPathsFailBeforeMutation()
        {
            string nested = Path.Combine(_root, new string('x', 125));
            foreach (string child in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(nested, child));
            Assert.Throws<IOException>(() => ArchangelsAgentGenerator.Generate(nested, new ArchangelsSettings(), Definitions));
            Assert.That(Directory.Exists(Path.Combine(nested, ".codex")), Is.False);
        }

        /// <summary>Uses a real isolated Windows junction to prove generation never writes through a linked output ancestor.</summary>
        [Test]
        public void LinkedOutputAncestorIsPreservedWithoutWriting()
        {
            string elsewhere = Path.Combine(_root, "Elsewhere"); Directory.CreateDirectory(elsewhere);
            string link = Path.Combine(_root, ".codex");
            var launch = new System.Diagnostics.ProcessStartInfo(Environment.GetEnvironmentVariable("ComSpec"),
                "/d /c mklink /J \"" + link + "\" \"" + elsewhere + "\"")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            using (var process = System.Diagnostics.Process.Start(launch))
            { Assert.That(process.WaitForExit(10000), Is.True); Assert.That(process.ExitCode, Is.Zero, process.StandardError.ReadToEnd()); }
            try
            {
                Assert.Throws<IOException>(() => ArchangelsAgentGenerator.Generate(_root, new ArchangelsSettings(), Definitions));
                Assert.That(Directory.GetFileSystemEntries(elsewhere), Is.Empty);
            }
            finally { if (Directory.Exists(link)) Directory.Delete(link, false); }
        }

        /// <summary>Exercises actual God unknown-field/enabled preservation and malformed/newer-settings rejection.</summary>
        [Test]
        public void GodStoreRetainsSettingsAndRejectsUnsupportedPayloads()
        {
            string root = Path.Combine(_root, "ProjectSettings", "GeurtsGameForge"); var store = new BrickSettingsStore(root);
            store.SaveJson(ArchangelsBrick.PackageIdentity, "{\"formatVersion\":1,\"futureField\":{\"value\":42}}");
            store.SetEnabled(ArchangelsBrick.PackageIdentity, false);
            var value = store.Load<ArchangelsSettings>(ArchangelsBrick.PackageIdentity); value.projectName = "Team game";
            store.Save(ArchangelsBrick.PackageIdentity, value);
            Assert.That(store.Read(ArchangelsBrick.PackageIdentity).json, Does.Contain("futureField"));
            Assert.That(store.Read(ArchangelsBrick.PackageIdentity).enabled, Is.False);
            string path = Path.Combine(root, ArchangelsBrick.PackageIdentity + ".json");
            File.WriteAllText(path, "malformed saved bytes"); byte[] before = File.ReadAllBytes(path);
            Assert.Throws<InvalidDataException>(() => store.Save(ArchangelsBrick.PackageIdentity, new ArchangelsSettings()));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
            Assert.Throws<InvalidDataException>(() => BrickSettingsStore.ValidateJson<ArchangelsSettings>("{\"formatVersion\":2}"));
        }

        /// <summary>Rejects unsupported field shapes, duplicate role identities and credential-like Notion URL shapes.</summary>
        [Test]
        public void SettingsValidateBoundariesAndOptionalRoleDefaults()
        {
            var settings = new ArchangelsSettings(); Assert.That(settings.ValidateSettings(), Is.Null);
            Assert.That(settings.roles.Single(role => role.identifier == ArchangelsQueueSupport.RoleIdentity).enabled, Is.False);
            settings.notionGameDesignLink = "https://secret@notion.so/page"; Assert.That(settings.ValidateSettings(), Is.Not.Null);
            settings.notionGameDesignLink = "https://workspace.notion.site/page"; Assert.That(settings.ValidateSettings(), Is.Null);
            settings.roles[1].identifier = settings.roles[0].identifier; Assert.That(settings.ValidateSettings(), Is.Not.Null);
            Assert.Throws<InvalidDataException>(() => BrickSettingsStore.ValidateJson<ArchangelsSettings>("{\"roles\":false}"));
        }

        /// <summary>Exercises the actual absent optional-package admission, leaving core generation usable.</summary>
        [Test]
        public void MissingGitFlowBlocksOnlySelectedQueueRole()
        {
            Assert.That(ArchangelsQueueSupport.Installed, Is.False, "This acceptance fixture intentionally omits optional GitFlow.");
            var settings = new ArchangelsSettings(); ArchangelsAgentGenerator.Generate(_root, settings, Definitions);
            settings.roles.Single(role => role.identifier == ArchangelsQueueSupport.RoleIdentity).enabled = true;
            Assert.Throws<InvalidOperationException>(() => ArchangelsAgentGenerator.Generate(_root, settings, Definitions));
            Assert.That(File.Exists(Path.Combine(_root, ".codex", "agents", "geurts_gitflow_queue_steward.toml")), Is.False);
        }

        /// <summary>Exports actual renderer output for an independent TOML parser and ready-to-use distribution.</summary>
        [Test]
        public void ExportRealRendererOutputForIndependentParsing()
        {
            string output = Path.GetFullPath("Evidence/Generated"); Directory.CreateDirectory(output);
            var settings = new ArchangelsSettings();
            string common = File.ReadAllText(Path.Combine(Definitions, "Common.md"));
            foreach (var role in settings.roles)
                File.WriteAllText(Path.Combine(output, "geurts_" + role.identifier + ".toml"), ArchangelsAgentGenerator.Render(settings, role, common, File.ReadAllText(Path.Combine(Definitions, role.identifier + ".md"))), new UTF8Encoding(false));
            settings.projectName = "Quotes \"\"\" and C:\\game\nline";
            settings.projectRules = "TOML \\\"\"\"\nname = \"injected\"\u0000\tðŸ˜€";
            File.WriteAllText(Path.Combine(output, "escaping.toml"), ArchangelsAgentGenerator.Render(settings, settings.roles[0], common, "role instructions"), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(output, "expected-rules.txt"), settings.projectRules, new UTF8Encoding(false));
        }

        /// <summary>Checks visible setup status uses actual current files and never creates targets while inspecting.</summary>
        [Test]
        public void SetupStatusTracksMissingReadyStaleAndConflictWithoutWriting()
        {
            var settings = new ArchangelsSettings(); var missing = ArchangelsAgentGenerator.Inspect(_root, settings, Definitions);
            Assert.That(missing.Ready, Is.False); Assert.That(missing.PendingChanges, Is.EqualTo(5));
            Assert.That(Directory.Exists(Path.Combine(_root, ".codex")), Is.False);
            ArchangelsAgentGenerator.Generate(_root, settings, Definitions);
            Assert.That(ArchangelsAgentGenerator.Inspect(_root, settings, Definitions).Ready, Is.True);
            settings.projectName = "New saved project name";
            Assert.That(ArchangelsAgentGenerator.Inspect(_root, settings, Definitions).PendingChanges, Is.EqualTo(5));
            string lead = Path.Combine(_root, ".codex", "agents", "geurts_lead_developer.toml"); File.AppendAllText(lead, "#custom"); byte[] before = File.ReadAllBytes(lead);
            var conflict = ArchangelsAgentGenerator.Inspect(_root, settings, Definitions);
            Assert.That(conflict.Ready, Is.False); Assert.That(conflict.Conflicts, Is.EqualTo(1));
            Assert.That(File.ReadAllBytes(lead), Is.EqualTo(before));
        }

        /// <summary>Builds and disposes the actual hidden Toolkit/Odin window without desktop interaction or claiming pixel acceptance.</summary>
        [Test]
        public void HiddenWindowProvidesExplicitActionsAndCleansUp()
        {
            var window = ScriptableObject.CreateInstance<ArchangelsWindow>();
            try
            {
                window.CreateGUI();
                Assert.That(window.rootVisualElement.Query<UnityEngine.UIElements.Button>().ToList().Select(button => button.text), Does.Contain("Save Settings"));
                Assert.That(window.rootVisualElement.Query<UnityEngine.UIElements.Button>().ToList().Select(button => button.text), Does.Contain("Generate Agent Files"));
                Assert.That(window.rootVisualElement.Query<UnityEngine.UIElements.Button>().ToList().Select(button => button.text), Does.Contain("Copy Start Request"));
                Assert.That(window.rootVisualElement.Query<UnityEngine.UIElements.HelpBox>().ToList().Any(box => box.text.Contains("You do not need to find or paste any role definitions")), Is.True);
                Assert.That(window.rootVisualElement.Query<UnityEngine.UIElements.HelpBox>().ToList().Any(box => box.text.Contains("Continuous recovery is unavailable") || box.text.Contains("GitFlow is not installed")), Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
        }
    }
}
