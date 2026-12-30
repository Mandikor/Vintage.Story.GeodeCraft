using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace geodecraft.src
{
    /// <summary>
    /// The vanilla chisel-ready posture drives both arms and adds a torso
    /// twist. Temporarily exclude it while the dedicated pry clip is active.
    /// No held-item animations or behavior are patched globally.
    /// </summary>
    public sealed class GeodePryAnimation : ModSystem
    {
        private const string Pry = "geodecraft-pry-fp";
        private const string Ready = "chiselready-fp";
        private ICoreClientAPI? client;
        private PlayerAnimationManager? manager;
        private long tickId;
        private bool restoreReady;
        private readonly Dictionary<PlayerAnimationManager, IPlayer> tpReady = new();

        public override void StartClientSide(ICoreClientAPI api)
        {
            client = api;
            tickId = api.Event.RegisterGameTickListener(_ => Update(), 25);
        }

        private static bool IsPrying(PlayerAnimationManager m) =>
            m.IsAnimationActive(Pry) || m.Animator?.GetAnimationState(Pry)?.Running == true;

        private bool OnStart(ref AnimationMetaData metadata, ref EnumHandling handling)
        {
            if (manager == null || !IsPrying(manager)) return false;
            if (metadata.Code == Ready || metadata.Code == "chiselready")
                restoreReady = true;
            else if (metadata.Code != "interactstatic-fp")
                return false;
            handling = EnumHandling.PreventSubsequent;
            return true;
        }

        private void Update()
        {
            UpdateThirdPerson();
            var next = client?.World?.Player?.Entity?.SelfFpAnimManager;
            if (!ReferenceEquals(next, manager))
            {
                if (manager != null) manager.OnStartAnimation -= OnStart;
                manager = next;
                restoreReady = false;
                if (manager != null) manager.OnStartAnimation += OnStart;
            }

            var m = manager;
            if (m == null) return;
            if (IsPrying(m))
            {
                if (m.IsAnimationActive(Ready) || m.Animator?.GetAnimationState(Ready)?.Running == true)
                {
                    restoreReady = true;
                    // Remove the already-running additive ready pose too.
                    m.StopSelfAnimation("chiselready");
                    m.Animator?.GetAnimationState(Ready)?.Stop();
                }
                if (m.IsAnimationActive("interactstatic-fp"))
                    m.StopSelfAnimation("interactstatic");
                return;
            }

            if (!restoreReady) return;
            restoreReady = false;
            var slot = client?.World?.Player?.InventoryManager.ActiveHotbarSlot;
            // Do not restore an old chisel posture after switching tools.
            if (slot?.Itemstack?.Collectible?.GetTool(slot) == EnumTool.Chisel &&
                !m.IsAnimationActive(Ready))
                m.StartAnimationBase("chiselready");
        }

        private void UpdateThirdPerson()
        {
            if (client?.World?.Player == null) return;
            foreach (var player in client.World.AllOnlinePlayers)
            {
                var tp = player.Entity?.TpAnimManager as PlayerAnimationManager ??
                    player.Entity?.AnimManager as PlayerAnimationManager;
                if (tp == null || ReferenceEquals(tp, manager) ||
                    (!tp.IsAnimationActive("geodecraft-pry") &&
                    tp.Animator?.GetAnimationState("geodecraft-pry")?.Running != true))
                    continue;

                if (tp.IsAnimationActive("chiselready") || tp.Animator?.GetAnimationState("chiselready")?.Running == true)
                {
                    tpReady[tp] = player;
                    tp.StopSelfAnimation("chiselready");
                    tp.Animator?.GetAnimationState("chiselready")?.Stop();
                }
                if (tp.IsAnimationActive("interactstatic"))
                    tp.StopSelfAnimation("interactstatic");
            }
            if (tpReady.Count == 0) return;
            var finished = new List<PlayerAnimationManager>();
            foreach (var pair in tpReady)
            {
                if (pair.Key.IsAnimationActive("geodecraft-pry") ||
                    pair.Key.Animator?.GetAnimationState("geodecraft-pry")?.Running == true)
                    continue;
                finished.Add(pair.Key);
                var slot = pair.Value.InventoryManager.ActiveHotbarSlot;
                if (slot?.Itemstack?.Collectible?.GetTool(slot) == EnumTool.Chisel &&
                    !pair.Key.IsAnimationActive("chiselready"))
                    pair.Key.StartAnimationBase("chiselready");
            }
            foreach (var tp in finished) tpReady.Remove(tp);
        }

        public override void Dispose()
        {
            if (tickId != 0) client?.Event.UnregisterGameTickListener(tickId);
            if (manager != null) manager.OnStartAnimation -= OnStart;
            manager = null;
            restoreReady = false;
            tpReady.Clear();
            base.Dispose();
        }
    }
}
