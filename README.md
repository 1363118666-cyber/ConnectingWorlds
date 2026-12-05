# Connecting Worlds

**Connecting Worlds** is an in-development Stardew Valley world-expansion project intended as a companion submod for [AliveNpcs](https://github.com/LucasGatica/AliveNpcsRevamp). The current repository contains source code and tests for four connected systems: **World Channel, World Knowledge, World Commerce, and World Map**.

> Connecting Worlds is planned as an independent submod for AliveNpcs. It does not redistribute AliveNpcs or any of its assets.

## Compatibility Status

> **Not compatible with AliveNpcs 1.8.6.**
>
> AliveNpcs 1.8.6 does not yet provide the targeted NPC memory and conditional dialogue context interfaces required by this project. The required upstream API work is still under review in [AliveNpcsRevamp PR #46](https://github.com/LucasGatica/AliveNpcsRevamp/pull/46) and has **not been merged**.
>
> This repository is a source preview, not an installable release. Do not install a locally built copy alongside AliveNpcs 1.8.6 and expect it to work. Compatibility cannot be claimed until the upstream interfaces are merged and released, this project is rebuilt against that host version, and the integrated build passes in-game validation.

## Four Modules

The capabilities below describe the current source implementation. They are not a promise that every workflow is available in a currently supported runtime build.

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

World Map is a separate computer app within the mod for documenting the wider world. It provides a 64×48 pixel map canvas with place ownership stored by stable IDs rather than raw colors. Each place can be linked to World Knowledge without copying the knowledge text into the map save.

Key capabilities:

- 64×48 map canvas with brush, eraser, fill, and whole-stroke undo/redo.
- Zoom, pan, fit-to-window, and small-window fallback layouts.
- Up to 24 places with stable IDs, colors, and player-visible names.
- An initial map with five world locations.
- Optional links to World Knowledge entries.

## How the Modules Work Together

World Knowledge is the shared memory layer for world facts. World Commerce writes product knowledge into it, World Map links places to it, and World Channel uses it as background context. Stable IDs keep every subsystem separate while allowing the player to move naturally between the TV, computer apps, NPC dialogue, gifts, and map.

The project follows a simple design rule: **code decides facts; AI only decides wording**. The source implementation keeps money, products, dates, deliveries, prices, effects, and world state independent of AI output. This architecture has not yet completed an integrated in-game validation pass.

## Localization

The current source tree includes complete UI and long-content layers for:

- English (`default`)
- Simplified Chinese (`zh`)
- Brazilian Portuguese (`pt`)

A localized product falls back to English if its localized long content is incomplete, rather than displaying blank text. Existing generated text and knowledge snapshots keep the language in which they were created.

## Build Prerequisites

- Stardew Valley 1.6.15
- SMAPI 4.5.2
- An AliveNpcs host build containing both proposed upstream interfaces from PR #46. Stock AliveNpcs 1.8.6 does **not** meet this requirement.

Building against a local host assembly is a development step, not evidence of runtime compatibility. The required host version and the integrated runtime behavior must still be verified after the upstream API is accepted.

## Build and Test

```powershell
dotnet test tests\ConnectingWorlds.AliveNpcs.Tests\ConnectingWorlds.AliveNpcs.Tests.csproj -c Release
dotnet build src\ConnectingWorlds.AliveNpcs\ConnectingWorlds.AliveNpcs.csproj -c Release
```

The production build references locally installed Stardew Valley and AliveNpcs assemblies. Adjust the `GamePath` and `AliveNpcsAssembly` MSBuild properties for your machine if needed. A successful build does not establish compatibility with AliveNpcs 1.8.6.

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

Connecting Worlds is a source preview under active development.

- Automated tests: **562/562 passed**.
- Local Release-configuration build: **0 errors**.
- AliveNpcs 1.8.6: **incompatible** because the required interfaces are absent.
- Upstream API PR: **open and awaiting review; not merged**.
- Installable release or supported runtime package: **none**.
- Integrated in-game validation: **not complete**.
- Brazilian Portuguese localization: included in source and build output, but not yet fully validated in game.

## Acknowledgements

Special thanks to **[LucasGatica](https://github.com/LucasGatica)** for creating AliveNpcs, for his technical support, and for reviewing the proposed host APIs needed by this project. Connecting Worlds is being developed as an AliveNpcs companion submod and would not exist without his help.

## Disclaimer

Connecting Worlds is an unofficial community project. It is not affiliated with ConcernedApe, Stardew Valley, or the official AliveNpcs distribution.