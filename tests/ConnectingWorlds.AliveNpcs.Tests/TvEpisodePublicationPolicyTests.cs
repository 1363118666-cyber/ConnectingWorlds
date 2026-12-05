using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvEpisodePublicationPolicyTests
{
    [Fact]
    public void PublicBriefFallbackMustWriteWorldFact()
    {
        var episode = new TvEpisode
        {
            Source = "Fallback",
            Reach = NewsReach.Public,
            Layout = NewsLayout.Brief
        };

        Assert.True(TvEpisodePublicationPolicy.ShouldWriteWorldFact(episode));
    }

    [Fact]
    public void TargetedFallbackMustWriteWorldFactAndDeliverPrivateMemory()
    {
        var episode = new TvEpisode
        {
            Source = "Fallback",
            Reach = NewsReach.Targeted,
            Layout = NewsLayout.Standard,
            TargetedAudience = new TargetedNewsAudiencePlan
            {
                EpisodeId = "targeted",
                AnchorNpcName = "Emily",
                CircleId = "sisters",
                Recipients =
                {
                    new TargetedNewsAudienceRecipient
                    {
                        NpcName = "Emily",
                        Role = TargetedNewsAudienceRole.Anchor
                    }
                }
            }
        };

        Assert.True(TvEpisodePublicationPolicy.ShouldWriteWorldFact(episode));
        Assert.True(TvEpisodePublicationPolicy.ShouldDeliverTargetedAudience(episode));
    }

    [Fact]
    public void EffectlessPublicStandardFallbackKeepsLegacyNoFactBehavior()
    {
        var episode = new TvEpisode
        {
            Source = "Fallback",
            Reach = NewsReach.Public,
            Layout = NewsLayout.Standard
        };

        Assert.False(TvEpisodePublicationPolicy.ShouldWriteWorldFact(episode));
        Assert.False(TvEpisodePublicationPolicy.ShouldDeliverTargetedAudience(episode));
    }

    [Fact]
    public void AiEpisodeAlwaysWritesWorldFact()
    {
        var episode = new TvEpisode
        {
            Source = "Ai",
            Reach = NewsReach.Public,
            Layout = NewsLayout.Standard
        };

        Assert.True(TvEpisodePublicationPolicy.ShouldWriteWorldFact(episode));
    }
}