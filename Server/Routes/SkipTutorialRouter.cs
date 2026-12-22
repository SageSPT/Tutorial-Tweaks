using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Utils;

namespace TutorialTweaks.Server;

[Injectable]
public class SkipTutorialRouter(JsonUtil json, TutorialSkip skip) : StaticRouter(json,
[
    new RouteAction<SkipTutorialRequest>(TutorialIds.SkipRoute, (_, info, sessionId, _, _) =>
    {
        skip.Set(sessionId, info.Skip);
        return new ValueTask<string>("{\"ok\":true}");
    })
]);
