// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.UIElements;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.GameForge.Archangels.Editor
{
    /// <summary>Standalone and God-embedded Editor configuration with explicit save and generation actions.</summary>
    public sealed class ArchangelsWindow : EditorWindow
    {
        [SerializeField, Tooltip("Unsaved project settings draft retained by Unity across a script reload.")]
        private ArchangelsSettings _settings;
        [SerializeField, Tooltip("Saved payload originally loaded; used to reject a concurrent settings change.")]
        private string _loadedPayload;
        private PropertyTree _properties;
        private ForgeEditorTheme _theme;
        private HelpBox _findings;
        private HelpBox _result;
        private HelpBox _queueStatus;
        private HelpBox _workerStatus;
        private Button _save;
        private Button _generate;
        private string _loadFailure;

        /// <summary>Opens the canonical themed standalone surface; God independently owns its embedded instance.</summary>
        [MenuItem("Tools/Geurts Game Forge/Archangels")]
        [BrickEditorMenu(ArchangelsBrick.PackageIdentity)]
        public static void Open() => ForgeEditorTheme.OpenWindow<ArchangelsWindow>(new Vector2(380, 440), "Forge Archangels");

        /// <summary>Builds UI Toolkit navigation around the supported Odin settings property tree.</summary>
        public void CreateGUI()
        {
            rootVisualElement.Clear(); ForgeEditorTheme.ApplyToolkit(rootVisualElement);
            var scroll = new ScrollView(); rootVisualElement.Add(scroll);
            var title = new Label("Geurts Game Forge Archangels"); title.AddToClassList("forge-title"); scroll.Add(title);
            var help = Section("Help", false);
            help.Add(new HelpBox("Configure this game, then Save Settings and Generate Agent Files. Open the game in a current Codex client and ask it to use geurts_lead_developer. Start with the design interview. You remain the coordinator.\n\nPrerequisites: God 0.43.0+, licensed Odin Inspector and Quantum Console, current local Commandments, and your own authorized Notion connection when needed.\n\nNotion links are pointers. No model work, network call, package installation or documentation update starts here. The roles inherit your active Codex tools and permissions.\n\nGenerated files live in .codex/agents. Custom edits are preserved as conflicts. Add custom direction in Roles, Save, then Generate again. Disabled roles remove only unchanged owned files.\n\nShare the project settings and generated files through Git. Each teammate connects their own account. See the package's Documentation~/BeginnerGuide.md for handoffs, updates and limitations.", HelpBoxMessageType.Info));
            scroll.Add(help);
            _findings = new HelpBox("Not checked", HelpBoxMessageType.Info); scroll.Add(_findings);
            var configuration = Section("Configuration (Project and Roles)", true);
            configuration.Add(new IMGUIContainer(DrawSettings)); scroll.Add(configuration);
            var queue = Section("Optional GitFlow Queue Steward", false);
            _queueStatus = new HelpBox(ArchangelsQueueSupport.Status, HelpBoxMessageType.Warning); queue.Add(_queueStatus);
            queue.Add(new HelpBox("This role starts OFF. Role generation never starts recovery. The separate explicit boot-worker controls below reuse an already configured supported game IntegrationQueue runner. GitFlow must be installed; its own 0.1.2 API is read-only. The existing game runner owns checks, bounded repair and publication. Boot setup needs administrator access; no package is automatically installed.", HelpBoxMessageType.Info));
            _workerStatus = new HelpBox(ArchangelsQueueWorkerEditor.ReadStatus(ProjectRoot()), HelpBoxMessageType.Info); queue.Add(_workerStatus);
            var installWorker = new Button(() => QueueSetup("Install")) { text = "Install and Start Boot Worker" }; installWorker.SetEnabled(ArchangelsQueueSupport.Installed); queue.Add(installWorker);
            var enableWorker = new Button(() => QueueSetup("Enable")) { text = "Enable Existing Boot Worker" }; enableWorker.SetEnabled(ArchangelsQueueSupport.Installed); queue.Add(enableWorker);
            var updateWorker = new Button(() => QueueSetup("Update")) { text = "Update Worker and Adopt Reviewed Runner" }; updateWorker.SetEnabled(ArchangelsQueueSupport.Installed); queue.Add(updateWorker);
            queue.Add(new Button(() => QueueSetup("Disable")) { text = "Disable Boot Worker (leave shared processor intact)" });
            queue.Add(new Button(() => QueueSetup("ConfigureCredentials")) { text = "Configure Protected Windows Task Credentials" });
            queue.Add(new Button(RefreshWorkerStatus) { text = "Refresh Worker Status" });
            scroll.Add(queue);
            var actions = Section("Save and generate", true);
            actions.Add(new HelpBox("Save writes only this brick's God settings file. Generate uses the saved settings and changes only six geurts_*.toml role targets. The optional GitFlow Queue Steward starts disabled. Root AGENTS.md, Codex config.toml, Copilot routes and your GDD stay untouched.", HelpBoxMessageType.Info));
            _save = new Button(SaveSettings) { text = "Save Settings" }; actions.Add(_save);
            _generate = new Button(GenerateAgentFiles) { text = "Generate Agent Files" }; actions.Add(_generate);
            actions.Add(new Button(ReloadSettings) { text = "Reload Saved Settings (discard unsaved draft)" });
            scroll.Add(actions);
            _result = new HelpBox("Not run. No agents are running because of this window.", HelpBoxMessageType.Info); scroll.Add(_result);
            if (_settings == null || _loadedPayload == null) LoadSettings(); else RebuildProperties();
            RefreshFindings();
            Undo.undoRedoPerformed -= UndoChanged; Undo.undoRedoPerformed += UndoChanged;
            EditorApplication.playModeStateChanged -= PlayModeChanged; EditorApplication.playModeStateChanged += PlayModeChanged;
            Events.registeredPackages -= PackagesChanged; Events.registeredPackages += PackagesChanged;
        }

        /// <summary>Creates a labelled collapsible section using God's canonical geometry and styling.</summary>
        private static Foldout Section(string title, bool expanded)
        {
            var section = new Foldout { text = title, value = expanded };
            section.AddToClassList("forge-card");
            section.style.marginBottom = ForgeEditorTheme.SectionGap;
            section.style.paddingLeft = ForgeEditorTheme.ContentInset;
            section.style.paddingRight = ForgeEditorTheme.ContentInset;
            return section;
        }

        /// <summary>Draws meaningful Odin tabs and boxed foldouts while retaining a Unity-owned Undo draft.</summary>
        private void DrawSettings()
        {
            if (_properties == null) return;
            _theme = _theme ?? new ForgeEditorTheme();
            using (_theme.Scope())
            using (new EditorGUI.DisabledScope(_loadFailure != null || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                Undo.RecordObject(this, "Edit Archangels settings draft");
                EditorGUI.BeginChangeCheck(); _properties.Draw(false);
                if (EditorGUI.EndChangeCheck()) RefreshFindings();
            }
        }

        /// <summary>Obtains the project store without constructing another God registry or starting services.</summary>
        private static BrickSettingsStore Store() => new BrickSettingsStore(Path.Combine(ProjectRoot(), "ProjectSettings", "GeurtsGameForge"));

        /// <summary>Resolves the Unity project's root from Unity's supported Assets location.</summary>
        private static string ProjectRoot() => Path.GetDirectoryName(Application.dataPath);

        /// <summary>Reads only the owned settings, retaining the saved bytes on every admission failure.</summary>
        private void LoadSettings()
        {
            try
            {
                var store = Store();
                var current = store.Read(ArchangelsBrick.PackageIdentity);
                var settings = store.Load<ArchangelsSettings>(ArchangelsBrick.PackageIdentity);
                _loadedPayload = current.json; _settings = settings; _loadFailure = null; RebuildProperties();
            }
            catch (Exception error) { _loadFailure = error.Message; _properties?.Dispose(); _properties = null; }
        }

        /// <summary>Explicitly discards the local draft and retries reading the unchanged saved configuration.</summary>
        private void ReloadSettings() { LoadSettings(); RefreshFindings(); }

        /// <summary>Rebinds Odin after loading or Undo replaces the serialized draft.</summary>
        private void RebuildProperties() { _properties?.Dispose(); _properties = _settings == null ? null : PropertyTree.Create(_settings); }

        /// <summary>Refreshes the binding and visible findings after Unity restores the draft.</summary>
        private void UndoChanged() { RebuildProperties(); RefreshFindings(); Repaint(); }

        /// <summary>Persists the draft through God's actual store, preserving unknown data and the current enabled flag.</summary>
        public void SaveSettings()
        {
            try
            {
                RequireActionReady();
                var store = Store();
                if (store.Read(ArchangelsBrick.PackageIdentity).json != _loadedPayload) throw new IOException("Saved Archangels settings changed elsewhere. Reload and review before saving.");
                store.Save(ArchangelsBrick.PackageIdentity, _settings);
                _loadedPayload = store.Read(ArchangelsBrick.PackageIdentity).json;
                Outcome("Complete: settings saved to ProjectSettings/GeurtsGameForge/" + ArchangelsBrick.PackageIdentity + ".json. No agent work started.", false);
            }
            catch (Exception error) { Outcome(error.Message, true); }
            RefreshFindings();
        }

        /// <summary>Generates only from current saved settings after checking the draft and package source.</summary>
        public void GenerateAgentFiles()
        {
            try
            {
                RequireActionReady();
                var store = Store(); var saved = store.Load<ArchangelsSettings>(ArchangelsBrick.PackageIdentity);
                if (store.Read(ArchangelsBrick.PackageIdentity).json != _loadedPayload || JsonUtility.ToJson(saved) != JsonUtility.ToJson(_settings))
                    throw new IOException("Save Settings first, or reload settings changed elsewhere, then generate.");
                var package = PackageInfo.FindForAssembly(typeof(ArchangelsWindow).Assembly);
                if (package == null) throw new IOException("Archangels must be resolved as its own Unity package.");
                string result = ArchangelsAgentGenerator.Generate(ProjectRoot(), saved, Path.Combine(package.resolvedPath, "RoleDefinitions~"));
                Outcome(result, false);
            }
            catch (Exception error) { Outcome(error.Message, true); }
            RefreshFindings();
        }

        /// <summary>Enforces the same operation guard for public API callers and UI buttons.</summary>
        private void RequireActionReady()
        {
            if (_loadFailure != null) throw new InvalidOperationException(_loadFailure);
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Leave Play Mode before saving or generating.");
            if (!Store().Read(ArchangelsBrick.PackageIdentity).enabled) throw new InvalidOperationException("Enable Archangels in God before saving or generating.");
            string failure = _settings?.ValidateSettings() ?? (_settings == null ? "Load settings first." : null);
            if (failure != null) throw new InvalidDataException(failure);
            ArchangelsQueueSupport.RequireInstalledIfSelected(_settings);
        }

        /// <summary>Shows all current findings above collapsed sections and inactive Odin tabs without Console spam.</summary>
        private void RefreshFindings()
        {
            if (_findings == null) return;
            string failure = _loadFailure ?? _settings?.ValidateSettings();
            if (failure == null && EditorApplication.isPlayingOrWillChangePlaymode) failure = "Leave Play Mode before saving or generating.";
            try { if (failure == null && !Store().Read(ArchangelsBrick.PackageIdentity).enabled) failure = "Archangels is disabled. Enable it in God to save or generate."; }
            catch (Exception error) { failure = error.Message; }
            try { if (failure == null && _settings != null) ArchangelsQueueSupport.RequireInstalledIfSelected(_settings); }
            catch (Exception error) { failure = error.Message; }
            if (_queueStatus != null) _queueStatus.text = ArchangelsQueueSupport.Status;
            _findings.messageType = failure == null ? HelpBoxMessageType.Info : HelpBoxMessageType.Error;
            _findings.text = failure == null ? "Information: Project and Roles configuration checked. Save and generation remain explicit. Notion access and rendered appearance have not been checked." : "Error in Project / Roles configuration: " + failure;
            _save?.SetEnabled(failure == null); _generate?.SetEnabled(failure == null);
        }

        /// <summary>Retains genuine operation failures in the view and routes them through God's optional capture-only logging.</summary>
        private void Outcome(string message, bool failed)
        {
            if (_result != null) { _result.text = (failed ? "Failed: " : "") + message; _result.messageType = failed ? HelpBoxMessageType.Error : HelpBoxMessageType.Info; }
            if (failed) GodLog.Error("Archangels: " + message);
        }

        /// <summary>Refreshes action admission when the Editor changes play state.</summary>
        private void PlayModeChanged(PlayModeStateChange state) => RefreshFindings();

        /// <summary>Refreshes the optional-package status after Unity changes the installed graph.</summary>
        private void PackagesChanged(PackageRegistrationEventArgs arguments) => RefreshFindings();

        /// <summary>Dispatches only the explicitly clicked machine setup action and preserves actual outcomes separately.</summary>
        private void QueueSetup(string action)
        {
            try { Outcome(ArchangelsQueueWorkerEditor.LaunchSetup(ProjectRoot(), action), false); }
            catch (Exception error) { Outcome(error.Message, true); }
        }

        /// <summary>Explicitly rereads the recorded machine heartbeat; no queue/model work is started.</summary>
        private void RefreshWorkerStatus()
        {
            try { _workerStatus.text = ArchangelsQueueWorkerEditor.ReadStatus(ProjectRoot()); }
            catch (Exception error) { _workerStatus.text = "Unavailable: " + error.Message; }
        }

        /// <summary>Releases owned property trees, temporary theme resources and callbacks without stopping other work.</summary>
        private void OnDisable()
        {
            Undo.undoRedoPerformed -= UndoChanged;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            Events.registeredPackages -= PackagesChanged;
            _properties?.Dispose(); _properties = null; _theme?.Dispose(); _theme = null;
        }
    }
}
