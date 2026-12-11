using System;
using System.IO;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed class GlobalDestinationStore
{
    private readonly string path;

    public GlobalDestinationStore(string path)
    {
        this.path = path ?? throw new ArgumentNullException(nameof(path));
        Catalog = new WorldTravelDestinationCatalog();
    }

    public WorldTravelDestinationCatalog Catalog { get; private set; }

    public bool Load(out string error)
    {
        Catalog = new WorldTravelDestinationCatalog();
        error = "";
        if (!File.Exists(path))
            return true;

        try
        {
            string json = File.ReadAllText(path, System.Text.Encoding.UTF8);
            WorldTravelDestinationCatalog? catalog = WorldTravelJson.Deserialize<WorldTravelDestinationCatalog>(json);
            if (catalog is null || catalog.SchemaVersion != 1)
            {
                error = "Destination catalog schema is missing or unsupported.";
                return false;
            }
            catalog.Normalize();
            Catalog = catalog;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public bool Save(WorldTravelDestinationCatalog catalog, out string error)
    {
        error = "";
        if (catalog is null)
        {
            error = "Destination catalog is required.";
            return false;
        }

        string? directory = Path.GetDirectoryName(path);
        string tempPath = path + ".tmp";
        try
        {
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);
            catalog.Normalize();
            string json = WorldTravelJson.Serialize(catalog);
            File.WriteAllText(tempPath, json, new System.Text.UTF8Encoding(false));
            File.Move(tempPath, path, overwrite: true);
            Catalog = catalog;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            try
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
            catch
            {
                // The previous catalog is more important than temp-file cleanup.
            }
            return false;
        }
    }
}