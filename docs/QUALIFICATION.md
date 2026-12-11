# BuyNotTalk qualification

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
