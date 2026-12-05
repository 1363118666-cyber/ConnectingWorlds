using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class WorldCommerceArchitectureTests
{
    [Fact]
    public void ModuleUsesApprovedFoldersAndBootstrapsFromModEntry()
    {
        string root = FindModuleRoot();
        string module = Path.Combine(root, "Modules", "WorldCommerce");
        Assert.True(File.Exists(Path.Combine(module, "WorldCommerceModule.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Presentation", "WorldCommerceAppRegistrar.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Presentation", "WorldCommerceMenu.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Presentation", "WorldCommerceIcons.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Commands", "WorldCommerceDebugCommands.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Shared", "WorldKnowledge", "WorldKnowledgeBridgeContracts.cs")));
        Assert.False(Directory.Exists(Path.Combine(root, "Commerce")));

        string entry = File.ReadAllText(Path.Combine(root, "ModEntry.cs"));
        Assert.Contains("new WorldCommerceModule", entry);
        Assert.DoesNotContain("InjectGossip", entry);
    }

    [Fact]
    public void CommerceSaveDataDoesNotDuplicateWorldKnowledge()
    {
        string json = JsonSerializer.Serialize(new WorldCommerceSaveData()).ToLowerInvariant();

        Assert.DoesNotContain("knowledge", json);
        Assert.DoesNotContain("keywords", json);
        Assert.DoesNotContain("content", json);
    }
    [Fact]
    public void ShipsFirstPhotographyCatalogWithBrandedProductsAndIcons()
    {
        string root = FindModuleRoot();
        string assets = Path.Combine(root, "assets", "world-commerce");
        string catalogPath = Path.Combine(assets, "data", "catalog.json");
        string defaultPath = Path.Combine(assets, "content", "default", "world_commerce.json");
        string zhPath = Path.Combine(assets, "content", "zh", "world_commerce.json");
        Assert.True(File.Exists(catalogPath));
        Assert.True(File.Exists(defaultPath));
        Assert.True(File.Exists(zhPath));

        string catalogJson = File.ReadAllText(catalogPath);
        string defaultJson = File.ReadAllText(defaultPath);
        string zhJson = File.ReadAllText(zhPath);
        using JsonDocument catalog = JsonDocument.Parse(catalogJson);
        using JsonDocument defaultContent = JsonDocument.Parse(defaultJson);
        using JsonDocument zhContent = JsonDocument.Parse(zhJson);

        string[] expectedIds =
        {
            "camera.morrow-vale-m2",
            "film.sunmill-400",
            "album.bramble-bay-travel",
            "frame.alder-ember-walnut"
        };
        var expectedOrdered = expectedIds.OrderBy(id => id, StringComparer.Ordinal).ToArray();
        var catalogProducts = catalog.RootElement.GetProperty("Products").EnumerateArray().ToArray();
        Assert.Equal(expectedOrdered, catalogProducts.Select(product => product.GetProperty("ProductId").GetString()!).OrderBy(id => id, StringComparer.Ordinal));
        Assert.Contains("photography", catalog.RootElement.GetProperty("Categories").EnumerateArray().Select(category => category.GetString()));

        var defaultProducts = defaultContent.RootElement.GetProperty("Products");
        var zhProducts = zhContent.RootElement.GetProperty("Products");
        Assert.Equal(expectedOrdered, defaultProducts.EnumerateObject().Select(product => product.Name).OrderBy(id => id, StringComparer.Ordinal));
        Assert.Equal(expectedOrdered, zhProducts.EnumerateObject().Select(product => product.Name).OrderBy(id => id, StringComparer.Ordinal));

        var brands = new Dictionary<string, string>
        {
            ["camera.morrow-vale-m2"] = "Morrow & Vale",
            ["film.sunmill-400"] = "Sunmill",
            ["album.bramble-bay-travel"] = "Bramble Bay",
            ["frame.alder-ember-walnut"] = "Alder & Ember"
        };
        foreach (string id in expectedIds)
        {
            string englishName = defaultProducts.GetProperty(id).GetProperty("Name").GetString()!;
            string chineseName = zhProducts.GetProperty(id).GetProperty("Name").GetString()!;
            Assert.Contains(brands[id], englishName);
            Assert.Contains(brands[id], chineseName);

            string iconPath = catalogProducts
                .Single(product => product.GetProperty("ProductId").GetString() == id)
                .GetProperty("IconPath")
                .GetString()!;
            AssertPng(Path.Combine(assets, iconPath.Replace('/', Path.DirectorySeparatorChar)), 64, 64);
        }

        var localized = new Dictionary<string, string> { ["zh"] = zhJson };
        bool loaded = WorldCommerceCatalogLoader.TryLoad(
            catalogJson,
            defaultJson,
            localized,
            out ProductCatalog parsed,
            out IReadOnlyList<string> errors);
        Assert.True(loaded);
        Assert.Empty(errors);
        Assert.Equal(4, parsed.Products.Count);
        Assert.True(parsed.TryGet("camera.morrow-vale-m2", "zh", out ProductOffer? offer));
        Assert.Equal("Morrow & Vale M2 旁轴相机", offer!.Content.Name);
    }

    [Fact]
    public void WorldCommerceShipsComputerAppIconsAtNativeSizes()
    {
        string root = FindModuleRoot();
        string ui = Path.Combine(root, "assets", "world-commerce", "ui");
        AssertPng(Path.Combine(ui, "app.png"), 16, 16);
        AssertPng(Path.Combine(ui, "app@4x.png"), 64, 64);
    }

    [Fact]
    public void WorldCommerceTranslationKeysExistInBothLanguages()
    {
        string root = FindModuleRoot();
        Dictionary<string, string> defaultText = ReadTranslations(Path.Combine(root, "i18n", "default.json"));
        Dictionary<string, string> chineseText = ReadTranslations(Path.Combine(root, "i18n", "zh.json"));

        string[] keys =
        {
            "world-commerce.app.name",
            "world-commerce.empty",
            "world-commerce.orders",
            "world-commerce.orders.empty",
            "world-commerce.status.pending",
            "world-commerce.status.delivered",
            "world-commerce.status.refunded"
        };
        foreach (string key in keys)
        {
            Assert.True(defaultText.TryGetValue(key, out string? en), key);
            Assert.True(chineseText.TryGetValue(key, out string? zh), key);
            Assert.False(string.IsNullOrWhiteSpace(en), key);
            Assert.False(string.IsNullOrWhiteSpace(zh), key);
        }

        Assert.Equal(
            defaultText.Keys.OrderBy(key => key, StringComparer.Ordinal),
            chineseText.Keys.OrderBy(key => key, StringComparer.Ordinal));
    }


    private static void AssertPng(string path, int width, int height)
    {
        Assert.True(File.Exists(path), path);
        byte[] header = File.ReadAllBytes(path).Take(26).ToArray();
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, header.Take(8));
        int actualWidth = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
        int actualHeight = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
        Assert.Equal(width, actualWidth);
        Assert.Equal(height, actualHeight);
        Assert.Contains(header[25], new byte[] { 4, 6 });
    }

    private static Dictionary<string, string> ReadTranslations(string path)
    {
        using JsonDocument json = JsonDocument.Parse(File.ReadAllText(path));
        return json.RootElement.EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetString() ?? "");
    }

    private static string FindModuleRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            string candidate = Path.Combine(current.FullName, "src", "ConnectingWorlds.AliveNpcs");
            if (Directory.Exists(candidate))
                return candidate;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not find src/ConnectingWorlds.AliveNpcs.");
    }
}