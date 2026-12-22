using System;
using System.Reflection;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace TutorialTweaks.Client;

internal class HeadSelectionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(HeadSelectionState), nameof(HeadSelectionState.ShowState));
    }

    [PatchPostfix]
    private static void Postfix(HeadSelectionState __instance)
    {
        try
        {
            SkipTutorialToggle.Show(__instance);
        }
        catch (Exception error)
        {
            Plugin.Log.LogError("the Skip Tutorial toggle could not be shown: " + error);
        }
    }
}
