using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Hospital.Utilities;

public class SurgeryUtility
{
        // True for surgery recipes the mod is willing to assign as a random "needs an operation" event.
        // Mirrors the per-pawn filtering in AddRandomSurgeryBill, minus the runtime checks, so the
        // blacklist picker dialog shows exactly the recipes that could otherwise show up.
        public static bool IsBlacklistableSurgery(RecipeDef recipe)
        {
                return recipe.IsSurgery
                       && !recipe.isViolation
                       && !recipe.defName.ToLower().Contains("abasia")
                       && !recipe.defName.ToLower().Contains("coma")
                       && !recipe.defName.ToLower().Contains("remove")
                       && !recipe.defName.ToLower().Contains("anesthetize")
                       && !recipe.defName.ToLower().Contains("blood")
                       && !recipe.defName.ToLower().Contains("admin")
                       && !recipe.defName.ToLower().Contains("rib")
                       && !recipe.defName.ToLower().Contains("harvest")
                       && !recipe.defName.ToUpper().Contains("VREA") // androids expanded
                       && !recipe.defName.ToUpper().Contains("GR"); // weird genetics expanded surgeries
        }

        // All surgeries applicable to humanlike patients that may be randomly assigned.
        public static IEnumerable<RecipeDef> CandidateSurgeries()
        {
                return ThingDefOf.Human.AllRecipes.Where(IsBlacklistableSurgery).Distinct();
        }

        /// <summary>
        /// Checks whether the map currently has enough accessible, non-forbidden ingredients to perform
        /// <paramref name="recipe"/>, optionally subtracting fixed ingredients already committed to other
        /// active surgery patients in the same hospital.
        /// </summary>
        public static bool HasRequiredIngredientsForSurgery(Map map, RecipeDef recipe, HospitalMapComponent hospital, Pawn excludePawn = null, bool subtractCommittedByOtherPatients = true)
        {
                if (map == null || recipe == null) return false;
                if (recipe.ingredients == null || recipe.ingredients.Count == 0) return true;

                Dictionary<ThingDef, int> committedFixed = null;
                if (subtractCommittedByOtherPatients && hospital?.Patients != null)
                {
                        committedFixed = CollectCommittedFixedIngredients(hospital, excludePawn);
                }

                for (int i = 0; i < recipe.ingredients.Count; i++)
                {
                        IngredientCount ing = recipe.ingredients[i];
                        if (ing == null) continue;

                        int needed = Mathf.Max(1, Mathf.CeilToInt(ing.GetBaseCount()));

                        if (ing.IsFixedIngredient)
                        {
                                ThingDef fixedDef = ing.FixedIngredient;
                                if (fixedDef == null) return false;

                                int available = CountAvailableThingDef(map, fixedDef);
                                if (committedFixed != null && committedFixed.TryGetValue(fixedDef, out int committed))
                                {
                                        available -= committed;
                                }
                                if (available < needed)
                                {
                                        return false;
                                }
                        }
                        else if (ing.filter != null)
                        {
                                int available = 0;
                                foreach (ThingDef allowedDef in ing.filter.AllowedThingDefs)
                                {
                                        if (allowedDef == null) continue;
                                        int defAvail = CountAvailableThingDef(map, allowedDef);
                                        if (committedFixed != null && committedFixed.TryGetValue(allowedDef, out int committed))
                                        {
                                                defAvail = Mathf.Max(0, defAvail - committed);
                                        }
                                        available += defAvail;
                                        if (available >= needed)
                                        {
                                                break;
                                        }
                                }
                                if (available < needed)
                                {
                                        return false;
                                }
                        }
                }

                return true;
        }

        /// <summary>
        /// Returns true if any pending medical bill on <paramref name="pawn"/> is currently missing
        /// required ingredients/organs on the patient's map.
        /// </summary>
        public static bool IsMissingIngredientsForPendingSurgery(Pawn pawn, HospitalMapComponent hospital)
        {
                if (pawn == null || pawn.Map == null || pawn.health?.surgeryBills == null) return false;
                List<Bill> bills = pawn.health.surgeryBills.Bills;
                if (bills == null || bills.Count == 0) return false;

                for (int i = 0; i < bills.Count; i++)
                {
                        if (bills[i] is Bill_Medical medBill && medBill.recipe != null)
                        {
                                if (!HasRequiredIngredientsForSurgery(pawn.Map, medBill.recipe, hospital, excludePawn: pawn, subtractCommittedByOtherPatients: false))
                                {
                                        return true;
                                }
                        }
                }
                return false;
        }

        private static int CountAvailableThingDef(Map map, ThingDef def)
        {
                List<Thing> things = map.listerThings.ThingsOfDef(def);
                if (things == null || things.Count == 0) return 0;

                int total = 0;
                for (int i = 0; i < things.Count; i++)
                {
                        Thing t = things[i];
                        if (t == null || t.Destroyed || !t.Spawned || t.IsBurning()) continue;
                        if (t.IsForbidden(Faction.OfPlayer)) continue;
                        if (t.Position.Fogged(map)) continue;
                        total += t.stackCount;
                }
                return total;
        }

        private static Dictionary<ThingDef, int> CollectCommittedFixedIngredients(HospitalMapComponent hospital, Pawn excludePawn)
        {
                Dictionary<ThingDef, int> committed = null;
                foreach (var pair in hospital.Patients)
                {
                        Pawn other = pair.Key;
                        PatientData otherData = pair.Value;
                        if (other == null || other == excludePawn || other.Destroyed || other.Dead) continue;
                        if (otherData == null || otherData.Dismissed || !otherData.HasPendingSurgeryBill) continue;
                        List<Bill> bills = other.health?.surgeryBills?.Bills;
                        if (bills == null) continue;

                        for (int b = 0; b < bills.Count; b++)
                        {
                                if (bills[b] is not Bill_Medical medBill || medBill.recipe?.ingredients == null) continue;
                                List<IngredientCount> ings = medBill.recipe.ingredients;
                                for (int k = 0; k < ings.Count; k++)
                                {
                                        IngredientCount ing = ings[k];
                                        if (ing == null || !ing.IsFixedIngredient || ing.FixedIngredient == null) continue;
                                        committed ??= new Dictionary<ThingDef, int>();
                                        int needed = Mathf.Max(1, Mathf.CeilToInt(ing.GetBaseCount()));
                                        if (committed.TryGetValue(ing.FixedIngredient, out int existing))
                                        {
                                                committed[ing.FixedIngredient] = existing + needed;
                                        }
                                        else
                                        {
                                                committed[ing.FixedIngredient] = needed;
                                        }
                                }
                        }
                }
                return committed;
        }

        public static bool AddRandomSurgeryBill(Pawn pawn, PatientData patientData, HospitalMapComponent hospital)
        {
	        List<RecipeDef> list = new List<RecipeDef>();
	        bool requireExecutable = HospitalMod.Settings.OnlyAcceptExecutableSurgeries;
	        //Log.Message($"pawn.def.AllRecipes " + pawn.def.AllRecipes.Count);
	        foreach (RecipeDef recipe in pawn.def.AllRecipes)
	        {
		        if (recipe.AvailableNow 
		            && hospital.IsSurgeryRecipeAllowed(recipe)
		            && !recipe.isViolation
		            //&& recipe.Worker.GetPartsToApplyOn(pawn, recipe).Any()
		            && !recipe.defName.ToLower().Contains("abasia")
		            && !recipe.defName.ToLower().Contains("coma")
		            && !recipe.defName.ToLower().Contains("remove")
		            && !recipe.defName.ToLower().Contains("anesthetize")
		            && !recipe.defName.ToLower().Contains("blood")
		            && !recipe.defName.ToLower().Contains("admin")
		            && !recipe.defName.ToLower().Contains("rib")
		            && !recipe.defName.ToLower().Contains("harvest")
		            && !recipe.defName.ToUpper().Contains("VREA") // androids expanded
		            && !recipe.defName.ToUpper().Contains("GR") // weird genetics expanded surgeries
					)
		        {
			        if (!(from p in pawn.MapHeld.mapPawns.PawnsInFaction(Faction.OfPlayer)
				            where p.IsFreeColonist || p.IsColonyMechPlayerControlled
				            select p).Any((Pawn col) => recipe.PawnSatisfiesSkillRequirements(col)))
			        {
				        continue;
			        }
			        if (requireExecutable)
			        {
				        if (HasRequiredIngredientsForSurgery(pawn.MapHeld, recipe, hospital, excludePawn: pawn)
				            && !recipe.PotentiallyMissingIngredients(null, pawn.MapHeld).Any())
				        {
					        list.Add(recipe);
				        }
			        }
			        else
			        {
				        list.Add(recipe);
			        }
		        }
	        }

	        if (list.Count == 0) {
		        if (HospitalMod.Settings.EnableDebugLogging)
		        {
			        Log.Message($"[Hospital] AddRandomSurgeryBill: no eligible surgery found (OnlyAcceptExecutableSurgeries={requireExecutable}). Falling back to wounds.");
		        }
		        return true; // in case someone blacklisted all possible surgery recipes or lacks ingredients
			}

	        RecipeDef selectedRecipe = list.RandomElement();
	        //Log.Message($"recipe selected:" + selectedRecipe.defName);
	        
	        BodyPartRecord part = null;
	        if (selectedRecipe.appliedOnFixedBodyParts != null && selectedRecipe.appliedOnFixedBodyParts.Count > 0)
	        {
		        BodyPartDef bpd = selectedRecipe.appliedOnFixedBodyParts.RandomElement();
		        foreach (BodyPartRecord notMissingPart in pawn.health.hediffSet.GetNotMissingParts())
		        {
			        if (notMissingPart.def.Equals(bpd))
			        {
				        part = notMissingPart;
				        //Log.Message($"part selected1:" + part.def.defName);
			        }
		        }
	        }
	        if (part == null && selectedRecipe.Worker.GetPartsToApplyOn(pawn, selectedRecipe).Any())
	        {
		        part = selectedRecipe.Worker.GetPartsToApplyOn(pawn, selectedRecipe).RandomElement();
		        //Log.Message($"part selected2:" + part.def.defName);
	        }
	        if (selectedRecipe.removesHediff != null)
	        {
		        // some hardcoded parts from disease overhauled
		        if (selectedRecipe.removesHediff.defName.ToLower().Equals("appendicitis"))
		        {
			        part = pawn.health.hediffSet.GetNotMissingParts()
				        .Where(record => record.def.label.ToLower().Equals("torso")).FirstOrFallback(null);
		        }
		        if (selectedRecipe.removesHediff.defName.ToLower().Equals("toothache"))
		        {
			        part = pawn.health.hediffSet.GetNotMissingParts()
				        .Where(record => record.def.label.ToLower().Equals("jaw")).FirstOrFallback(null);
		        }		        
	        }
	        if (selectedRecipe.defName.ToLower().Contains("kidney"))
	        {
		        part = pawn.health.hediffSet.GetNotMissingParts()
			        .Where(record => record.def.label.ToLower().Equals("kidney")).FirstOrFallback(null);		        
	        }
	        if (selectedRecipe.defName.ToLower().Contains("deaf"))
	        {
		        part = pawn.health.hediffSet.GetNotMissingParts()
			        .Where(record => record.def.label.ToLower().Equals("kidney")).FirstOrFallback(null);		        
	        }
	        if (selectedRecipe.defName.ToLower().Contains("glaucoma") || selectedRecipe.defName.ToLower().Contains("strabismus"))
	        {
		        part = pawn.health.hediffSet.GetNotMissingParts()
			        .Where(record => record.def.label.ToLower().Equals("eye")).FirstOrFallback(null);		        
	        }	     
	        if (selectedRecipe.defName.ToLower().Contains("arrhythmia") || selectedRecipe.defName.ToLower().Contains("heart"))
	        {
		        part = pawn.health.hediffSet.GetNotMissingParts()
			        .Where(record => record.def.label.ToLower().Equals("heart")).FirstOrFallback(null);		        
	        }
	        if (selectedRecipe.defName.ToLower().Contains("spinal") || selectedRecipe.defName.ToLower().Contains("hernia"))
	        {
		        part = pawn.health.hediffSet.GetNotMissingParts()
			        .Where(record => record.def.label.ToLower().Equals("spine")).FirstOrFallback(null);		        
	        }	
	        if (selectedRecipe.defName.ToLower().Contains("gastritis"))
	        {
		        part = pawn.health.hediffSet.GetNotMissingParts()
			        .Where(record => record.def.label.ToLower().Equals("stomach")).FirstOrFallback(null);		        
	        }
	        if (part == null)
	        {
		        IEnumerable<BodyPartRecord> source = from x in pawn.health.hediffSet.GetNotMissingParts()
			        where pawn.health.hediffSet.GetPartHealth(x) >= 2f && x.def.canScarify
			        select x;
		        if (!source.Any())
		        {
			        Log.Message($"tried to find part but could not find one");
			        return true;
		        }
		        part = source.RandomElement();
		        //Log.Message($"part selected3:" + part.def.defName);
	        }
	        //Log.Message($"part selected:" + part.Label);
	        if (selectedRecipe.removesHediff != null)
	        {
		        /*
		         * if the operation removes a hediff, we need to add it first...
		         */
		        //Log.Message($"removesHediff selected:" + selectedRecipe.removesHediff.label);
		        Hediff hediff = HediffMaker.MakeHediff(selectedRecipe.removesHediff, pawn);
		        hediff.Part = part;
		        pawn.health.AddHediff(hediff, part);
		        patientData.Diagnosis = selectedRecipe.removesHediff.label;
	        }
	        else if (selectedRecipe.workerClass != null &&
	                 (typeof(Recipe_InstallArtificialBodyPart).IsAssignableFrom(selectedRecipe.workerClass) ||
	                  typeof(Recipe_InstallNaturalBodyPart).IsAssignableFrom(selectedRecipe.workerClass)))
	        {
		        /*
				* if we are installing an artificial body part, it is more fun to amputate the body part first
				*/
		        if (!part.def.canSuggestAmputation)
		        {
			        // For organs (can't be amputated), damage them significantly so patient doesn't heal before surgery
			        float partHealth = pawn.health.hediffSet.GetPartHealth(part);
			        float desiredDamage = partHealth * 0.5f; // 50% damage to ensure they need the transplant

			        DamageDef damageType = HealthUtility.RandomPermanentInjuryDamageType(
				        part.def.frostbiteVulnerability > 0f && pawn.RaceProps.ToolUser);
			        HediffDef hediffDefFromDamage = HealthUtility.GetHediffDefFromDamage(damageType, pawn, part);

			        Hediff hediff = HediffMaker.MakeHediff(hediffDefFromDamage, pawn, part);
			        hediff.Severity = desiredDamage;
			        pawn.health.AddHediff(hediff, part);
		        }
		        else
		        {
			        Hediff_MissingPart hediffMissingPart =
				        (Hediff_MissingPart)HediffMaker.MakeHediff(HediffDefOf.MissingBodyPart, pawn);
			        hediffMissingPart.lastInjury = HealthUtility.GetHediffDefFromDamage(
				        HealthUtility.RandomPermanentInjuryDamageType(part.def.frostbiteVulnerability > 0f &&
				                                                      pawn.RaceProps.ToolUser), pawn, part);
			        hediffMissingPart.Part = part;
			        hediffMissingPart.IsFresh = false;
			        pawn.health.AddHediff(hediffMissingPart, part);			        
		        }


		        patientData.Diagnosis =
			        TranslatorFormattedStringExtensions.Translate("DiagnosisArtificialBodyPart", selectedRecipe.addsHediff != null ? selectedRecipe.addsHediff.label: part.Label);
	        }
	        else
	        {
		        /*
		         * all other surgeries
		         */
		        patientData.Diagnosis =
			        TranslatorFormattedStringExtensions.Translate("DiagnosisSurgeryOnPart", part.Label);
	        }

	        // Pass an empty ingredient list rather than null: vanilla accepts null, but other mods'
	        // CreateSurgeryBill patches (e.g. Multi-Doctor Surgery) iterate it and throw.
	        HealthCardUtility.CreateSurgeryBill(pawn, selectedRecipe, part, new List<Thing>(), false);
	        patientData.Cure = selectedRecipe.Worker.GetLabelWhenUsedOn(pawn, part);
	        patientData.CureRecipe = selectedRecipe;

	        if (pawn.health.surgeryBills.Count == 0)
	        {
		        Log.Message($"something went wrong creating surgery bill - recipe:" + selectedRecipe.label + " part:" + part.Label);
		        return true;
	        }

	        // Mark that this patient has a pending surgery that needs billing
	        patientData.HasPendingSurgeryBill = true;

	        return false;
        }
}