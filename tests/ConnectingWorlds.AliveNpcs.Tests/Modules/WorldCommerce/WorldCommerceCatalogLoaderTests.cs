using System;
using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class WorldCommerceCatalogLoaderTests
{
    [Fact]
    public void TryLoad_ParsesEmptyFrameworkContent()
    {
        bool loaded = WorldCommerceCatalogLoader.TryLoad(
            "{\"SchemaVersion\":1,\"Categories\":[],\"Products\":[]}",
            "{\"Products\":{}}",
            new Dictionary<string, string>(),
            out ProductCatalog? catalog,
            out IReadOnlyList<string> errors);

        Assert.True(loaded);
        Assert.NotNull(catalog);
        Assert.Empty(catalog!.Products);
        Assert.Empty(errors);
    }

    [Fact]
    public void TryLoad_ParsesCatalogAndLocalizedContent()
    {
        string catalogJson = @"
        {
          ""SchemaVersion"": 1,
          ""Categories"": [""gift""],
          ""Products"": [
            {
              ""ProductId"": ""camera"",
              ""CategoryId"": ""gift"",
              ""Price"": 1200,
              ""DeliveryDays"": 1,
              ""RetentionDays"": 14,
              ""KnowledgeId"": ""world-commerce.product.camera"",
              ""Enabled"": true
            }
          ]
        }";
        string defaultJson = @"
        {
          ""Products"": {
            ""camera"": {
              ""Name"": ""Camera"",
              ""Description"": ""A camera."",
              ""StyleName"": ""Classic"",
              ""KnowledgeSummary"": ""A camera."",
              ""KnowledgeTitle"": ""Camera"",
              ""Keywords"": [""camera""],
              ""MemoryTemplate"": ""{player} gave {npc} {product}.""
            }
          }
        }";
        string zhJson = defaultJson
            .Replace("\"Camera\"", "\"相机\"", StringComparison.Ordinal)
            .Replace("\"Classic\"", "\"经典\"", StringComparison.Ordinal);

        bool loaded = WorldCommerceCatalogLoader.TryLoad(
            catalogJson,
            defaultJson,
            new Dictionary<string, string> { ["zh"] = zhJson },
            out ProductCatalog? catalog,
            out IReadOnlyList<string> errors);

        Assert.True(loaded, string.Join(" | ", errors));
        Assert.True(catalog!.TryGet("camera", "zh", out ProductOffer? offer));
        Assert.Equal("经典", offer!.Content.StyleName);
    }

    [Fact]
    public void TryLoad_ReturnsFalseForMalformedJson()
    {
        bool loaded = WorldCommerceCatalogLoader.TryLoad(
            "{not json",
            "{\"Products\":{}}",
            new Dictionary<string, string>(),
            out ProductCatalog? catalog,
            out IReadOnlyList<string> errors);

        Assert.False(loaded);
        Assert.NotNull(catalog);
        Assert.Empty(catalog!.Products);
        Assert.NotEmpty(errors);
    }
}