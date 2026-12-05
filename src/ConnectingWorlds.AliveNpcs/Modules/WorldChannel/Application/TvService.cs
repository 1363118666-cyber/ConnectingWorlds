using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using StardewModdingAPI;
using StardewValley;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>
/// Loads/saves World TV state and generates one episode per due day.
/// Code chooses the day and the single location; the AI only writes the body.
/// </summary>
internal sealed class TvService
{

    private readonly IModHelper Helper;
    private readonly IMonitor Monitor;
    private readonly Action<Action> RunOnMainThread;
    private readonly WorldChannelText Text;
    private readonly WorldFactService Facts;
    private readonly PriceEffectService Prices;
    private readonly TvEpisodePlanner Planner;
    private readonly NewsPromptComposer PromptComposer;
    private readonly WorldChannelContentCatalog Content;
    private readonly TvEpisodeStore Store;
    private readonly TvUnsavedCacheStore PendingStore;
    private WorldLocationCatalog? Locations;
    public ITargetedMemorySink TargetedMemorySink { get; set; } = new AliveNpcsTargetedMemorySink(null, "");

    private TvSaveData State => this.Store.State;

    public TvService(
        IModHelper helper,
        IMonitor monitor,
        Action<Action> runOnMainThread,
        WorldChannelText text,
        WorldFactService facts,
        PriceEffectService prices,
        TvEpisodePlanner planner,
        NewsPromptComposer promptComposer,
        WorldChannelContentCatalog content)
    {
        this.Helper = helper;
        this.Monitor = monitor;
        this.RunOnMainThread = runOnMainThread;
        this.Text = text;
        this.Facts = facts;
        this.Prices = prices;
        this.Planner = planner;
        this.PromptComposer = promptComposer;
        this.Content = content;
        this.Store = new TvEpisodeStore(helper, monitor);
        this.PendingStore = new TvUnsavedCacheStore(helper, monitor);
    }

    public event Action<TvEpisode>? EpisodeReady;

    public TvProgram Program => this.State.Program;

    /// <summary>Debug-only test mode: force economic branches and bypass price/lottery pacing limits.</summary>
    public bool ForceEconomicEffects { get; set; }
    public TvDailyPlan TodayPlan { get; private set; } = new(false);
    public bool IsGenerating { get; private set; }
    private int GenerationVersion;

    public void Load()
    {
        this.Store.Load();
        this.Locations ??= WorldLocationCatalog.Load(this.Helper, this.Monitor, this.Content);
        this.PendingStore.Load();
        this.MergePendingEpisodeForToday();
        this.RefreshDailyPlan();
        this.RecoverPendingTargetedAudiences();

        this.IsGenerating = false;

        this.GenerationVersion++;
    }

    public void Save()
    {
        try
        {
            this.Locations ??= WorldLocationCatalog.Load(this.Helper, this.Monitor, this.Content);
            this.Store.Save();
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Could not save World TV settings: {ex.Message}", LogLevel.Error);
        }
    }

    public void Reset()
    {
        this.Store.Reset();
        this.PendingStore.Reset();
        this.TodayPlan = new TvDailyPlan(false);
        this.IsGenerating = false;
        this.GenerationVersion++;
    }

    public void RefreshDailyPlan()
    {
        if (!Context.IsWorldReady)
        {
            this.TodayPlan = new TvDailyPlan(false);
            return;
        }

        this.TodayPlan = TvScheduleMath.CreatePlan(
            Game1.uniqueIDForThisGame,
            (int)Game1.stats.DaysPlayed,
            this.Program);
    }

    /// <summary>Backfill facts for TV episodes that are generated or carry a code-owned economic impact.</summary>
    public void SyncFactsFromEpisodes()
    {
        foreach (TvEpisode episode in this.State.Episodes.Values)
        {
            string factId = $"tv:{episode.Id}";
            if (TvEpisodePublicationPolicy.ShouldWriteWorldFact(episode))
            {
                WorldFact fact = this.Facts.AddFromEpisode(episode);
                this.Prices.EnsureFromFact(fact);
            }
            else if (this.Facts.Contains(factId))
            {
                this.Facts.Remove(factId);
            }
        }
    }
    public TvEpisode? GetTodayEpisode()
    {
        if (!Context.IsWorldReady)
            return null;

        return this.State.Episodes.TryGetValue(this.GetTodayKey(), out TvEpisode? episode)
            ? episode
            : null;
    }

    public TvEpisode? GetLatestEpisode()
    {
        if (string.IsNullOrWhiteSpace(this.State.LatestEpisodeId))
            return null;

        return this.State.Episodes.TryGetValue(this.State.LatestEpisodeId, out TvEpisode? episode)
            ? episode
            : null;
    }

    public TvEpisode? GetDisplayEpisode()
    {
        return this.GetTodayEpisode() ?? this.GetLatestEpisode();
    }

    public IReadOnlyList<TvEpisode> GetEpisodesNewestFirst()
    {
        return TvEpisodeNavigation.SortNewestFirst(
            this.State.Episodes.Values.Where(episode =>
                string.Equals(episode.ProgramId, this.Program.Id, StringComparison.OrdinalIgnoreCase)));
    }

    public bool IsEconomicEffectAvailable(string kind)
    {
        return this.Prices.IsKindAvailable(kind);
    }

    public TvEpisode? GetEpisodeById(string? id)
    {
        return !string.IsNullOrWhiteSpace(id) && this.State.Episodes.TryGetValue(id, out TvEpisode? episode)
            ? episode
            : null;
    }

    /// <summary>Start today's episode as soon as the world is ready and the daily roll is due.</summary>
    public void TickDailyGeneration(IAliveNpcsApi? api)
    {
        bool hasTodayEpisode = this.GetTodayEpisode() is not null;
        if (!TvGenerationGate.ShouldStart(
            Context.IsWorldReady,
            this.Program.Enabled,
            this.TodayPlan.AirsToday,
            hasTodayEpisode,
            this.IsGenerating))
        {
            return;
        }

        WorldLocationCatalog locations = this.Locations ??= WorldLocationCatalog.Load(this.Helper, this.Monitor, this.Content);
        TvEpisodePlan? plan = this.Planner.Plan(
            api,
            this.Program,
            this.State.Episodes.Values,
            locations,
            this.GetTodayKey(),
            this.GenerationVersion,
            this.ForceEconomicEffects,
            this.TargetedMemorySink.IsAvailable);
        if (plan is null)
            return;

        TvEpisodeSlot slot = plan.Slot;
        this.IsGenerating = true;

        if (api is null)
        {
            this.Monitor.Log("World TV: AliveNpcs AI API is unavailable; using fallback text.", LogLevel.Warn);
            this.RunOnMainThread(() => this.StoreFallback(slot, "AI API unavailable"));
            return;
        }

        (string systemPrompt, string userPrompt) =
            this.PromptComposer.Build(this.Program, this.Text, slot, plan.Location, plan.Angle, plan.Parent);
        _ = this.GenerateAsync(api, slot, systemPrompt, userPrompt);
    }

    private async Task GenerateAsync(
        IAliveNpcsApi api,
        TvEpisodeSlot slot,
        string systemPrompt,
        string userPrompt)
    {
        try
        {
            string? raw = await api.GenerateOutputAsync(
                templateName: null,
                systemPrompt: systemPrompt,
                userPrompt: userPrompt).ConfigureAwait(false);

            NewsResponse? response = NewsResponseParser.Parse(raw);
            string headline = response is null
                ? TvFallbackText.BuildHeadline(slot.LocationName, slot.Effect, this.Text)
                : NewsResponseCleaner.Clean(response.Headline);
            string body = NewsResponseCleaner.Clean(response?.Body ?? raw);
            if (string.IsNullOrWhiteSpace(body))
            {
                this.RunOnMainThread(() => this.StoreFallback(slot, "AI returned empty text"));
                return;
            }

            if (string.IsNullOrWhiteSpace(headline))
                headline = TvFallbackText.BuildHeadline(slot.LocationName, slot.Effect, this.Text);
            this.RunOnMainThread(() => this.StoreEpisode(slot, body, "Ai", headline));
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"World TV generation failed: {ex.Message}", LogLevel.Warn);
            this.RunOnMainThread(() => this.StoreFallback(slot, "AI request failed"));
        }
    }

    private void StoreFallback(TvEpisodeSlot slot, string reason)
    {
        if (!this.CanStore(slot))
            return;

        WorldEffectPlan? fallbackEffect = slot.Effect ?? WorldEffectPlan.FromEconomicImpact(slot.EconomicImpact);
        string body = TvFallbackText.BuildBody(slot.LocationName, fallbackEffect, this.Text);
        string headline = TvFallbackText.BuildHeadline(slot.LocationName, fallbackEffect, this.Text);
        this.Monitor.Log($"World TV: {reason}; using fallback for {slot.LocationName}.", LogLevel.Info);
        this.StoreEpisode(slot, body, "Fallback", headline);
    }

    private void StoreEpisode(TvEpisodeSlot slot, string body, string source, string headline)
    {
        if (!this.CanStore(slot))
            return;

        TvEpisode episode = TvEpisodeFactory.Create(
            slot,
            title: this.Text.ProgramName(this.Program.Name),
            headline: NormalizeHeadline(headline),
            body: body,
            source: source);
        this.State.Episodes[episode.Id] = episode;
        this.State.LatestEpisodeId = episode.Id;
        this.SettleLotteryIfNeeded(episode);
        this.IsGenerating = false;
        this.Save();
        this.RememberPendingEpisode(episode);

        if (TvEpisodePublicationPolicy.ShouldWriteWorldFact(episode))
        {
            WorldFact fact = this.Facts.AddFromEpisode(episode);
            this.Prices.EnsureFromFact(fact);
        }

        if (TvEpisodePublicationPolicy.ShouldDeliverTargetedAudience(episode))
            this.DeliverTargetedAudience(episode);

        this.EpisodeReady?.Invoke(episode);
        this.Monitor.Log($"World TV episode ready: {episode.LocationName} ({episode.Source}, {episode.Body.Length} chars, headline={episode.Headline}).", LogLevel.Info);
    }

    private void RecoverPendingTargetedAudiences()
    {
        try
        {
            var delivery = new TargetedNewsDeliveryService(this.TargetedMemorySink, this.Content);
            int recovered = delivery.DeliverPending(
                this.State.Episodes.Values,
                GetNpcDisplayName,
                this.Save,
                (int)Game1.stats.DaysPlayed);
            if (recovered > 0)
                this.Monitor.Log($"World TV targeted memory recovery completed for {recovered} episode(s).", LogLevel.Info);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"World TV targeted memory recovery failed safely: {ex.Message}", LogLevel.Warn);
        }
    }
    private void DeliverTargetedAudience(TvEpisode episode)
    {
        if (episode.TargetedAudience is not { Recipients.Count: > 0 })
            return;

        try
        {
            var delivery = new TargetedNewsDeliveryService(this.TargetedMemorySink, this.Content);
            delivery.Deliver(episode, GetNpcDisplayName, () =>
            {
                this.Save();
                this.RememberPendingEpisode(episode);
            });
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"World TV targeted memory delivery failed safely: {ex.Message}", LogLevel.Warn);
        }
    }

    private static string GetNpcDisplayName(string npcName)
    {
        return NpcDisplayNameResolver.Resolve(npcName);
    }
    private void SettleLotteryIfNeeded(TvEpisode episode)
    {
        if (episode.Effect?.Lottery is null)
            return;

        var settledIds = new HashSet<string>(this.State.SettledLotteryIds, StringComparer.Ordinal);
        bool changed = LotterySettlementService.SettleIfNeeded(
            episode,
            settledIds,
            () => Game1.player?.Money ?? 0,
            amount =>
            {
                if (Game1.player is null)
                    return;

                Game1.player.Money = (int)Math.Min(int.MaxValue, (long)Game1.player.Money + Math.Max(0, amount));
            });
        if (!changed)
            return;

        this.State.SettledLotteryIds = settledIds
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();

        LotteryResult result = episode.Effect.Lottery;
        this.Monitor.Log(
            $"World TV lottery settled: winner={result.WinnerDisplayName}, player={result.WinnerIsPlayer}, draw={result.DrawType}, wheel={result.WheelId}, tier={result.PrizeTierId}, award={result.AwardAmount} G, walletBase={result.WealthBase} G, applied={result.AppliedToPlayer}.",
            LogLevel.Info);
    }

    private static string NormalizeHeadline(string? headline)
    {
        string value = (headline ?? "")
            .Replace("\r", " ")
            .Replace('\n', ' ')
            .Trim();
        return value.Length <= 60 ? value : value[..60].TrimEnd() + "…";
    }

    private bool CanStore(TvEpisodeSlot slot)
    {
        if (!Context.IsWorldReady || Game1.uniqueIDForThisGame != slot.SaveId || slot.GenerationVersion != this.GenerationVersion)
        {
            this.Monitor.Log("World TV generation finished after the save changed; discarding it.", LogLevel.Warn);
            this.IsGenerating = false;
            return false;
        }

        return true;
    }


    public void EnsureTodayEpisode(IAliveNpcsApi? api)
    {
        this.TickDailyGeneration(api);
    }

    private string GetTodayKey()
    {
        return $"{this.Program.Id}_{Game1.year}_{Game1.currentSeason}_{Game1.dayOfMonth}";
    }

    private void MergePendingEpisodeForToday()
    {
        string saveKey = this.GetSaveKey();
        if (!this.PendingStore.Data.PendingBySave.ContainsKey(saveKey))
            return;

        string todayKey = this.GetTodayKey();
        TvEpisode? pending = TvUnsavedEpisodeSelection.Select(
            this.PendingStore.Data,
            saveKey,
            todayKey);

        if (pending is not null && !this.State.Episodes.ContainsKey(todayKey))
        {
            this.State.Episodes[pending.Id] = pending;
            this.State.LatestEpisodeId = pending.Id;
            this.SettleLotteryIfNeeded(pending);
            this.Save();
            this.Monitor.Log($"Recovered today's unsaved World TV episode: {pending.Id}.", LogLevel.Info);
            return;
        }

        this.PendingStore.Data.PendingBySave.Remove(saveKey);
        this.PendingStore.Save();
    }

    private void RememberPendingEpisode(TvEpisode episode)
    {
        this.PendingStore.Data.PendingBySave[this.GetSaveKey()] = episode;
        this.PendingStore.Save();
    }

    private string GetSaveKey()
    {
        return Game1.uniqueIDForThisGame.ToString(CultureInfo.InvariantCulture);
    }
}