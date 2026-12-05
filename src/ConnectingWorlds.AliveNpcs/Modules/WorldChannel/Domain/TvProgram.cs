using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>The editable settings of the World News program.</summary>
internal sealed class TvProgram
{
    public string Id { get; set; } = "world_news";
    public string Name { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public string Cadence { get; set; } = "random_daily";
    public string DayOfWeek { get; set; } = "Mon";
    public int IntervalDays { get; set; } = 2;
    public int DailyAirChancePercent { get; set; } = 25;
    public int LowImportanceWeight { get; set; } = 60;
    public int MediumImportanceWeight { get; set; } = 30;
    public int HighImportanceWeight { get; set; } = 10;
    public List<string> Topics { get; set; } = new();
    public string Tone { get; set; } = "";
    public string PromptHints { get; set; } = "";

    public void Normalize()
    {
        this.Id = string.IsNullOrWhiteSpace(this.Id) ? "world_news" : this.Id;
        this.Name = (this.Name ?? "").Trim();
        this.Cadence = "random_daily";
        this.DayOfWeek = string.IsNullOrWhiteSpace(this.DayOfWeek) ? "Mon" : this.DayOfWeek;
        this.IntervalDays = Math.Clamp(this.IntervalDays, 1, 60);
        this.DailyAirChancePercent = Math.Clamp(this.DailyAirChancePercent, 0, 100);
        this.LowImportanceWeight = Math.Clamp(this.LowImportanceWeight, 0, 1000);
        this.MediumImportanceWeight = Math.Clamp(this.MediumImportanceWeight, 0, 1000);
        this.HighImportanceWeight = Math.Clamp(this.HighImportanceWeight, 0, 1000);
        if (this.LowImportanceWeight + this.MediumImportanceWeight + this.HighImportanceWeight <= 0)
        {
            this.LowImportanceWeight = 60;
            this.MediumImportanceWeight = 30;
            this.HighImportanceWeight = 10;
        }
        this.Topics ??= new List<string>();
        this.Tone = (this.Tone ?? "").Trim();
        this.PromptHints = (this.PromptHints ?? "").Trim();

        for (int i = this.Topics.Count - 1; i >= 0; i--)
        {
            this.Topics[i] = (this.Topics[i] ?? "").Trim();
            if (this.Topics[i].Length == 0)
                this.Topics.RemoveAt(i);
        }
    }
}