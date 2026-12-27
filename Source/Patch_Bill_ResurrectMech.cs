using HarmonyLib;
using RimWorld;
using Verse;

namespace ResurrectEnemyMechanoids
{
    [HarmonyPatch(typeof(Bill_ResurrectMech), nameof(Bill_ResurrectMech.IsFixedOrAllowedIngredient))]
    class Patch_Bill_ResurrectMech_IsFixedOrAllowedIngredient
    {
        static readonly SpecialThingFilterDef AllowCorpsesMechEnemy = SpecialThingFilterDef.Named("AllowCorpsesMechEnemy");

        delegate bool IngredientCheck(Bill bill, Thing thing);

        // Call Bill directly to avoid re-entering the patched override.
        static readonly IngredientCheck BaseIsFixedOrAllowedIngredient =
            AccessTools.MethodDelegate<IngredientCheck>(
                AccessTools.Method(typeof(Bill), nameof(Bill.IsFixedOrAllowedIngredient), [typeof(Thing)]),
                virtualCall: false);

        static bool Prefix(Bill_ResurrectMech __instance, ref bool __result, Thing thing)
        {
            if (thing is Corpse corpse
                && corpse.InnerPawn.RaceProps.IsMechanoid
                && corpse.InnerPawn.Faction != Faction.OfPlayer
                && __instance.recipe.fixedIngredientFilter.Allows(AllowCorpsesMechEnemy))
            {
                __result = BaseIsFixedOrAllowedIngredient(__instance, thing);

                if (__result && Prefs.DevMode)
                {
                    Log.Message("ResurrectEnemyMechanoids | Allowing resurrection of enemy mech " + corpse.InnerPawn);
                }

                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(Bill_ResurrectMech), nameof(Bill_ResurrectMech.CreateProducts))]
    class Patch_Bill_ResurrectMech_CreateProducts
    {
        static bool Prefix(Bill_ResurrectMech __instance)
        {
            Pawn innerPawn = __instance.Gestator.ResurrectingMechCorpse.InnerPawn;

            if (innerPawn.Faction != Faction.OfPlayer)
            {
                innerPawn.SetFaction(Faction.OfPlayer);

                if (Prefs.DevMode)
                {
                    Log.Message("ResurrectEnemyMechanoids | " + innerPawn + " has been resurrected");
                }
            }

            return true;
        }
    }
}
