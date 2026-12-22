using System.Reflection;
using HarmonyLib;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Services.Profile;

namespace TutorialTweaks.Server;

public class CreateProfilePatch : AbstractPatch
{
    private static TutorialSkip _skip = null!;

    public CreateProfilePatch(TutorialSkip skip)
    {
        _skip = skip;
    }

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(CreateProfileService), nameof(CreateProfileService.CreateProfile));
    }

    [PatchPostfix]
    private static void Postfix(MongoId sessionId, ref ValueTask<string> __result)
    {
        __result = ApplyAfter(__result, sessionId);
    }

    private static async ValueTask<string> ApplyAfter(ValueTask<string> creation, MongoId sessionId)
    {
        string profileId = await creation;
        await _skip.ApplyAsync(sessionId);
        return profileId;
    }
}
