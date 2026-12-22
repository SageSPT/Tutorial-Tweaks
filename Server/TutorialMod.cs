using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace TutorialTweaks.Server;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class TutorialMod(ISptLogger<TutorialMod> logger, TutorialLoot loot, TutorialSkip skip) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            new EndLocalRaidPatch(loot).Enable();
            new CreateProfilePatch(skip).Enable();
        }
        catch (Exception error)
        {
            logger.Error($"[TutorialTweaks] load failed: {error}");
        }

        return Task.CompletedTask;
    }
}
