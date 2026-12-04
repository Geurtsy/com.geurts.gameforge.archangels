# Geurts Game Forge Archangels

Optional Forge brick for a human coordinator and a small AI development team. It creates actual project-scoped Codex roles and provides a Unity configuration screen. It does not run models or connect to Notion by itself.

Version **0.1.2**, distributed through the [private source repository](https://github.com/Geurtsy/com.geurts.gameforge.archangels). Select its immutable versioned release explicitly after required prerequisites are ready. Publishing source does not install it in a game.

Start with [the beginner guide](Documentation~/BeginnerGuide.md). Five core roles are enabled by default: lead developer, programmer, Forge specialist, tester and reviewer. A sixth, **GitFlow Queue Steward**, starts OFF and is available only when GitFlow is installed. The separate optional [Windows boot supervisor](Documentation~/QueueWorker.md) reuses an existing game's supported queue processor. GitFlow0.1.2 itself is read-only; the game runner owns actual checks, bounded repairs and publication.

Unity entry: **Tools > Geurts Game Forge > Archangels**, also available through God's installed-brick menu. Configure the project, select **Save Settings**, then **Generate Agent Files**. These actions do not launch AI work.

| What you need | Where |
|---|---|
| Setup, Notion workflow, sharing, manual updates | [Beginner guide](Documentation~/BeginnerGuide.md) |
| Ready-made core Codex role files | [Portable files](ReadyToUse~/.codex/agents/) |
| Common behavior and each role's source | [Role definitions](RoleDefinitions~/) |
| Supported code entry points | [API guide](Documentation~/API.md) |
| Actual checks and remaining acceptance | [Validation](Documentation~/Validation.md) |

Requires Unity6000.6.3f1+, God0.44.0+ and separately licensed Odin Inspector/Quantum Console. Forge's project prerequisites still apply. No licensed assets or credentials are included. The package is Editor-only; it adds no game AI or player runtime assembly. God, Angels and Commandments retain their names and ownership.

God0.44.0 requires the independent [Compatibility0.1.0 core](https://github.com/Geurtsy/com.geurts.gameforge.compatibility/releases/tag/v0.1.0). Prepare Compatibility first through its host route if broken vendor compilation prevents Unity setup. Installation and updates are explicit. Draft checks are grouped while you edit, and explicit Save and Generate actions still validate immediately. The existing Windows release job uses the shared committed Unity metadata action. Unity 6000.6.10f1 passed 5 focused Editor checks for this package. The shared fixture compiled 31 assemblies with zero default C# diagnostics. Nine isolated worker checks passed and all six generated role files parsed independently. See the [validation report](Documentation~/Validation.md) for benchmark scope and exact release evidence.
