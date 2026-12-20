# BuyNotTalk qualification

## v1.3.0

- All 46 archive members were checked. Only the installer version changed after gameplay acceptance. The four ESMs and 37 PEX files match the accepted build byte for byte.
- The installer passed 288 runs covering 286 distinct selections plus defaults and backtracking. All 32 combinations of the five Key options were exercised across four earlier selection patterns. All 143 paired Shinya checks changed only its optional plugin.
- All 23 deployed files matched the all-enabled configuration. Gameplay covered Naeva's handoff, Shinya's registration, the four merchants, mission board access and progression to Delgado. The release archive was verified offline against those accepted gameplay files.
- A ship inventory initialization error was logged before the Jasmine visit. Ship services passed in the same session. Full stock coverage and the cause of that diagnostic remain unverified.

See the [default installation manifest](../distribution/1.3.0/installation.json) and [archive manifest](../distribution/1.3.0/manifest.json).

## v1.2.0

- **Installer**. The packaged XML passed schema validation. The Vortex installer component passed 67 targeted configurations plus defaults and backward deselection, covering every combination of the three additions. All 18 files deployed by the all-enabled install matched the expected hashes. The two existing plugins retained their bytes.
- **Gameplay**. The final Vortex install passed first-contact checks for Veronica, Franchesca and Lon. The log recorded Neon 600, Taiyo 150 then 200, and Red Mile 201 then 200. Earlier tests with identical gameplay files included a Narwhal purchase, customization at Taiyo and Red Mile, and a purchase from Franchesca.
- **Limits**. Lon displayed four ships despite a ShipList lookup error 17 seconds before the Red Mile stage changes. No completed purchase from Lon or full inventory comparison was recorded. The cause remains unconfirmed. Customer disposition, a separately timed interruption check, repairs, the spontaneous Lon and Mei exchange, and the relevant Mob Mentality, Saburo's Solution and Guilty Parties branches remain unverified. Selection-off checks for these additions were offline.
- **Source**. The three rebuilt ESMs matched byte for byte. All 29 PEX files matched after disassembly normalization. The 26 regional tests passed. See the [build guide](BUILD.md) and [37-file manifest](../distribution/1.2.0/manifest.json).

## v1.1.0

- **Installer.** The extracted production archive passed integrity and schema validation with Vortex 2.8.1.0 and FOMOD 0.13.4. The native installer passed 41 explicit selections, untouched defaults, and backward deselection. All 43 destination, copy, hash, and activation maps matched the gameplay-qualified candidate. The test covered each new option alone and deselected, existing mappings, shared components, and temporary file-tree replacement. All 13 merchants default to selected.
- **Gameplay.** From two isolated copies of the same pre-contact Neon hard save, the owner confirmed all three vanilla introductions with the options Off and the greeting bypass with them On. The On run showed all three Buy options, James's Rosa topic and *All For One* offer, Dietrich's related conversation, and the *Saburo's Solution* offer. Full quest playthroughs were waived. Transactions, full quest progression, rewards and a separate existing-merchant gameplay spot check were not independently recorded.
- **Runtime diagnostics.** The engine recorded exact stages 220, 150 and 450 set by the coordinator during loading into Neon. The retained On trace contains one such coordinator call per stage. Post-run checks verified all 15 deployed files, both active plugins, and 34 production saves. Original save routing was restored and verified.
- **Distribution.** Only the version in `fomod/info.xml` changed between the gameplay-qualified candidate and production archive. All other archive member hashes match. Both ESMs and all existing merchant configuration scripts retain their v1.0.0 bytes.

The [v1.1.0 distribution manifest](../distribution/1.1.0/manifest.json) identifies all 32 shipped files.

## v1.0.0 archive


- **Installer.** Vortex 2.8.1.0 and FOMOD 0.13.4 qualification covered untouched defaults, 24 explicit configurations, backward deselection and replacement. Ten merchants default on across three pages. All defaults activate two plugins.
- **Gameplay.** The owner confirmed Carlos's introduction bypass and normal barter. The coordinator ran on a post-Unity save. Callback execution during the Unity transition was outside the observation.
- **Logging.** The owner observed initial Disable, no XP change, a later save restoring Enable, and earlier saves staying disabled. Two qualifying executions in Disable produced no authored diagnostics. The enabled session lacked an equivalent stage execution. Live enabled emission, identified-save cold-restart persistence and Unity persistence remain unverified. No BuyNotTalk-attributable errors were identified in the reviewed logs.
- **Source.** Both source-built ESMs matched the accepted bytes. All nineteen PEX disassemblies matched after normalizing timestamps and named declaration ordering. The release preserves the original qualified PEX bytes.

The [distribution manifest](../distribution/1.0.0/manifest.json) identifies all 26 shipped files.
