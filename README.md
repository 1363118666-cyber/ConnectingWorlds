# Connecting Worlds

**Connecting Worlds** is a Stardew Valley world-expansion submod for [AliveNpcs](https://github.com/LucasGatica/AliveNpcsRevamp). It brings the world beyond Pelican Town into the player's daily life through five connected systems: **World Channel, World Knowledge, World Commerce, World Map, and World Travel**.

> Connecting Worlds is an independent submod for AliveNpcs. It does not redistribute AliveNpcs or any of its assets.

## Compatibility Status

> **Not compatible with stock AliveNpcs 1.8.6 as an installable release.**
>
> The targeted NPC memory, conditional dialogue-context, and player place-context interfaces are still under review in [AliveNpcsRevamp PR #46](https://github.com/LucasGatica/AliveNpcsRevamp/pull/46). The PR has been updated with guarded place-context reuse, but it has not been merged.
>
> This repository is a source preview. Compatibility requires the upstream APIs to be merged and released, this project to be rebuilt against that host version, and the integrated build to pass in-game validation.

## Five Modules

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

### 5. World Travel

World Travel is an experimental source module for turning recorded locations into scheduled trips. It records the player's current location and facing direction, offers tickets through the AliveNpcs computer app, and supports up to two NPC companions. The current source includes live travel dialogue context, post-trip memories, and location-based World Knowledge for NPC conversations. The opening place record is captured once and reused only as guarded background on later turns. The place-context flow has been tested in the author's modded environment; full release validation remains incomplete.

Key source capabilities:

- Record a destination with the `D4` shortcut and return home with `D5`.
- Ticket purchase, cancellation, refunds, scheduled departure, and return handling.
- Searchable companion selection for up to two AliveNpcs NPCs, with availability checks and restoration.
- Active-trip dialogue context for participating NPCs.
- Two-day trip memories after returning and fourteen-day memories after a missed departure.
- Rename recorded destinations and choose their linked World Knowledge entry.

## How the Modules Work Together

World Knowledge is the shared memory layer for world facts. World Commerce writes product knowledge into it, World Map and World Travel link places to it, and World Channel uses it as background context. Stable IDs keep every subsystem separate while allowing the player to move naturally between the TV, computer apps, NPC dialogue, gifts, map, and travel.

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
- An AliveNpcs host build containing the integration APIs proposed in PR #46: targeted memory, conditional dialogue context, and player place context. Stock AliveNpcs 1.8.6 does not provide these interfaces.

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
  Modules/          World Channel, Knowledge, Commerce, Map, and Travel
  Shared/           Stable cross-module contracts
  assets/           Runtime data, prompts, UI, and localized content
  i18n/             Short UI and system text
tests/              Automated tests for logic, contracts, layouts, and localization
```

## Current Status

Connecting Worlds is a source preview under active development.

- Automated tests: **875/875 passed**.
- Local Release-configuration build: **0 errors** (one existing CS9057 analyzer warning).
- AliveNpcs 1.8.6: **incompatible** because the required upstream interfaces are absent.
- Upstream API PR #46: **open and awaiting review; not merged**.
- Installable release or supported runtime package: **none**.
- Integrated in-game validation: **partial**; the place-context flow was reported working in the author's modded environment, while full release validation is not complete.
- Brazilian Portuguese localization: included in source and build output, but not yet fully validated in game.

## Acknowledgements

Special thanks to **[LucasGatica](https://github.com/LucasGatica)** for creating AliveNpcs, for the technical support, and for the API work that made Connecting Worlds possible. This project is a submod built on top of his work and would not exist without his help.

## Disclaimer

Connecting Worlds is an unofficial community project. It is not affiliated with ConcernedApe, Stardew Valley, or the official AliveNpcs distribution.