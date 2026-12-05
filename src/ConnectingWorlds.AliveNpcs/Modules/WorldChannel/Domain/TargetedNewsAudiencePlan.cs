using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal enum TargetedNewsAudienceRole
{
    Anchor = 0,
    CircleMember = 1,
    Solo = 2
}

internal enum TargetedNewsDeliveryStatus
{
    Pending = 0,
    Delivered = 1,
    Failed = 2,
    Skipped = 3
}

internal sealed class TargetedNewsAudienceRecipient
{
    public string NpcName { get; set; } = "";
    public TargetedNewsAudienceRole Role { get; set; } = TargetedNewsAudienceRole.CircleMember;
    public TargetedNewsDeliveryStatus DeliveryStatus { get; set; } = TargetedNewsDeliveryStatus.Pending;

    public void Normalize()
    {
        this.NpcName = (this.NpcName ?? "").Trim();
        this.Role = Enum.IsDefined(typeof(TargetedNewsAudienceRole), this.Role)
            ? this.Role
            : TargetedNewsAudienceRole.CircleMember;
        this.DeliveryStatus = Enum.IsDefined(typeof(TargetedNewsDeliveryStatus), this.DeliveryStatus)
            ? this.DeliveryStatus
            : TargetedNewsDeliveryStatus.Pending;
    }
}

internal sealed class TargetedNewsAudiencePlan
{
    public string EpisodeId { get; set; } = "";
    public string AnchorNpcName { get; set; } = "";
    public string CircleId { get; set; } = "";
    public List<string> MatchedInterestTags { get; set; } = new();
    public List<TargetedNewsAudienceRecipient> Recipients { get; set; } = new();

    public void Normalize()
    {
        this.EpisodeId = (this.EpisodeId ?? "").Trim();
        this.AnchorNpcName = (this.AnchorNpcName ?? "").Trim();
        this.CircleId = (this.CircleId ?? "").Trim();
        this.MatchedInterestTags = TargetedNewsNpcProfile.NormalizeList(this.MatchedInterestTags);
        this.Recipients ??= new List<TargetedNewsAudienceRecipient>();

        for (int i = this.Recipients.Count - 1; i >= 0; i--)
        {
            TargetedNewsAudienceRecipient? recipient = this.Recipients[i];
            if (recipient is null)
            {
                this.Recipients.RemoveAt(i);
                continue;
            }

            recipient.Normalize();
            if (recipient.NpcName.Length == 0)
                this.Recipients.RemoveAt(i);
        }

        this.Recipients = this.Recipients
            .GroupBy(recipient => recipient.NpcName, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
    }
}