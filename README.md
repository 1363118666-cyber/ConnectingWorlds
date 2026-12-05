# Connecting Worlds

**Connecting Worlds** is a Stardew Valley world-expansion submod for [AliveNpcs](https://github.com/LucasGatica/AliveNpcsRevamp). It brings the world beyond Pelican Town into the player's daily life through four connected systems: **World Channel, World Knowledge, World Commerce, and World Map**.

> Connecting Worlds is an independent submod for AliveNpcs. It does not redistribute AliveNpcs or any of its assets.

## Four Modules

### 1. World Channel

World Channel turns the world outside the valley into a living news source. Its in-game TV app can generate location-based news, market effects, and lottery broadcasts. News can remain public or become a private piece of information known only by a specific NPC. When AI is unavailable, the channel still runs with deterministic fallback text and code-decided results.

Key capabilities:

- Location-aware world news with recurring schedules.
- Public broadcasts, public briefs, and targeted private news.
- Code-decided market effects, prize tiers, lottery wheels, and settlements.
- NPC world context and private memories for targeted stories.
- Optional AI writing with safe template fallbacks.

### 2. World Knowledge

World Knowledge is a player-authored facts system. Each entry has trigger keywords and can be injected into an NPC's dialogue only when the player's message matches it. This lets players define places, homes, rooms, travel routes, products, and other world details that NPCs can naturally refer to later.

Key capabilities:

- Conditional knowledge injection during NPC dialogue.
- Player-defined titles, facts, keywords, target NPCs, priority, and matching mode.
- Built-in location presets plus JSON import/export and sharing.
- Separate location, commerce, and other knowledge views.
- Shared knowledge links used by World Commerce and World Map.

### 3. World Commerce

World Commerce is a virtual gift shop for NPC relationships. Products are not registered as vanilla inventory items; orders, prices, delivery dates, retries, and refunds are tracked as code-owned facts. Delivered gifts can create private memories for the recipient NPC, and product knowledge can appear naturally in later conversations.

Key capabilities:

- Product catalog with icons, prices, delivery times, and descriptions.
- Recipient selection, optional gift notes, purchase confirmation, and order history.
- Scheduled delivery with retry and idempotent refund handling.
- Private targeted NPC memories for delivered gifts.
- Product-specific World Knowledge entries and keyword aliases.
- Custom player display names without changing stable product IDs.

### 4. World Map

World Map is a standalone computer app for documenting the wider world. It provides a 64×48 pixel map canvas with place ownership stored by stable IDs rather than raw colors. Each place can be linked to World Knowledge without copying the knowledge text into the map save.

Key capabilities:

- 64×48 map canvas with brush, eraser, fill, and whole-stroke undo/redo.
- Zoom, pan, fit-to-window, and small-window fallback layouts.
- Up to 24 places with stable IDs, colors, and player-visible names.
- An initial map with five world locations.
- Optional links to World Knowledge entries.

## How the Modules Work Together

World Knowledge is the shared memory layer for world facts. World Commerce writes product knowledge into it, World Map links places to it, and World Channel uses it as background context. Stable IDs keep every subsystem separate while allowing the player to move naturally between the TV, computer apps, NPC dialogue, gifts, and map.

The project follows a simple rule: **code decides facts; AI only decides wording**. Money, products, dates, deliveries, prices, effects, and world state remain deterministic and safe when AI is disabled.

## Localization

The current source tree includes complete UI and long-content layers for:

- English (`default`)
- Simplified Chinese (`zh`)
- Brazilian Portuguese (`pt`)

A localized product falls back to English if its localized long content is incomplete, rather than displaying blank text. Existing generated text and knowledge snapshots keep the language in which they were created.

## Requirements

- Stardew Valley 1.6.15
- SMAPI 4.5.2
- AliveNpcs 1.8.6

Some deep integrations use AliveNpcs APIs for targeted NPC memory and conditional dialogue context. When an API is unavailable, the affected feature degrades or disables according to its module rules instead of corrupting game state.

## Build and Test

```powershell
dotnet test tests\ConnectingWorlds.AliveNpcs.Tests\ConnectingWorlds.AliveNpcs.Tests.csproj -c Release
dotnet build src\ConnectingWorlds.AliveNpcs\ConnectingWorlds.AliveNpcs.csproj -c Release
```

The production build references the locally installed Stardew Valley and AliveNpcs assemblies. Adjust the `GamePath` and `AliveNpcsAssembly` MSBuild properties for your machine if needed.

## Project Structure

```text
src/ConnectingWorlds.AliveNpcs/
  Core/             Shared configuration and language services
  Integrations/     Optional host and game integrations
  Modules/          World Channel, Knowledge, Commerce, and Map
  Shared/           Stable cross-module contracts
  assets/           Runtime data, prompts, UI, and localized content
  i18n/             Short UI and system text
tests/              Automated tests for logic, contracts, layouts, and localization
```

## Current Status

Connecting Worlds is under active development. The current automated suite passes **562/562 tests**, and the Release build completes with no errors. In-game validation is still ongoing, so individual workflows should be treated as experimental until verified in a real save. The Brazilian Portuguese localization is included in the source and build output, but has not yet completed a full in-game language pass.

## Acknowledgements

Special thanks to **[LucasGatica](https://github.com/LucasGatica)** for creating AliveNpcs, for the technical support, and for the API work that made Connecting Worlds possible. This project is a submod built on top of his work and would not exist without his help.

## Disclaimer

Connecting Worlds is an unofficial community project. It is not affiliated with ConcernedApe, Stardew Valley, or the official AliveNpcs distribution.