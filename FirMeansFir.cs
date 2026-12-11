using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using FIR_MEANS_FIR.Patches;

namespace FIR_MEANS_FIR;

[Injectable(TypePriority = OnLoadOrder.Preload + 1)]
public class FirMeansFir(
    ISptLogger<FirMeansFir> logger,
    ModHelper modHelper,
    RemoveFirPatch removeFirPatch,
    SecureContainerFirPatch secureContainerFirPatch,
    SnapshotFirOnRaidStartPatch snapshotPatch,
    RestoreFirOnRaidEndPatch restorePatch,
    BotFirPatch botFirPatch,
    RaidLootFirPatch raidLootFirPatch) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var modPath = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        var config = modHelper.GetJsonDataFromFile<ModConfig>(modPath, "config.jsonc");

        RemoveFirPatch.SetConfig(config);
        SecureContainerFirPatch.SetConfig(config);
        RestoreFirOnRaidEndPatch.SetConfig(config);
        BotFirPatch.SetConfig(config);
        RaidLootFirPatch.SetConfig(config);

        removeFirPatch.Enable();
        secureContainerFirPatch.Enable();
        snapshotPatch.Enable();
        restorePatch.Enable();
        botFirPatch.Enable();
        raidLootFirPatch.Enable();

        logger.Success("FIR_MEANS_FIR loaded");
        logger.Info($"  KeepFirOnDeath: {config.KeepFirOnDeath}");
        logger.Info($"  KeepFirOnBroughtItems: {config.KeepFirOnBroughtItems}");
        logger.Info($"  KeepFirInProtectedSlots: {config.KeepFirInProtectedSlots}");
        logger.Info($"  BotItemsAreFir: {config.BotItemsAreFir}");
        logger.Info($"  LootedItemsAreFir: {config.LootedItemsAreFir}");

        return Task.CompletedTask;
    }
}
