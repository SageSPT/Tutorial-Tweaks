using System.Text.Json.Serialization;
using SPTarkov.Server.Core.Models.Utils;

namespace TutorialTweaks.Server;

public record SkipTutorialRequest : IRequestData
{
    [JsonPropertyName("skip")]
    public bool Skip { get; set; }
}
