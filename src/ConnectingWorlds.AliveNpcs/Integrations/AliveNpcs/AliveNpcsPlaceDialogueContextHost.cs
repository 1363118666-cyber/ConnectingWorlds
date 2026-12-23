using System;
using System.Collections;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

/// <summary>
/// Optional boundary for an AliveNpcs build that captures the farmer's position before opening
/// dialogue and group prompts. Reflection keeps current official hosts usable without changing their DLL.
/// </summary>
internal sealed class AliveNpcsPlaceDialogueContextHost : IPlaceDialogueContextRegistrar
{
    private const string RegistrationMethod = "RegisterDialoguePlaceContextProvider";

    private readonly IMonitor monitor;
    private readonly string ownerModId;
    private readonly object? api;
    private readonly MethodInfo? registrationMethod;

    private AliveNpcsPlaceDialogueContextHost(
        IMonitor monitor,
        string ownerModId,
        object? api,
        MethodInfo? registrationMethod)
    {
        this.monitor = monitor;
        this.ownerModId = ownerModId;
        this.api = api;
        this.registrationMethod = registrationMethod;
    }

    public bool IsAvailable => this.api is not null && this.registrationMethod is not null;

    public static AliveNpcsPlaceDialogueContextHost Create(
        IModHelper helper,
        IMonitor monitor,
        string aliveNpcsId,
        string ownerModId)
    {
        try
        {
            object? api = helper.ModRegistry.GetApi(aliveNpcsId);
            Type? callbackInterface = api?.GetType();
            callbackInterface = callbackInterface?.GetInterfaces().FirstOrDefault(candidate =>
                string.Equals(candidate.Name, "IAliveNpcsPlaceContextApi", StringComparison.Ordinal)) ?? callbackInterface;
            MethodInfo? method = callbackInterface is null ? null : Array.Find(
                callbackInterface.GetMethods(BindingFlags.Instance | BindingFlags.Public),
                candidate => string.Equals(candidate.Name, RegistrationMethod, StringComparison.Ordinal)
                    && candidate.GetParameters().Length == 3);
            bool available = api is not null && method is not null;
            monitor.Log(
                available
                    ? "AliveNpcs opening/group place-context API detected."
                    : "AliveNpcs opening/group place-context API is unavailable; first lines and group chats will not receive place knowledge.",
                available ? LogLevel.Info : LogLevel.Warn);
            return new AliveNpcsPlaceDialogueContextHost(monitor, ownerModId, api, method);
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not initialize the AliveNpcs place-context API: {ex.Message}", LogLevel.Warn);
            return new AliveNpcsPlaceDialogueContextHost(monitor, ownerModId, null, null);
        }
    }

    public IDisposable? Register(string providerId, Func<PlaceDialogueContext, string?> provider)
    {
        if (!this.IsAvailable || provider is null)
            return null;
        try
        {
            ParameterInfo[] parameters = this.registrationMethod!.GetParameters();
            Type callbackType = parameters[2].ParameterType;
            Type[] callbackArguments = callbackType.GetGenericArguments();
            if (callbackArguments.Length != 2)
                throw new InvalidOperationException("The host place-context callback must have one context and one string result.");

            ParameterExpression context = Expression.Parameter(callbackArguments[0], "context");
            Expression body = Expression.Call(
                typeof(AliveNpcsPlaceDialogueContextHost),
                nameof(InvokeProvider),
                typeArguments: null,
                Expression.Convert(Expression.Constant(provider), typeof(object)),
                Expression.Convert(context, typeof(object)));
            Delegate callback = Expression.Lambda(callbackType, body, context).Compile();
            object? registration = this.registrationMethod.Invoke(
                this.api,
                new object[] { this.ownerModId, providerId, callback });
            return registration as IDisposable;
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not register the place-context provider: {ex.Message}", LogLevel.Warn);
            return null;
        }
    }

    public static string? InvokeProvider(object? provider, object? snapshot)
    {
        if (provider is not Func<PlaceDialogueContext, string?> callback || snapshot is null)
            return null;

        string trigger = ReadString(snapshot, "Trigger");
        string location = ReadString(snapshot, "LocationUniqueName");
        int tileX = ReadInt(snapshot, "PlayerTileX");
        int tileY = ReadInt(snapshot, "PlayerTileY");
        object? namesValue = snapshot.GetType().GetProperty("ParticipantNpcNames")?.GetValue(snapshot);
        var names = new System.Collections.Generic.List<string>();
        if (namesValue is IEnumerable source)
        {
            foreach (object? value in source)
                names.Add(value?.ToString() ?? "");
        }

        return callback(new PlaceDialogueContext
        {
            Trigger = trigger,
            LocationUniqueName = location,
            PlayerTileX = tileX,
            PlayerTileY = tileY,
            ParticipantNpcNames = names
        });
    }

    private static string ReadString(object source, string property) =>
        source.GetType().GetProperty(property)?.GetValue(source)?.ToString() ?? "";

    private static int ReadInt(object source, string property)
    {
        object? value = source.GetType().GetProperty(property)?.GetValue(source);
        return value is null ? 0 : Convert.ToInt32(value);
    }
}