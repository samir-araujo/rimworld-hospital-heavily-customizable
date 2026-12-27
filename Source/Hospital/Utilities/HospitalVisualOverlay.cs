using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Hospital.Utilities
{
    public enum HospitalBubbleType
    {
        Happy = 0,
        Waiting = 1,
        Beauty = 2,
        Dirty = 3,
        Silver = 4,
        Charity = 5
    }

    public struct HospitalBubbleInstance
    {
        public Pawn Pawn;
        public Map Map;
        public HospitalBubbleType Type;
        public float StartRealTime;
        public float Duration;
    }

    public static class HospitalVisualOverlay
    {
        public static bool QuickVisualsVisible = true;

        private const int MaxActiveBubbles = 40;
        private const float DefaultBubbleDuration = 2.6f;

        private static readonly List<HospitalBubbleInstance> ActiveBubbles = new List<HospitalBubbleInstance>(32);
        private static readonly Dictionary<int, float> LastBubbleRealTimeByPawn = new Dictionary<int, float>();

        // Stage ring colors for patient badges
        private static readonly Color StageCriticalColor = new Color(0.95f, 0.26f, 0.26f);
        private static readonly Color StageSurgeryColor = new Color(0.75f, 0.42f, 0.96f);
        private static readonly Color StageWaitingColor = new Color(0.96f, 0.78f, 0.24f);
        private static readonly Color StageRecoveringColor = new Color(0.32f, 0.76f, 0.95f);

        public static bool IsPanoramicActive =>
            HospitalMod.Settings.EnablePanoramicVisuals && QuickVisualsVisible;

        public static void ClearAll()
        {
            ActiveBubbles.Clear();
            LastBubbleRealTimeByPawn.Clear();
        }

        public static void TryEmitBubble(Pawn pawn, HospitalBubbleType type, bool bypassCooldown = false)
        {
            if (pawn == null || pawn.Destroyed || !pawn.Spawned || pawn.Map == null) return;
            if (!IsPanoramicActive || !HospitalMod.Settings.ShowEmotionBubbles) return;

            float now = Time.realtimeSinceStartup;
            float cooldown = Mathf.Max(0f, HospitalMod.Settings.EmotionBubbleCooldownSeconds);
            int pawnId = pawn.thingIDNumber;

            if (!bypassCooldown && cooldown > 0f && LastBubbleRealTimeByPawn.TryGetValue(pawnId, out float lastTime))
            {
                if (now - lastTime < cooldown) return;
            }

            LastBubbleRealTimeByPawn[pawnId] = now;
            if (ActiveBubbles.Count >= MaxActiveBubbles)
            {
                ActiveBubbles.RemoveAt(0);
            }

            ActiveBubbles.Add(new HospitalBubbleInstance
            {
                Pawn = pawn,
                Map = pawn.Map,
                Type = type,
                StartRealTime = now,
                Duration = DefaultBubbleDuration
            });
        }

        public static void TickAmbientPatientBubbles(Map map, HospitalMapComponent hospital)
        {
            if (map == null || hospital == null || !IsPanoramicActive || !HospitalMod.Settings.ShowEmotionBubbles) return;
            if (hospital.Patients == null || hospital.Patients.Count == 0) return;

            foreach (var pair in hospital.Patients)
            {
                Pawn pawn = pair.Key;
                PatientData data = pair.Value;
                if (pawn == null || data == null || data.Dismissed || pawn.Dead || !pawn.Spawned || pawn.Map != map) continue;

                if (!pawn.InBed())
                {
                    int waitTicks = Find.TickManager.TicksGame - data.ArrivedAtTick;
                    if (waitTicks > 2500 && Rand.Chance(0.30f))
                    {
                        TryEmitBubble(pawn, HospitalBubbleType.Waiting);
                    }
                    continue;
                }

                Room room = pawn.GetRoom();
                if (room == null || room.PsychologicallyOutdoors) continue;

                float cleanliness = room.GetStat(RoomStatDefOf.Cleanliness);
                float beauty = room.GetStat(RoomStatDefOf.Beauty);

                if (cleanliness < -0.5f || (data.IsVip && data.LastRoomTier == HospitalRoomTier.Basic))
                {
                    if (Rand.Chance(0.35f))
                    {
                        TryEmitBubble(pawn, HospitalBubbleType.Dirty);
                    }
                }
                else if (beauty >= 1.5f || data.LastRoomTier == HospitalRoomTier.LuxuryVip)
                {
                    if (Rand.Chance(0.22f))
                    {
                        TryEmitBubble(pawn, HospitalBubbleType.Beauty);
                    }
                }
            }
        }

        public static void DrawOnGUI(Map map, HospitalMapComponent hospital, HospitalRoomOverlay roomOverlay)
        {
            if (map == null || hospital == null || Find.CurrentMap != map) return;
            if (Event.current.type != EventType.Repaint) return;
            if (WorldRendererUtility.WorldRendered) return;

            CellRect viewRect = Find.CameraDriver.CurrentViewRect.ExpandedBy(2);

            if (IsPanoramicActive)
            {
                if (HospitalMod.Settings.ShowPatientBadges)
                {
                    DrawPatientBadges(map, hospital, viewRect);
                }
                if (HospitalMod.Settings.ShowStaffBadges)
                {
                    DrawStaffBadges(map, hospital, viewRect);
                }
                if (HospitalMod.Settings.ShowEmotionBubbles && ActiveBubbles.Count > 0)
                {
                    DrawEmotionBubbles(map, viewRect);
                }
            }

            if (HospitalMod.Settings.EnableRoomTiersAndWards && roomOverlay != null)
            {
                if (HospitalMod.Settings.ShowRoomQualityAlerts && (IsPanoramicActive || HospitalRoomOverlay.ShowRoomQualityOverlay))
                {
                    roomOverlay.EnsureFresh();
                    DrawBedQualityAlerts(roomOverlay, viewRect);
                }

                if (HospitalRoomOverlay.ShowRoomQualityOverlay)
                {
                    roomOverlay.EnsureFresh();
                    DrawRoomOverlayLabelsAndHoverCard(map, roomOverlay, viewRect);
                }
            }
        }

        private static void DrawPatientBadges(Map map, HospitalMapComponent hospital, CellRect viewRect)
        {
            if (hospital.Patients == null || hospital.Patients.Count == 0) return;

            float zoomScale = Mathf.Clamp(22f / Mathf.Max(12f, Find.CameraDriver.CellSizePixels), 0.72f, 1.15f);
            float badgeSize = Mathf.Clamp(22f / zoomScale, 18f, 26f);

            foreach (var pair in hospital.Patients)
            {
                Pawn pawn = pair.Key;
                PatientData data = pair.Value;
                if (pawn == null || data == null || data.Dismissed || pawn.Dead || !pawn.Spawned || pawn.Map != map) continue;
                if (!viewRect.Contains(pawn.Position)) continue;

                Texture2D icon = HospitalTextures.GetPatientBadge(data);
                if (icon == null) continue;

                Vector3 worldPos = pawn.DrawPos + new Vector3(0.32f, 0f, 0.58f);
                Vector2 uiPos = Find.Camera.WorldToScreenPoint(worldPos) / Prefs.UIScale;
                uiPos.y = UI.screenHeight - uiPos.y;

                Rect badgeRect = new Rect(uiPos.x - badgeSize * 0.5f, uiPos.y - badgeSize * 0.5f, badgeSize, badgeSize);

                // Circular stage ring around the badge (smooth & non-intrusive)
                Color ringColor = GetPatientStageColor(pawn, data);
                if (ringColor == StageCriticalColor)
                {
                    float pulse = 0.65f + 0.35f * Mathf.Sin(Time.realtimeSinceStartup * 6f);
                    ringColor.a = pulse;
                }
                Rect ringRect = badgeRect.ExpandedBy(3f);
                Color prev = GUI.color;
                GUI.DrawTexture(badgeRect, icon);
                if (HospitalTextures.StageRing != null)
                {
                    GUI.color = ringColor;
                    GUI.DrawTexture(ringRect, HospitalTextures.StageRing);
                }
                GUI.color = Color.white;

                // Charity mini-heart overlay
                if (data.IsCharityPatient && HospitalTextures.PatientCharity != null)
                {
                    float mini = badgeSize * 0.52f;
                    Rect miniRect = new Rect(badgeRect.xMax - mini * 0.7f, badgeRect.yMax - mini * 0.7f, mini, mini);
                    GUI.DrawTexture(miniRect, HospitalTextures.PatientCharity);
                }

                // Hover tooltip explaining the badge icon and stage ring color
                if (Mouse.IsOver(ringRect))
                {
                    TooltipHandler.TipRegion(ringRect, GetPatientBadgeSummary(pawn, data));
                }

                GUI.color = prev;
            }
        }

        public static string GetPatientCaseLabel(PatientData data)
        {
            if (data == null) return "HospitalCase_Wounds".Translate();
            string baseCase;
            switch (data.Type)
            {
                case PatientType.Disease: baseCase = "HospitalCase_Disease".Translate(); break;
                case PatientType.Surgery: baseCase = "HospitalCase_Surgery".Translate(); break;
                case PatientType.Rehab: baseCase = "HospitalCase_Rehab".Translate(); break;
                default: baseCase = "HospitalCase_Wounds".Translate(); break;
            }

            if (data.IsVip)
            {
                baseCase += $" ({"HospitalCase_VipTag".Translate()})";
            }
            else if (data.IsCharityPatient)
            {
                baseCase += $" ({"HospitalCase_CharityTag".Translate()})";
            }
            return baseCase;
        }

        public static string GetPatientStageLabel(Pawn pawn, PatientData data)
        {
            if (pawn == null || data == null) return "HospitalStage_Recovering".Translate();
            float bleed = pawn.health?.hediffSet?.BleedRateTotal ?? 0f;
            if (bleed > 0.35f || (pawn.Downed && !pawn.InBed()))
            {
                return "HospitalStage_Critical".Translate();
            }
            if (data.HasPendingSurgeryBill)
            {
                return "HospitalStage_PreOp".Translate();
            }
            if (!pawn.InBed())
            {
                return "HospitalStage_Waiting".Translate();
            }
            return "HospitalStage_Recovering".Translate();
        }

        public static string GetPatientBadgeSummary(Pawn pawn, PatientData data)
        {
            return "HospitalPatientInspectStatus".Translate(
                GetPatientCaseLabel(data),
                GetPatientStageLabel(pawn, data));
        }

        private static Color GetPatientStageColor(Pawn pawn, PatientData data)
        {
            float bleed = pawn.health?.hediffSet?.BleedRateTotal ?? 0f;
            if (bleed > 0.35f || (pawn.Downed && !pawn.InBed()))
            {
                return StageCriticalColor;
            }
            if (data.HasPendingSurgeryBill)
            {
                return StageSurgeryColor;
            }
            if (!pawn.InBed())
            {
                return StageWaitingColor;
            }
            return StageRecoveringColor;
        }

        private static void DrawStaffBadges(Map map, HospitalMapComponent hospital, CellRect viewRect)
        {
            float badgeSize = 19f;

            // Allied Garrison guards
            if (AlliedDefenseUtility.IsEnabled && hospital.GarrisonGuards != null && HospitalTextures.StaffSecurity != null)
            {
                for (int i = 0; i < hospital.GarrisonGuards.Count; i++)
                {
                    Pawn g = hospital.GarrisonGuards[i];
                    if (g == null || g.Dead || !g.Spawned || g.Map != map || !viewRect.Contains(g.Position)) continue;
                    DrawWorldIcon(g.DrawPos + new Vector3(0.32f, 0f, 0.56f), badgeSize, HospitalTextures.StaffSecurity);
                }
            }

            // Academy Mentors & Residents (Stage 1 staff visibility; Phase 2 expands to full 5-role 24h schedule)
            if (HospitalAcademy.IsEnabled && hospital.Academy != null && HospitalTextures.StaffDoctor != null)
            {
                List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
                for (int i = 0; i < colonists.Count; i++)
                {
                    Pawn c = colonists[i];
                    if (c == null || c.Dead || !viewRect.Contains(c.Position)) continue;
                    AcademyRole role = hospital.Academy.GetRole(c);
                    if (role == AcademyRole.None) continue;
                    Texture2D tex = role == AcademyRole.Mentor ? HospitalTextures.StaffDoctor : HospitalTextures.StaffNurse;
                    if (tex != null)
                    {
                        DrawWorldIcon(c.DrawPos + new Vector3(0.32f, 0f, 0.56f), badgeSize, tex);
                    }
                }
            }
        }

        private static void DrawEmotionBubbles(Map map, CellRect viewRect)
        {
            float now = Time.realtimeSinceStartup;
            for (int i = ActiveBubbles.Count - 1; i >= 0; i--)
            {
                HospitalBubbleInstance b = ActiveBubbles[i];
                float age = now - b.StartRealTime;
                if (age >= b.Duration || b.Pawn == null || b.Pawn.Destroyed || !b.Pawn.Spawned || b.Pawn.Map != map)
                {
                    ActiveBubbles.RemoveAt(i);
                    continue;
                }

                if (!viewRect.Contains(b.Pawn.Position)) continue;

                Texture2D tex = HospitalTextures.GetBubbleTexture(b.Type);
                if (tex == null) continue;

                float t = Mathf.Clamp01(age / b.Duration);
                float alpha = t < 0.15f
                    ? t / 0.15f
                    : (t > 0.70f ? (1f - t) / 0.30f : 1f);
                float lift = Mathf.Lerp(0.75f, 1.45f, t);

                Vector3 worldPos = b.Pawn.DrawPos + new Vector3(-0.18f, 0f, lift);
                Vector2 uiPos = Find.Camera.WorldToScreenPoint(worldPos) / Prefs.UIScale;
                uiPos.y = UI.screenHeight - uiPos.y;

                float size = 28f;
                Rect r = new Rect(uiPos.x - size * 0.5f, uiPos.y - size * 0.5f, size, size);
                Color prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                GUI.DrawTexture(r, tex);
                GUI.color = prev;
            }
        }

        private static void DrawBedQualityAlerts(HospitalRoomOverlay roomOverlay, CellRect viewRect)
        {
            Texture2D alertTex = HospitalTextures.AlertRoomWarning;
            if (alertTex == null) return;

            IReadOnlyList<Building_Bed> beds = roomOverlay.WarningBeds;
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.realtimeSinceStartup * 4.5f);
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, pulse);

            for (int i = 0; i < beds.Count; i++)
            {
                Building_Bed bed = beds[i];
                if (bed == null || !bed.Spawned || !viewRect.Contains(bed.Position)) continue;
                DrawWorldIcon(bed.DrawPos + new Vector3(0.32f, 0f, 0.36f), 20f, alertTex, keepColor: true);
            }

            GUI.color = prev;
        }

        private static void DrawRoomOverlayLabelsAndHoverCard(Map map, HospitalRoomOverlay roomOverlay, CellRect viewRect)
        {
            IReadOnlyList<HospitalRoomSnapshot> rooms = roomOverlay.Rooms;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;

            for (int i = 0; i < rooms.Count; i++)
            {
                HospitalRoomSnapshot snap = rooms[i];
                if (snap == null || !viewRect.Contains(snap.CenterCell)) continue;

                Vector3 worldPos = snap.CenterCell.ToVector3Shifted();
                Vector2 uiPos = Find.Camera.WorldToScreenPoint(worldPos) / Prefs.UIScale;
                uiPos.y = UI.screenHeight - uiPos.y;

                string label = snap.HasWarning
                    ? $"⚠ {RoomTierUtility.GetRoomTierLabel(snap.Evaluation.Tier)}"
                    : RoomTierUtility.GetRoomTierLabel(snap.Evaluation.Tier);
                Vector2 textSize = Text.CalcSize(label);
                Rect bgRect = new Rect(uiPos.x - (textSize.x + 12f) * 0.5f, uiPos.y - 10f, textSize.x + 12f, 20f);

                Widgets.DrawBoxSolid(bgRect, new Color(0.08f, 0.10f, 0.12f, 0.80f));
                Color border = HospitalRoomOverlay.GetSnapshotColor(snap);
                border.a = 0.95f;
                GUI.color = border;
                Widgets.DrawBox(bgRect, 1);
                GUI.color = Color.white;
                Widgets.Label(bgRect, label);
            }

            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;

            // Hover checklist card for the room under the mouse cursor
            IntVec3 mouseCell = UI.MouseCell();
            if (mouseCell.InBounds(map))
            {
                Room hoverRoom = mouseCell.GetRoom(map);
                if (roomOverlay.TryGetSnapshotForRoom(hoverRoom, out HospitalRoomSnapshot hoveredSnap))
                {
                    DrawHoverChecklistCard(hoveredSnap);
                }
            }
        }

        private static void DrawHoverChecklistCard(HospitalRoomSnapshot snap)
        {
            string title = $"{RoomTierUtility.GetBedClassLabel(snap.HighestBedClass)} — {RoomTierUtility.GetRoomTierLabel(snap.Evaluation.Tier)}";
            string checklist = RoomTierUtility.BuildChecklistSummary(snap.Evaluation, snap.HighestBedClass);
            string body = $"{title}\n{checklist}";

            Text.Font = GameFont.Tiny;
            float width = 290f;
            float height = Text.CalcHeight(body, width - 16f) + 16f;
            Vector2 mouse = Event.current.mousePosition;
            float x = Mathf.Clamp(mouse.x + 18f, 8f, UI.screenWidth - width - 8f);
            float y = Mathf.Clamp(mouse.y + 18f, 8f, UI.screenHeight - height - 8f);

            Rect card = new Rect(x, y, width, height);
            Widgets.DrawBoxSolid(card, new Color(0.09f, 0.11f, 0.14f, 0.94f));
            GUI.color = HospitalRoomOverlay.GetSnapshotColor(snap);
            Widgets.DrawBox(card, 1);
            GUI.color = Color.white;
            Widgets.Label(card.ContractedBy(8f), body);
            Text.Font = GameFont.Small;
        }

        private static void DrawWorldIcon(Vector3 worldPos, float size, Texture2D tex, bool keepColor = false)
        {
            Vector2 uiPos = Find.Camera.WorldToScreenPoint(worldPos) / Prefs.UIScale;
            uiPos.y = UI.screenHeight - uiPos.y;
            Rect r = new Rect(uiPos.x - size * 0.5f, uiPos.y - size * 0.5f, size, size);
            if (!keepColor)
            {
                Color prev = GUI.color;
                GUI.color = Color.white;
                GUI.DrawTexture(r, tex);
                GUI.color = prev;
            }
            else
            {
                GUI.DrawTexture(r, tex);
            }
        }
    }

    /// <summary>
    /// Shows the patient's case type, VIP/Charity tag, and current care stage in the bottom-left
    /// inspect pane when clicking a patient, so players always know what badge icons and ring colors mean.
    /// </summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetInspectString))]
    public static class Pawn_HospitalInspectString_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn __instance, ref string __result)
        {
            if (__instance == null || __instance.Dead || !__instance.Spawned) return;
            if (!__instance.IsPatient(out HospitalMapComponent hospital)) return;
            if (!hospital.GetPatientData(__instance, out PatientData data) || data == null || data.Dismissed) return;

            string line = HospitalVisualOverlay.GetPatientBadgeSummary(__instance, data);
            if (string.IsNullOrEmpty(line)) return;

            if (string.IsNullOrEmpty(__result))
            {
                __result = line;
            }
            else
            {
                __result = __result + "\n" + line;
            }
        }
    }
}
