using System.Runtime.CompilerServices;
using Vintagestory.API.Common;

namespace geodecraft.src
{
    internal static class GeodeStrikeAnimation
    {
        private const string Strike = "geodecraft-strike-fp";
        private static readonly ConditionalWeakTable<PlayerAnimationManager, object> Registered = new();

        public static void Register(PlayerAnimationManager manager)
        {
            // The registration is scoped to the player's FP manager and has its
            // lifetime; the weak table does not retain managers over world reloads.
            Registered.GetValue(manager, m =>
            {
                m.OnStartAnimation += (ref AnimationMetaData metadata, ref EnumHandling handling) =>
                {
                    if (metadata.Code == "interactstatic-fp" &&
                        (m.IsAnimationActive(Strike) || m.Animator?.GetAnimationState(Strike)?.Running == true))
                    {
                        handling = EnumHandling.PreventSubsequent;
                        return true;
                    }
                    return false;
                };
                return new object();
            });
        }
    }
}