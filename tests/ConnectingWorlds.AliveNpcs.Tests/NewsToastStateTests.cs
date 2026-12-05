using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class NewsToastStateTests
{
    [Fact]
    public void Update_WaitsForAllowedDisplayThenExpires()
    {
        var toast = new NewsToastState(7.0);
        toast.Queue("姜岛餐饮临时降价");

        Assert.False(toast.Update(1.0, canShow: false));
        Assert.True(toast.Update(0.0, canShow: true));
        Assert.Equal("姜岛餐饮临时降价", toast.Headline);

        Assert.True(toast.Update(5.0, canShow: true));
        Assert.False(toast.Update(2.1, canShow: true));
        Assert.False(toast.IsActive);
    }

    [Fact]
    public void EmptyHeadline_DoesNotQueueToast()
    {
        var toast = new NewsToastState(7.0);
        toast.Queue("   ");

        Assert.False(toast.Update(0.0, canShow: true));
        Assert.False(toast.IsActive);
    }
}
