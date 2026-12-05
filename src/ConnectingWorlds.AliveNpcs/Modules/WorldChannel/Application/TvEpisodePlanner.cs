using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using ConnectingWorlds.AliveNpcs.Shared.Effects;
using ConnectingWorlds.AliveNpcs.Shared.World;
using StardewModdingAPI;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Selects the code-owned facts and creative inputs for one news episode.</summary>
internal sealed class TvEpisodePlanner
{
    private readonly IMonitor monitor;
    private readonly WorldFactService facts;
    private readonly PriceEffectService prices;
    private readonly EconomyEffectConfig economy;
    private readonly WorldEffectRegistry worldEffects;
    private readonly WorldEffectBranchCatalog effectBranches;
    private readonly NpcInterestProfileCatalog npcProfiles;
    private readonly TargetedNewsProfileCatalog targetedProfiles;
    private readonly TargetedNewsAudienceCircleCatalog targetedCircles;
    private readonly TargetedNewsAngleInterestCatalog targetedAngleInterests;

    public TvEpisodePlanner(
        IMonitor monitor,
        WorldFactService facts,
        PriceEffectService prices,
        EconomyEffectConfig economy,
        WorldEffectRegistry worldEffects,
        WorldEffectBranchCatalog effectBranches,
        NpcInterestProfileCatalog npcProfiles,
        TargetedNewsProfileCatalog targetedProfiles,
        TargetedNewsAudienceCircleCatalog targetedCircles,
        TargetedNewsAngleInterestCatalog targetedAngleInterests)
    {
        this.monitor = monitor;
        this.facts = facts;
        this.prices = prices;
        this.economy = economy;
        this.worldEffects = worldEffects;
        this.effectBranches = effectBranches;
        this.npcProfiles = npcProfiles;
        this.targetedProfiles = targetedProfiles;
        this.targetedCircles = targetedCircles;
        this.targetedAngleInterests = targetedAngleInterests;
    }

    public TvEpisodePlan? Plan(
        IAliveNpcsApi? api,
        TvProgram program,
        IEnumerable<TvEpisode> episodes,
        WorldLocationCatalog locations,
        string todayKey,
        int generationVersion,
        bool forceEconomicEffects,
        bool targetedMemoryAvailable)
    {
        WorldLocation location = locations.Pick(
            Game1.uniqueIDForThisGame,
            (int)Game1.stats.DaysPlayed,
            program.Id);

        int importance = this.RollImportance(program, episodes);
        int totalDay = (int)Game1.stats.DaysPlayed;
        HashSet<string> recentAngles = this.GetRecentAngleIds(episodes);
        ChainPlan chain = this.BuildChainPlan(program, location, importance, todayKey);
        Random effectRandom = new(TvScheduleMath.StableSeed(
            $"{Game1.uniqueIDForThisGame}|{totalDay}|{program.Id}|effect-branch"));

        NewsEffectChoice? choice = null;
        if (chain.Parent is not null)
        {
            choice = this.SelectNewsEffect(
                api,
                location,
                importance,
                chain.Parent.Tags,
                recentAngles,
                totalDay,
                todayKey,
                forceEconomicEffects,
                effectRandom);
            if (choice is null)
            {
                this.monitor.Log("World TV: follow-up had no compatible effect branch; generating independently.", LogLevel.Info);
                chain = IndependentChainPlan(todayKey);
            }
        }

        choice ??= this.SelectNewsEffect(
            api,
            location,
            importance,
            parentTags: null,
            recentAngles,
            totalDay,
            todayKey,
            forceEconomicEffects,
            effectRandom);
        if (choice is null)
        {
            this.monitor.Log("World TV: no eligible effect branch; episode generation skipped.", LogLevel.Error);
            return null;
        }

        WorldNewsAngle? angle = choice.Angle;
        string angleId = angle?.Id ?? "";
        WorldEffectPlan? effect = choice.Effect;
        EconomicImpact? economicImpact = effect?.ToEconomicImpact();
        if (chain.Parent is not null && choice.Branch is not null)
        {
            HashSet<string> branchTags = new(choice.Branch.CauseTags, StringComparer.OrdinalIgnoreCase);
            foreach (string tag in choice.Branch.InterestTags.Concat(angle?.Tags ?? new List<string>()))
                branchTags.Add(tag);
            string? sharedTag = chain.Parent.Tags.FirstOrDefault(branchTags.Contains);
            if (!string.IsNullOrWhiteSpace(sharedTag))
                chain = chain with { LinkType = sharedTag };
            this.monitor.Log(
                $"World TV follow-up: {chain.Parent.Id} -> {location.Name} (depth {chain.ChainDepth}, link {chain.LinkType}).",
                LogLevel.Info);
        }

        SpotlightInfo spotlight = this.SelectSpotlight(
            api,
            effect,
            totalDay,
            program,
            this.facts.GetRecent(100));
        string effectLog = effect is null
            ? "World effect: none."
            : $"World effect: branch={choice.Branch?.Id ?? "none"}, handler={effect.HandlerId}, kind={effect.Kind}, category={effect.CategoryGroupId}, magnitude={effect.Magnitude:0.00}, days={effect.DurationDays}, spotlight={(spotlight.Name.Length == 0 ? "none" : spotlight.Name)}.";
        this.monitor.Log(effectLog, LogLevel.Info);

        WorldStoryAnchors storyAnchors = WorldStoryAnchorSelector.Select(
            location,
            angle?.Tags ?? new List<string>(),
            $"{Game1.uniqueIDForThisGame}|{todayKey}|story-anchor");
        List<string> angleInterestTags = this.targetedAngleInterests.Get(angleId)
            .Concat(storyAnchors.Group?.Interests ?? new List<string>())
            .ToList();
        List<string> targetingTags = TargetedNewsInterestTags.Build(
            angle?.Tags,
            angleInterestTags,
            effect?.InterestTags);

        bool canTryTargeted = importance <= 3
            && targetedMemoryAvailable
            && !NewsDistributionPolicy.IsPublicByNature(effect);
        TargetedNewsAudiencePlan? targetedAudience = canTryTargeted
            ? this.SelectTargetedAudience(
                api,
                targetingTags,
                location,
                episodes,
                totalDay,
                program,
                todayKey,
                targetedMemoryAvailable)
            : null;
        NewsDistributionRoute distribution = NewsDistributionPolicy.Route(
            importance,
            effect,
            targetedAudience is not null);
        WorldFactVisibility visibility = distribution.Reach == NewsReach.Targeted
            ? WorldFactVisibility.ProgramOnly
            : WorldFactVisibility.Public;
        if (targetedAudience is not null)
        {
            this.monitor.Log(
                $"World TV targeted audience: anchor={targetedAudience.AnchorNpcName}, circle={targetedAudience.CircleId}, recipients={targetedAudience.Recipients.Count}.",
                LogLevel.Info);
        }
        this.monitor.Log(
            $"World TV distribution: reach={distribution.Reach}, layout={distribution.Layout}, importance={importance}, targetable={canTryTargeted}.",
            LogLevel.Info);
        TvEpisodeSlot slot = new(
            Key: todayKey,
            SaveId: Game1.uniqueIDForThisGame,
            GenerationVersion: generationVersion,
            Importance: importance,
            AngleId: angleId,
            AngleTags: angle?.Tags ?? new List<string>(),
            ParentFactId: chain.Parent?.Id ?? "",
            ChainId: chain.ChainId,
            ChainDepth: chain.ChainDepth,
            LinkType: chain.LinkType,
            EconomicImpact: economicImpact,
            Effect: effect,
            EffectCauseHint: choice.Branch?.CauseHint ?? "",
            SpotlightNpcName: spotlight.Name,
            SpotlightInterestTags: spotlight.InterestTags,
            SpotlightPersona: spotlight.Persona,
            ProgramId: program.Id,
            LocationId: location.Id,
            LocationName: location.Name,
            Year: Game1.year,
            Season: Game1.currentSeason,
            Day: Game1.dayOfMonth,
            Visibility: visibility,
            EffectMemoryFact: choice.Branch?.MemoryFact ?? "",
            Reach: distribution.Reach,
            Layout: distribution.Layout,
            TargetedAudience: targetedAudience);

        return new TvEpisodePlan(slot, location, angle, chain.Parent);
    }

    private TargetedNewsAudiencePlan? SelectTargetedAudience(
        IAliveNpcsApi? api,
        IReadOnlyList<string> targetingTags,
        WorldLocation location,
        IEnumerable<TvEpisode> episodes,
        int totalDay,
        TvProgram program,
        string todayKey,
        bool targetedMemoryAvailable)
    {
        if (!targetedMemoryAvailable
            || api is null
            || targetingTags.Count == 0
            || this.targetedProfiles.Profiles.Count == 0
            || this.targetedCircles.Circles.Count == 0)
        {
            return null;
        }

        try
        {
            string[] available = api.GetAvailableNpcNames().ToArray();
            List<string> recentAnchors = episodes
                .Where(episode => episode.TargetedAudience is not null)
                .Where(episode => totalDay - ToTotalDay(episode.Year, episode.Season, episode.Day) is >= 0 and <= 7)
                .Select(episode => episode.TargetedAudience!.AnchorNpcName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var recentRecipients = episodes
                .Where(episode => episode.TargetedAudience is not null)
                .Where(episode => totalDay - ToTotalDay(episode.Year, episode.Season, episode.Day) is >= 0 and <= 7)
                .SelectMany(episode => episode.TargetedAudience!.Recipients)
                .Where(recipient => recipient.DeliveryStatus == TargetedNewsDeliveryStatus.Delivered)
                .Where(recipient => !string.IsNullOrWhiteSpace(recipient.NpcName))
                .GroupBy(recipient => recipient.NpcName, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
            string seed = $"{Game1.uniqueIDForThisGame}|{totalDay}|{program.Id}|targeted-anchor";
            TargetedNewsAudiencePlan? plan = TargetedNewsAudiencePlanner.Plan(
                todayKey,
                targetingTags,
                this.targetedProfiles.Profiles,
                this.targetedCircles.Circles,
                available,
                api.IsNpcDisabled,
                location.Id,
                recentAnchors,
                seed,
                recentRecipients);
            if (plan is null)
            {
                this.monitor.Log("World TV targeted audience: no eligible anchor; using public brief.", LogLevel.Info);
            }
            return plan;
        }
        catch (Exception ex)
        {
            this.monitor.Log($"World TV targeted audience selection failed: {ex.Message}", LogLevel.Warn);
            return null;
        }
    }
    private HashSet<string> GetRecentAngleIds(IEnumerable<TvEpisode> episodes)
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int today = ToTotalDay(Game1.year, Game1.currentSeason, Game1.dayOfMonth);

        foreach (TvEpisode episode in episodes)
        {
            if (episode.Source != "Ai" || string.IsNullOrWhiteSpace(episode.AngleId))
                continue;

            int day = ToTotalDay(episode.Year, episode.Season, episode.Day);
            if (today - day >= 0 && today - day <= 14)
                ids.Add(episode.AngleId);
        }

        return ids;
    }

    private static ChainPlan IndependentChainPlan(string todayKey)
    {
        return new ChainPlan(null, $"chain:{todayKey}", 0, "");
    }

    private NewsEffectChoice? SelectNewsEffect(
        IAliveNpcsApi? api,
        WorldLocation location,
        int importance,
        IReadOnlyList<string>? parentTags,
        ISet<string> recentAngles,
        int totalDay,
        string todayKey,
        bool forceEconomicEffects,
        Random random)
    {
        List<EconomicImpact> history = this.facts.GetRecent(500)
            .Select(fact => fact.Effect?.ToEconomicImpact() ?? fact.EconomicImpact)
            .Where(impact => impact is not null)
            .Select(impact => impact!)
            .ToList();
        var context = new WorldEffectSelectionContext
        {
            Branches = this.effectBranches.Branches,
            Registry = this.worldEffects,
            Location = location,
            Importance = importance,
            ParentTags = parentTags,
            RecentAngleIds = recentAngles,
            FactId = $"tv:{todayKey}",
            StartTotalDay = totalDay,
            History = history,
            ActivePriceCount = this.prices.ActiveCount(totalDay),
            LastLotteryStartDay = this.GetLastLotteryStartDay(),
            LotteryPlayerName = Game1.player?.displayName ?? "",
            LotteryNpcCandidates = GetLotteryNpcCandidates(api),
            PlayerMoney = Game1.player?.Money ?? 0,
            ForceEconomicEffects = forceEconomicEffects,
            Economy = this.economy,
            IsKindAvailable = this.prices.IsKindAvailable,
            Random = random
        };
        return NewsEffectSelector.Select(context);
    }

    private int? GetLastLotteryStartDay()
    {
        int? lastStartDay = null;
        foreach (WorldFact fact in this.facts.GetRecent(500))
        {
            if (fact.Effect?.Lottery is null)
                continue;

            int day = ToTotalDay(fact.Year, fact.Season, fact.Day);
            if (!lastStartDay.HasValue || day > lastStartDay.Value)
                lastStartDay = day;
        }

        return lastStartDay;
    }

    private static List<LotteryNpcCandidate> GetLotteryNpcCandidates(IAliveNpcsApi? api)
    {
        if (api is null)
            return new List<LotteryNpcCandidate>();

        return LotteryNpcNames.Filter(
                api.GetAvailableNpcNames(),
                NpcDisplayNameResolver.Resolve)
            .ToList();
    }

    private SpotlightInfo SelectSpotlight(
        IAliveNpcsApi? api,
        WorldEffectPlan? effect,
        int totalDay,
        TvProgram program,
        IReadOnlyList<WorldFact> recentFacts)
    {
        if (api is null || effect is null || effect.InterestTags.Count == 0 || this.npcProfiles.Profiles.Count == 0)
            return SpotlightInfo.Empty;

        try
        {
            string[] available = api.GetAvailableNpcNames().ToArray();
            int today = totalDay;
            List<string> recent = recentFacts
                .Where(fact => !string.IsNullOrWhiteSpace(fact.SpotlightNpcName))
                .Where(fact => today - ToTotalDay(fact.Year, fact.Season, fact.Day) is >= 0 and <= 7)
                .Select(fact => fact.SpotlightNpcName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            string? name = NpcSpotlightSelector.SelectName(
                this.npcProfiles.Profiles,
                effect.InterestTags,
                available,
                api.IsNpcDisabled,
                recent,
                $"{Game1.uniqueIDForThisGame}|{today}|{program.Id}|spotlight");
            if (string.IsNullOrWhiteSpace(name))
                return SpotlightInfo.Empty;

            string persona = (api.GetDefaultPersonality(name) ?? "").Trim();
            if (persona.Length > 700)
                persona = persona[..700].TrimEnd();
            if (persona.Length == 0)
                return SpotlightInfo.Empty;

            return new SpotlightInfo(name, new List<string>(effect.InterestTags), persona);
        }
        catch (Exception ex)
        {
            this.monitor.Log($"World TV: NPC spotlight selection failed: {ex.Message}", LogLevel.Warn);
            return SpotlightInfo.Empty;
        }
    }

    private ChainPlan BuildChainPlan(
        TvProgram program,
        WorldLocation location,
        int importance,
        string todayKey)
    {
        if (importance < 3)
            return IndependentChainPlan(todayKey);

        Random random = new(TvScheduleMath.StableSeed($"{Game1.uniqueIDForThisGame}|{(int)Game1.stats.DaysPlayed}|{program.Id}|chain"));
        if (random.Next(100) >= 50)
            return IndependentChainPlan(todayKey);

        int maxParentImportance = importance == 3 ? 2 : 3;
        int maxAge = importance == 3 ? 14 : 30;
        int today = ToTotalDay(Game1.year, Game1.currentSeason, Game1.dayOfMonth);

        var candidates = new List<(WorldFact Fact, int Score, string LinkType)>();
        foreach (WorldFact fact in this.facts.GetPublicRecent(500))
        {
            if (!string.Equals(fact.SourceType, "tv", StringComparison.OrdinalIgnoreCase))
                continue;
            if (fact.Importance < 1 || fact.Importance > maxParentImportance)
                continue;
            if (fact.ChainDepth >= 2 || this.facts.HasChild(fact.Id))
                continue;

            int age = today - ToTotalDay(fact.Year, fact.Season, fact.Day);
            if (age < 1 || age > maxAge)
                continue;

            bool sameLocation = string.Equals(fact.LocationId, location.Id, StringComparison.OrdinalIgnoreCase);
            WorldConnection? connection = location.Connections.FirstOrDefault(item =>
                string.Equals(item.LocationId, fact.LocationId, StringComparison.OrdinalIgnoreCase));
            if (!sameLocation && connection is null)
                continue;

            int score = 1
                + (sameLocation ? 40 : 0)
                + (connection is not null ? 20 : 0)
                + (maxAge - age) * 2
                + fact.Importance * 2;

            string linkType = connection?.Type ?? (sameLocation ? "continuation" : "follow_up");
            candidates.Add((fact, score, linkType));
        }

        if (candidates.Count == 0)
            return IndependentChainPlan(todayKey);

        int totalWeight = candidates.Sum(item => item.Score);
        int roll = random.Next(Math.Max(1, totalWeight));
        (WorldFact Fact, int Score, string LinkType) chosen = candidates[0];
        foreach ((WorldFact fact, int score, string linkType) candidate in candidates)
        {
            if (roll < candidate.score)
            {
                chosen = candidate;
                break;
            }

            roll -= candidate.score;
        }

        string chainId = string.IsNullOrWhiteSpace(chosen.Fact.ChainId)
            ? $"chain:{chosen.Fact.Id}"
            : chosen.Fact.ChainId;

        return new ChainPlan(chosen.Fact, chainId, chosen.Fact.ChainDepth + 1, chosen.LinkType);
    }

    private int RollImportance(TvProgram program, IEnumerable<TvEpisode> episodes)
    {
        Random random = new(TvScheduleMath.StableSeed($"{Game1.uniqueIDForThisGame}|{(int)Game1.stats.DaysPlayed}|{program.Id}|importance"));
        int importance = TvImportanceMath.Roll(
            program.LowImportanceWeight,
            program.MediumImportanceWeight,
            program.HighImportanceWeight,
            random);

        int today = ToTotalDay(Game1.year, Game1.currentSeason, Game1.dayOfMonth);
        if (importance >= 5 && today - this.GetLastImportanceDay(episodes, 5) < 30)
            importance = 4;
        if (importance >= 4 && today - this.GetLastImportanceDay(episodes, 4) < 14)
            importance = 3;

        return importance;
    }

    private int GetLastImportanceDay(IEnumerable<TvEpisode> episodes, int minimum)
    {
        int last = -100000;
        foreach (TvEpisode episode in episodes)
        {
            if (episode.Source == "Ai" && episode.Importance >= minimum)
                last = Math.Max(last, ToTotalDay(episode.Year, episode.Season, episode.Day));
        }

        return last;
    }

    private static int ToTotalDay(int year, string season, int day)
    {
        int seasonIndex = (season ?? "").ToLowerInvariant() switch
        {
            "spring" => 0,
            "summer" => 1,
            "fall" => 2,
            "winter" => 3,
            _ => 0
        };

        return (year - 1) * 112 + seasonIndex * 28 + (day - 1);
    }

    private sealed record ChainPlan(WorldFact? Parent, string ChainId, int ChainDepth, string LinkType);

    private sealed record SpotlightInfo(string Name, List<string> InterestTags, string Persona)
    {
        public static SpotlightInfo Empty => new("", new List<string>(), "");
    }
}