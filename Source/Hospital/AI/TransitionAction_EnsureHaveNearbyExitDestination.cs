using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace Hospital
{
	public class TransitionAction_EnsureHaveNearbyExitDestination : TransitionAction
	{
		public override void DoAction(Transition trans)
		{
			if (trans?.target is not LordToil_Travel target) return;
			if (target.HasDestination()) return;
			if (target.lord?.ownedPawns == null || target.lord.ownedPawns.Count == 0) return;

			var validPawns = target.lord.ownedPawns
				.Where(p => p != null && p.Spawned && !p.Dead && !p.Destroyed && p.Map != null)
				.ToList();
			if (validPawns.Count == 0) return;

			var searcher = validPawns.RandomElement();
			var map = searcher.Map;

			var closestTarget = IntVec3.Invalid;
			var roots = validPawns.Select(p => p.Position).ToArray();

			bool Processor(IntVec3 x)
			{
				if (x.OnEdge(map))
				{
					closestTarget = x;
					return true;
				}

				return false;
			}

			bool PassCheck(IntVec3 x, Danger maxDanger)
			{
				return x.Walkable(map) && x.GetDangerFor(searcher, map) <= maxDanger && (!(x.GetEdifice(map) is Building_Door edifice) || edifice.CanPhysicallyPass(searcher));
			}

			// First try, for no danger
			map.floodFiller.FloodFill(searcher.Position, x => PassCheck(x, Danger.None), Processor, int.MaxValue, false, roots);

			// Second try, some danger
			if (!closestTarget.IsValid)
			{
				map.floodFiller.FloodFill(searcher.Position, x => PassCheck(x, Danger.Some), Processor, int.MaxValue, false, roots);
			}

			// Third try, any edge cell
			if (!closestTarget.IsValid)
			{
				//Log.Message($"{searcher.NameShortColored}: Couldn't find path to edge cell.");
				RCellFinder.TryFindRandomPawnEntryCell(out closestTarget, map, 0.0f);
			}
			//Log.Message($"{searcher.NameShortColored}: Found closest edge cell: {closestTarget}");

			if (closestTarget.IsValid)
			{
				target.SetDestination(closestTarget);
			}
		}
	}
}
