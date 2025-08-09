using UnityEngine;
using Platformer.Mechanics;

public class SkeletonAnimationEvents : MonoBehaviour
{
    public SkeletonController controller;
    public AudioSource audioSource;
    
    [Header("Sound Effects")]
    public AudioClip[] footstepSounds;
    public AudioClip[] attackSounds;
    public AudioClip[] hurtSounds;
    public AudioClip deathSound;
    
    [Header("Attack Settings")]
    public Transform attackPoint;
    public float attackRadius = 0.8f;
    public LayerMask playerLayer;
    
    private void Start()
    {
        // Get references if not set
        if (controller == null)
            controller = GetComponentInParent<SkeletonController>();
            
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }
    
    // Called from animation events in attack animation
    public void AttackDamage()
    {
        // Check for player in attack radius
        Collider[] hitColliders = Physics.OverlapSphere(attackPoint.position, attackRadius, playerLayer);
        
        foreach (var hitCollider in hitColliders)
        {
            Health health = hitCollider.GetComponent<Health>();
            if (health != null)
            {
                health.Decrement(/*controller.attackDamage*/);
                
                // Play random attack sound
                PlayRandomSound(attackSounds);
            }
        }
    }
    
    // Called from animation events in walk/run animations
    public void PlayFootstep()
    {
        PlayRandomSound(footstepSounds);
    }
    
    // Called from animation events in death animation
    public void PlayDeathSound()
    {
        if (deathSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(deathSound);
        }
    }
    
    // Called from animation events in hurt animations
    public void PlayHurtSound()
    {
        PlayRandomSound(hurtSounds);
    }
    
    // Helper method to play a random sound from an array
    private void PlayRandomSound(AudioClip[] sounds)
    {
        if (sounds == null || sounds.Length == 0 || audioSource == null)
            return;
            
        AudioClip randomSound = sounds[Random.Range(0, sounds.Length)];
        if (randomSound != null)
        {
            audioSource.PlayOneShot(randomSound);
        }
    }
    
    // Visualization for attack range in editor
    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
            return;
            
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
    }
}