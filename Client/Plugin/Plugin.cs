using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;

namespace TutorialTweaks.Client;

[BepInPlugin("com.sage.tutorialtweaks", "Sage's Tutorial Tweaks", "1.0.0")]
[BepInDependency("com.sptushonka.core")]
public class Plugin : BasePlugin
{
    internal static new ManualLogSource Log;

    public override void Load()
    {
        Log = base.Log;
        new HeadSelectionPatch().Enable();
    }
}
