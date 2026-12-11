using System.Reflection;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Helpers.InRaid;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace FIR_MEANS_FIR.Patches;

/// <summary>
///     Bot items are marked FIR at generation time by BotFirPatch, but the client
///     rebuilds the post-raid profile itself and can send looted items (most often
///     PMC-corpse gear) back with SpawnedInSession stripped. SetInventory copies
///     that profile verbatim into the server profile, so the flag is lost for good.
///     Re-mark everything the player carries out of the raid before the copy.
/// </summary>
[Injectable]
public class RaidLootFirPatch : AbstractPatch
{
    private static ISptLogger<RaidLootFirPatch> _logger = default!;
    private static ModConfig _config = default!;

    public RaidLootFirPatch(ISptLogger<RaidLootFirPatch> logger)
    {
        _logger = logger;
    }

    public static void SetConfig(ModConfig config) => _config = config;

    protected override MethodBase GetTargetMethod()
    {
        return typeof(InRaidHelper).GetMethod(
            "SetInventory",
            BindingFlags.Public | BindingFlags.Instance)!;
    }

    [PatchPrefix]
    public static void Prefix(
        MongoId sessionId,
        SPTarkov.Server.Core.Models.Eft.Common.PmcData postRaidProfile)
    {
        if (!_config.LootedItemsAreFir)
            return;

        if (postRaidProfile?.Inventory?.Items == null)
            return;

        if (!SnapshotFirOnRaidStartPatch.BroughtItemSnapshots.TryGetValue(sessionId.ToString()!, out var broughtItemIds))
        {
            // No raid-start snapshot means we cannot tell loot from brought gear.
            // Mark nothing rather than risk turning a non-FIR purchase into FIR.
            _logger.Warning("FIR_MEANS_FIR: no brought-item snapshot for this raid, skipping loot FIR marking");
            return;
        }

        // Runs before RemoveFiRStatusFromItems, so the death path (KeepFirOnDeath off)
        // still strips as configured; on extract, loot is FIR but brought items keep
        // whatever status they entered with.
        int marked = 0;
        foreach (var item in postRaidProfile.Inventory.Items)
        {
            if (item.Id != null && broughtItemIds.Contains(item.Id.ToString()!))
                continue;

            if (item.Upd == null)
                item.Upd = new Upd { SpawnedInSession = true };
            else if (item.Upd.SpawnedInSession != true)
                item.Upd.SpawnedInSession = true;

            marked++;
        }

        if (marked > 0)
            _logger.Info($"FIR_MEANS_FIR: Marked {marked} looted items as FIR before post-raid copy");
    }
}
