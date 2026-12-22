using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Helpers.InRaid;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Inventory;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Utils.Cloners;

namespace TutorialTweaks.Server;

[Injectable(InjectionType.Singleton)]
public class TutorialLoot(
    ISptLogger<TutorialLoot> logger,
    SaveServer saveServer,
    ProfileHelper profileHelper,
    InRaidHelper inRaidHelper,
    InventoryHelper inventoryHelper,
    MailSendService mailSendService,
    ICloner cloner)
{
    private const long MailStorageSeconds = 31536000L;

    private static readonly HashSet<string?> TakenIntoTutorial = ["Pockets", "SecuredContainer", "Scabbard"];
    private static readonly HashSet<string?> AlwaysWorn = ["Dogtag", "ArmBand"];

    public static bool IsTutorial(EndLocalRaidRequestData? request) =>
        string.Equals(request?.ServerId?.Split('.')[0], TutorialIds.LocationKey, StringComparison.OrdinalIgnoreCase);

    public async Task SaveAsync(MongoId sessionId, EndRaidResult? results)
    {
        PmcData? pmc = saveServer.GetProfile(sessionId).CharacterData?.PmcData;
        PmcData? raid = results?.Profile;
        if (results?.Result == null || pmc?.Inventory?.Items == null || raid?.Inventory?.Items == null
            || pmc.Inventory.Equipment != raid.Inventory.Equipment)
        {
            logger.Warning($"[TutorialTweaks] the tutorial raid sent no usable inventory, nothing was saved (result {results?.Result}, "
                + $"items {pmc?.Inventory?.Items?.Count} on the server and {raid?.Inventory?.Items?.Count} from the raid, "
                + $"equipment {pmc?.Inventory?.Equipment} on the server and {raid?.Inventory?.Equipment} from the raid)");
            return;
        }

        var before = cloner.Clone(pmc.Inventory);
        List<Item> mail = [];
        try
        {
            if (results.IsPlayerDead())
            {
                KeepSecuredContainer(pmc, raid);
            }
            else
            {
                mail = KeepEverything(sessionId, pmc, raid);
            }

            pmc.Encyclopedia = Merge(pmc.Encyclopedia, raid.Encyclopedia);
            pmc.CompletableItems = Merge(pmc.CompletableItems, raid.CompletableItems);
            profileHelper.RemoveFoundCompletableItems(pmc);
        }
        catch (Exception error)
        {
            pmc.Inventory = before;
            logger.Error($"[TutorialTweaks] saving the tutorial loot failed ({results.Result}), your inventory was left as it was: {error}");
            return;
        }

        try
        {
            if (mail.Count > 0)
            {
                mailSendService.SendSystemMessageToPlayer(sessionId, "Starter gear that did not fit in your stash", mail, MailStorageSeconds);
            }

            await saveServer.SaveProfileAsync(sessionId);
            logger.Info($"[TutorialTweaks] tutorial loot saved ({results.Result})");
        }
        catch (Exception error)
        {
            logger.Error($"[TutorialTweaks] the tutorial loot was kept, but mailing gear or writing the profile failed: {error}");
        }
    }

    private List<Item> KeepEverything(MongoId sessionId, PmcData pmc, PmcData raid)
    {
        string equipment = pmc.Inventory!.Equipment!.Value.ToString();
        List<Item> starter = cloner.Clone(pmc.Inventory.Items!.GetItemWithChildren(equipment))!;
        List<Item> gear = ReplacedGear(starter, raid.Inventory!.Items!.GetItemWithChildren(equipment), equipment);
        inRaidHelper.SetInventory(sessionId, pmc, raid, true, false);

        var mail = new List<Item>();
        foreach (Item root in gear)
        {
            List<Item> group = starter.GetItemWithChildren(root.Id);
            if (AlwaysWorn.Contains(root.SlotId) && !pmc.Inventory.Items!.Any(i => i.ParentId == equipment && i.SlotId == root.SlotId))
            {
                pmc.Inventory.Items!.AddRange(group);
            }
            else if (!AddToStash(sessionId, pmc, group))
            {
                root.Location = null;
                mail.AddRange(group);
            }
        }

        return mail;
    }

    private static List<Item> ReplacedGear(List<Item> starter, List<Item> carried, string equipment)
    {
        string? pockets = starter.FirstOrDefault(i => i.SlotId == "Pockets")?.Id;
        List<Item> gear = starter
            .Where(i => i.ParentId == equipment || (pockets != null && i.ParentId == pockets))
            .Where(i => !TakenIntoTutorial.Contains(i.SlotId))
            .ToList();

        var carriedIds = carried.Select(i => i.Id).ToHashSet();
        bool woreOwnGear = gear.Any(i => !AlwaysWorn.Contains(i.SlotId) && carriedIds.Contains(i.Id));
        if (woreOwnGear)
        {
            return [];
        }

        gear.RemoveAll(i => carriedIds.Contains(i.Id)
            || (IsSpecialSlot(i) && carried.Any(c => IsSpecialSlot(c) && c.Template == i.Template)));
        return gear;
    }

    private static void KeepSecuredContainer(PmcData pmc, PmcData raid)
    {
        List<Item> items = pmc.Inventory!.Items!;
        MongoId? container = items.FirstOrDefault(i => i.SlotId == "SecuredContainer")?.Id;
        if (container == null || raid.Inventory!.Items!.All(i => i.Id != container))
        {
            return;
        }

        List<Item> kept = raid.Inventory.Items!.GetItemWithChildren(container.Value);
        var replaced = items.GetItemWithChildren(container.Value).Concat(kept).Select(i => i.Id).ToHashSet();
        items.RemoveAll(i => replaced.Contains(i.Id));
        items.AddRange(kept);
        pmc.RemoveFiRStatusFromItemsInContainer("SecuredContainer");
    }

    private bool AddToStash(MongoId sessionId, PmcData pmc, List<Item> group)
    {
        var changes = new ProfileChange { Items = new ItemChanges { NewItems = [] } };
        var output = new ItemEventRouterResponse { ProfileChanges = new() { [sessionId] = changes }, Warnings = [] };
        var request = new AddItemDirectRequest { ItemWithModsToAdd = group, FoundInRaid = group[0].Upd?.SpawnedInSession };
        inventoryHelper.AddItemToStash(sessionId, request, pmc, output);
        return output.Warnings.Count == 0;
    }

    private static Dictionary<MongoId, bool> Merge(Dictionary<MongoId, bool>? own, Dictionary<MongoId, bool>? found) =>
        (own ?? []).Concat(found ?? []).GroupBy(i => i.Key).ToDictionary(i => i.Key, i => i.Any(seen => seen.Value));

    private static bool IsSpecialSlot(Item item) => item.SlotId?.StartsWith("SpecialSlot") == true;
}
