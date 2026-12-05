using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal interface IWorldEffectHandler
{
    string HandlerId { get; }

    bool CanPlan(WorldEffectPlanContext context);

    WorldEffectPlan? TryPlan(WorldEffectPlanContext context);
}
