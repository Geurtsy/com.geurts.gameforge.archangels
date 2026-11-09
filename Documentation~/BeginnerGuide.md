# Archangels beginner guide

## What it does

You are the coordinator. Archangels gives Codex ready-made project roles, with the same definitions available to each teammate. The lead developer helps turn your ideas into a Notion GDD, asks useful questions and coordinates clear tasks. The programmer builds bounded approved tasks. The Forge specialist checks current installed Forge guidance and reuse before, during and after coding. Tester and reviewer provide a review phase; you do not need five agents running at once.

These files configure supported local Codex clients. They do not automatically configure ordinary ChatGPT voice chats. To use the conversational behavior there, explicitly provide the relevant Common and lead-developer instructions in that chat's supported instruction surface. Voice and tool availability depend on the product/account. A role is guidance, not an autonomous employee running after a chat closes.

## Installation status and prerequisites

Archangels is distributed from the [private Geurtsy source repository](https://github.com/Geurtsy/com.geurts.gameforge.archangels). Choose its verified immutable release explicitly; a source release does not automatically install or start anything.

Each teammate explicitly installs the same released Git target through Forge/Unity Package Manager after God and the licensed prerequisites are ready. Verify the release and current catalogue target before installation. Share the project settings and generated definitions through the game repository; each person authorizes their own tools/connections. Updates also remain explicit. Nothing in this package installs or updates another package.

Required: supported Windows Unity6000.6.3f1+, God0.44.0+, separately acquired licensed Odin Inspector and Quantum Console, and the project's current Forge prerequisites. For game work, maintain a current installed Commandments copy with `GeurtsGameForgeCommandments/AGENTS.md`. Notion use additionally needs an authorized Notion connection with access to the configured pages. A URL is not authentication.

## Configure a game in Unity

1. Open **Tools > Geurts Game Forge > Archangels**, or its installed-brick menu in God.
2. Expand **Configuration**, then fill in **Project**: project name, optional Notion GDD link, optional task-board link and project-specific rules.
3. Open **Roles** to choose roles and add any per-role direction. Keep GitFlow Queue Steward OFF unless GitFlow is installed and you want its optional definition.
4. Select **Save Settings**. This writes only `ProjectSettings/GeurtsGameForge/com.geurts.gameforge.archangels.json` using God's store. The enabled flag and supported unknown fields are retained. It starts no AI work.
5. Select **Generate Agent Files**. It uses the saved settings and creates enabled `.codex/agents/geurts_*.toml` definitions. Save changes first. It starts no AI work and makes no Notion request.
6. Open the game repository in a current Codex client. Ask: **Use geurts_lead_developer to help me plan this project. Read my configured GDD and board, interview me one question at a time, record approved decisions and open questions, then prepare the next ready task.**

If the client cannot use custom roles, update/configure that client through its supported settings or explicitly ask it to read the role instructions. Archangels does not silently change Codex configuration. The native role schema is documented in [official Codex guidance](https://learn.chatgpt.com/docs/agent-configuration/subagents). Each role inherits active permissions and connections. **No model or reasoning level is forced by these profiles.** Actual model/account readiness still depends on the client; a stale inherited global setting can fail even when the profile supplies none. The worker's game-runner integration must resolve an actually available account default rather than silently guessing another model.

## Start now with the portable files

You can use the files in `ReadyToUse~/.codex/agents/` without authoring role definitions. After checking that those five exact `geurts_*.toml` names do not already contain custom content, copy the five files into the game's `.codex/agents/` folder. Never overwrite a custom definition. Tell the lead the game name, authorized GDD/board links and project rules in the initial request; the portable files are deliberately project-neutral. Do not copy this source repository's root AGENTS.md into the game.

The optional Queue Steward file lives separately in `ReadyToUse~/Optional/`. Copy it only when GitFlow is installed, after checking the exact destination. Copying it does not start a queue worker. Once the Unity package is released and installed, the configuration screen can generate these same role identities with saved per-game details.

## Planning and delivery

For new games, build most of the GDD through a short interview before gameplay implementation. Keep approved decisions separate from suggestions and unanswered questions. The lead uses your priorities to choose the next task whose requirements, dependencies and owner are clear. Existing approved tasks can proceed while unrelated design questions remain open. Unclear gameplay or scope returns to you.

The lead can maintain authorized Notion design/tasks using the actual board schema and active connection. It does not invent schema fields or claim a write without verification. Clear user tasks and ready unambiguous tasks can proceed within an authorized project session; no background work is implied. Lack of Notion access should produce useful drafts and an exact access blocker.

Use an explicit handoff: task link/identity, approved requirements and design links, acceptance criteria, priority/dependencies, one owner, source revision/workspace, changes, test evidence, bugs/open questions and next action. Share this through the project's agreed task records and repository. Notion assignment is not an atomic cross-machine lock. Check ownership and use separate code workspaces before editing. Follow the actual game's integration queue; do not invent another one.

## Team and multiple computers

Commit the per-game settings and generated role files to the game's Git repository. Teammates pull the same definitions and settings, then connect their own tools/accounts. Keep credentials and individual authorizations outside Git. A teammate's successful Notion request proves neither your access nor an always-running agent. Status and handoffs must be explicit rather than relying on private chat history.

Settings remain outside the package, so replacing/updating package source does not reset them. **God0.43.0 exports settings for installed bricks into player defaults during a build**, including Editor-only package settings. Do not put credentials, private project secrets or information unsuitable for your build in these fields. Generated instructions also contain the saved links/rules and are intended to be shared with your team.

## Optional continuous queue assistance

Queue Steward starts OFF. Archangels detects the installed identity `com.geurts.gameforge.gitflow` locally; when absent, enabling/saving/generating this role is blocked with a reason. Core roles work without it. There is no mandatory peer dependency or automatic GitFlow installation.

The actual inspected GitFlow0.1.2 (`a74071830b7aab17c47a10dbdb8eddc482625ddd`) provides only read-only `inspect_queue` / `GitFlowInspection.RefreshAsync(GitFlowTarget)`. It cannot submit, retry, release a lease, repair or publish. A role profile alone cannot continuously unblock a queue. Archangels uses the game's existing supported IntegrationQueue processor for those capabilities; it does not invent GitFlow retry APIs or a second publisher.

The optional [Windows boot supervisor](QueueWorker.md) is implemented for the inspected existing game runner. Install/start it separately through the explicit worker controls or its owning setup tool. Saving/generating roles never installs it. It runs deterministic observations, preserves exclusive supervisor ownership and uses only supported idempotent start/resume operations, with bounded backoff for genuine transient transport failures. The actual game processor owns checks and bounded model repairs. Unknown retained work, design decisions, model/account failures and unchanged required-check failures remain actionable blockers.

The user selected HEATEXHAUST and explicitly authorized Dreadvault installation/start. Its real boot task and watcher were started, with an independently observed processor actively integrating a queued request. The current selected CLI model was rejected by the account backend; unattended AI repair is not accepted merely because the watcher runs. Before-sign-in execution after a real reboot remains unverified. See the current runtime evidence and exact limits in the owning worker guide. No power presets were changed and no team messages were posted.

## Manual updates and custom changes

Update a released Archangels package only through an explicit manual package update. After reading its change notes, review your settings and explicitly Generate again when you want updated role definitions. Updating the package alone never regenerates files or starts agents. Existing generated files remain until that action, even after disabling/removing the package; remove only their exact known owned files when you explicitly want that cleanup.

Use per-role overrides for ordinary project additions. A generated file's ownership fingerprint protects custom edits: if anyone edits its bytes, generation stops before target writes and identifies the conflict. Preserve that custom file elsewhere or under a different role name, then explicitly remove the conflicting exact target if you want generation to own it again. Never delete unrelated role files or native instruction routes.

## Common problems and limits

- **Missing Forge entry:** obtain/update Commandments through its own explicit supported action; do not replace the authority with remembered rules. Existing outdated consumers require deliberate updates.
- **Save rejected:** correct the visible Project/Role finding. If another editor changed saved settings, reload and review. Reload discards the current draft. Save is blocked during Play Mode or while Archangels is disabled.
- **Malformed or newer settings:** the file is retained. Close Unity before any manual repair. Preserve a copy if wanted, use a compatible package, or explicitly remove only this brick's exact settings file to request defaults; that loses its configuration. Do not reset other modules.
- **Generation conflict/failure:** custom files and directory/link collisions are preserved. Resolve the exact reported target. A late filesystem failure may leave earlier owned files changed; the result identifies them and an explicit rerun recognizes intact generated files. There is no multi-file rollback claim.
- **Native UI/gameplay:** compilation and isolated tests do not prove normal/narrow docking, skin/scaling, physical input, voice, real Notion writes or gameplay. Consult the actual validation record.

## Help for code extensions

Ordinary use needs no code. Developers can call the same supported settings/generation APIs described in [API.md](API.md) for custom tooling. That path shares validation and preservation guards; it grants no new account or mutation permissions.

## Setup directly in Unity

The expanded setup card gives four steps. Configure Project and Roles, click Save Settings, then Generate Agent Files. Status distinguishes no saved configuration, unsaved changes, missing/stale output, ready files and preserved conflicts. Choose a role under Use your agents to see its purpose, enter a short task if wanted, and click Copy Start Request. Open the displayed project folder in a custom-agent-capable Codex client and send the short request in a new chat. You do not paste or search for role-definition contents. Copy Project Folder and Show Generated Agent Files are optional navigation aids. Copy Start Request is enabled only when selected generated files match saved settings.

If another process changes saved settings, reload and review. Modified generated files remain conflicts; preserve custom direction in the role override or under another file name before explicitly resolving a collision. This window does not control Codex UI, authorize Notion or launch persistent agents.
