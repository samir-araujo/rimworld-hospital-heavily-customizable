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
        Charity = 5,
        Sanctuary = 6,
        Funeral = 7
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
        private static readonly Color StageCheckInColor = new Color(0.22f, 0.85f, 0.92f);
        private static readonly Color StageCriticalColor = new Color(0.95f, 0.26f, 0.26f);
        private static readonly Color StageSurgeryColor = new Color(0.75f, 0.42f, 0.96f);
        private static readonly Color StageWaitingColor = new Color(0.96f, 0.78f, 0.24f);
        private static readonly Color StageRecoveringColor = new Color(0.28f, 0.84f, 0.48f);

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
                DrawInspectorBadge(hospital, viewRect);
                if (HospitalMod.Settings.ShowEmotionBubbles && ActiveBubbles.Count > 0)
                {
                    DrawEmotionBubbles(map, viewRect);
                }
            }

            DrawVendingMachineStatusIcons(map, viewRect);
            DrawRestrictedDoorIcons(map, hospital, viewRect);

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
                if (ringColor == StageCriticalColor || ringColor == StageCheckInColor)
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

            if (data.IsRoyal)
            {
                baseCase += $" ({"HospitalCase_RoyalTag".Translate()})";
            }
            else if (data.IsVip)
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
            if (data.Stage == PatientStage.Restrained || data.RestraintState == RestraintState.RestrainedAgitated || data.RestraintState == RestraintState.Sedated)
            {
                return "HospitalStage_Restrained".Translate();
            }
            if (HospitalMod.Settings.EnableClinicalStagingAndReception && !data.CheckedInAtReception)
            {
                return "HospitalStage_CheckIn".Translate();
            }
            float bleed = pawn.health?.hediffSet?.BleedRateTotal ?? 0f;
            if (bleed > 0.35f || (pawn.Downed && !pawn.InBed()) || data.Stage == PatientStage.CriticalIcu)
            {
                return "HospitalStage_Critical".Translate();
            }
            if (data.HasPendingSurgeryBill || data.Stage == PatientStage.Surgery)
            {
                return "HospitalStage_PreOp".Translate();
            }
            if (!pawn.InBed() || data.Stage == PatientStage.WaitingRoom)
            {
                return "HospitalStage_Waiting".Translate();
            }
            return "HospitalStage_Recovering".Translate();
        }

        public static string GetPatientBadgeSummary(Pawn pawn, PatientData data)
        {
            string stageText = GetPatientStageLabel(pawn, data);
            string baseLine = "HospitalPatientInspectStatus".Translate(
                GetPatientCaseLabel(data),
                stageText);

            if (HospitalMod.Settings.EnableClinicalStagingAndReception && data != null)
            {
                string flow = BuildClinicalFlowTrack(pawn, data);
                if (!string.IsNullOrEmpty(flow))
                {
                    baseLine += "\n" + flow;
                }
            }
            return baseLine;
        }

        private static string BuildClinicalFlowTrack(Pawn pawn, PatientData data)
        {
            string sCheckIn = "HospitalFlow_CheckIn".Translate();
            string sWait = "HospitalFlow_Waiting".Translate();
            string sTreat = data.Type == PatientType.Surgery
                ? "HospitalFlow_Surgery".Translate().ToString()
                : "HospitalFlow_Icu".Translate().ToString();
            string sRec = "HospitalFlow_Recovery".Translate();

            int activeIdx;
            if (!data.CheckedInAtReception) activeIdx = 0;
            else if (data.Stage == PatientStage.CriticalIcu || data.Stage == PatientStage.Surgery) activeIdx = 2;
            else if (!pawn.InBed() || data.Stage == PatientStage.WaitingRoom) activeIdx = 1;
            else activeIdx = 3;

            string[] steps = { sCheckIn, sWait, sTreat, sRec };
            for (int i = 0; i < steps.Length; i++)
            {
                if (i == activeIdx) steps[i] = $"[{steps[i]}]";
            }
            return "HospitalFlowPrefix".Translate(string.Join(" → ", steps));
        }

        private static Color GetPatientStageColor(Pawn pawn, PatientData data)
        {
            if (HospitalMod.Settings.EnableClinicalStagingAndReception && data != null && !data.CheckedInAtReception)
            {
                return StageCheckInColor;
            }
            float bleed = pawn.health?.hediffSet?.BleedRateTotal ?? 0f;
            if (bleed > 0.35f || (pawn.Downed && !pawn.InBed()) || (data != null && data.Stage == PatientStage.CriticalIcu))
            {
                return StageCriticalColor;
            }
            if ((data != null && data.HasPendingSurgeryBill) || (data != null && data.Stage == PatientStage.Surgery))
            {
                return StageSurgeryColor;
            }
            if (!pawn.InBed() || (data != null && data.Stage == PatientStage.WaitingRoom))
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

            // Phase 2: 24h Hospital Staff Schedule active role badges (hidden off-shift)
            List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn c = colonists[i];
                if (c == null || c.Dead || !viewRect.Contains(c.Position)) continue;

                Texture2D tex = null;
                if (HospitalStaffSchedule.IsEnabled && hospital.StaffSchedule != null)
                {
                    HospitalStaffRole activeRole = hospital.StaffSchedule.GetCurrentRole(c, map);
                    tex = GetStaffRoleTexture(activeRole);
                }

                // Fallback to Academy badges if colonist has no active 24h staff role right now
                if (tex == null && HospitalAcademy.IsEnabled && hospital.Academy != null)
                {
                    AcademyRole role = hospital.Academy.GetRole(c);
                    if (role == AcademyRole.Mentor) tex = HospitalTextures.StaffDoctor;
                    else if (role == AcademyRole.Resident) tex = HospitalTextures.StaffNurse;
                }

                if (tex != null)
                {
                    DrawWorldIcon(c.DrawPos + new Vector3(0.32f, 0f, 0.56f), badgeSize, tex);
                }
            }
        }

        private static Texture2D GetStaffRoleTexture(HospitalStaffRole role)
        {
            switch (role)
            {
                case HospitalStaffRole.Doctor: return HospitalTextures.StaffDoctor;
                case HospitalStaffRole.Nurse: return HospitalTextures.StaffNurse;
                case HospitalStaffRole.Receptionist: return HospitalTextures.StaffReceptionist;
                case HospitalStaffRole.Janitor: return HospitalTextures.StaffJanitor;
                case HospitalStaffRole.Security: return HospitalTextures.StaffSecurity;
                default: return null;
            }
        }

        private static ThingDef _vendingDef;

        private static void DrawInspectorBadge(HospitalMapComponent hospital, CellRect viewRect)
        {
            HospitalInspectionSession session = hospital?.ActiveInspection;
            if (session == null || !session.IsActive) return;
            Pawn inspector = session.Inspector;
            if (inspector == null || !inspector.Spawned || !viewRect.Contains(inspector.Position)) return;

            Texture2D tex = session.IsSuspicious ? HospitalTextures.InspectorSuspicious : HospitalTextures.StaffInspector;
            if (tex == null) return;

            Vector3 worldPos = inspector.DrawPos + new Vector3(0f, 0f, 0.85f);
            Vector2 uiPos = Find.Camera.WorldToScreenPoint(worldPos) / Prefs.UIScale;
            uiPos.y = UI.screenHeight - uiPos.y;
            float size = session.IsSuspicious ? 28f : 22f;
            Rect r = new Rect(uiPos.x - size * 0.5f, uiPos.y - size * 0.5f, size, size);
            Color prev = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(r, tex);
            GUI.color = prev;

            if (Mouse.IsOver(r))
            {
                string tip = "HospitalInspectorBadgeTip".Translate(
                    inspector.LabelShortCap,
                    Mathf.RoundToInt(session.Suspicion * 100f),
                    session.RoomsInspected);
                TooltipHandler.TipRegion(r, tip);
            }
        }

        private static void DrawRestrictedDoorIcons(Map map, HospitalMapComponent hospital, CellRect viewRect)
        {
            if (map == null || hospital?.RestrictedDoorIds == null || hospital.RestrictedDoorIds.Count == 0) return;
            Texture2D tex = HospitalTextures.RestrictedAccess;
            if (tex == null) return;

            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building b = buildings[i];
                if (b == null || !b.Spawned || !(b is Building_Door)) continue;
                if (!hospital.RestrictedDoorIds.Contains(b.thingIDNumber)) continue;
                if (!viewRect.Contains(b.Position)) continue;

                DrawWorldIcon(b.DrawPos + new Vector3(0f, 0f, 0.25f), 20f, tex, keepColor: true);
            }
        }

        private static void DrawVendingMachineStatusIcons(Map map, CellRect viewRect)
        {
            _vendingDef ??= DefDatabase<ThingDef>.GetNamedSilentFail("Hospital_VendingMachine");
            if (_vendingDef == null) return;

            List<Building> machines = map.listerBuildings.AllBuildingsColonistOfDef(_vendingDef);
            if (machines == null || machines.Count == 0) return;

            for (int i = 0; i < machines.Count; i++)
            {
                if (!(machines[i] is Building_HospitalVendingMachine vm) || !vm.Spawned) continue;
                if (!viewRect.Contains(vm.Position)) continue;

                bool empty = vm.IsEmpty;
                bool cashFull = vm.IsCashboxFull;
                if (!empty && !cashFull) continue;

                Texture2D icon = (empty && cashFull)
                    ? HospitalTextures.VendingEmptyAndCashFull
                    : (empty ? HospitalTextures.VendingEmpty : HospitalTextures.VendingCashFull);
                if (icon != null)
                {
                    DrawWorldIcon(vm.DrawPos + new Vector3(0.28f, 0f, 0.42f), 22f, icon);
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

                string line1;
                string line2;
                if (snap.ModularRoomType != ModularHospitalRoomType.None)
                {
                    line1 = HospitalAlignmentExclusives.GetModularRoomLabel(snap.ModularRoomType);
                    line2 = "HospitalModularRoomQuality".Translate(Mathf.RoundToInt(snap.ModularQualityScore));
                }
                else if (snap.SanctuaryKind != SanctuaryRoomKind.None)
                {
                    line1 = snap.SanctuaryKind == SanctuaryRoomKind.IdeologicalShrine
                        ? "HospitalSanctuaryOverlayShrine".Translate()
                        : "HospitalSanctuaryOverlayChapel".Translate();
                    line2 = !string.IsNullOrEmpty(snap.SanctuaryIdeoName)
                        ? snap.SanctuaryIdeoName
                        : "HospitalSanctuaryOverlayUniversal".Translate().ToString();
                }
                else if (snap.IsFuneralRoom)
                {
                    line1 = "HospitalFuneralOverlayRoom".Translate();
                    line2 = "HospitalFuneralOverlayReady".Translate();
                }
                else
                {
                    string wardText = snap.HasSurgeryBed
                        ? "HospitalRoomSurgeryTag".Translate().ToString()
                        : RoomTierUtility.GetWardTypeLabel(snap.PrimaryWardType);
                    string classText = RoomTierUtility.GetBedClassLabel(snap.HighestBedClass);
                    line1 = $"{wardText} • {classText}";
                    line2 = snap.HasWarning
                        ? $"⚠ {RoomTierUtility.GetRoomTierLabel(snap.Evaluation.Tier)}"
                        : RoomTierUtility.GetRoomTierLabel(snap.Evaluation.Tier);
                }

                string label = $"{line1}\n{line2}";
                float w1 = Text.CalcSize(line1).x;
                float w2 = Text.CalcSize(line2).x;
                float boxW = Mathf.Max(w1, w2) + 14f;
                float boxH = 34f;
                Rect bgRect = new Rect(uiPos.x - boxW * 0.5f, uiPos.y - boxH * 0.5f, boxW, boxH);

                Widgets.DrawBoxSolid(bgRect, new Color(0.08f, 0.10f, 0.12f, 0.84f));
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
            string body;
            if (snap.ModularRoomType != ModularHospitalRoomType.None)
            {
                string title = $"{HospitalAlignmentExclusives.GetModularRoomLabel(snap.ModularRoomType)} — {"HospitalModularRoomQuality".Translate(Mathf.RoundToInt(snap.ModularQualityScore))}";
                string details = "HospitalModularRoomElementsLine".Translate(snap.ModularElementsCount);
                body = $"{title}\n{details}";
            }
            else
            {
                string title = $"{RoomTierUtility.GetBedClassLabel(snap.HighestBedClass)} — {RoomTierUtility.GetRoomTierLabel(snap.Evaluation.Tier)}";
                string checklist = RoomTierUtility.BuildChecklistSummary(snap.Evaluation, snap.HighestBedClass);
                body = $"{title}\n{checklist}";
            }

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
            if (!__instance.IsPatient(out HospitalMapComponent hospital))
            {
                if (HospitalInspectorUtility.IsInspector(__instance, out HospitalMapComponent inspHosp)
                    && inspHosp.ActiveInspection != null && inspHosp.ActiveInspection.IsActive)
                {
                    string inspLine = "HospitalInspectorInspectString".Translate(
                        Mathf.RoundToInt(inspHosp.ActiveInspection.Suspicion * 100f),
                        inspHosp.ActiveInspection.RoomsInspected);
                    __result = string.IsNullOrEmpty(__result) ? inspLine : __result + "\n" + inspLine;
                }
                return;
            }
            if (!hospital.GetPatientData(__instance, out PatientData data) || data == null || data.Dismissed) return;

            string line = HospitalVisualOverlay.GetPatientBadgeSummary(__instance, data);
            if (data.IsConditioned)
            {
                line += "\n" + "HospitalPatientConditionedTag".Translate();
            }
            else if (data.ConditioningProgress > 0.01f)
            {
                line += "\n" + "HospitalPatientConditioningProgress".Translate(Mathf.RoundToInt(data.ConditioningProgress * 100f));
            }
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
