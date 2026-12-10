using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Starfield;
using Noggog;

namespace BuyNotTalk.Authoring;

internal static class Program
{
    private const string PluginName = "BuyNotTalk.esm";
    private const string QuestEditorId = "BNT001_MatiasInitializationQuest";
    private const string AliasScriptName = "BNT001_MatiasPlayerAliasScript";
    private const uint PlayerAliasId = 0;

    private static int Main(string[] args)
    {
        if (args.Length < 2 || args.Length > 3 || (args.Length == 3 && args[2] is not ("--regional" or "--hopetown" or "--diagnostic-logging")))
        {
            Console.Error.WriteLine("Usage: BuyNotTalk.Authoring <Starfield.esm path> <output ESM path> [--regional|--hopetown|--diagnostic-logging]");
            return 2;
        }

        var masterPath = Path.GetFullPath(args[0]);
        var outputPath = Path.GetFullPath(args[1]);
        if (!File.Exists(masterPath))
        {
            Console.Error.WriteLine($"Starfield master not found: {masterPath}");
            return 2;
        }

        using var master = StarfieldMod.CreateFromBinaryOverlay(masterPath, StarfieldRelease.Starfield);
        ValidateMaster(master);
        var diagnosticLogging = args.Length == 3 && args[2] == "--diagnostic-logging";
        var hopeTown = diagnosticLogging || (args.Length == 3 && args[2] == "--hopetown");
        if (hopeTown)
        {
            RequireRecord(master.Quests, StarfieldFormKey(0x2A823E), "DialogueHopeTown");
            RequireRecord(master.Locations, StarfieldFormKey(0x016027), "SettleHopeTownLocation");
        }
        var mod = CreatePlugin(args.Length == 3, hopeTown, diagnosticLogging);
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        using (var output = File.Create(outputPath))
        {
            var masterFlags = new Cache<IModMasterStyledGetter, ModKey>(item => item.ModKey, EqualityComparer<ModKey>.Default);
            masterFlags.Set(master);
            mod.WriteToBinary(output, new BinaryWriteParameters { MasterFlagsLookup = masterFlags });
        }

        Console.WriteLine($"Wrote {outputPath}");
        Console.WriteLine($"Plugin={PluginName}; records={mod.GetRecordCount()}; master=Starfield.esm");
        return 0;
    }

    internal static StarfieldMod CreatePlugin(bool regional = false, bool hopeTown = false, bool diagnosticLogging = false)
    {
        var modKey = ModKey.FromFileName(PluginName);
        var mod = new StarfieldMod(modKey, StarfieldRelease.Starfield)
        {
            IsMaster = true,
        };
        mod.ModHeader.Author = "Henry";
        mod.ModHeader.Description = "Private BuyNotTalk development prototype.";
        mod.ModHeader.InteriorCellCount = 0;
        mod.ModHeader.MasterReferences.Add(new MasterReference
        {
            Master = ModKey.FromFileName("Starfield.esm"),
        });

        var quest = new Quest(mod, QuestEditorId)
        {
            Data = new QuestData
            {
                Flags = Quest.Flag.StartGameEnabled | Quest.Flag.StartsEnabled,
                Priority = 50,
            },
            Aliases = [],
            DialogConditions = [],
            UnusedConditions = [],
        };

        var playerAlias = new QuestReferenceAlias
        {
            ID = PlayerAliasId,
            Name = "Player",
            Flags = 0,
            ALFG = 0,
            VoiceTypes = new FormLinkNullable<IAliasVoiceTypeGetter>(FormKey.Null),
        };
        playerAlias.UniqueActor.SetTo(StarfieldFormKey(0x000007));
        quest.Aliases.Add(playerAlias);

        var aliasScript = new ScriptEntry
        {
            Name = AliasScriptName,
            Flags = ScriptEntry.Flag.Local,
        };
        aliasScript.Properties.Add(ObjectProperty("DialogueFCNeon", StarfieldFormKey(0x22DAD6)));
        aliasScript.Properties.Add(ObjectProperty("CityNeonLocation", StarfieldFormKey(0x15FFE)));

        if (regional)
        {
            aliasScript.Properties.Add(ObjectProperty("DialogueUCNewAtlantis", StarfieldFormKey(0x013497)));
            aliasScript.Properties.Add(ObjectProperty("CityNewAtlantisLocation", StarfieldFormKey(0x01295A)));
        }

        if (hopeTown)
        {
            aliasScript.Properties.Add(ObjectProperty("DialogueHopeTown", StarfieldFormKey(0x2A823E)));
            aliasScript.Properties.Add(ObjectProperty("HopeTownLocation", StarfieldFormKey(0x016027)));
        }

        if (diagnosticLogging)
        {
            var option = AddDiagnosticLogging(mod);
            aliasScript.Properties.Add(ObjectProperty("DiagnosticLogging", option.FormKey));
        }

        quest.VirtualMachineAdapter = new QuestAdapter
        {
            Version = 6,
            ObjectFormat = 2,
            Aliases =
            {
                new QuestFragmentAlias
                {
                    Property = new ScriptObjectProperty
                    {
                        Name = string.Empty,
                        Object = quest.FormKey.ToLink<IStarfieldMajorRecordGetter>(),
                        Alias = checked((short)PlayerAliasId),
                    },
                    Version = 6,
                    ObjectFormat = 2,
                    Scripts = { aliasScript },
                },
            },
        };

        mod.Quests.Add(quest);
        return mod;
    }

    private static GameplayOption AddDiagnosticLogging(StarfieldMod mod)
    {
        // Keep these IDs stable for settings and existing saves. The coordinator quest owns 0x800.
        var option = new GameplayOption(new FormKey(mod.ModKey, 0x801), StarfieldRelease.Starfield)
        {
            EditorID = "BNT011_DiagnosticLogging",
            FormVersion = 582,
            Name = "  Diagnostic Logging",
            Description = "Writes BuyNotTalk diagnostic messages when PC Papyrus logging and tracing are enabled. Disable is the default.",
            Data = new BoolGameplayOptionData { Value1 = false, Value2 = false },
            Rewards =
            {
                new GameplayOptionReward { Description = "", Name = "DISABLE", SettingValue = 0, RewardValue = 0 },
                new GameplayOptionReward { Description = "", Name = "ENABLE", SettingValue = 1, RewardValue = 0 },
            },
        };
        mod.GameplayOptions.Add(option);
        var group = new GameplayOptionsGroup(new FormKey(mod.ModKey, 0x802), StarfieldRelease.Starfield)
        {
            EditorID = "BNT011_GameplayOptions",
            FormVersion = 582,
            Name = "BuyNotTalk",
            Options = new GameplayOptionsGroupLeaf
            {
                GameplayOptions = { option.FormKey.ToLink<IGameplayOptionGetter>() },
            },
        };
        mod.GameplayOptionsGroups.Add(group);
        return option;
    }

    private static ScriptObjectProperty ObjectProperty(string name, FormKey target) => new()
    {
        Name = name,
        Object = target.ToLink<IStarfieldMajorRecordGetter>(),
    };

    internal static FormKey StarfieldFormKey(uint id) => new(ModKey.FromFileName("Starfield.esm"), id);

    private static void ValidateMaster(IStarfieldModGetter master)
    {
        RequireRecord(master.Quests, StarfieldFormKey(0x22DAD6), "DialogueFCNeon");
        RequireRecord(master.Locations, StarfieldFormKey(0x15FFE), "CityNeonLocation");
        RequireRecord(master.Npcs, StarfieldFormKey(0x000007), "Player");
        RequireRecord(master.Npcs, StarfieldFormKey(0x26FDD4), null);
        RequireRecord(master.Locations, StarfieldFormKey(0x23447B), "CityNeonTradeTowerKoreKineticsRetailLocation");
        RequireRecord(master.Npcs, StarfieldFormKey(0x2C4887), "FC_Neon_BooneMorgan");
        RequireRecord(master.Locations, StarfieldFormKey(0x2CDDFB), "CityNeonTradeTowerAstralLoungeLocation");
        RequireRecord(master.EnumerateMajorRecords<IPlacedNpcGetter>(), StarfieldFormKey(0x2C5C0A), "Neon_BooneMorganRef");
        RequireRecord(master.Npcs, StarfieldFormKey(0x26FDE8), "FC_Neon_TevinAnastas");
        RequireRecord(master.Locations, StarfieldFormKey(0x19FC), "CityNeonEmporiumLocation");
        RequireRecord(master.EnumerateMajorRecords<IPlacedNpcGetter>(), StarfieldFormKey(0x115438), "Neon_TevinAnastasREF");
        RequireRecord(master.Npcs, StarfieldFormKey(0x26FDDE), "FC_Neon_FrankRenick");
        RequireRecord(master.Locations, StarfieldFormKey(0x15FFE), "CityNeonLocation");
        RequireRecord(master.EnumerateMajorRecords<IPlacedNpcGetter>(), StarfieldFormKey(0x115443), "Neon_FrankRenickREF");
        RequireRecord(master.Quests, StarfieldFormKey(0x0A935F), "FFNeonZ03");
        RequireRecord(master.Quests, StarfieldFormKey(0x06E0A1), "FFNeonZ07");
    }

    private static void RequireRecord<T>(IEnumerable<T> records, FormKey key, string? editorId)
        where T : IMajorRecordGetter
    {
        var record = records.SingleOrDefault(item => item.FormKey == key);
        if (record is null || (editorId is not null && record.EditorID != editorId))
        {
            throw new InvalidDataException($"Expected {typeof(T).Name} {key} with EditorID '{editorId ?? "<actor identity only>"}' was not found in Starfield.esm.");
        }
    }
}
