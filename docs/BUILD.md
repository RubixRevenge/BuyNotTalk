# Build and verify BuyNotTalk 1.1.0

Open BuyNotTalk.slnx in Visual Studio or use .NET SDK 10 with locked NuGet restore. Mutagen.Bethesda.Starfield 0.54.4 is a build-time dependency. Both linked .NET projects are GPL-3.0-only under their directory notices. Mod sources and authored game payloads have separate terms in the root license.

## Reproduce and compare locally

1. Supply Starfield 1.16.244.0 and its official Papyrus imports and flags from your installation. The qualified master SHA-256 is `1DABED00C3F4282DD3BB54D2E9601E40B577D8742D078B7CCEF203ADBF0DA7`. Keep builds and game inputs outside the checkout.
2. Run `dotnet restore BuyNotTalk.slnx --locked-mode` and `dotnet run --project src/BuyNotTalk.Authoring -c Release --no-restore -- <Starfield.esm> <scratch/BuyNotTalk.esm> --diagnostic-logging`. Apply the release description using `python eng/Set-ReleaseDescription.py <scratch/BuyNotTalk.esm>`. Run `python eng/Build-Wen.py <Starfield.esm> <scratch/BuyNotTalk-Wen.esm>`. The recipes retain the legacy author field in the frozen ESMs for byte identity.
3. With Papyrus Compiler 4.7.0.5, compile the twelve selection sources in each of `src/Scripts/Selections/On` and `Off` into corresponding scratch directories. Use the installed `Starfield_Papyrus_Flags.flg` with `-f`, and the source directory and official imports with `-i`. Compile the BNT012 coordinator into scratch `Scripts` with its source directory, the On source directory and the official imports on the search path. Omit Papyrus release and release-final flags to retain diagnostics. The coordinator in `src/Scripts/Source` is a legacy test fixture.
4. Extract the official archive separately and disassemble both sets of PEX files with Papyrus Assembler 4.4.0.1 using `-D`. Preserve the `On`, `Off` and `Scripts` layout. Run `python eng/Verify-ReleaseSource.py <official extract> <official disassemblies> <rebuilt tree> 25`. It compares exact ESM bytes and normalized PEX disassembly. A fresh PEX can differ bytewise because of compiler metadata and table ordering.
5. For production record tests, set `BNT_STARFIELD_MASTER` to the qualified master, `BNT_PLUGIN_PATH` to the accepted shared ESM, and `BNT_COORDINATOR_SOURCE` to the BNT012 PSC. Run `dotnet test BuyNotTalk.slnx -c Release --no-restore --filter "FullyQualifiedName!~FomodSelectionTests"`. The mask-installer tests use earlier fixtures specified by `BNT_FOMOD_ROOT` and `BNT_FOMOD_SOURCE_ROOT`. For the current installer, see the production FOMOD XML and [qualification summary](QUALIFICATION.md).

## Verify the exact distribution

Use [manifest.json](../distribution/1.1.0/manifest.json) to verify the official archive and extracted members. The checkout includes the production FOMOD XML and the notices shipped in 1.1.0. The repository root license additionally names its two GPL directories.

Final packaging uses `python eng/Finalize-Bnt012.py <qualified 1.1.0-dev.1 archive> <new output directory>`. The recipe checks the candidate digest and verifies every extracted release member. The shipped production archive is distributed through Releases.

The historical v1.0.0 packaging step takes the owner's SHA-256-pinned pre-license 1.0.0 archive. With qualified NanaZip 7.0 build 2610.2 available as `7z`, run `python eng/Build-LicensedRelease.py <pre-license 1.0.0 archive> <new scratch output directory>`. The historical input is preserved in the engineering freeze. The recipe updates package notices and FOMOD metadata while preserving gameplay bytes. For public downloads, verify and use the official release asset.
