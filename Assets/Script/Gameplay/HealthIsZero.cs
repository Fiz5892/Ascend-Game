using System.Collections;
using UnityEngine;
using Platformer.Gameplay;
using Platformer.Mechanics;
using static Platformer.Core.Simulation;

namespace Platformer.Core
{
    /// <summary>
    /// The Event class for connecting Health zero events to Player Death events
    /// </summary>
    public class HealthIsZero : Simulation.Event<HealthIsZero>
    {
        public Health health;

        public override void Execute()
        {
            // Check if this health component belongs to the player
            var player = health.GetComponent<PlayerController>();
            if (player != null)
            {
                // Schedule player death event
                var playerDeathEvent = Schedule<PlayerDeath>();
                playerDeathEvent.playerHealth = health;
            }
            else
            {
                // For non-player entities, just log the death
                Debug.Log($"Health is zero for {health.gameObject.name}");
            }
        }
    }
}