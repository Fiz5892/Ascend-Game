using System.Collections;
using UnityEngine;
using Platformer.Core;
using Platformer.Mechanics;
using Platformer.Model;

namespace Platformer.Gameplay
{
    /// <summary>
    /// Fired when the player health reaches zero. Handles player death sequence.
    /// </summary>
    public class PlayerDeath : Simulation.Event<PlayerDeath>
    {
        public Health playerHealth;
        
        public override void Execute()
        {
            var player = playerHealth.GetComponent<PlayerController>();
            if (player != null)
            {
                player.HandleDeath();
            }
        }
    }

    /// <summary>
    /// Fired after player death sequence completes. Resets the player.
    /// </summary>
    public class PlayerRespawn : Simulation.Event<PlayerRespawn>
    {
        public PlayerController player;
        
        public override void Execute()
        {
            player.HandleRespawn();
        }
    }
}