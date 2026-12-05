using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>A place outside Pelican Town that World News can report on.</summary>
internal sealed class WorldLocation
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Tone { get; set; } = "";
    public string Background { get; set; } = "";
    public List<WorldLandmark> Landmarks { get; set; } = new();
    public List<WorldGroup> Groups { get; set; } = new();
    public List<WorldNewsAngle> NewsAngles { get; set; } = new();
    public List<WorldConnection> Connections { get; set; } = new();
    public List<string> Constraints { get; set; } = new();

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.Name = (this.Name ?? "").Trim();
        this.Type = (this.Type ?? "").Trim();
        this.Summary = (this.Summary ?? "").Trim();
        this.Tone = (this.Tone ?? "").Trim();
        this.Background = (this.Background ?? "").Trim();

        this.Landmarks ??= new List<WorldLandmark>();
        this.Groups ??= new List<WorldGroup>();
        this.NewsAngles ??= new List<WorldNewsAngle>();
        this.Connections ??= new List<WorldConnection>();
        this.Constraints ??= new List<string>();

        foreach (WorldLandmark landmark in this.Landmarks)
            landmark.Normalize();
        this.Landmarks = this.Landmarks
            .Where(landmark => !string.IsNullOrWhiteSpace(landmark.Id))
            .GroupBy(landmark => landmark.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        foreach (WorldGroup group in this.Groups)
            group.Normalize();
        this.Groups = this.Groups
            .Where(group => !string.IsNullOrWhiteSpace(group.Id))
            .GroupBy(group => group.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        foreach (WorldNewsAngle angle in this.NewsAngles)
            angle.Normalize();
        this.NewsAngles = this.NewsAngles
            .Where(angle => !string.IsNullOrWhiteSpace(angle.Id) && angle.Description.Length > 0)
            .GroupBy(angle => angle.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        foreach (WorldConnection connection in this.Connections)
            connection.Normalize();
        this.Connections = this.Connections
            .Where(connection => !string.IsNullOrWhiteSpace(connection.LocationId))
            .GroupBy(connection => $"{connection.LocationId}|{connection.Type}", StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        for (int i = this.Constraints.Count - 1; i >= 0; i--)
        {
            this.Constraints[i] = (this.Constraints[i] ?? "").Trim();
            if (this.Constraints[i].Length == 0)
                this.Constraints.RemoveAt(i);
        }
    }

    public WorldNewsAngle? PickAngle(int importance, ulong saveId, int day, ISet<string> recentAngleIds)
    {
        importance = Math.Clamp(importance, 1, 5);

        List<WorldNewsAngle> candidates = this.NewsAngles
            .Where(angle => angle.ImportanceMin <= importance && importance <= angle.ImportanceMax)
            .ToList();

        if (candidates.Count == 0)
        {
            candidates = this.NewsAngles
                .Where(angle => angle.ImportanceMax >= importance)
                .ToList();
        }

        if (candidates.Count == 0)
            candidates = this.NewsAngles.ToList();

        if (candidates.Count == 0)
            return null;

        List<WorldNewsAngle> fresh = candidates
            .Where(angle => !recentAngleIds.Contains(angle.Id))
            .ToList();

        if (fresh.Count > 0)
            candidates = fresh;

        int index = (int)(StableHash($"{saveId}|{day}|{this.Id}|angle") % (ulong)candidates.Count);
        return candidates[index];
    }

    private static ulong StableHash(string text)
    {
        ulong hash = 14695981039346656037UL;
        foreach (byte b in Encoding.UTF8.GetBytes(text))
        {
            hash ^= b;
            hash *= 1099511628211UL;
        }

        return hash;
    }
}

internal sealed class WorldLandmark
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<string> Tags { get; set; } = new();
    public string Description { get; set; } = "";

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.Name = (this.Name ?? "").Trim();
        this.Description = (this.Description ?? "").Trim();
        this.Tags = NormalizeList(this.Tags);
    }

    internal static List<string> NormalizeList(List<string>? values)
    {
        values ??= new List<string>();
        for (int i = values.Count - 1; i >= 0; i--)
        {
            values[i] = (values[i] ?? "").Trim();
            if (values[i].Length == 0)
                values.RemoveAt(i);
        }

        return values
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}

internal sealed class WorldGroup
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<string> Tags { get; set; } = new();
    public List<string> Interests { get; set; } = new();

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.Name = (this.Name ?? "").Trim();
        this.Tags = WorldLandmark.NormalizeList(this.Tags);
        this.Interests = WorldLandmark.NormalizeList(this.Interests);
    }
}

internal sealed class WorldNewsAngle
{
    public string Id { get; set; } = "";
    public string Description { get; set; } = "";
    public int ImportanceMin { get; set; } = 1;
    public int ImportanceMax { get; set; } = 5;
    public List<string> Tags { get; set; } = new();
    public List<string> Examples { get; set; } = new();

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.Description = (this.Description ?? "").Trim();
        this.ImportanceMin = Math.Clamp(this.ImportanceMin, 1, 5);
        this.ImportanceMax = Math.Clamp(this.ImportanceMax, 1, 5);
        if (this.ImportanceMax < this.ImportanceMin)
            this.ImportanceMax = this.ImportanceMin;

        this.Tags = WorldLandmark.NormalizeList(this.Tags);
        this.Examples = WorldLandmark.NormalizeList(this.Examples);
    }
}

internal sealed class WorldConnection
{
    public string LocationId { get; set; } = "";
    public string Type { get; set; } = "";
    public List<string> Tags { get; set; } = new();

    public void Normalize()
    {
        this.LocationId = (this.LocationId ?? "").Trim();
        this.Type = (this.Type ?? "").Trim();
        this.Tags = WorldLandmark.NormalizeList(this.Tags);
    }
}