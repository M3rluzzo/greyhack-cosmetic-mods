using HarmonyLib;

namespace GreyHackDynamicWallpapers
{
    internal static class Patches
    {
        [HarmonyPatch(typeof(DesktopFinder), "Start")]
        [HarmonyPostfix]
        private static void OnDesktopStart(DesktopFinder __instance)
        {
            Plugin.Instance.Cycler.Attach(__instance);
        }

        [HarmonyPatch(typeof(Ventana), "Start")]
        [HarmonyPostfix]
        private static void OnWindowStart(Ventana __instance)
        {
            Plugin.Instance.Context.OnWindowOpened(__instance);
        }

        [HarmonyPatch(typeof(Apariencia), nameof(Apariencia.OnApplyChanges))]
        [HarmonyPostfix]
        private static void OnManualWallpaperApply()
        {
            Plugin.Instance.Cycler.OnManualApply();
        }

        [HarmonyPatch(typeof(Terminal), nameof(Terminal.UpdateTerminalRemote))]
        [HarmonyPostfix]
        private static void OnTerminalRemote(Terminal __instance, string activeUser, bool isRemoteConnection)
        {
            Plugin.Instance.Context.OnTerminalRemote(__instance, isRemoteConnection, activeUser);
        }

        [HarmonyPatch(typeof(Terminal), "ProcesaLinea")]
        [HarmonyPrefix]
        private static void BeforeProcesaLinea(bool ___isPasswordMode, bool ___pendingAnyKey, out bool __state)
        {
            // skip password prompts and press-any-key waits
            __state = ___isPasswordMode || ___pendingAnyKey;
        }

        [HarmonyPatch(typeof(Terminal), "ProcesaLinea")]
        [HarmonyPostfix]
        private static void AfterProcesaLinea(string __result, bool __state)
        {
            if (!__state && !string.IsNullOrWhiteSpace(__result))
                Plugin.Instance.Context.OnCommand(__result);
        }

        [HarmonyPatch(typeof(Terminal), nameof(Terminal.ResumeCommand))]
        [HarmonyPostfix]
        private static void OnResumeCommand(FileSystem.Archivo program)
        {
            if (program != null)
                Plugin.Instance.Context.OnCommand(program.GetComando());
        }
    }
}
