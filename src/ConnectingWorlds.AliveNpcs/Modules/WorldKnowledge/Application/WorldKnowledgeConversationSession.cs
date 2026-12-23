using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>
/// Keeps player-triggered knowledge briefly active within one NPC/context conversation.
/// Only a player message starts or extends the window; an NPC line can still match the
/// current reply, but it cannot keep injecting itself on later turns.
/// </summary>
internal sealed class WorldKnowledgeConversationSession
{
    public const int ActivatedReplyCount = 3;
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(5);

    private readonly object gate = new();
    private readonly Func<DateTime> utcNow;
    private readonly Dictionary<string, int> activeRootsRemaining =
        new(StringComparer.OrdinalIgnoreCase);
    private string scope = "";
    private DateTime lastSeenUtc = DateTime.MinValue;

    public WorldKnowledgeConversationSession(Func<DateTime>? utcNow = null)
    {
        this.utcNow = utcNow ?? (() => DateTime.UtcNow);
    }

    public void Reset()
    {
        lock (this.gate)
        {
            this.activeRootsRemaining.Clear();
            this.scope = "";
            this.lastSeenUtc = DateTime.MinValue;
        }
    }

    public WorldKnowledgeSelection Select(
        IEnumerable<WorldKnowledgeEntry>? entries,
        WorldKnowledgeDialogueContext? context)
    {
        if (entries is null || context is null)
            return new WorldKnowledgeSelection();

        IReadOnlyList<WorldKnowledgeEntry> snapshot = entries as IReadOnlyList<WorldKnowledgeEntry>
            ?? entries.ToList();
        lock (this.gate)
        {
            DateTime now = this.utcNow();
            string nextScope = BuildScope(context);
            bool scopeChanged = !string.Equals(this.scope, nextScope, StringComparison.Ordinal);
            bool idleExpired = this.lastSeenUtc != DateTime.MinValue
                && now - this.lastSeenUtc >= IdleTimeout;
            if (scopeChanged || idleExpired)
            {
                this.activeRootsRemaining.Clear();
                this.scope = nextScope;
            }

            this.lastSeenUtc = now;
            this.AgeActiveRoots();
            List<WorldKnowledgeDirectMatch> directMatches =
                WorldKnowledgeSelector.FindDirectMatches(snapshot, context);
            WorldKnowledgeSelection selection = WorldKnowledgeSelector.SelectForConversation(
                snapshot,
                context,
                this.activeRootsRemaining.Keys.ToArray());

            if (directMatches.Count == 0)
                return selection;

            var selectedIds = new HashSet<string>(
                selection.Entries.Select(entry => entry.Id),
                StringComparer.OrdinalIgnoreCase);
            foreach (WorldKnowledgeDirectMatch match in directMatches)
            {
                if (!match.MatchedByPlayer || !selectedIds.Contains(match.Entry.Id))
                    continue;

                this.activeRootsRemaining[match.Entry.Id] = ActivatedReplyCount;
            }

            return selection;
        }
    }

    private void AgeActiveRoots()
    {
        if (this.activeRootsRemaining.Count == 0)
            return;

        var expired = new List<string>();
        foreach (KeyValuePair<string, int> pair in this.activeRootsRemaining)
        {
            if (pair.Value <= 1)
                expired.Add(pair.Key);
        }

        foreach (string id in this.activeRootsRemaining.Keys.ToList())
            this.activeRootsRemaining[id]--;
        foreach (string id in expired)
            this.activeRootsRemaining.Remove(id);
    }

    private static string BuildScope(WorldKnowledgeDialogueContext context)
    {
        string npc = (context.NpcName ?? "").Trim().ToLowerInvariant();
        string type = (context.ContextType ?? "").Trim().ToLowerInvariant();
        return npc + "\n" + type;
    }
}
