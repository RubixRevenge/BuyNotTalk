# How we built BuyNotTalk

## v1.3.0 · Why we tested the first line

Shinya has to speak for the quest to continue. In the first test the game reached the automatic handoff but could not start his scene. Pressing Activate also did nothing. A test that only checked whether the introduction disappeared would have missed the failure.

A scene in Bethesda's SFBGS050.esm provided a useful comparison. It included a partial parent quest containing only its editor ID. We used that structure for CF02 and kept the Shinya scene bytes identical between tests. The next run from the same checkpoint began registration automatically and continued through mission board access to Delgado. This result supports the change on the tested setup. The release does not replace CF02's scripts, aliases or stages.

The [Shinya build recipe](eng/Build-Shinya.py) reads the installed game master, changes the opening action to a phase 7 link and checks the finished plugin against its release hash.

## v1.2.0 addendum

Veronica had two separate delays. A trigger started a customer scene after eight seconds, and a second introduction controlled access to ship services. Advancing the introduction alone could still leave a delayed interruption. Her optional plugin changes the trigger's StageToSet from 100 to -1. The coordinator handles Taiyo stages 150 and 200. Leaving Veronica unchecked omits that plugin.

At Red Mile the order matters. Lon's stage 201 must be confirmed before stage 200. A retry can finish a partially completed sequence. Frank's optional dialogue in Neon also uses 200, which exposed a problem in an older source test. We now check both the quest and the stage number.

We also tested the actual service menus. A ship vendor lookup reported an error before Lon's stage changes, but the sales screen displayed four ships. That resolved whether the inventory opened in this run. It left the completeness of the inventory open.

## v1.1.0 addendum

The Neon expansion reused the shared coordinator and added independent On/Off modules for James, Dietrich and Saburo. Each vanilla greeting had its own exact completion stage. James’s Rosa topic and quest acceptance use separate states, which the coordinator leaves to player dialogue. See the [v1.1.0 qualification](docs/QUALIFICATION.md).

## Original release

BuyNotTalk started with a narrow question: could the first visit go straight to the merchant's existing service? We followed the vanilla greeting, its quest conditions and the next available business dialogue. When the game already had a completion stage for the greeting, the coordinator could request that stage without replacing the service dialogue.

Nine merchants use one coordinator. Each selection supplies a small Papyrus module with the same interface and an On or Off result. The installer swaps that merchant's module independently. The coordinator checks the selection, the location, quest readiness and the exact stage before requesting a change. For Carlos Shenton in HopeTown, the target is stage 400 of DialogueHopeTown. It runs the latent stage call outside the guard and tracks the in-flight request to keep repeated events from submitting the same change.

Wen Tseng uses a narrower exception. Her independently selectable Small Master changes the condition on the greeting scene, preserving the existing Buy dialogue. The shared plugin and Wen's optional plugin are the only two plugins. All ten merchants start selected on three populated regional pages.

Diagnostic logging is a native Gameplay Option with zero XP contribution. The coordinator reads it where a diagnostic would be written. Disable is the default. The option adds no polling and leaves global Papyrus logging settings alone. The Papyrus build retains the trace calls so enabling diagnostics has a code path to use.

Qualification paired static checks with owner gameplay. Installer checks covered untouched defaults, independent deselection and mixed configurations. Source verification reproduced both ESMs byte for byte and compared all nineteen script disassemblies after normalizing compiler timestamps and declaration ordering. The original shipped PEX bytes were retained. The owner confirmed Carlos's greeting bypass and normal HopeTown barter. The [qualification summary](docs/QUALIFICATION.md) records the limits of the live logging and persistence observations.

The owner directed product choices and performed gameplay acceptance. OpenAI Codex assisted with source, tooling, documentation and offline qualification.
