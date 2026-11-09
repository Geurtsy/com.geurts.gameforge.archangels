// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Archangels.Editor
{
    /// <summary>Per-game configuration stored by God, separate from package source and machine credentials.</summary>
    [Serializable]
    public sealed class ArchangelsSettings : IValidatedBrickSettings
    {
        [HideInInspector] public int formatVersion = 1;
        [TabGroup("Configuration", "Project"), FoldoutGroup("Configuration/Project/Project details"), BoxGroup("Configuration/Project/Project details/Values", false)]
        [Tooltip("The name of this game or software project."), LabelText("Project name"), Required]
        [ValidateInput(nameof(ValidProjectName), "Enter 1 to 200 characters.")]
        public string projectName = "My project";
        [TabGroup("Configuration", "Project"), FoldoutGroup("Configuration/Project/Project details"), BoxGroup("Configuration/Project/Project details/Values", false)]
        [Tooltip("Optional HTTPS Notion GDD page link. This is a pointer, not authentication."), LabelText("Notion GDD link")]
        [ValidateInput(nameof(ValidNotionLink), "Use an empty or HTTPS notion.so / notion.site link without credentials.")]
        public string notionGameDesignLink = "";
        [TabGroup("Configuration", "Project"), FoldoutGroup("Configuration/Project/Project details"), BoxGroup("Configuration/Project/Project details/Values", false)]
        [Tooltip("Optional HTTPS Notion task-board link. Each teammate authorizes their own connection."), LabelText("Notion task-board link")]
        [ValidateInput(nameof(ValidNotionLink), "Use an empty or HTTPS notion.so / notion.site link without credentials.")]
        public string notionTaskBoardLink = "";
        [TabGroup("Configuration", "Project"), FoldoutGroup("Configuration/Project/Project rules"), BoxGroup("Configuration/Project/Project rules/Values", false)]
        [Tooltip("Project-specific guidance; never paste passwords, API keys or tokens here."), TextArea(4, 12), LabelText("Project rules")]
        [ValidateInput(nameof(ValidProjectRules), "Use at most 16000 characters; never include credentials.")]
        public string projectRules = "";
        [TabGroup("Configuration", "Roles"), FoldoutGroup("Configuration/Roles/Role definitions"), BoxGroup("Configuration/Roles/Role definitions/Values", false)]
        [Tooltip("Choose roles and append project-specific direction. Disabled owned files are removed only when unchanged."), ListDrawerSettings(IsReadOnly = true), LabelText("Enabled roles and overrides")]
        public ArchangelsRoleSettings[] roles = ArchangelsRoleSettings.Defaults();

        /// <summary>Rejects incompatible settings without repairing or overwriting saved data.</summary>
        public string ValidateSettings()
        {
            if (formatVersion != 1) return "Unsupported Archangels formatVersion. Use a compatible package; the saved file was preserved.";
            if (string.IsNullOrWhiteSpace(projectName) || projectName.Length > 200) return "Project name must contain 1 to 200 characters.";
            if (projectRules == null || projectRules.Length > 16000) return "Project rules must be present and at most 16000 characters.";
            if (!ValidNotionLink(notionGameDesignLink) || !ValidNotionLink(notionTaskBoardLink)) return "Use an empty link or an HTTPS notion.so / notion.site page link without credentials or a port.";
            if (roles == null || roles.Length != ArchangelsRoleSettings.Identifiers.Length) return "Archangels requires exactly one entry for each of its six role definitions.";
            var found = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (var role in roles)
                if (role == null || Array.IndexOf(ArchangelsRoleSettings.Identifiers, role.identifier) < 0 || !found.Add(role.identifier) || role.additionalInstructions == null || role.additionalInstructions.Length > 16000)
                    return "Role entries must have unique supported identities and instructions of at most 16000 characters.";
            return null;
        }

        /// <summary>Checks only the saved pointer shape; no network request or authentication is attempted.</summary>
        private static bool ValidNotionLink(string value)
        {
            if (value == "") return true;
            return value != null && value.Length <= 2048 && Uri.TryCreate(value, UriKind.Absolute, out var address) && address.Scheme == "https" &&
                address.IsDefaultPort && string.IsNullOrEmpty(address.UserInfo) &&
                (address.Host == "notion.so" || address.Host.EndsWith(".notion.so", StringComparison.OrdinalIgnoreCase) ||
                 address.Host == "notion.site" || address.Host.EndsWith(".notion.site", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Shares the project-name bound with Odin's inline field finding.</summary>
        private static bool ValidProjectName(string value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 200;

        /// <summary>Shares the authored-rule bound with Odin's inline field finding.</summary>
        private static bool ValidProjectRules(string value) => value != null && value.Length <= 16000;
    }

    /// <summary>One supported role's enabled preference and appended project direction.</summary>
    [Serializable]
    public sealed class ArchangelsRoleSettings
    {
        internal static readonly string[] Identifiers = { "lead_developer", "programmer", "forge_specialist", "tester", "reviewer", "gitflow_queue_steward" };
        [ReadOnly, Tooltip("Stable role identity used by the generated Codex file.")] public string identifier;
        [Tooltip("Generate this role. Existing unchanged owned files for disabled roles are removed by Generate Agent Files.")] public bool enabled = true;
        [TextArea(3, 10), Tooltip("Additional project direction. Does not grant permissions or replace Forge policy.")] public string additionalInstructions = "";

        /// <summary>Returns fresh independent role settings for a new project.</summary>
        public static ArchangelsRoleSettings[] Defaults()
        {
            return Array.ConvertAll(Identifiers, identity => new ArchangelsRoleSettings { identifier = identity, enabled = identity != "gitflow_queue_steward" });
        }
    }
}
