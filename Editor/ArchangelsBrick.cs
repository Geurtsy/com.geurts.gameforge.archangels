// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine.Scripting;

namespace Geurts.GameForge.Archangels.Editor
{
    /// <summary>Registers the optional Editor-only configuration owner without starting agents or external work.</summary>
    [Brick, Preserve]
    public sealed class ArchangelsBrick : IBrick, IBrickSettingsValidation
    {
        public const string PackageIdentity = "com.geurts.gameforge.archangels";
        public const string PackageVersion = "0.1.1";
        public string Id => PackageIdentity;
        public string DisplayName => "Geurts Game Forge Archangels";
        public string Version => PackageVersion;
        public string[] Dependencies => new[] { BrickHost.GodId };

        /// <summary>Checks settings through God's owner schema; this never writes or contacts a service.</summary>
        public void ValidateSettingsJson(string json) => BrickSettingsStore.ValidateJson<ArchangelsSettings>(json);
        /// <summary>Retains a passive Editor lifecycle; explicit UI actions own all writes.</summary>
        public void Start(BrickContext context) { }
        /// <summary>Releases no external work because registration never starts any.</summary>
        public void Stop() { }
    }
}
