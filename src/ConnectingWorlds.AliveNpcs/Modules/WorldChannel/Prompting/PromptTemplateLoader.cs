using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Loads English prompt skeletons from assets/world-channel/prompts.</summary>
internal sealed class PromptTemplateLoader : IPromptTemplateSource
{
    private readonly IMonitor monitor;
    private readonly Dictionary<string, string> templates = new(StringComparer.OrdinalIgnoreCase);

    public PromptTemplateLoader(IModHelper helper, IMonitor monitor)
        : this(
            Path.Combine(
                helper.DirectoryPath,
                WorldChannelAssetPaths.PromptsRoot.Replace('/', Path.DirectorySeparatorChar)),
            monitor)
    {
    }

    internal PromptTemplateLoader(string promptsDirectory, IMonitor monitor)
    {
        this.monitor = monitor;
        if (!Directory.Exists(promptsDirectory))
        {
            this.monitor.Log($"World prompts directory not found: {promptsDirectory}.", LogLevel.Error);
            return;
        }

        foreach (string path in Directory.GetFiles(promptsDirectory, "*.txt"))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            try
            {
                string template = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(template))
                {
                    this.monitor.Log($"World prompt template is empty: {path}.", LogLevel.Error);
                    continue;
                }

                this.templates[name] = template.Trim();
            }
            catch (Exception ex)
            {
                this.monitor.Log($"Could not read World prompt template '{path}': {ex.Message}", LogLevel.Error);
            }
        }

        this.monitor.Log($"Loaded {this.templates.Count} World prompt templates.", LogLevel.Info);
    }

    public string? Render(string templateName, IReadOnlyDictionary<string, string> replacements)
    {
        if (!this.templates.TryGetValue(templateName, out string? template))
        {
            this.monitor.Log($"World prompt template not loaded: {templateName}.", LogLevel.Error);
            return null;
        }

        List<string> missing = PromptTemplateRenderer.FindPlaceholders(template)
            .Where(name => !replacements.ContainsKey(name))
            .ToList();
        if (missing.Count > 0)
        {
            this.monitor.Log(
                $"World prompt template '{templateName}' is missing replacement(s): {string.Join(", ", missing)}.",
                LogLevel.Error);
            return null;
        }

        string? rendered = PromptTemplateRenderer.Render(template, replacements);
        if (rendered is null)
        {
            this.monitor.Log(
                $"World prompt template '{templateName}' still has unresolved placeholders after rendering.",
                LogLevel.Error);
            return null;
        }

        return rendered;
    }
    public bool Contains(string templateName)
    {
        return this.templates.ContainsKey(templateName);
    }
}
