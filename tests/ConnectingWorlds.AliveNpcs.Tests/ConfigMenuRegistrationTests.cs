using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Core.Config;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class ConfigMenuRegistrationTests
{
    [Fact]
    public void RegistrationExposesEverySharedConfigOption()
    {
        var backend = new FakeConfigMenuBackend();
        var config = new ModConfig();

        ConfigMenuRegistration.Register(
            backend,
            config,
            key => key,
            () => { },
            () => { });

        Assert.True(backend.IsRegistered);
        Assert.Equal(
            new[]
            {
                "enable-debug-commands",
                "record-travel-destination-key",
                "return-travel-destination-key",
                "select-place-area-key"
            },
            backend.Options.Select(option => option.FieldId));
        Assert.Equal(
            new[]
            {
                "config.enable-debug-commands.name",
                "config.record-travel-key.name",
                "config.return-travel-key.name",
                "config.select-place-area-key.name"
            },
            backend.Options.Select(option => option.Name));
        Assert.All(backend.Options, option => Assert.StartsWith("config.", option.Tooltip));
    }

    [Fact]
    public void ModEntryRegistersThePageWhenTheGameHasLaunched()
    {
        string sourceRoot = FindSourceRoot();
        string entry = File.ReadAllText(Path.Combine(sourceRoot, "ModEntry.cs"));
        string integration = File.ReadAllText(Path.Combine(
            sourceRoot,
            "Integrations",
            "GenericModConfigMenu",
            "GenericModConfigMenuIntegration.cs"));
        string backend = File.ReadAllText(Path.Combine(
            sourceRoot,
            "Integrations",
            "GenericModConfigMenu",
            "GenericModConfigMenuBackend.cs"));

        Assert.Contains("GameLoop.GameLaunched += this.OnGameLaunched", entry);
        Assert.Contains("GenericModConfigMenuIntegration.Register(", entry);
        Assert.Contains("spacechase0.GenericModConfigMenu", integration);
        Assert.Contains("api.AddBoolOption", backend);
        Assert.Contains("api.AddKeybind", backend);
    }

    [Fact]
    public void SavePersistsAndImmediatelyAppliesChangedSettings()
    {
        var backend = new FakeConfigMenuBackend();
        var config = new ModConfig();
        int saves = 0;
        int applies = 0;
        ConfigMenuRegistration.Register(
            backend,
            config,
            key => key,
            () => saves++,
            () => applies++);

        backend.SetBool("enable-debug-commands", false);
        backend.SetKeybind("record-travel-destination-key", "F6");
        backend.SetKeybind("return-travel-destination-key", "F7");
        backend.SetKeybind("select-place-area-key", "F8");
        backend.Save();

        Assert.False(config.EnableDebugCommands);
        Assert.Equal("F6", config.RecordTravelDestinationKey);
        Assert.Equal("F7", config.ReturnTravelDestinationKey);
        Assert.Equal("F8", config.SelectPlaceAreaKey);
        Assert.Equal(1, saves);
        Assert.Equal(1, applies);
    }

    [Fact]
    public void ResetRestoresDefaultsPersistsAndImmediatelyApplies()
    {
        var backend = new FakeConfigMenuBackend();
        var config = new ModConfig
        {
            EnableDebugCommands = false,
            RecordTravelDestinationKey = "F6",
            ReturnTravelDestinationKey = "F7",
            SelectPlaceAreaKey = "F8"
        };
        int saves = 0;
        int applies = 0;
        ConfigMenuRegistration.Register(
            backend,
            config,
            key => key,
            () => saves++,
            () => applies++);

        backend.Reset();

        Assert.True(config.EnableDebugCommands);
        Assert.Equal(ModConfig.DefaultRecordTravelDestinationKey, config.RecordTravelDestinationKey);
        Assert.Equal(ModConfig.DefaultReturnTravelDestinationKey, config.ReturnTravelDestinationKey);
        Assert.Equal(ModConfig.DefaultSelectPlaceAreaKey, config.SelectPlaceAreaKey);
        Assert.Equal(1, saves);
        Assert.Equal(1, applies);
    }

    [Fact]
    public void BlankTravelKeysFallBackToDefaultsWhenSaved()
    {
        var backend = new FakeConfigMenuBackend();
        var config = new ModConfig
        {
            RecordTravelDestinationKey = " ",
            ReturnTravelDestinationKey = "",
            SelectPlaceAreaKey = ""
        };
        ConfigMenuRegistration.Register(
            backend,
            config,
            key => key,
            () => { },
            () => { });

        backend.Save();

        Assert.Equal(ModConfig.DefaultRecordTravelDestinationKey, config.RecordTravelDestinationKey);
        Assert.Equal(ModConfig.DefaultReturnTravelDestinationKey, config.ReturnTravelDestinationKey);
        Assert.Equal(ModConfig.DefaultSelectPlaceAreaKey, config.SelectPlaceAreaKey);
    }

    private static string FindSourceRoot()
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

    private sealed class FakeConfigMenuBackend : IConfigMenuBackend
    {
        private readonly List<FakeOption> options = new();
        private Action reset = () => { };
        private Action save = () => { };

        public bool IsRegistered { get; private set; }
        public IReadOnlyList<FakeOption> Options => this.options;

        public void Register(Action reset, Action save)
        {
            this.IsRegistered = true;
            this.reset = reset;
            this.save = save;
        }

        public void AddBoolOption(
            string fieldId,
            Func<bool> getValue,
            Action<bool> setValue,
            Func<string> name,
            Func<string> tooltip)
        {
            this.options.Add(new FakeOption(
                fieldId,
                name(),
                tooltip(),
                value => setValue((bool)value),
                () => getValue()));
        }

        public void AddKeybindOption(
            string fieldId,
            string defaultValue,
            Func<string> getValue,
            Action<string> setValue,
            Func<string> name,
            Func<string> tooltip)
        {
            this.options.Add(new FakeOption(
                fieldId,
                name(),
                tooltip(),
                value => setValue((string)value),
                () => getValue()));
        }

        public void Reset() => this.reset();
        public void Save() => this.save();

        public void SetBool(string fieldId, bool value)
        {
            this.options.Single(option => option.FieldId == fieldId).SetValue(value);
        }

        public void SetKeybind(string fieldId, string value)
        {
            this.options.Single(option => option.FieldId == fieldId).SetValue(value);
        }

        public sealed record FakeOption(
            string FieldId,
            string Name,
            string Tooltip,
            Action<object> SetValue,
            Func<object> GetValue);
    }
}