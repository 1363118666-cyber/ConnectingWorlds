using System;
using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class ProductNameCustomizationTests
{
    [Fact]
    public void NormalizeName_CollapsesWhitespaceAndControlCharacters()
    {
        string normalized = ProductNameRules.Normalize("  Old\u0001Camera\r\nM2  ");

        Assert.Equal("Old Camera M2", normalized);
    }

    [Fact]
    public void Resolve_DoesNotTruncateLongOfficialName()
    {
        string officialName = new string('A', 80);

        string resolved = ProductNameOverrideService.Resolve(
            new WorldCommerceSaveData(),
            "camera",
            officialName);

        Assert.Equal(officialName, resolved);
    }

    [Fact]
    public void Set_PersistsOverrideAndResolveUsesIt()
    {
        var state = new WorldCommerceSaveData();
        int saves = 0;

        ProductNameOverrideResult result = ProductNameOverrideService.Set(
            state,
            "camera",
            "Official Camera",
            "  老莫相机  ",
            () => { saves++; return true; });

        Assert.Equal(ProductNameOverrideStatus.Saved, result.Status);
        Assert.Equal("老莫相机", state.ProductNameOverrides["camera"]);
        Assert.Equal("老莫相机", ProductNameOverrideService.Resolve(state, "camera", "Official Camera"));
        Assert.Equal(1, saves);
    }

    [Fact]
    public void Set_OfficialNameClearsOverride()
    {
        var state = new WorldCommerceSaveData();
        state.ProductNameOverrides["camera"] = "Old Name";

        ProductNameOverrideResult result = ProductNameOverrideService.Set(
            state,
            "camera",
            "Official Camera",
            "Official Camera",
            () => true);

        Assert.Equal(ProductNameOverrideStatus.Cleared, result.Status);
        Assert.DoesNotContain("camera", state.ProductNameOverrides);
    }

    [Fact]
    public void Set_PersistenceFailureRestoresPreviousName()
    {
        var state = new WorldCommerceSaveData();
        state.ProductNameOverrides["camera"] = "Old Name";

        ProductNameOverrideResult result = ProductNameOverrideService.Set(
            state,
            "camera",
            "Official Camera",
            "New Name",
            () => false);

        Assert.Equal(ProductNameOverrideStatus.PersistenceFailed, result.Status);
        Assert.Equal("Old Name", state.ProductNameOverrides["camera"]);
    }

    [Fact]
    public void SaveDataNormalize_CleansOverrideIdsAndNames()
    {
        var state = new WorldCommerceSaveData
        {
            ProductNameOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [" camera "] = "  Old\u0001Camera  ",
                ["blank"] = "   ",
                [""] = "Ignored"
            }
        };

        state.Normalize();

        Assert.Equal("Old Camera", state.ProductNameOverrides["camera"]);
        Assert.False(state.ProductNameOverrides.ContainsKey("blank"));
        Assert.False(state.ProductNameOverrides.ContainsKey(""));
    }
}