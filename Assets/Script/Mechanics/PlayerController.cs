using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Platformer.Gameplay;
using static Platformer.Core.Simulation;
using Platformer.Model;
using Platformer.Core;
using UnityEngine.InputSystem;

namespace Platformer.Mechanics
{
    /// <summary>
    /// This is the main class used to implement control of the player.
    /// It is a superset of the AnimationController class, but is inlined to allow for any kind of customisation.
    /// </summary>
    public class PlayerController : KinematicObject
    {
        public AudioClip jumpAudio;
        public AudioClip respawnAudio;
        public AudioClip ouchAudio;
        public AudioClip rollAudio;
        public AudioClip hurtAudio;
        public AudioClip attackAudio; // Add attack audio clip
        public AudioClip deathAudio; // New audio for player death
        [Header("Time Rewind Integration")]
        public TimeRewindSkill timeRewindSkill;
        [Header("Audio Sources")]
        public AudioSource mainAudioSource;      // Audio source utama
        public AudioSource sfxAudioSource;       // Audio source khusus untuk SFX (hurt, ouch, attack, etc.)

        [Header("Movement Audio")]
        public AudioClip walkAudio;        // Suara jalan
        public AudioClip runAudio;         // Suara lari (opsional)
        [Range(0f, 1f)]
        public float walkVolume = 0.7f;    // Volume suara jalan
        public float walkAudioInterval = 0.5f; // Interval waktu antara step sounds
        
        [Header("Attack Settings")]
        public Transform attackPoint; // Point from which attacks are initiated
        public float attackRange = 1.2f; // Range of the attack
        public LayerMask enemyLayers; // Which layers should be affected by the attack
        public float attackCooldown = 0.5f; // Time between attacks
        
        [Header("Health Settings")]
        public int maxHealth = 3; // Maximum health of player
        private int currentHealth; // Current health of player
        public float invulnerabilityTime = 1.0f; // Time player is invulnerable after taking damage
        private bool isInvulnerable = false; // Is player currently invulnerable
        
        [Header("Respawn Settings")]
        public Vector3 respawnPosition; // Position to respawn the player at
        public float respawnDelay = 2.0f; // Time before respawning
        public bool autoRespawn = true; // Whether to automatically respawn
        
        [Header("Knockback Settings")]
        public float knockbackForce = 10f;        // Kekuatan knockback
        public float knockbackDuration = 0.2f;    // Durasi knockback
        public float flashingDuration = 1.5f;     // Durasi efek kelap-kelip
        public float invulnerableDuration = 1.5f; // Durasi invulnerable
        private float attackTimeoutDuration = 1.0f; // Maximum time an attack should last
        private Coroutine attackTimeoutCoroutine;        
        /// <summary>
        /// Max horizontal speed of the player.
        /// </summary>
        public float maxSpeed = 7;
        /// <summary>
        /// Initial jump velocity at the start of a jump.
        /// </summary>
        public float jumpTakeOffSpeed = 7;
        /// <summary>
        /// Duration of the roll animation in seconds
        /// </summary>
        public float rollDuration = 0.5f;
        /// <summary>
        /// Knockback recovery time in seconds
        /// </summary>
        public float knockbackRecoveryTime = 0.2f;

        public JumpState jumpState = JumpState.Grounded;
        private bool stopJump;
        /*internal new*/ public Collider2D collider2d;
        /*internal new*/ public AudioSource audioSource;
        public Health health;
        public bool controlEnabled = true;

        private float lastWalkAudioTime = 0f;
        private bool wasWalking = false;

        private AudioSource walkingAudioSource; // AudioSource khusus untuk walking audio
        private bool isWalkingAudioPlaying = false; 
        private AudioSource jumpAudioSource; // AudioSource khusus untuk jump audio
        private bool isJumpAudioPlaying = false;

        // Animation states
        private bool isRolling = false;
        private float rollTimeRemaining = 0f;
        private bool isHurtAnimPlaying = false;
        
        // Attack states
        private bool isAttacking = false;
        private bool attackInProgress = false; // New variable to track if attack is in progress
        private float lastAttackTime = 0f;
        private PlayerAttack attackHandler;
        
        // Knockback handling
        private bool isInKnockback = false;
        private Vector2 knockbackVelocity = Vector2.zero;
        
        // Death handling
        private bool isDead = false;
        private float deathAnimationLength = 1.0f; // Estimated length of death animation
        
        bool jump;
        Vector2 move;
        SpriteRenderer spriteRenderer;
        internal Animator animator;
        readonly PlatformerModel model = Simulation.GetModel<PlatformerModel>();

        private InputAction m_MoveAction;
        private InputAction m_JumpAction;
        private InputAction m_RollAction; // New action for rolling
        private InputAction m_AttackAction; // New action for attacking



        public Bounds Bounds => collider2d.bounds;

        private void Awake()
        {
            if (timeRewindSkill == null)
            {
                timeRewindSkill = GetComponent<TimeRewindSkill>();
            }
            health = GetComponent<Health>();
            audioSource = GetComponent<AudioSource>();
            collider2d = GetComponent<Collider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            m_AttackAction = InputSystem.actions.FindAction("Player/Attack");
            if (m_AttackAction == null)
            {
                Debug.LogError("Attack action not found in Input System! Make sure you have 'Player/Attack' action defined.");
            }
            else
            {
                Debug.Log("Attack action found and enabled");
                m_AttackAction.Enable();
            }

            // Setup health component
            if (health == null)
            {
                // Add health component if missing
                health = gameObject.AddComponent<Health>();
                health.maxHP = maxHealth;
                // Reset health to match maxHealth
                for (int i = 0; i < maxHealth; i++)
                {
                    health.Increment();
                }
            }
            else
            {
                // Ensure health component has correct values
                health.maxHP = maxHealth;
                // Reset current HP
                for (int i = 0; i < maxHealth; i++)
                {
                    health.Increment();
                }
            }
            // Setup walking audio source
            GameObject walkingAudioObj = new GameObject("WalkingAudioSource");
            walkingAudioObj.transform.parent = transform;
            walkingAudioSource = walkingAudioObj.AddComponent<AudioSource>();
            walkingAudioSource.volume = walkVolume;
            walkingAudioSource.loop = true; // Set ke loop
            walkingAudioSource.playOnAwake = false;

            // Setup jump audio source
            GameObject jumpAudioObj = new GameObject("JumpAudioSource");
            jumpAudioObj.transform.parent = transform;
            jumpAudioSource = jumpAudioObj.AddComponent<AudioSource>();
            jumpAudioSource.volume = 0.8f; // Volume jump audio
            jumpAudioSource.loop = false; // Jump audio tidak perlu loop
            jumpAudioSource.playOnAwake = false;
            
            // Sync internal health tracker
            currentHealth = maxHealth;
            
            Debug.Log($"Player initialized with {currentHealth}/{maxHealth} health");

            // Save initial position as respawn point if not set
            if (respawnPosition == Vector3.zero)
            {
                respawnPosition = transform.position;
            }

            // Setup attack point if not assigned
            if (attackPoint == null)
            {
                var attackPointObj = new GameObject("AttackPoint");
                attackPointObj.transform.parent = transform;
                attackPointObj.transform.localPosition = new Vector3(0.5f, 0f, 0f);
                attackPoint = attackPointObj.transform;
            }

            mainAudioSource = GetComponent<AudioSource>();
            if (mainAudioSource == null)
            {
                mainAudioSource = gameObject.AddComponent<AudioSource>();
            }
            
            // Setup dedicated SFX audio source untuk responsivitas lebih baik
            GameObject sfxAudioObj = new GameObject("SFXAudioSource");
            sfxAudioObj.transform.parent = transform;
            sfxAudioSource = sfxAudioObj.AddComponent<AudioSource>();
            
            // Konfigurasi SFX Audio Source untuk performa optimal
            sfxAudioSource.volume = 1.0f;
            sfxAudioSource.pitch = 1.0f;
            sfxAudioSource.priority = 0;           // Highest priority
            sfxAudioSource.playOnAwake = false;
            sfxAudioSource.loop = false;
            
            // Setup attack handler
            var hitboxObj = attackPoint.gameObject;
            attackHandler = hitboxObj.GetComponent<PlayerAttack>();
            if (attackHandler == null)
            {
                attackHandler = hitboxObj.AddComponent<PlayerAttack>();
                attackHandler.attackDamage = 1;
                attackHandler.attackRange = attackRange;
                attackHandler.enemyLayers = enemyLayers;
                
                // Set enemy layers if not assigned
                if (enemyLayers == 0)
                {
                    enemyLayers = LayerMask.GetMask("Enemy");
                    attackHandler.enemyLayers = enemyLayers;
                }
                
                // Disable by default
                hitboxObj.SetActive(false);
            }

            // Setup controls
            m_MoveAction = InputSystem.actions.FindAction("Player/Move");
            m_JumpAction = InputSystem.actions.FindAction("Player/Jump");
            m_RollAction = InputSystem.actions.FindAction("Player/Roll"); 
            m_AttackAction = InputSystem.actions.FindAction("Player/Attack");
            
            if (m_AttackAction == null)
            {
                Debug.LogError("Attack action not found in Input System! Make sure you have 'Player/Attack' action defined.");
            }
            else
            {
                Debug.Log("Attack action found and enabled");
                m_AttackAction.Enable();
            }
                    
            m_MoveAction.Enable();
            m_JumpAction.Enable();
            if (m_RollAction != null)
                m_RollAction.Enable();
        }

        protected override void Update()
        {
            // Skip updates if player is dead
            if (isDead)
            {
                // TAMBAHAN: Stop semua audio jika player mati
                StopAllAudio();
                // Immediately zero out velocity when dead to prevent falling
                velocity = Vector2.zero;
                targetVelocity = Vector2.zero;
                return;
            }
            
            // TAMBAHAN: Stop jump audio jika player sudah grounded dan tidak sedang jumping
            if (IsGrounded && jumpState == JumpState.Grounded && isJumpAudioPlaying)
            {
                StopJumpAudio();
            }
            // TAMBAHAN: Safety check - jika attack terlalu lama tanpa reset
            if (isAttacking && Time.time - lastAttackTime > attackTimeoutDuration * 1.5f)
            {
                Debug.LogWarning("Attack state stuck detected! Force resetting...");
                OnAttackEnd();
            }
            
            // PERBAIKAN: Pastikan controlEnabled tidak stuck dalam kondisi false
            // Jika tidak ada kondisi khusus yang mengharuskan control disabled, enable kembali
            if (!controlEnabled && !isDead && !isHurtAnimPlaying && !isInKnockback && !isRolling)
            {
                Debug.LogWarning("Control was disabled without valid reason, re-enabling...");
                controlEnabled = true;
            }
                
            // Handle knockback state
            if (isInKnockback)
            {
                // Player is in knockback state, don't process regular input
                move.x = 0;
            }
            // FIXED: Separated isInvulnerable from controlEnabled check
            // Now player can move while being invulnerable, as long as they're not in knockback or hurt animation
            else if (controlEnabled && !isRolling && !isAttacking && !isHurtAnimPlaying)
            {
                move.x = m_MoveAction.ReadValue<Vector2>().x;

                // Jump handling
                if (jumpState == JumpState.Grounded && m_JumpAction.WasPressedThisFrame())
                    jumpState = JumpState.PrepareToJump;
                else if (m_JumpAction.WasReleasedThisFrame())
                {
                    stopJump = true;
                    Schedule<PlayerStopJump>().player = this;
                }

                // Roll handling
                if (m_RollAction != null && m_RollAction.WasPressedThisFrame() && IsGrounded && !isRolling)
                {
                    StartRoll();
                }

                // Attack handling - MODIFIED to only set up the attack without activating hitbox
                if (m_AttackAction != null && m_AttackAction.WasPressedThisFrame() && !isAttacking && Time.time >= lastAttackTime + attackCooldown)
                {
                    StartAttack();
                }
            }
            else if (isRolling)
            {
                // Handle roll state
                rollTimeRemaining -= Time.deltaTime;
                if (rollTimeRemaining <= 0)
                {
                    isRolling = false;
                    // Re-enable normal controls after rolling
                    controlEnabled = true;
                }
            }
            else
            {
                move.x = 0;
            }
            
            UpdateJumpState();
            base.Update();
            
            // Check for death condition
            if (currentHealth <= 0 || (health != null && !health.IsAlive))
            {
                HandleDeath();
            }
        }

        // This method is called by Animation Event when the attack frame occurs in the animation
        public void OnAttackFrame()
        {
            // Only activate attack if we're in attack state and the attack hasn't been activated yet
            if (isAttacking && !attackInProgress)
            {
                // Set flag to prevent multiple activations
                attackInProgress = true;
                
                // TAMBAHAN: Stop timeout coroutine karena attack berhasil dieksekusi
                if (attackTimeoutCoroutine != null)
                {
                    StopCoroutine(attackTimeoutCoroutine);
                    attackTimeoutCoroutine = null;
                }
                
                // Activate attack using the handler
                if (attackHandler != null)
                {
                    attackHandler.ActivateAttack();
                    
                    // Play attack sound
                    if (attackAudio != null && audioSource != null)
                    {
                        PlaySFXOneShot(attackAudio, 0.9f);
                    }
                }
                else
                {
                    // Fallback if no attack handler
                    PerformAttack();
                }
                
                Debug.Log("Attack activated on animation frame");
            }
        }
        
        // This method is called by Animation Event when the attack animation ends
        public void OnAttackEnd()
        {
            // Reset all attack states
            isAttacking = false;
            attackInProgress = false;
            
            // TAMBAHAN: Pastikan control selalu di-enable kembali setelah attack
            if (!isDead && !isHurtAnimPlaying && !isInKnockback)
            {
                controlEnabled = true;
            }
            
            // Ensure hitbox is deactivated
            if (attackHandler != null)
            {
                attackHandler.DeactivateAttack();
            }
            
            Debug.Log("Attack animation ended, attack states reset, controls re-enabled");
        }
                /// <summary>
        /// Handle player death sequence
        /// </summary>
        public void HandleDeath()
        {
            if (isDead) return; // Prevent multiple death calls
            
            Debug.Log("Player died!");
            isDead = true;
            controlEnabled = false;

            // TAMBAHAN: Stop semua audio ketika mati
            StopJumpAudio();
            StopWalkingAudio();
            
            // Important: Freeze physics to prevent falling
            velocity = Vector2.zero;
            move = Vector2.zero;
            
            // Override gravity effect
            SetGravityScale(0);
            
            // Disable physics for the rigidbody to prevent interactions
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                // Change to kinematic to prevent gravity effects
                rb.bodyType = RigidbodyType2D.Kinematic;
                // Zero out velocity to ensure no movement
                rb.linearVelocity = Vector2.zero;
            }
            
            // Play death animation
            if (animator != null)
            {
                animator.SetTrigger("die");
                animator.SetBool("isDead", true);
            }
            
            // Play death sound
            if (deathAudio != null && audioSource != null)
            {
                PlaySFXOneShot(deathAudio, 1.0f);
            }
            else if (deathAudio != null && sfxAudioSource != null)
            {
                PlaySFXOneShot(deathAudio, 1.0f);
            }
            else if (audioSource != null && ouchAudio != null)
            {
                // Use ouch audio as fallback
                audioSource.PlayOneShot(ouchAudio);
            }
            if (BackgroundMusicManager.Instance != null)
            {
                BackgroundMusicManager.Instance.StopMusic();
            }

            // Disable player collisions with enemies but keep collisions with ground
            // We don't want to disable the collider entirely as that would let the player fall through the ground
            if (collider2d != null)
            {
                // Option 1: Change the layer to one that doesn't interact with enemies
                // gameObject.layer = LayerMask.NameToLayer("DeadPlayer"); // You would need to create this layer
                
                // Option 2: Keep collider but disable trigger collisions
                // collider2d.isTrigger = false;
                
                // Option 3: Just disable interactions but keep collision (better approach)
                // We'll keep the collider enabled so player stays on ground
            }
            
            // Auto respawn if enabled - wait for death animation to complete first
            if (autoRespawn)
            {
                // Get death animation length from animator if possible
                AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
                foreach (AnimationClip clip in clips)
                {
                    if (clip.name.Contains("death") || clip.name.Contains("die") || clip.name.Contains("dead"))
                    {
                        deathAnimationLength = clip.length;
                        break;
                    }
                }
                
                // Use death animation length or default respawn delay, whichever is longer
                float actualRespawnDelay = Mathf.Max(deathAnimationLength, respawnDelay);
                StartCoroutine(RespawnAfterDelay(actualRespawnDelay));
            }
        }
        
        // Helper method to set gravity scale (affects how physics are applied)
        void SetGravityScale(float scale)
        {
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.gravityScale = scale;
            }
        }
        
        // Di dalam HandleRespawn() method, tambahkan kode untuk memulai musik kembali:

        /// <summary>
        /// Handle player respawn sequence
        /// </summary>
        public void HandleRespawn()
        {
            // Reset death state
            isDead = false;
            
            // Reset health
            if (health != null)
            {
                // Restore all health
                while (!health.IsAlive)
                {
                    health.Increment();
                }
                // Make sure we're at max health
                for (int i = 0; i < health.maxHP; i++)
                {
                    health.Increment();
                }
            }
            
            // Reset manual health tracking
            currentHealth = maxHealth;
            
            // Teleport to respawn position
            transform.position = respawnPosition;
            
            // Re-enable physics
            SetGravityScale(1);
            
            // Reset rigidbody state
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                // Change back to dynamic to re-enable physics
                rb.bodyType = RigidbodyType2D.Kinematic;
                // Reset velocity
                rb.linearVelocity = Vector2.zero;
            }
            
            // Re-enable collisions
            if (collider2d != null)
            {
                collider2d.enabled = true;
            }
            
            // Reset animation state
            if (animator != null)
            {
                animator.SetBool("isDead", false);
                
                // FIX: Use more reliable method to reset animation state
                // Instead of Play("Idle") which might not exist, reset to defaults with parameters
                animator.Rebind();
                animator.Update(0f);
                
                // Set basic animation parameters to default values
                animator.SetFloat("velocityX", 0);
                animator.SetFloat("velocityY", 0);
                animator.SetBool("grounded", true);
                animator.SetBool("isRunning", false);
                animator.SetBool("isRolling", false);
                animator.SetBool("isAttacking", false);
                animator.SetBool("isHurt", false);
                animator.SetBool("isKnockback", false);
            }
            
            // Play respawn sound
            if (audioSource != null && respawnAudio != null)
            {
                audioSource.PlayOneShot(respawnAudio);
            }
            
            // TAMBAHAN: Restart background music setelah respawn
            if (BackgroundMusicManager.Instance != null)
            {
                // Tunggu sebentar agar respawn sound bisa dimainkan terlebih dahulu
                StartCoroutine(RestartBackgroundMusicDelayed(0.5f));
            }
            
            // Re-enable controls after a short delay
            StartCoroutine(EnableControlsAfterDelay(0.5f));
        }

        /// <summary>
        /// Restart background music dengan delay
        /// </summary>
        private IEnumerator RestartBackgroundMusicDelayed(float delay)
        {
            yield return new WaitForSeconds(delay);
            
            if (BackgroundMusicManager.Instance != null)
            {
                BackgroundMusicManager.Instance.PlayMusic();
                Debug.Log("Background music restarted after respawn");
            }
        }
        /// <summary>
        /// Method stop audio
        /// </summary>
        private void StopAllAudio()
        {
            StopJumpAudio();
            StopWalkingAudio();
            
            // Stop main audio source juga jika sedang playing
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
        }

        
        /// <summary>
        /// Player takes damage from any source
        /// </summary>
        public void TakeDamage(int damage, Vector2 knockbackDirection = default)
        {
            // TAMBAHAN: Skip damage jika player sedang immune dari time rewind
            if (timeRewindSkill != null && timeRewindSkill.IsTimeRewindImmune())
            {
                Debug.Log("Player is immune from Time Rewind skill - damage blocked!");
                return;
            }
            
            // TAMBAHAN: Skip damage jika sedang dalam proses rewind
            if (timeRewindSkill != null && timeRewindSkill.IsRewindActive())
            {
                Debug.Log("Player is currently rewinding time - damage blocked!");
                return;
            }
            
            // Skip if player is invulnerable, hurt animation is playing, or player is dead
            if (isInvulnerable || isHurtAnimPlaying || isDead) return;

            // LANGSUNG mainkan hurt sound di awal untuk responsivitas maksimal
            if (hurtAudio != null)
            {
                PlaySFXImmediate(hurtAudio, 0.8f);
            }
            else if (ouchAudio != null)
            {
                PlaySFXImmediate(ouchAudio, 0.8f);
            }

            // TAMBAHAN: Stop jump audio saat terkena damage
            StopJumpAudio();

            // Update our manual health tracking
            currentHealth -= damage;

            Debug.Log($"Player taking damage: {damage}. Current health: {currentHealth}/{maxHealth}");

            // Also update the Health component
            if (health != null && health.IsAlive)
            {
                health.Decrement();
            }

            // Check if health is zero and handle death
            if (currentHealth <= 0 || (health != null && !health.IsAlive))
            {
                Debug.Log("Player health is 0 or less. Triggering death.");
                HandleDeath();
                return;
            }

            // Start hurt animation
            isHurtAnimPlaying = true;

            // Trigger hurt animation
            if (animator != null)
            {
                animator.SetTrigger("hurt");
            }

            // Make player invulnerable briefly
            isInvulnerable = true;

            // Apply knockback
            if (knockbackDirection != default)
            {
                // Apply knockback with provided direction
                ApplyKnockback(knockbackDirection);
            }
            else
            {
                // Default knockback (backward based on sprite direction)
                float directionX = spriteRenderer.flipX ? 1f : -1f;
                ApplyKnockback(new Vector2(directionX, 0.5f));
            }

            // Flash player sprite and reset hurt state after animation completes
            StartCoroutine(FlashDamage());
        }

        // Add this new method to handle knockback
        private void ApplyKnockback(Vector2 direction)
        {
            // Normalize direction to get proper direction vector
            direction = direction.normalized;
            
            // Apply knockback force (stronger horizontally than vertically)
            Vector2 force = new Vector2(direction.x * knockbackForce, direction.y * knockbackForce * 0.5f);
            
            // Call the external force method
            StartCoroutine(KnockbackRoutine(force));
        }

        // KnockbackRoutine implementation (keeping only one version)
        private IEnumerator KnockbackRoutine(Vector2 force)
        {
            // Enter knockback state
            isInKnockback = true;
            controlEnabled = false;

            // TAMBAHAN: Stop jump audio saat knockback
            StopJumpAudio();
            
            // Apply the force to velocity
            velocity = force;
            
            
            // Wait for recovery time
            yield return new WaitForSeconds(knockbackDuration);
            
            // Exit knockback state but keep player invulnerable
            isInKnockback = false;
            
            // FIXED: Re-enable control even while invulnerable
            controlEnabled = true;
        }

        // Replaced FlashDamage routine to separate invulnerability from movement control
        IEnumerator FlashDamage()
        {
            // Visual feedback with red flash and blinking effect
            float elapsed = 0;
            
            // Initial red flash
            spriteRenderer.color = Color.red;
            yield return new WaitForSeconds(0.1f);
            spriteRenderer.color = Color.white;
            
            // FIXED: Re-enable player control after hurt animation completes
            // This ensures player can move while still being invulnerable
            yield return new WaitForSeconds(0.2f); // Wait for hurt animation to complete
            isHurtAnimPlaying = false;  // Reset hurt animation state
            
            // Keep flashing for invulnerableDuration but ALLOW MOVEMENT
            while (elapsed < flashingDuration)
            {
                // Toggle visibility every 0.1 seconds
                spriteRenderer.color = new Color(1, 1, 1, spriteRenderer.color.a == 1 ? 0.5f : 1);
                yield return new WaitForSeconds(0.1f);
                elapsed += 0.1f;
            }
            
            // Make sure sprite is fully visible at the end
            spriteRenderer.color = Color.white;
            
            // Keep invulnerability for the full duration if it's longer than flashing
            if (invulnerableDuration > flashingDuration)
            {
                yield return new WaitForSeconds(invulnerableDuration - flashingDuration);
            }
            
            // End invulnerability
            isInvulnerable = false;
        }
        
        private IEnumerator RespawnAfterDelay(float delay)
        {
            Debug.Log($"Respawning player after {delay} seconds");
            yield return new WaitForSeconds(delay);
            
            // Schedule respawn event
            var respawnEvent = Schedule<PlayerRespawn>();
            respawnEvent.player = this;
            
            // Direct call to handle respawn in case the event system fails
            HandleRespawn();
        }
        
        private IEnumerator EnableControlsAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            controlEnabled = true;
        }

        /// <summary>
        /// Start player attack sequence - MODIFIED to only trigger animation, not damage
        /// </summary>
        void StartAttack()
        {
            if (isAttacking) return; // Prevent multiple attacks
            
            // Set attack state flags
            isAttacking = true;
            attackInProgress = false;
            lastAttackTime = Time.time;
            
            // Set animation trigger
            animator.SetTrigger("attack");
            
            // TAMBAHAN: Start timeout coroutine sebagai safety mechanism
            if (attackTimeoutCoroutine != null)
            {
                StopCoroutine(attackTimeoutCoroutine);
            }
            attackTimeoutCoroutine = StartCoroutine(AttackTimeoutCoroutine());
            
            Debug.Log("Attack animation started with timeout safety");
}
        private IEnumerator AttackTimeoutCoroutine()
        {
            yield return new WaitForSeconds(attackTimeoutDuration);
            
            // Jika masih dalam state attack setelah timeout, force reset
            if (isAttacking)
            {
                Debug.LogWarning("Attack timeout reached! Force resetting attack state.");
                OnAttackEnd(); // Reset semua attack states
            }
        }

        /// <summary>
        /// SFX Delay
        /// </summary>
        private void PlaySFXImmediate(AudioClip clip, float volume = 1.0f)
        {
            if (clip != null && sfxAudioSource != null)
            {
                // Stop any currently playing SFX untuk mencegah overlap
                sfxAudioSource.Stop();
                
                // Set clip dan mainkan langsung
                sfxAudioSource.clip = clip;
                sfxAudioSource.volume = volume;
                sfxAudioSource.Play();
                
                Debug.Log($"Playing SFX: {clip.name} immediately");
            }
            else
            {
                Debug.LogWarning($"Cannot play SFX - clip or audio source is null");
            }
        }

        /// <summary>
        /// PlayOneShot Tinggi
        /// </summary>
        private void PlaySFXOneShot(AudioClip clip, float volume = 1.0f)
        {
            if (clip != null && sfxAudioSource != null)
            {
                sfxAudioSource.PlayOneShot(clip, volume);
                Debug.Log($"Playing SFX OneShot: {clip.name}");
            }
        }

        /// <summary>
        /// pre-load audio
        /// </summary>
        private void PreloadAudioClips()
        {
            // Pre-load audio clips yang sering digunakan
            if (hurtAudio != null) hurtAudio.LoadAudioData();
            if (ouchAudio != null) ouchAudio.LoadAudioData();
            if (attackAudio != null) attackAudio.LoadAudioData();
            if (jumpAudio != null) jumpAudio.LoadAudioData();
            if (rollAudio != null) rollAudio.LoadAudioData();
            if (deathAudio != null) deathAudio.LoadAudioData();
            Debug.Log("Audio clips preloaded for better performance");
        }

        /// <summary>
        /// pre-load audio
        /// </summary>
        private void OptimizeAudioSettings()
        {
            // Optimasi main audio source
            if (mainAudioSource != null)
            {
                mainAudioSource.priority = 128;  // Lower priority untuk background sounds
            }

            // Optimasi SFX audio source
            if (sfxAudioSource != null)
            {
                sfxAudioSource.priority = 0;     // Highest priority untuk immediate response
                sfxAudioSource.dopplerLevel = 0; // Disable doppler untuk SFX
                sfxAudioSource.rolloffMode = AudioRolloffMode.Linear;
            }

            // Optimasi walking audio source
            if (walkingAudioSource != null)
            {
                walkingAudioSource.priority = 64; // Medium priority
            }

            // Optimasi jump audio source  
            if (jumpAudioSource != null)
            {
                jumpAudioSource.priority = 32;   // Higher priority untuk jump sounds
            }
            
            
        }

        /// <summary>
        /// Fallback method for attack if no attack handler component exists
        /// </summary>
        void PerformAttack()
        {
            // Find all enemies in scene with Enemy tag
            GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
            
            foreach (GameObject enemy in enemies)
            {
                // Calculate distance between attack point and enemy
                float distance = Vector2.Distance(attackPoint.position, enemy.transform.position);
                
                // Check if enemy is within attack range
                if (distance <= attackRange)
                {
                    // Check if enemy is in front of player based on facing direction
                    bool playerFacingRight = !spriteRenderer.flipX;
                    bool enemyOnRight = enemy.transform.position.x > transform.position.x;
                    
                    if ((playerFacingRight && enemyOnRight) || (!playerFacingRight && !enemyOnRight))
                    {
                        // Get skeleton controller and apply damage
                        SkeletonController skeleton = enemy.GetComponent<SkeletonController>();
                        if (skeleton != null)
                        {
                            skeleton.TakeDamage(1);
                            
                            // Apply knockback
                            Vector2 knockbackDirection = (enemy.transform.position - transform.position).normalized;
                            Rigidbody2D skeletonRb = enemy.GetComponent<Rigidbody2D>();
                            if (skeletonRb != null)
                            {
                                skeletonRb.AddForce(knockbackDirection * 5f, ForceMode2D.Impulse);
                            }
                        }
                    }
                }
            }
        }
        

        /// <summary>
        /// Handle walking/running audio based on player movement
        /// </summary>
        private void HandleWalkingAudio()
        {
            // Check if player is walking/running
            bool isWalking = Mathf.Abs(move.x) > 0.1f && IsGrounded && 
                            !isRolling && !isAttacking && !isHurtAnimPlaying && 
                            !isInKnockback && !isDead && controlEnabled;
            
            if (isWalking)
            {
                // Determine which audio to play based on speed
                AudioClip audioToPlay = null;
                float currentSpeed = Mathf.Abs(velocity.x);
                
                // If running (high speed) and runAudio exists, use runAudio
                if (currentSpeed > maxSpeed * 0.7f && runAudio != null)
                {
                    audioToPlay = runAudio;
                }
                // Otherwise use walk audio
                else if (walkAudio != null)
                {
                    audioToPlay = walkAudio;
                }
                
                // Start or switch audio if needed
                if (audioToPlay != null)
                {
                    // If not playing or playing different audio, start new audio
                    if (!walkingAudioSource.isPlaying || walkingAudioSource.clip != audioToPlay)
                    {
                        walkingAudioSource.Stop();
                        walkingAudioSource.clip = audioToPlay;
                        walkingAudioSource.Play();
                        isWalkingAudioPlaying = true;
                    }
                }
            }
            else
            {
                // Player stopped walking, stop walking audio immediately
                StopWalkingAudio();
            }
        }

        /// <summary>
        /// Play walking audio (called at intervals)
        /// </summary>
        private void PlayWalkingAudio()
        {
            if (audioSource == null) return;
            
            // Determine which audio to play based on speed
            AudioClip audioToPlay = null;
            float currentSpeed = Mathf.Abs(velocity.x);
            
            // If running (high speed) and runAudio exists, use runAudio
            if (currentSpeed > maxSpeed * 0.7f && runAudio != null)
            {
                audioToPlay = runAudio;
            }
            // Otherwise use walk audio
            else if (walkAudio != null)
            {
                audioToPlay = walkAudio;
            }
            
            // Play the audio
            if (audioToPlay != null)
            {
                audioSource.PlayOneShot(audioToPlay, walkVolume);
            }
        }

        /// <summary>
        /// Stop walking audio immediately
        /// </summary>
        private void StopWalkingAudio()
        {
            if (walkingAudioSource != null && isWalkingAudioPlaying)
            {
                walkingAudioSource.Stop();
                isWalkingAudioPlaying = false;
            }
        }

        /// <summary>
        /// Stop walking audio with fade out effect
        /// </summary>
        private void StopWalkingAudioWithFade()
        {
            if (walkingAudioSource != null && isWalkingAudioPlaying)
            {
                StartCoroutine(FadeOutWalkingAudio());
            }
        }

        private IEnumerator FadeOutWalkingAudio()
        {
            float startVolume = walkingAudioSource.volume;
            
            while (walkingAudioSource.volume > 0)
            {
                walkingAudioSource.volume -= startVolume * Time.deltaTime / 0.2f; // Fade dalam 0.2 detik
                yield return null;
            }
            
            walkingAudioSource.Stop();
            walkingAudioSource.volume = startVolume; // Reset volume untuk next play
            isWalkingAudioPlaying = false;
        }


        /// <summary>
        /// Stop jump audio ketika mendarat
        /// </summary>
        private void PlayJumpAudio()
        {
            if (jumpAudio != null && jumpAudioSource != null)
            {
                jumpAudioSource.clip = jumpAudio;
                jumpAudioSource.Play();
                isJumpAudioPlaying = true;
                Debug.Log("Jump audio started");
            }
            else
            {
                Debug.LogWarning("Jump audio or jump audio source is null!");
                if (jumpAudio == null) Debug.LogWarning("jumpAudio is null - assign it in Inspector");
                if (jumpAudioSource == null) Debug.LogWarning("jumpAudioSource is null - check setup in Awake()");
            }
        }

        /// <summary>
        /// Stop jump audio ketika mendarat
        /// </summary>
        private void StopJumpAudio()
        {
            if (jumpAudioSource != null && isJumpAudioPlaying)
            {
                jumpAudioSource.Stop();
                isJumpAudioPlaying = false;
                Debug.Log("Jump audio stopped");
            }
        }

        /// <summary>
        /// Apply an external force to the player (like knockback) and optionally apply damage
        /// </summary>
        public void ApplyExternalForce(Vector2 force, int damage = 0)
        {
            // If damage is provided, apply it
            if (damage > 0)
            {
                TakeDamage(damage);
            }

            if (!isInKnockback) // Prevent applying multiple knockbacks
            {
                StartCoroutine(KnockbackRoutine(force));
            }
        }

        void StartRoll()
        {
            isRolling = true;
            rollTimeRemaining = rollDuration;
            
            // Play roll audio
            if (rollAudio != null)
            {
                audioSource.PlayOneShot(rollAudio);
            }
            
            // Set animation parameter
            animator.SetTrigger("roll");
            
            // Optional: Add some forward momentum during roll
            float rollDirection = spriteRenderer.flipX ? -1f : 1f;
            velocity.x = maxSpeed * 1.5f * rollDirection;
        }

        void UpdateJumpState()
        {
            jump = false;
            switch (jumpState)
            {
                case JumpState.PrepareToJump:
                    jumpState = JumpState.Jumping;
                    jump = true;
                    stopJump = false;
                    break;
                case JumpState.Jumping:
                    if (!IsGrounded)
                    {
                        Schedule<PlayerJumped>().player = this;
                        jumpState = JumpState.InFlight;
                    }
                    break;
                case JumpState.InFlight:
                    if (IsGrounded)
                    {
                        Schedule<PlayerLanded>().player = this;
                        jumpState = JumpState.Landed;
                        
                        // Stop jump audio ketika mendarat
                        StopJumpAudio();
                    }
                    // TAMBAHAN: Stop audio jika jump dibatalkan (stopJump = true)
                    else if (stopJump)
                    {
                        StopJumpAudio();
                    }
                    break;
                case JumpState.Landed:
                    jumpState = JumpState.Grounded;
                    break;
            }
        }

        protected override void ComputeVelocity()
        {
            if (isDead)
            {
                // Don't compute velocity if player is dead
                targetVelocity = Vector2.zero;
                return;
            }
            
            if (isInKnockback)
            {
                // During knockback, we let the knockback routine control the velocity
                // Just gradually reduce the velocity for a smooth recovery
                velocity.x *= 0.9f;
                targetVelocity = Vector2.zero; // Don't apply additional velocity during knockback
                return;
            }
            
            if (jump && IsGrounded)
            {
                velocity.y = jumpTakeOffSpeed * model.jumpModifier;
                jump = false;
                
                // Trigger jump animation
                animator.SetTrigger("jump");

                // TAMBAHKAN INI: Play jump audio
                PlayJumpAudio();
            }

            // Flip sprite based on movement direction
            if (move.x > 0.01f)
                spriteRenderer.flipX = false;
            else if (move.x < -0.01f)
                spriteRenderer.flipX = true;
                
            // Update attack point position based on facing direction
            if (attackPoint != null)
            {
                float facingDirection = spriteRenderer.flipX ? -1f : 1f;
                Vector3 localPos = attackPoint.localPosition;
                localPos.x = Mathf.Abs(localPos.x) * facingDirection;
                attackPoint.localPosition = localPos;
            }

            // Update animator parameters
            if (animator != null)
            {
                animator.SetBool("grounded", IsGrounded);
                animator.SetFloat("velocityX", Mathf.Abs(velocity.x) / maxSpeed);
                animator.SetFloat("velocityY", velocity.y);
                animator.SetBool("isRolling", isRolling);
                animator.SetBool("isAttacking", isAttacking);
                animator.SetBool("isHurt", isHurtAnimPlaying);
                
                // Determine if player is running
                bool isRunning = Mathf.Abs(move.x) > 0.5f && IsGrounded && !isRolling && !isAttacking;
                animator.SetBool("isRunning", isRunning);
                
                // Set knockback state for any special animations
                animator.SetBool("isKnockback", isInKnockback);
            }
            // TAMBAHKAN BAGIAN INI UNTUK WALKING AUDIO:
            HandleWalkingAudio();

            // Only apply regular movement if not in special states
            if (!isRolling && !isAttacking && !isHurtAnimPlaying)
            {
                targetVelocity = move * maxSpeed;
            }
            else if (isRolling)
            {
                // During roll, maintain roll velocity with some decay
                targetVelocity.x = velocity.x * 0.98f;
            }
            else if (isAttacking)
            {
                // Slow down during attack but don't completely stop
                targetVelocity = move * maxSpeed * 0.3f;
            }
            else if (isHurtAnimPlaying)
            {
                // Apply minimal movement during hurt animation
                targetVelocity = Vector2.zero;
            }
        }

        
        
        private void OnDrawGizmosSelected()
        {
            // Visualize attack range
            if (attackPoint != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(attackPoint.position, attackRange);
            }
        }
        
        // Public method to check if player is currently invulnerable
        public bool IsInvulnerable()
        {
                // Check regular invulnerability
            bool regularInvulnerable = isInvulnerable;
            
            // Check time rewind immunity
            bool timeRewindImmune = timeRewindSkill != null && timeRewindSkill.IsTimeRewindImmune();
            
            // Check if currently rewinding
            bool currentlyRewinding = timeRewindSkill != null && timeRewindSkill.IsRewindActive();
            
            return regularInvulnerable || timeRewindImmune || currentlyRewinding;
        }
            
        // Public method to get current health
        public int GetCurrentHealth()
        {
            return currentHealth;
        }
        
        // Public method to check if player is dead
        public bool IsDead()
        {
            return isDead;
        }
    
        public enum JumpState
        {
            Grounded,
            PrepareToJump,
            Jumping,
            InFlight,
            Landed
        }
    }
}