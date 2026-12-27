using HarmonyLib;
using Hospital.Utilities;
using RimWorld;
using Verse;

namespace Hospital.Patches
{
    /// <summary>
    /// Adds quick-toggle buttons to the bottom-right PlaySettings bar for:
    /// 1) Panoramic Visual Layer (Badges & Emotion Bubbles)
    /// 2) Hospital Room Quality Overlay
    /// </summary>
    [HarmonyPatch(typeof(PlaySettings), nameof(PlaySettings.DoPlaySettingsGlobalControls))]
    public static class PlaySettings_Overlay_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(WidgetRow row, bool worldView)
        {
            if (worldView || row == null) return;

            if (HospitalMod.Settings.EnablePanoramicVisuals && HospitalTextures.ToggleVisuals != null)
            {
                bool visualsOn = HospitalVisualOverlay.QuickVisualsVisible;
                row.ToggleableIcon(
                    ref visualsOn,
                    HospitalTextures.ToggleVisuals,
                    "HospitalToggleVisualsTooltip".Translate(),
                    SoundDefOf.Mouseover_ButtonToggle);
                HospitalVisualOverlay.QuickVisualsVisible = visualsOn;
            }

            if (HospitalMod.Settings.EnableRoomTiersAndWards && HospitalTextures.ToggleRoomOverlay != null)
            {
                bool overlayOn = HospitalRoomOverlay.ShowRoomQualityOverlay;
                row.ToggleableIcon(
                    ref overlayOn,
                    HospitalTextures.ToggleRoomOverlay,
                    "HospitalToggleRoomOverlayTooltip".Translate(),
                    SoundDefOf.Mouseover_ButtonToggle);
                if (overlayOn != HospitalRoomOverlay.ShowRoomQualityOverlay)
                {
                    HospitalRoomOverlay.ShowRoomQualityOverlay = overlayOn;
                    HospitalMapComponent hosp = Find.CurrentMap?.GetComponent<HospitalMapComponent>();
                    hosp?.RoomOverlay?.MarkDirty();
                }
            }
        }
    }
}
