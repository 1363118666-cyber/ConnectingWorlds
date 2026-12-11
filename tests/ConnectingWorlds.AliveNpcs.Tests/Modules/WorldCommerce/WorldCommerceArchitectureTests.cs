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
    public void ShipsBrandedCatalogProductsAndIcons()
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
            "frame.alder-ember-walnut",
            "dagger.violet-vein-a2",
            "haircomb.nightwing-n1",
            "flute.nightingale-f1",
            "knifeset.grain-gouge-w3",
            "book.little-lantern-b1",
            "telescope.starstring-t1",
            "beadstrand.tide-tassel-s2",
            "barbell.ironfield-b2",
            "guitar.juniper-string-g1",
            "model.nightshift-m2"
        };
        var expectedOrdered = expectedIds.OrderBy(id => id, StringComparer.Ordinal).ToArray();
        var catalogProducts = catalog.RootElement.GetProperty("Products").EnumerateArray().ToArray();
        Assert.Equal(expectedOrdered, catalogProducts.Select(product => product.GetProperty("ProductId").GetString()!).OrderBy(id => id, StringComparer.Ordinal));
        Assert.Contains("photography", catalog.RootElement.GetProperty("Categories").EnumerateArray().Select(category => category.GetString()));
        Assert.Contains("adventure", catalog.RootElement.GetProperty("Categories").EnumerateArray().Select(category => category.GetString()));
        Assert.Contains("pastimes", catalog.RootElement.GetProperty("Categories").EnumerateArray().Select(category => category.GetString()));

        var defaultProducts = defaultContent.RootElement.GetProperty("Products");
        var zhProducts = zhContent.RootElement.GetProperty("Products");
        Assert.Equal(expectedOrdered, defaultProducts.EnumerateObject().Select(product => product.Name).OrderBy(id => id, StringComparer.Ordinal));
        Assert.Equal(expectedOrdered, zhProducts.EnumerateObject().Select(product => product.Name).OrderBy(id => id, StringComparer.Ordinal));

        var brands = new Dictionary<string, (string English, string Chinese)>
        {
            ["camera.morrow-vale-m2"] = ("Morrow & Vale", "Morrow & Vale"),
            ["film.sunmill-400"] = ("Sunmill", "Sunmill"),
            ["album.bramble-bay-travel"] = ("Bramble Bay", "Bramble Bay"),
            ["frame.alder-ember-walnut"] = ("Alder & Ember", "Alder & Ember"),
            ["dagger.violet-vein-a2"] = ("Violet Vein", "紫脉工坊"),
            ["haircomb.nightwing-n1"] = ("Nightwing", "夜翼"),
            ["flute.nightingale-f1"] = ("Nightingale", "夜莺工坊"),
            ["knifeset.grain-gouge-w3"] = ("Grain & Gouge", "木纹工坊"),
            ["book.little-lantern-b1"] = ("Little Lantern Press", "小灯出版社"),
            ["telescope.starstring-t1"] = ("Starstring", "星弦工坊"),
            ["beadstrand.tide-tassel-s2"] = ("Tide & Tassel", "潮汐流苏"),
            ["barbell.ironfield-b2"] = ("Ironfield", "铁原工坊"),
            ["guitar.juniper-string-g1"] = ("Juniper & String", "杜松弦音"),
            ["model.nightshift-m2"] = ("Nightshift", "夜行车房")
        };
        foreach (string id in expectedIds)
        {
            string englishName = defaultProducts.GetProperty(id).GetProperty("Name").GetString()!;
            string chineseName = zhProducts.GetProperty(id).GetProperty("Name").GetString()!;
            Assert.Contains(brands[id].English, englishName);
            Assert.Contains(brands[id].Chinese, chineseName);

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
        Assert.Equal(14, parsed.Products.Count);
        Assert.True(parsed.TryGet("camera.morrow-vale-m2", "zh", out ProductOffer? offer));
        Assert.Equal("Morrow & Vale M2 旁轴相机", offer!.Content.Name);
    }

    [Fact]
    public void ShipsRefinedAdventureProductsWithStableDefinitionsAndLocalizedContent()
    {
        string root = FindModuleRoot();
        string assets = Path.Combine(root, "assets", "world-commerce");
        string catalogJson = File.ReadAllText(Path.Combine(assets, "data", "catalog.json"));
        string defaultJson = File.ReadAllText(Path.Combine(assets, "content", "default", "world_commerce.json"));
        string zhJson = File.ReadAllText(Path.Combine(assets, "content", "zh", "world_commerce.json"));
        string ptJson = File.ReadAllText(Path.Combine(assets, "content", "pt", "world_commerce.json"));
        var localized = new Dictionary<string, string> { ["zh"] = zhJson, ["pt"] = ptJson };

        bool loaded = WorldCommerceCatalogLoader.TryLoad(
            catalogJson,
            defaultJson,
            localized,
            out ProductCatalog catalog,
            out IReadOnlyList<string> errors);

        Assert.True(loaded);
        Assert.Empty(errors);
        Assert.Contains(catalog.Categories, category => string.Equals(category, "adventure", StringComparison.OrdinalIgnoreCase));

        Assert.True(catalog.TryGet("dagger.violet-vein-a2", "zh", out ProductOffer? dagger));
        Assert.Equal("adventure", dagger!.Definition.CategoryId);
        Assert.Equal(1680, dagger.Definition.Price);
        Assert.Equal(3, dagger.Definition.DeliveryDays);
        Assert.Equal(21, dagger.Definition.RetentionDays);
        Assert.Equal("world-commerce.product.dagger.violet-vein-a2", dagger.Definition.KnowledgeId);
        Assert.False(dagger.Definition.MatureContent);
        Assert.Equal("紫脉工坊 A2 紫水晶短刀", dagger.Content.Name);
        Assert.Contains("紫水晶短刀", dagger.Content.Keywords);
        AssertPng(Path.Combine(assets, "ui", "products", "adventure", "violet-vein-a2-dagger.png"), 64, 64);
        AssertPng(Path.Combine(assets, "ui", "products", "adventure", "violet-vein-a2-dagger@4x.png"), 256, 256);

        Assert.True(catalog.TryGet("haircomb.nightwing-n1", "pt", out ProductOffer? hairComb));
        Assert.Equal("adventure", hairComb!.Definition.CategoryId);
        Assert.Equal(560, hairComb.Definition.Price);
        Assert.Equal(1, hairComb.Definition.DeliveryDays);
        Assert.Equal(14, hairComb.Definition.RetentionDays);
        Assert.Equal("world-commerce.product.haircomb.nightwing-n1", hairComb.Definition.KnowledgeId);
        Assert.False(hairComb.Definition.MatureContent);
        Assert.Equal("Pente de Cabelo Morcego Nightwing N1", hairComb.Content.Name);
        Assert.Contains("pente de cabelo morcego", hairComb.Content.Keywords);
        AssertPng(Path.Combine(assets, "ui", "products", "adventure", "nightwing-n1-hair-comb.png"), 64, 64);
        AssertPng(Path.Combine(assets, "ui", "products", "adventure", "nightwing-n1-hair-comb@4x.png"), 256, 256);
    }

    [Fact]
    public void ShipsPastimesProductsWithStableDefinitionsAndLocalizedContent()
    {
        string root = FindModuleRoot();
        string assets = Path.Combine(root, "assets", "world-commerce");
        string catalogJson = File.ReadAllText(Path.Combine(assets, "data", "catalog.json"));
        string defaultJson = File.ReadAllText(Path.Combine(assets, "content", "default", "world_commerce.json"));
        string zhJson = File.ReadAllText(Path.Combine(assets, "content", "zh", "world_commerce.json"));
        string ptJson = File.ReadAllText(Path.Combine(assets, "content", "pt", "world_commerce.json"));
        var localized = new Dictionary<string, string> { ["zh"] = zhJson, ["pt"] = ptJson };

        bool loaded = WorldCommerceCatalogLoader.TryLoad(
            catalogJson,
            defaultJson,
            localized,
            out ProductCatalog catalog,
            out IReadOnlyList<string> errors);

        Assert.True(loaded);
        Assert.Empty(errors);
        Assert.Contains(catalog.Categories, category => string.Equals(category, "pastimes", StringComparison.OrdinalIgnoreCase));

        Assert.True(catalog.TryGet("flute.nightingale-f1", "zh", out ProductOffer? flute));
        Assert.Equal("pastimes", flute!.Definition.CategoryId);
        Assert.Equal(1350, flute.Definition.Price);
        Assert.Equal(2, flute.Definition.DeliveryDays);
        Assert.Equal(21, flute.Definition.RetentionDays);
        Assert.Equal("world-commerce.product.flute.nightingale-f1", flute.Definition.KnowledgeId);
        Assert.Equal("夜莺工坊 F1 银月长笛", flute.Content.Name);
        Assert.Contains("银月长笛", flute.Content.Keywords);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "nightingale-f1-flute.png"), 64, 64);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "nightingale-f1-flute@4x.png"), 256, 256);

        Assert.True(catalog.TryGet("knifeset.grain-gouge-w3", "zh", out ProductOffer? knifeSet));
        Assert.Equal(680, knifeSet!.Definition.Price);
        Assert.Equal(1, knifeSet.Definition.DeliveryDays);
        Assert.Equal(21, knifeSet.Definition.RetentionDays);
        Assert.Equal("木纹工坊 W3 木雕刻刀套装", knifeSet.Content.Name);
        Assert.Contains("木雕刻刀套装", knifeSet.Content.Keywords);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "grain-gouge-w3-carving-set.png"), 64, 64);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "grain-gouge-w3-carving-set@4x.png"), 256, 256);

        Assert.True(catalog.TryGet("book.little-lantern-b1", "zh", out ProductOffer? book));
        Assert.Equal(420, book!.Definition.Price);
        Assert.Equal(1, book.Definition.DeliveryDays);
        Assert.Equal(14, book.Definition.RetentionDays);
        Assert.Equal("小灯出版社 B1 儿童识字绘本", book.Content.Name);
        Assert.Contains("儿童识字绘本", book.Content.Keywords);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "little-lantern-b1-picture-book.png"), 64, 64);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "little-lantern-b1-picture-book@4x.png"), 256, 256);

        Assert.True(catalog.TryGet("telescope.starstring-t1", "pt", out ProductOffer? telescope));
        Assert.Equal(1450, telescope!.Definition.Price);
        Assert.Equal(2, telescope.Definition.DeliveryDays);
        Assert.Equal(21, telescope.Definition.RetentionDays);
        Assert.Equal("Mini Telescópio Starstring T1", telescope.Content.Name);
        Assert.Contains("mini telescópio", telescope.Content.Keywords);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "starstring-t1-telescope.png"), 64, 64);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "starstring-t1-telescope@4x.png"), 256, 256);
    }

    [Fact]
    public void ShipsCollectiblePastimesProductsWithStableDefinitionsAndLocalizedContent()
    {
        string root = FindModuleRoot();
        string assets = Path.Combine(root, "assets", "world-commerce");
        string catalogJson = File.ReadAllText(Path.Combine(assets, "data", "catalog.json"));
        string defaultJson = File.ReadAllText(Path.Combine(assets, "content", "default", "world_commerce.json"));
        string zhJson = File.ReadAllText(Path.Combine(assets, "content", "zh", "world_commerce.json"));
        string ptJson = File.ReadAllText(Path.Combine(assets, "content", "pt", "world_commerce.json"));
        var localized = new Dictionary<string, string> { ["zh"] = zhJson, ["pt"] = ptJson };

        bool loaded = WorldCommerceCatalogLoader.TryLoad(
            catalogJson,
            defaultJson,
            localized,
            out ProductCatalog catalog,
            out IReadOnlyList<string> errors);

        Assert.True(loaded);
        Assert.Empty(errors);

        Assert.True(catalog.TryGet("beadstrand.tide-tassel-s2", "zh", out ProductOffer? beads));
        Assert.Equal("pastimes", beads!.Definition.CategoryId);
        Assert.Equal(520, beads.Definition.Price);
        Assert.Equal(1, beads.Definition.DeliveryDays);
        Assert.Equal(14, beads.Definition.RetentionDays);
        Assert.Equal("潮汐流苏 S2 贝壳珠串", beads.Content.Name);
        Assert.Contains("贝壳珠串", beads.Content.Keywords);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "tide-tassel-s2-shell-bead-strand.png"), 64, 64);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "tide-tassel-s2-shell-bead-strand@4x.png"), 256, 256);

        Assert.True(catalog.TryGet("barbell.ironfield-b2", "pt", out ProductOffer? barbell));
        Assert.Equal(1100, barbell!.Definition.Price);
        Assert.Equal(2, barbell.Definition.DeliveryDays);
        Assert.Equal(21, barbell.Definition.RetentionDays);
        Assert.Equal("Barra de Treino Ironfield B2", barbell.Content.Name);
        Assert.Contains("barra de treino", barbell.Content.Keywords);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "ironfield-b2-training-barbell.png"), 64, 64);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "ironfield-b2-training-barbell@4x.png"), 256, 256);

        Assert.True(catalog.TryGet("guitar.juniper-string-g1", "zh", out ProductOffer? guitar));
        Assert.Equal(1850, guitar!.Definition.Price);
        Assert.Equal(3, guitar.Definition.DeliveryDays);
        Assert.Equal(21, guitar.Definition.RetentionDays);
        Assert.Equal("杜松弦音 G1 原声吉他", guitar.Content.Name);
        Assert.Contains("原声吉他", guitar.Content.Keywords);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "juniper-string-g1-acoustic-guitar.png"), 64, 64);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "juniper-string-g1-acoustic-guitar@4x.png"), 256, 256);

        Assert.True(catalog.TryGet("model.nightshift-m2", "pt", out ProductOffer? motorcycle));
        Assert.Equal(680, motorcycle!.Definition.Price);
        Assert.Equal(1, motorcycle.Definition.DeliveryDays);
        Assert.Equal(21, motorcycle.Definition.RetentionDays);
        Assert.Equal("Modelo de Moto Nightshift M2", motorcycle.Content.Name);
        Assert.Contains("modelo de moto", motorcycle.Content.Keywords);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "nightshift-m2-motorcycle-model.png"), 64, 64);
        AssertPng(Path.Combine(assets, "ui", "products", "pastimes", "nightshift-m2-motorcycle-model@4x.png"), 256, 256);
    }

    [Fact]
    public void EnglishCommerceMemoryTemplatesUseNaturalDefiniteArticleBeforeProductName()
    {
        string root = FindModuleRoot();
        string path = Path.Combine(root, "assets", "world-commerce", "content", "default", "world_commerce.json");
        using JsonDocument json = JsonDocument.Parse(File.ReadAllText(path));
        foreach (JsonProperty product in json.RootElement.GetProperty("Products").EnumerateObject())
        {
            string template = product.Value.GetProperty("MemoryTemplate").GetString() ?? "";
            Assert.DoesNotContain(" a {product}", template);
            Assert.DoesNotContain(" an {product}", template);
            Assert.Contains("gave {npc} the {product}", template);
        }
    }

    [Fact]
    public void ChineseFluteUsesMeasureWordForWindInstrument()
    {
        string root = FindModuleRoot();
        string path = Path.Combine(root, "assets", "world-commerce", "content", "zh", "world_commerce.json");
        using JsonDocument json = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement flute = json.RootElement.GetProperty("Products").GetProperty("flute.nightingale-f1");
        string playerText = string.Join(" ",
            flute.GetProperty("Description").GetString(),
            flute.GetProperty("KnowledgeSummary").GetString(),
            flute.GetProperty("MemoryTemplate").GetString());

        Assert.DoesNotContain("一柄", playerText);
        Assert.Contains("一支", playerText);
    }

    [Fact]
    public void WorldCommerceCategoryLabelsCoverAllCatalogCategoriesInEveryLanguage()
    {
        string root = FindModuleRoot();
        string catalogPath = Path.Combine(root, "assets", "world-commerce", "data", "catalog.json");
        using JsonDocument catalog = JsonDocument.Parse(File.ReadAllText(catalogPath));
        string[] categories = catalog.RootElement.GetProperty("Categories")
            .EnumerateArray()
            .Select(category => category.GetString() ?? "")
            .Where(category => category.Length > 0)
            .ToArray();

        foreach (string locale in new[] { "default", "zh", "pt" })
        {
            Dictionary<string, string> text = ReadTranslations(Path.Combine(root, "i18n", locale + ".json"));
            Assert.True(text.ContainsKey("world-commerce.category.all"), locale + " category all");
            foreach (string category in categories)
            {
                string key = "world-commerce.category." + category;
                Assert.True(text.TryGetValue(key, out string? value), locale + " " + key);
                Assert.False(string.IsNullOrWhiteSpace(value), locale + " " + key);
            }
        }
    }

    [Fact]
    public void BrowseCategoryHoverTooltipIsDrawnAfterContentPanels()
    {
        string root = FindModuleRoot();
        string path = Path.Combine(root, "Modules", "WorldCommerce", "Presentation", "WorldCommerceMenu.Browse.cs");
        string source = File.ReadAllText(path);
        int browseStart = source.IndexOf("private void DrawBrowse(", StringComparison.Ordinal);
        int browseEnd = source.IndexOf("private string? DrawCategoryRail(", browseStart, StringComparison.Ordinal);
        Assert.True(browseStart >= 0, "DrawBrowse not found");
        Assert.True(browseEnd > browseStart, "DrawCategoryRail boundary not found");
        string browse = source[browseStart..browseEnd];
        int detail = browse.IndexOf("this.DrawBrowseDetail(b);", StringComparison.Ordinal);
        int hover = browse.IndexOf("IClickableMenu.drawHoverText", StringComparison.Ordinal);
        Assert.True(detail >= 0, "Browse detail draw not found");
        Assert.True(hover > detail, "Category hover text must be drawn after browse content panels");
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