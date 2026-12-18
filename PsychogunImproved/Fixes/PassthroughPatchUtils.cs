namespace PsychogunImproved.Fixes;

internal static class PassthroughPatchUtils
{
    public static bool TryOverrideDamageReactionResult(Damage.DamageType damageType, out Damage.Reaction reaction)
    {
        if (damageType != Damage.DamageType.Psychogun || !Plugin.UnchargedShotsPassThroughEnemies.Value)
        {
            reaction = default;
            return false;
        }

        reaction = Damage.Reaction.PassThrough;
        return true;
    }
}