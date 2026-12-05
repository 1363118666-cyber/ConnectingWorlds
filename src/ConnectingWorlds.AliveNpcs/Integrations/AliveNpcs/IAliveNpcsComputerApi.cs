using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

/// <summary>
/// The copyable subset of AliveNpcs' computer API (verified against AliveNpcs 1.8.3).
/// SMAPI maps this local copy onto the real API at runtime.
/// </summary>
public interface IAliveNpcsComputerApi
{
    IDisposable RegisterComputerApp(
        string ownerModId,
        string appId,
        Func<string> getName,
        Texture2D? iconTexture,
        Rectangle? iconSourceRect,
        Func<IClickableMenu?> createMenu);
}