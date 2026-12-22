using System.Reflection;
using HarmonyLib;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Match;
using SPTarkov.Server.Core.Services.InRaid;

namespace TutorialTweaks.Server;

public class EndLocalRaidPatch : AbstractPatch
{
    private static TutorialLoot _loot = null!;

    public EndLocalRaidPatch(TutorialLoot loot)
    {
        _loot = loot;
    }

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(LocationLifecycleService), nameof(LocationLifecycleService.EndLocalRaidAsync));
    }

    [PatchPostfix]
    private static void Postfix(MongoId sessionId, EndLocalRaidRequestData request, ref Task __result)
    {
        if (TutorialLoot.IsTutorial(request))
        {
            __result = SaveAfter(__result, sessionId, request);
        }
    }

    private static async Task SaveAfter(Task processing, MongoId sessionId, EndLocalRaidRequestData request)
    {
        await processing;
        await _loot.SaveAsync(sessionId, request.Results);
    }
}
