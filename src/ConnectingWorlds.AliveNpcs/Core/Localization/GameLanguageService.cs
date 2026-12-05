using System;

namespace ConnectingWorlds.AliveNpcs.Core.Localization;

/// <summary>
/// Keeps a thread-safe snapshot of the current game language.
/// Refresh on the main thread; background work may read <see cref="Current"/>.
/// </summary>
internal sealed class GameLanguageService
{
    private readonly Func<string?> localeProvider;
    private readonly object sync = new();
    private GameLanguageSnapshot current;

    public GameLanguageService(Func<string?> localeProvider)
    {
        this.localeProvider = localeProvider ?? throw new ArgumentNullException(nameof(localeProvider));
        this.current = GameLanguageResolver.Resolve(localeProvider());
    }

    internal GameLanguageSnapshot Current
    {
        get
        {
            lock (this.sync)
                return this.current;
        }
    }

    internal event Action<GameLanguageSnapshot>? Changed;

    /// <summary>Re-reads the game locale and raises <see cref="Changed"/> only when it changed.</summary>
    internal void Refresh()
    {
        GameLanguageSnapshot next = GameLanguageResolver.Resolve(this.localeProvider());
        GameLanguageSnapshot? changed = null;

        lock (this.sync)
        {
            if (next == this.current)
                return;

            this.current = next;
            changed = next;
        }

        this.Changed?.Invoke(changed);
    }
}