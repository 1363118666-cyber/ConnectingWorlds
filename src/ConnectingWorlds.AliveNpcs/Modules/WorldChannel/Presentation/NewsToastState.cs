using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class NewsToastState
{
    private readonly double DisplaySeconds;
    private double RemainingSeconds;

    public NewsToastState(double displaySeconds)
    {
        this.DisplaySeconds = Math.Max(0.1, displaySeconds);
    }

    public string Headline { get; private set; } = "";
    public bool IsActive { get; private set; }

    public void Queue(string headline)
    {
        string value = (headline ?? "").Trim();
        if (value.Length == 0)
            return;

        this.Headline = value;
        this.RemainingSeconds = this.DisplaySeconds;
        this.IsActive = false;
    }

    public bool Update(double elapsedSeconds, bool canShow)
    {
        if (this.Headline.Length == 0)
            return false;

        if (!this.IsActive)
        {
            if (!canShow)
                return false;

            this.IsActive = true;
            return true;
        }

        if (!canShow)
            return true;

        this.RemainingSeconds -= Math.Max(0, elapsedSeconds);
        if (this.RemainingSeconds > 0)
            return true;

        this.RemainingSeconds = 0;
        this.IsActive = false;
        this.Headline = "";
        return false;
    }
}
