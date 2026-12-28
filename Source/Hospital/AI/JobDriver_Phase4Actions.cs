using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Hospital
{
    /// <summary>
    /// Patient, companion, or colonist walks to a Sauna Heater and pours water over the hot stones
    /// to generate steam and heat.
    /// </summary>
    public class JobDriver_PourSaunaWater : JobDriver
    {
        private Building_HospitalSaunaHeater Heater => TargetA.Thing as Building_HospitalSaunaHeater;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Wait(110).FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch).WithProgressBarToilDelay(TargetIndex.A);
            yield return new Toil
            {
                initAction = () =>
                {
                    Heater?.PourWater(pawn);
                },
                defaultCompleteMode = ToilCompleteMode.Instant
            };
        }
    }

    /// <summary>
    /// Colonist physically walks up to the Sanitary Inspector, holds a brief conversation/tour,
    /// and then applies the Guided Tour bonus.
    /// </summary>
    public class JobDriver_InspectorGuidedTour : JobDriver
    {
        private Pawn Inspector => TargetA.Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return Inspector != null && !Inspector.Dead;
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Inspector == null || Inspector.Dead);

            // 1. Walk up to the inspector
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            // 2. Greet & initiate the curated guided tour (reroutes inspector away from restricted/dirty rooms)
            yield return new Toil
            {
                initAction = () =>
                {
                    HospitalMapComponent hospital = Map?.GetComponent<HospitalMapComponent>();
                    if (hospital != null)
                    {
                        HospitalInspectorUtility.BeginGuidedTour(pawn, Map, hospital);
                    }
                },
                defaultCompleteMode = ToilCompleteMode.Instant
            };

            // 3. Escort the inspector side-by-side through every stop until the inspection finishes and they leave
            Toil escort = new Toil();
            escort.defaultCompleteMode = ToilCompleteMode.Never;
            escort.tickAction = () =>
            {
                HospitalMapComponent hospital = Map?.GetComponent<HospitalMapComponent>();
                HospitalInspectionSession s = hospital?.ActiveInspection;
                if (s == null || !s.IsActive || s.Phase == InspectionPhase.Leaving || s.TourGuide != pawn || Inspector == null || !Inspector.Spawned)
                {
                    ReadyForNextToil();
                    return;
                }

                if (pawn.IsHashIntervalTick(25))
                {
                    float dist = pawn.Position.DistanceTo(Inspector.Position);
                    if (dist > 2.5f)
                    {
                        if (pawn.pather != null && (!pawn.pather.Moving || pawn.pather.Destination.Cell.DistanceTo(Inspector.Position) > 3f))
                        {
                            pawn.pather.StartPath(Inspector.Position, PathEndMode.Touch);
                        }
                    }
                    else
                    {
                        pawn.rotationTracker?.FaceTarget(Inspector);
                    }
                }
            };
            escort.AddFinishAction(() =>
            {
                HospitalInspectionSession s = Map?.GetComponent<HospitalMapComponent>()?.ActiveInspection;
                if (s != null && s.TourGuide == pawn)
                {
                    s.TourGuide = null;
                }
            });
            yield return escort;
        }
    }

    /// <summary>
    /// Colonist physically walks up to the Sanitary Inspector to discreetly offer a silver bribe.
    /// </summary>
    public class JobDriver_InspectorBribe : JobDriver
    {
        private Pawn Inspector => TargetA.Pawn;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return Inspector != null && !Inspector.Dead;
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => Inspector == null || Inspector.Dead);

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil negotiate = Toils_General.WaitWith(TargetIndex.A, 120, useProgressBar: true);
            negotiate.FailOn(() => Inspector == null || Inspector.Dead || !pawn.Position.InHorDistOf(Inspector.Position, 5f));
            negotiate.tickAction = () =>
            {
                if (Inspector != null && Inspector.Spawned)
                {
                    pawn.rotationTracker.FaceTarget(Inspector);
                    Inspector.rotationTracker.FaceTarget(pawn);
                    Inspector.pather?.StopDead();
                }
            };
            yield return negotiate;

            yield return new Toil
            {
                initAction = () =>
                {
                    HospitalMapComponent hospital = Map?.GetComponent<HospitalMapComponent>();
                    if (hospital != null)
                    {
                        HospitalInspectorUtility.AttemptBribe(pawn, Map, hospital);
                    }
                },
                defaultCompleteMode = ToilCompleteMode.Instant
            };
        }
    }
}
