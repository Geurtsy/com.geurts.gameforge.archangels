# Archangels validation

## Archangels 0.1.2 release checks

The existing Windows release job uses the shared committed Unity metadata action. Unity 6000.6.10f1 passed 5 focused Editor checks for this package. The shared fixture compiled 31 assemblies with zero default C# diagnostics. Nine isolated worker checks passed and all six generated role files parsed independently. [Exact candidate evidence](Validation.json).

## Archangels 0.1.1 on Unity 6000.6.10f1

Unity 6000.6.10f1 passed 12 Edit Mode tests and native default-diagnostic qualification across 30 assemblies. The nine isolated host checks and independent parsing of all six role files passed.

The attached Editor fixture coalesced 24 rapid edits into one refresh. Over seven matched runs, median CPU-side elapsed time per burst fell from 203.02 ms to 13.48 ms. The timing excludes the intentional 120 ms pause. A separate assertion waits for the actual scheduler, checks the final invalid draft, and confirms immediate Generate admission, preservation of the saved configuration and generated files, and cancellation on disposal. The fixture uses God 0.50.0 and Compatibility 0.6.4. The receipt links the native test result, strict compiler report and reproducible probe. [Validation receipt](Evidence/Validation0.1.1.json).

Place the probe from the receipt in a disposable project Editor test folder as a C# source file. Add an assembly reference to Geurts.GameForge.Archangels.Editor.Tests and a marker named ArchangelsDraftProbe.fixture beside Assets. Use the receipt Git pins and prerequisites. Use batchmode with graphics initialized for the attached panel lifecycle assertion.

## Historical 0.1.0 release acceptance

The source-bound [release receipt](Evidence/Release0.1.0.json) supersedes historical candidate publication status below. All seven current C# files exactly match native-tested44a8805:11/11checks passed, with no failed/skipped Archangels checks. The complete67-assembly default-diagnostic qualification is centralized once in Compatibilityv0.1.0:zero diagnostics,2,546inputs unchanged, both Archangels Editor/test assemblies included. All seven current C# raw hashes match that qualified source. Native immutable-package warn0 remains disclosed; only private complete-response copies restore default policy. Nine current worker regressions pass; the unchanged source IPC protocol has isolated actual Windows persistence/duplicate-launch/cleanup evidence, and is not deployed to live Dreadvault.

Visual acceptance is explicitly user-waived, not passed: “Ignore visual checks and push. Continue live queue.” Desktop control stays stopped. Compiler and functional requirements were not waived. Real reboot/pre-sign-in operation, native Notion writes, voice behavior, native Steam/network/player services and autonomous game-source repair remain outside this release's verified scope. Generating files starts no agents and provides no authentication. God0.44.0 is the required package floor; Compatibility0.1.0 is required transitively. The stale repository-identity paragraph in AGENTS.md remains untouched after automatic review rejection; README/package metadata identify the actual private repository.

The following sections retain historical evidence and its original limitations; they do not describe current remote publication or runtime state.

## Historical candidate status

Local candidate0.1.0: **10 historical Editor behavior tests passed, 0 failed/skipped** at f337a634. That fixture inherited suppressCommonWarnings=1 / warning level0; it is **not** the strict zero-warning gate. The current owning C# source, including boot-setup controls, separately compiles at visible warning level4 with all nowarn entries removed and warnings as errors, producing zero own-source diagnostics against real dependencies. This component check does not recompile dependency sources or establish native UI acceptance. Six worker checks pass. Python3.14.7 independently parses all six current actual-renderer TOMLs, verifies escaping/hashes/CRLF and confirms no forced model/effort fields. The durable record is [the archived 0.1.0 validation](Evidence/Validation0.1.0.json).

The tested Git-resolved source is f337a634f484beae093b50cf52d5f5c6f770e2d0. A read-only localhost Git server supplied that exact local candidate without a guessed public remote or embedded/file package. God resolved to its real0.43.0 Git pin5bab056bd33c873ccd3edce2814ae7870cdfb119. Private Odin4.0.2.4 and the existing repaired Quantum Console profile were copied from the machine's disposable sources. All retained C#/DLL/asmdef bytes match; Odin import removed its two inactive Unity.Mathematics module files because that optional package is absent. Exact observations/hashes are recorded. This does not establish stock vendor compatibility or grant redistribution. The initial compile found a Unity PackageInfo type ambiguity; the owning source was fixed before the recorded passing run.

The focused tests address material data-loss and interoperability risks that source inspection alone cannot establish: custom-file preservation before writes, deterministic TOML escaping, idempotency/removal, real God settings preservation/admission, absent optional GitFlow and hidden Toolkit/Odin lifecycle. They do not mirror every helper or chase coverage counts.

## Repeatable checks

Use a disposable short-path Windows Unity6000.6.3f1 project with a unique marker, separately acquired licensed Odin/QC, actual Git-resolved candidate packages, Test Framework1.8.0 and `Assets/csc.rsp` containing `-warnaserror+`. Set PlayerSettings.suppressCommonWarnings=false through the native Editor API and inspect actual compiler response files; a warnaserror flag with -warn:0 is insufficient. Full visible-warning dependency compilation currently has external Unity/uGUI/QC diagnostics, tracked separately; no suppression was added to obtain a pass. Include Archangels in manifest testables and deliberately omit optional GitFlow for absent-package acceptance. Never run against an open/live game. Keep private dependencies outside distribution.

Run Unity in background with `-batchmode -nographics -noaudio -projectPath <fixture> -runTests -testPlatform EditMode -testFilter Geurts.GameForge.Archangels.Tests -testResults <result.xml> -logFile <log>`. Do not add `-quit` to the asynchronous test runner. Check process exit, complete log and result XML together. Then run `python Tools~/Verify-Toml.py <fixture>/Evidence/Generated` against the actual C# renderer output.

`ExportRealRendererOutputForIndependentParsing` supplies neutral portable definition files during native tests. For current source component verification, compile owning Editor C# with the fixture's real resolved references, warning4/warnaserror and no added suppressions, then run `Tools~/Export-Portable.ps1 -CompiledFixtureRoot <marked-fixture>`. It calls that actual compiled Render method with current role text; it invokes no native Unity API. Run Verify-Toml.py against Evidence/GeneratedCurrent. Five core files go to ReadyToUse~/.codex/agents and optional Queue Steward separately. These are actual C# renderer artifacts, not hand-maintained instructions.

## Remaining acceptance

Native normal/narrow UI, Odin visible grouping, floating/docked layouts, skins/scaling/focus and physical interaction remain unverified. Hidden tree construction does not establish those results. New boot-setup UI has component compilation only. No real Notion write or voice acceptance is claimed. Windows boot-task installation, heartbeat, actual game-processor integration and same-S4U-context Git/local-login probes were observed; real reboot/pre-sign-in operation and successful unattended model repair remain distinct unverified evidence. The task is temporarily held for coordinated runner maintenance; consult current runtime status and the [worker guide](QueueWorker.md). No public package release/catalogue target/live Unity package installation is claimed.

God0.43.0 is the inspected API baseline. Its current store/Editor APIs are used directly. Existing consumers require their own manual source/documentation updates. Current Commandments0.68.0 single-entry work is a separate owner; generated role files route to GeurtsGameForgeCommandments/AGENTS.md.

Current guided setup source44a8805 passed11/11actualUnity6000.6.3f1Direct3D11 tests with no skips, including read-only missing/ready/stale/conflict transitions and the hiddenToolkit/Odin setup controls. The consumer's entire declared37assemblyCsc closure independently qualified with zero diagnostics/allinputsunchanged through Compatibility559. This supplements the disclosed native immutable-package warn0 policy; physical rendered appearance and the broader game compiler/shader/runtime closure remain separate.
