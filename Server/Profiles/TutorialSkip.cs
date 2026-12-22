using System.Collections.Concurrent;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Quests;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.InRaid;

namespace TutorialTweaks.Server;

[Injectable(InjectionType.Singleton)]
public class TutorialSkip(
    ISptLogger<TutorialSkip> logger,
    SaveServer saveServer,
    QuestController questController,
    ProfileHelper profileHelper,
    LocationLifecycleService locationLifecycleService,
    GlobalTable globalTable,
    InRaidConfig inRaidConfig)
{
    private readonly ConcurrentDictionary<MongoId, bool> _choices = new();

    public void Set(MongoId sessionId, bool skip) => _choices[sessionId] = skip;

    public async Task ApplyAsync(MongoId sessionId)
    {
        if (!_choices.TryRemove(sessionId, out bool skip) || !skip)
        {
            return;
        }

        try
        {
            var profile = saveServer.GetProfile(sessionId);
            profile.SptData!.TutorialCompleted = true;
            CompleteStory(sessionId, profile.CharacterData!.PmcData!);
            await saveServer.SaveProfileAsync(sessionId);
            logger.Info("[TutorialTweaks] tutorial skipped for the new character");
        }
        catch (Exception error)
        {
            logger.Error($"[TutorialTweaks] skipping the tutorial failed: {error}");
        }
    }

    private void CompleteStory(MongoId sessionId, PmcData pmc)
    {
        var tour = new MongoId(globalTable.Configuration.Tutorial.TutorAutoStartQuestId);
        questController.CompleteStoryQuest(sessionId, new CompleteStoryQuestRequest { QuestId = tour });
        locationLifecycleService.CompleteTutorialQuestConditions(pmc);
        foreach (MongoId item in profileHelper.MarkCompletableItemsFound(pmc, inRaidConfig.TutorialCompletableItems).Keys)
        {
            pmc.Encyclopedia!.TryAdd(item, false);
        }
    }
}
