using System;
using System.Linq;
using System.Reflection;

namespace ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

/// <summary>Reflection-based fail-safe adapter for the optional host API.</summary>
internal sealed class AliveNpcsTargetedMemorySink : ITargetedMemorySink
{
    private static readonly string[] MemoryProperties =
    {
        "NpcName", "MemoryId", "Text", "SourceType", "RetentionDays"
    };

    private readonly object? api;
    private readonly string ownerModId;
    private readonly MethodInfo? injectMethod;
    private readonly Type? memoryType;

    public AliveNpcsTargetedMemorySink(object? api, string ownerModId)
    {
        this.api = api;
        this.ownerModId = (ownerModId ?? "").Trim();
        (this.injectMethod, this.memoryType) = ResolveContract(api);
    }

    public bool IsAvailable => this.api is not null && this.injectMethod is not null && this.memoryType is not null;

    public bool TryInjectTargetedMemory(
        string npcName,
        string memoryId,
        string text,
        string sourceType,
        int retentionDays)
    {
        if (!this.IsAvailable)
            return false;

        try
        {
            object memory = Activator.CreateInstance(this.memoryType!)!;
            Set(memory, "NpcName", (npcName ?? "").Trim());
            Set(memory, "MemoryId", (memoryId ?? "").Trim());
            Set(memory, "Text", (text ?? "").Trim());
            Set(memory, "SourceType", (sourceType ?? "").Trim());
            Set(memory, "RetentionDays", retentionDays);
            object? result = this.injectMethod!.Invoke(this.api, new object?[] { this.ownerModId, memory });
            return result is true;
        }
        catch
        {
            return false;
        }
    }

    private static (MethodInfo? Method, Type? MemoryType) ResolveContract(object? api)
    {
        if (api is null)
            return (null, null);

        MethodInfo? method = api.GetType()
            .GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .FirstOrDefault(candidate =>
            {
                if (!string.Equals(candidate.Name, "InjectNpcMemory", StringComparison.Ordinal)
                    || candidate.ReturnType != typeof(bool))
                {
                    return false;
                }

                ParameterInfo[] parameters = candidate.GetParameters();
                if (parameters.Length != 2
                    || parameters[0].ParameterType != typeof(string)
                    || parameters[1].ParameterType.IsByRef
                    || parameters[1].ParameterType.IsValueType)
                {
                    return false;
                }

                Type memoryType = parameters[1].ParameterType;
                return MemoryProperties.All(name => memoryType.GetProperty(name, BindingFlags.Instance | BindingFlags.Public) is not null);
            });

        return method is null ? (null, null) : (method, method.GetParameters()[1].ParameterType);
    }

    private static void Set(object target, string propertyName, object value)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public)
            ?? throw new MissingMemberException(target.GetType().FullName, propertyName);
        property.SetValue(target, value);
    }
}