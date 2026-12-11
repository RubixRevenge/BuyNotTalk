# BuyNotTalk 1.1.0

Skip mandatory first-contact dialogue for selected Starfield merchants and reach their existing shopping or service options sooner. The BuyNotTalk mod is source-available noncommercial freeware under [LICENSE.txt](LICENSE.txt). The separate [authoring tool](src/BuyNotTalk.Authoring/NOTICE.md) and [test suite](tests/BuyNotTalk.Tests/NOTICE.md) are GPL-3.0-only.

## Installation

1. Install BuyNotTalkv1.1.0.7z through Vortex. The archive includes LICENSE.txt, the distribution notice, and third-party notices. When replacing an earlier BuyNotTalk installation, disable the older package before deployment.
2. Choose your merchants on the **New Atlantis**, **Neon**, and **HopeTown** pages. All thirteen are selected by default. Each can be deselected independently.
3. Deploy and check that BuyNotTalk.esm is active. BuyNotTalk-Wen.esm is included and activated when Wen Tseng is selected.

| Region | Merchants |
| --- | --- |
| New Atlantis | Anya Griffon (Centaurian Arsenal), Cornelius Townard (Outland), Warner Connell (Enhance!), Wen Tseng (UC Distribution) |
| Neon | Matias Durant (Kore Kinetics), Kolman Lang (Trade Authority), Boone Morgan (Astral Lounge), Tevin Anastas (The Emporium), Frank Renick (Neon Tactical), James Newill (Newill's Goods), Dietrich Sieghart (Sieghart's Outfitters), Saburo Okadigbo (Mining League) |
| HopeTown | Carlos Shenton (Best Defense) |

## Diagnostic logging

Open **Settings â†’ Gameplay Options â†’ BuyNotTalk â†’ Diagnostic Logging**. The default is **Disable**. **Enable** allows BuyNotTalk-authored diagnostic messages at existing coordinator trace points. Either setting contributes zero XP. The option reads its current value when a trace point is reached. It does not change merchant selection, stage execution, or engine-generated diagnostics.

Disk output requires the game's global Papyrus logging and tracing to be enabled separately. BuyNotTalk leaves those settings alone. Ordinary interaction with a merchant whose introduction stage is already complete may produce no diagnostic message.

Testing confirmed initial Disable, save-specific restoration, and two qualifying stage executions with no BuyNotTalk output on Disable. The later live session logged no equivalent stage execution under Enable, so live emission was inconclusive. The compiled tracing path passed offline checks. Cold-restart and Unity persistence were not separately established.

## Compatibility

- Tested on Starfield PC Steam 1.16.244.0 and Vortex 2.8.1.0 with FOMOD 0.13.4. Other manager, platform, and executable combinations are unverified.
- Requires Starfield. The package adds no SFSE, DLC, or other runtime dependency.
- The shared plugin handles twelve merchants through the existing dialogue-quest stages. Wen's optional plugin overrides her specific greeting scene. A mod that overwrites that scene or alters the relevant vanilla stage, greeting or service conditions can affect the result.
- Completing a stage is saved by the game. Deselecting a merchant stops future BuyNotTalk requests for that merchant. Keep your mod configuration fixed during an ongoing playthrough. To compare first-contact behavior, use an independent save made before the corresponding stage completed.
- Akila is outside the supported merchant list.

## Source and documentation

See the [changelog](CHANGELOG.md) and [release notes](RELEASE_NOTES.md).

This repository contains the official 1.1.0 source snapshot. Open BuyNotTalk.slnx in Visual Studio. See [how we built it](HOW_WE_DID_IT.md), [build and verification instructions](docs/BUILD.md), [qualification results](docs/QUALIFICATION.md), and [contribution instructions](CONTRIBUTING.md). The installable package is listed under [Releases](https://github.com/RubixRevenge/BuyNotTalk/releases/tag/v1.1.0). See [permissions](PERMISSIONS.md) and [third-party notices](THIRD-PARTY-NOTICES.txt).
