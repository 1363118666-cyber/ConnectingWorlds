using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Safe file operations for player-shared preset files.</summary>
internal static class WorldKnowledgeSharedPresetFiles
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static bool TryRenameDisplayName(
        string? fullPath,
        string? newDisplayName,
        IEnumerable<string>? allowedDirectories)
    {
        string name = (newDisplayName ?? "").Trim();
        if (name.Length == 0 || !IsInsideAnyDirectory(fullPath, allowedDirectories))
            return false;

        string path = Path.GetFullPath(fullPath!);
        string? temporaryPath = null;
        try
        {
            if (!File.Exists(path))
                return false;

            WorldKnowledgePresetPack? pack = JsonSerializer.Deserialize<WorldKnowledgePresetPack>(
                File.ReadAllText(path, Encoding.UTF8),
                JsonOptions);
            if (pack == null)
                return false;

            pack.Id = (pack.Id ?? "").Trim();
            if (pack.SchemaVersion != 1 || pack.Id.Length == 0)
                return false;

            pack.Name = name;
            temporaryPath = path + ".tmp-" + Guid.NewGuid().ToString("N");
            File.WriteAllText(
                temporaryPath,
                JsonSerializer.Serialize(pack, new JsonSerializerOptions { WriteIndented = true }),
                new UTF8Encoding(false));
            File.Move(temporaryPath, path, overwrite: true);
            temporaryPath = null;
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (temporaryPath != null)
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch
                {
                    // Best-effort cleanup of an incomplete temporary file.
                }
            }
        }
    }

    public static bool TryDelete(string? fullPath, IEnumerable<string>? allowedDirectories)
    {
        if (!IsInsideAnyDirectory(fullPath, allowedDirectories))
            return false;

        try
        {
            string path = Path.GetFullPath(fullPath!);
            if (!File.Exists(path))
                return false;
            File.Delete(path);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool IsInsideAnyDirectory(
        string? fullPath,
        IEnumerable<string>? allowedDirectories)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
            return false;

        string path;
        try
        {
            path = Path.GetFullPath(fullPath);
        }
        catch
        {
            return false;
        }

        foreach (string directory in allowedDirectories ?? Enumerable.Empty<string>())
        {
            if (string.IsNullOrWhiteSpace(directory))
                continue;

            string root;
            try
            {
                root = Path.GetFullPath(directory)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;
            }
            catch
            {
                continue;
            }

            if (path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}