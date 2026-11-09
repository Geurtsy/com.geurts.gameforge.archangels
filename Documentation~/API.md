# Archangels API and Help

## Scope and prerequisites

Editor-only namespace `Geurts.GameForge.Archangels.Editor`, assembly `Geurts.GameForge.Archangels.Editor`. Custom Editor tooling references that assembly and the actual God runtime/Editor assemblies as needed. Use Unity6000.6.3f1+, God0.43.0+ and installed licensed Odin/QC. No runtime assembly or required optional peer is provided.

Normal use is the [Unity screen](BeginnerGuide.md#configure-a-game-in-unity). The following are supported source-verified APIs; see [Validation.md](Validation.md) for actual exercised coverage.

| API | Responsibility and side effects |
|---|---|
| `ArchangelsWindow.Open()` | Opens canonical themed standalone window. God creates its own embedded instance through `BrickEditorMenuAttribute`. |
| `ArchangelsSettings.ValidateSettings()` | Pure format/field admission; returns null or actionable failure. Supports payload formatVersion1. |
| `BrickSettingsStore.Load<ArchangelsSettings>(ArchangelsBrick.PackageIdentity)` | God's supported typed read. Store root is the game's `ProjectSettings/GeurtsGameForge`. |
| `BrickSettingsStore.Save(ArchangelsBrick.PackageIdentity, draft)` | God's supported explicit save, preserving enabled/unknown data under its contract. Custom callers retain their own stale-draft/Play Mode/authorization guards. |
| `ArchangelsAgentGenerator.Generate(projectRoot, savedSettings, definitionRoot)` | Explicit generation through shared validation/preservation. `definitionRoot` is the installed package's `RoleDefinitions~`. Returns actual written/removed/unchanged counts or throws with failure details. Does not save settings, start agents or contact Notion. |
| `ArchangelsAgentGenerator.Render(settings, role, common, roleText)` | Deterministic role-file rendering without filesystem writes. The role must be an entry in the supplied settings. Includes ownership hash, with no forced model or reasoning. Does not enable a role or operate GitFlow. |
| `ArchangelsQueueSupport.Installed`, `Status` | Local package admission/status only. Presence never means a recovery host exists. |
| `ArchangelsQueueWorkerEditor.LaunchSetup(projectRoot, action)`, `ReadStatus(projectRoot)` | Explicit Windows boot setup/action launch and bounded recorded heartbeat reading. Never called by Save/Generate. The game runner retains queue writes and model repair. |

The screen uses the real God store and rejects stale saved payloads, disabled-module actions, invalid drafts and Play Mode. Generate uses saved values; Save first. Generator extension callers must explicitly load/review saved settings and enforce their own caller lifecycle rather than assuming an arbitrary in-memory draft was saved. No ForgeOperations action IDs are invented; supported APIs are direct Editor APIs.

## Files and preservation

Six fixed possible role targets are derived from the supported role identities, never from user paths. Five core files start enabled; Queue Steward starts disabled and its generation requires installed GitFlow. Native `AGENTS.md`, `.codex/config.toml`, Copilot routes, managed Commandments and project GDD are excluded. Disabled unchanged owned files may be removed only during explicit Generate. Unrelated names are ignored.

Format-one generated TOMLs start with `# GEURTS-ARCHANGELS format=1 sha256=...`. The digest covers the complete remaining UTF-8 CRLF payload. Changed/custom/unknown-format bytes conflict. Preflight covers every target before mutation; each changed target is rechecked before atomic replacement. Linked ancestors, path escapes, directories at file targets, oversized files and paths above259 characters fail. A later OS I/O failure can leave earlier verified writes; the error identifies completed targets. No automatic retry, backup or rollback framework is implied.

Settings format1 fields: projectName, notionGameDesignLink, notionTaskBoardLink, projectRules, roles. Each role has identifier, enabled, additionalInstructions. Missing settings use constructor defaults. Newer/malformed values are rejected through God's shared owner validation. God's supported unknown-field handling is retained instead of converting/resetting unsupported data. Save through the store rather than writing its JSON envelope yourself.

## Role extension

Per-role overrides append project-specific direction. Changing the master role behavior belongs in this owning source, in `RoleDefinitions~/Common.md` or the relevant role file, with a newer package release before publishing. The generator uses those files directly. `ReadyToUse~` is generated from that same renderer during the focused acceptance workflow; regenerate it after role/source changes and parse with `Tools~/Verify-Toml.py`.

External account authorization and project design remain outside this package. The optional Windows host supervisor reuses the game's supported runner; it does not implement another publisher or require a GitFlow assembly reference. Current GitFlow0.1.2 provides read-only inspection only; see the [worker integration and limits](QueueWorker.md).

ArchangelsAgentGenerator.Inspect(projectRoot, settings, definitionRoot) reads each fixed role target and compares it with current rendered bytes. Results: EnabledRoles, ReadyRoles, PendingChanges, Conflicts, Findings and Ready. It creates no file or directory and starts no work. The setup UI also requires explicit Save before Generate and provides short start requests.
