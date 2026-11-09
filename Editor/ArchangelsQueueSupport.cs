// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using UnityEditor.PackageManager;

namespace Geurts.GameForge.Archangels.Editor
{
    /// <summary>Read-only optional-package admission; it never installs GitFlow or starts queue activity.</summary>
    public static class ArchangelsQueueSupport
    {
        public const string PackageIdentity = "com.geurts.gameforge.gitflow";
        public const string RoleIdentity = "gitflow_queue_steward";

        /// <summary>Reports the actual registered optional package; core roles do not require it.</summary>
        public static bool Installed => PackageInfo.GetAllRegisteredPackages().Any(package => package.name == PackageIdentity);

        /// <summary>Explains the verified integration limit without treating an installed package as a running recovery service.</summary>
        public static string Status => Installed
            ? "GitFlow is installed. Queue Steward definition and explicit boot-worker setup are available. Worker readiness depends on the game's actual configured runner, account/model access and recorded machine status. GitFlow 0.1.2 itself only supports read-only inspect_queue."
            : "GitFlow is not installed. Optional Queue Steward is unavailable; leave it disabled. Core Archangels works without GitFlow. No installation is started here.";

        /// <summary>Rejects enabling/generating queue assistance when its optional GitFlow prerequisite is absent.</summary>
        public static void RequireInstalledIfSelected(ArchangelsSettings settings)
        {
            if (settings.roles.Any(role => role.identifier == RoleIdentity && role.enabled) && !Installed)
                throw new InvalidOperationException(Status);
        }
    }
}
