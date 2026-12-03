// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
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
        private HelpBox _setupStatus;
        private HelpBox _rolePurpose;
        private DropdownField _startRole;
        private TextField _startTask;
        private TextField _startRequest;
        private Button _copyStart;
        private Button _revealFiles;
        private Button _save;
        private Button _generate;
        private string _loadFailure;
        private IVisualElementScheduledItem _draftRefresh;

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
            var quickStart = Section("Set up your agents", true);
            quickStart.Add(new HelpBox("1. In Project below, enter the project name and optional Notion links.\n2. In Roles, choose the agents and any extra direction. The five core roles are ready by default.\n3. Click Save Settings, then Generate Agent Files.\n4. Open this project folder in a Codex client that supports custom agents. In a new chat, use the short start request below. You do not need to find or paste any role definitions.", HelpBoxMessageType.Info));
            _setupStatus = new HelpBox("Checking saved configuration and actual generated files...", HelpBoxMessageType.Info); quickStart.Add(_setupStatus); scroll.Add(quickStart);
            var help = Section("Help", false);
            help.Add(new HelpBox("Configure this game, then Save Settings and Generate Agent Files. Open the game in a current Codex client and ask it to use geurts_lead_developer. Start with the design interview. You remain the coordinator.\n\nPrerequisites: God 0.44.0+ (requires Compatibility 0.1.0), licensed Odin Inspector and Quantum Console, current local Commandments, and your own authorized Notion connection when needed.\n\nNotion links are pointers. No model work, network call, package installation or documentation update starts here. The roles inherit your active Codex tools and permissions.\n\nGenerated files live in .codex/agents. Custom edits are preserved as conflicts. Add custom direction in Roles, Save, then Generate again. Disabled roles remove only unchanged owned files.\n\nShare the project settings and generated files through Git. Each teammate connects their own account. See the package's Documentation~/BeginnerGuide.md for handoffs, updates and limitations.", HelpBoxMessageType.Info));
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
            var start = Section("Use your agents", true);
            start.Add(new Label("Project folder: " + ProjectRoot()));
            start.Add(new Button(() => EditorGUIUtility.systemCopyBuffer = ProjectRoot()) { text = "Copy Project Folder" });
            _startRole = new DropdownField("Choose an enabled role", new System.Collections.Generic.List<string> { "Lead Developer" }, 0); start.Add(_startRole);
            _rolePurpose = new HelpBox("", HelpBoxMessageType.Info); start.Add(_rolePurpose);
            _startTask = new TextField("What should it help with?") { multiline = true, value = "" }; start.Add(_startTask);
            _startRequest = new TextField("Short request for Codex") { multiline = true, isReadOnly = true }; start.Add(_startRequest);
            _copyStart = new Button(() => { EditorGUIUtility.systemCopyBuffer = _startRequest.value; Outcome("Start request copied. Open this project in Codex and send the request in a new chat. Files alone do not start agents.", false); }) { text = "Copy Start Request" }; start.Add(_copyStart);
            _revealFiles = new Button(() => EditorUtility.RevealInFinder(Path.Combine(ProjectRoot(), ".codex", "agents"))) { text = "Show Generated Agent Files" }; start.Add(_revealFiles);
            start.Add(new Button(RefreshFindings) { text = "Check Setup and Generated Files" });
            start.Add(new HelpBox("Codex uses your existing account, tools and permissions. Each teammate opens the same project and authorizes their own Notion connection. Generation does not authenticate Notion, start AI work or keep agents running. The optional queue worker has separate explicit controls above.", HelpBoxMessageType.Info));
            _startRole.RegisterValueChangedCallback(_ => RefreshStartRequest()); _startTask.RegisterValueChangedCallback(_ => RefreshStartRequest()); scroll.Add(start);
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
                if (EditorGUI.EndChangeCheck()) QueueDraftRefresh();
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
                if (!File.Exists(Path.Combine(ProjectRoot(), "ProjectSettings", "GeurtsGameForge", ArchangelsBrick.PackageIdentity + ".json"))) throw new IOException("Save Settings first, then generate your shared agent files.");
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

        /// <summary>Coalesces Odin draft edits before rereading saved settings and generated role files.</summary>
        private void QueueDraftRefresh()
        {
            _draftRefresh ??= rootVisualElement.schedule.Execute(RefreshFindings);
            _draftRefresh.ExecuteLater(120);
            _copyStart?.SetEnabled(false);
            _revealFiles?.SetEnabled(false);
        }

        /// <summary>Shows all current findings above collapsed sections and inactive Odin tabs without Console spam.</summary>
        private void RefreshFindings()
        {
            _draftRefresh?.Pause();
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
            _save?.SetEnabled(failure == null); _generate?.SetEnabled(failure == null && File.Exists(Path.Combine(ProjectRoot(), "ProjectSettings", "GeurtsGameForge", ArchangelsBrick.PackageIdentity + ".json")));
            RefreshSetup(failure);
        }

        /// <summary>Shows unsaved, missing, ready and preserved-conflict states from actual saved payload and fixed target bytes.</summary>
        private void RefreshSetup(string failure)
        {
            if (_setupStatus == null) return;
            bool ready = false; string message; bool failed = false;
            try
            {
                if (failure != null) { message = "Setup blocked: " + failure; failed = true; }
                else
                {
                    var store = Store(); var saved = store.Load<ArchangelsSettings>(ArchangelsBrick.PackageIdentity);
                    if (!File.Exists(Path.Combine(ProjectRoot(), "ProjectSettings", "GeurtsGameForge", ArchangelsBrick.PackageIdentity + ".json"))) message = "Step 3: Save Settings first. This project has no saved Archangels configuration yet.";
                    else if (store.Read(ArchangelsBrick.PackageIdentity).json != _loadedPayload || JsonUtility.ToJson(saved) != JsonUtility.ToJson(_settings)) message = "Step 3: Save Settings first. Your project/role draft has changes; generated files still use the saved settings.";
                    else
                    {
                        var package = PackageInfo.FindForAssembly(typeof(ArchangelsWindow).Assembly);
                        if (package == null) throw new IOException("Resolve Archangels as its own package first.");
                        var state = ArchangelsAgentGenerator.Inspect(ProjectRoot(), saved, Path.Combine(package.resolvedPath, "RoleDefinitions~"));
                        ready = state.Ready;
                        if (state.Conflicts != 0) { failed = true; message = "Conflict preserved. Review the named file; copy its custom changes into the role override or preserve it under another name, then explicitly resolve this collision.\n" + string.Join("\n", state.Findings); }
                        else if (state.EnabledRoles == 0) message = "Step 2: Enable a role in the Roles tab, then Save and Generate.";
                        else if (!ready) message = "Step 3: Generate Agent Files. " + state.PendingChanges + " saved file changes are waiting; " + state.ReadyRoles + " roles already match.";
                        else message = "Ready: " + state.ReadyRoles + " selected agent files match your saved project settings. Step 4: open this project in Codex and use Copy Start Request below. No agent has been started by this window.";
                    }
                }
            }
            catch (Exception error) { message = "Setup unavailable: " + error.Message; failed = true; }
            _setupStatus.text = message; _setupStatus.messageType = failed ? HelpBoxMessageType.Error : HelpBoxMessageType.Info;
            _copyStart?.SetEnabled(ready); _revealFiles?.SetEnabled(ready);
            if (_startRole != null)
            {
                string previous = _startRole.value;
                var choices = _settings?.roles?.Where(role => role != null && role.enabled).Select(role => RoleLabel(role.identifier)).ToList() ?? new System.Collections.Generic.List<string>();
                _startRole.choices = choices; _startRole.SetValueWithoutNotify(choices.Contains(previous) ? previous : choices.FirstOrDefault() ?? "");
                _startRole.SetEnabled(choices.Count > 0); RefreshStartRequest();
            }
        }

        /// <summary>Builds only a short explicit task request; it never pastes role contents or executes a model/client.</summary>
        private void RefreshStartRequest()
        {
            if (_startRequest == null || _settings?.roles == null) return;
            var selected = _settings.roles.FirstOrDefault(role => role != null && role.enabled && RoleLabel(role.identifier) == _startRole.value);
            if (selected == null) { _startRequest.SetValueWithoutNotify(""); _rolePurpose.text = "Choose an enabled role after saving/generating."; return; }
            string task = string.IsNullOrWhiteSpace(_startTask.value) ? selected.identifier == "lead_developer" ? "Interview me about this project, one useful question at a time. Help me prepare the GDD and clear tasks before building." : "Help with the next clear task for your role. Confirm the task boundary and current project evidence first." : _startTask.value;
            _startRequest.SetValueWithoutNotify("Use the geurts_" + selected.identifier + " agent for " + _settings.projectName + ". " + task);
            _rolePurpose.text = RolePurpose(selected.identifier);
        }

        /// <summary>Uses clear human role labels while keeping generated identifiers stable.</summary>
        private static string RoleLabel(string identifier)
        {
            switch (identifier) { case "lead_developer": return "Lead Developer"; case "programmer": return "Programmer"; case "forge_specialist": return "Forge Specialist"; case "tester": return "Tester"; case "reviewer": return "Reviewer"; case "gitflow_queue_steward": return "GitFlow Queue Steward"; default: return identifier; }
        }

        /// <summary>Explains each enabled role without requiring a separate guide or agent-definition lookup.</summary>
        private static string RolePurpose(string identifier)
        {
            switch (identifier)
            {
                case "lead_developer": return "Start here: asks useful design questions, helps build the Notion GDD, records decisions and coordinates clear ready tasks. You remain the coordinator.";
                case "programmer": return "Implements a bounded task while preserving the approved design and reporting discoveries.";
                case "forge_specialist": return "Checks the actual current installed Forge documentation, reusable bricks, dependencies and compliance.";
                case "tester": return "Checks requirements, meaningful tests, bugs and what still needs real gameplay verification.";
                case "reviewer": return "Reviews the implementation and evidence before handoff; does not assume untested behavior works.";
                case "gitflow_queue_steward": return "Helps diagnose the configured GitFlow queue. This chat request is not a continuous worker; continuous operation uses the separate explicit boot-worker setup.";
                default: return "Use the selected saved role for a clear project task.";
            }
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
            _draftRefresh?.Pause(); _draftRefresh = null;
            _properties?.Dispose(); _properties = null; _theme?.Dispose(); _theme = null;
        }
    }
}
