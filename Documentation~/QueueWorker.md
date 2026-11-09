# Optional Windows queue worker

## Help and actual responsibility

The boot supervisor runs on the selected Windows PC without an AI chat staying open. It observes the actual configured game runner every30 seconds and records a heartbeat. It never publishes directly, edits a candidate, releases remote leases or skips checks. The game runner remains the sole publisher and owns bounded source repair. There are no idle model calls and no automatic GitFlow installation. Core Archangels remains independent of GitFlow.

The present adapter supports an existing committed `<Game>/Tools/IntegrationQueue/integration_queue.py` configured through that game's supported setup, including `processor-status`, `processor-start`, `processor-start --resume --operator` and its existing bounded repair path. It pins the actual runner cohort on adoption. A changed runner needs explicit review/adoption; no self-update is implied. This is an adapter to verified source, not a claim that GitFlow0.1.2 has recovery APIs.

## Setup and normal use

With GitFlow actually Git-resolved in the project and the game's queue processor already configured, open Archangels' **Optional GitFlow Queue Steward** section. The separate controls install/start the boot worker, enable an existing task, disable it, configure protected Windows credentials if needed and read recorded status. Role generation starts none of these actions. Boot setup requires administrator access and a supported Python3.10+ executable. Initial setup uses an existing local Python, never installs one.

The equivalent explicit source-tool operation is `Tools~/QueueWorker/Setup-QueueWorker.ps1 -Action Install -ProjectRoot <existing-game-root>`. `-Python` can select an already installed interpreter. Actions Update, Enable, Disable and Status use the same project root. The task name is `Geurts Archangels Queue - <project-folder>` and state is under `%ProgramData%/GeurtsGameForge/Archangels/<project-folder>/`.

Installation copies the runtime supervisor into that machine state directory and records its exact source hash in deployment.json. Package/source updates never replace it automatically. Explicit **Update Worker and Adopt Reviewed Runner** gracefully stops only the supervisor, preserves the shared processor, validates the newly reviewed committed runner cohort, checks the old deployed worker against its ownership hash, deploys the chosen source and updates/restarts the existing task. Custom deployment changes conflict rather than being silently overwritten. A runner source worktree must belong to the same Git common repository; the configured integration root remains untouched.

The task uses a Windows startup trigger, not a sign-in trigger, permits background operation on battery, has no execution time limit, ignores duplicate starts and restarts after failures. It changes no sleep/power presets and runs nothing while the PC is off. The supervisor's cross-session file lock is separate from the game publisher's own OS locks and fenced remote lease. A running publisher is observed, never replaced.

Disable stops the supervisor on its next bounded cycle and disables its boot task. It leaves the shared game processor intact. Stop that processor separately through its supported graceful `processor-stop` if explicitly wanted; never kill a publisher or Unity process to make a status look clean. No branch, worktree or package cleanup is implicit.

## Recovery and useful status

The worker may restart a proven stale/crashed processor using the real idempotent start. A concrete transient transport failure permits at most three supported operator resumes with backoff60/120/240 seconds; attempts persist across supervisor restarts. An unchanged failure cannot create a reset budget. Explicit operator stops, unknown/retained candidate work, failed required gates, model/account problems and ambiguous design remain needs-action states. Address the real blocker and use the game's supported continuation; no blind retries or new request IDs.

`status.json` records watcher PID, UTC heartbeat, machine and real processor observation. `events.jsonl` appends only meaningful changes; heartbeats do not spam notifications. These are local status records, not messages sent to the team. A recorded PID is not proof of current liveness; inspect the task/process and heartbeat together. A running processor does not prove a model is running. `retry-state.json` retains bounded backoff. No credential/token is stored in this configuration or logged.

## Startup authentication

Default installation uses the current operator's S4U task principal without saving a password. Existing task-context Git access and local Codex login must be tested; S4U does not itself prove network/DPAPI availability before sign-in. `queue_worker.py --config <machine-config> preflight` performs bounded noninteractive Git reads and checks local Codex login without displaying credentials or invoking a model.

If actual boot account access requires a password-backed task, **Configure Protected Windows Task Credentials** opens Windows' credential flow for the current account. Windows Task Scheduler stores the supplied credential; it is never requested in chat, copied to source/config or logged. Cancel preserves the existing task. Do not request this setup merely because S4U exists: test the actual task context first. Before-sign-in survival/network access requires genuine boot evidence; no reboot/sign-out was performed in this work.

## HEATEXHAUST / Dreadvault observed evidence

The user explicitly requested installation/start. GitFlow0.1.2 is actually resolved in Dreadvault. The configured game runner/root/Unity/acceptance policy were retained. On2026-11-09, the worker installed task **Geurts Archangels Queue - Dreadvault** with MSFT_TaskBootTrigger and S4U principal. Native task/process inspection observed watcher44176 and heartbeat; the real game processor19784 advanced into **Integrating and validating** request `q_20261106_164720_9eb04c9ce213`. That is active integration, not a completed delivery.

An actual same-S4U-principal one-shot probe at07:28:26UTC read remote main successfully and reported local Codex login available, without prompting/copying credentials. Before-sign-in after reboot remains unverified. Read-only top-level-window enumeration found none for the watcher/processor/known console-host at one observation; startup transients/full descendant visibility are not certified. No input was injected or user window manipulated.

The first real drain exposed a retained clean candidate guard. Under the existing launch/processor OS locks, the implementation agent preserved branch `codex/integration-worker-cathedral-network-recovery-20261030` at `b06adee1da32d31ab7f6b68dfbe34810577605aa`, including queued source `53117970b6117b44bb3dcd18ba1c672c154828cf`. It switched the same clean C:/dvint root to a fresh integration-worker branch at verified main, without reset/discard, then used supported operator resume. No policy/root/lease/check bypass was applied. The preserved candidate remains available.

Two actual Codex diagnostic starts using selected `gpt-6.1-sol` failed before inference with backend400 model_not_found, including one using unchanged current user config. A native app-server model/list response offered `gpt-5.6-sol` as the account default; one explicitly permitted ephemeral no-tools/no-project availability probe returned OK. No global model setting was changed. The user then explicitly requested removal of forced model/effort while retaining AI repair. Archangels profiles contain neither field and the supervisor has no model chooser/pin. The owning game's repair runner must resolve its actual available account default without inheriting a rejected saved model or silently pinning a different one. That dedicated source upgrade is verified separately; do not infer readiness from cache entries or a running watcher. Actual integration/check execution can continue independently where no model repair is needed.

## Maintainer checks and limits

Run `python Tools~/QueueWorker/test_queue_worker.py`: six focused tests cover optional installation detection, live-owner preservation, real-blocker classification, bounded persistent retry/backoff and secret-shaped status redaction. Actual Windows startup task/heartbeat and S4U transport/local-login observations are separate runtime evidence. Native UI, full reboot/sign-in behavior, unattended successful model repair, queue completion and every possible game-runner variant remain distinct acceptance. Consult the current runtime snapshot rather than historical PIDs before reporting status.
