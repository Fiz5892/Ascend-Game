using UnityEngine;

[RequireComponent(typeof(Animator), typeof(SkeletonController))]
public class SkeletonAnimatorManager : MonoBehaviour
{
    private Animator animator;
    private SkeletonController controller;
    
    // Animation parameter strings (should match your animator controller)
    private readonly string PARAM_SPEED = "Speed";
    private readonly string PARAM_IS_CHASING = "isChasing";
    private readonly string PARAM_IS_ATTACKING = "isAttacking";
    private readonly string PARAM_IS_DEAD = "isDead";
    private readonly string PARAM_IS_IDLE = "isIdle";
    private readonly string PARAM_HURT_TRIGGER = "Hurt";
    
    private void Awake()
    {
        animator = GetComponent<Animator>();
        controller = GetComponent<SkeletonController>();
    }
    
    private void Start()
    {
        // Make sure animator reference exists in controller
        controller.animator = animator;
    }
    
    public void SetSpeed(float speed)
    {
        animator.SetFloat(PARAM_SPEED, speed);
    }
    
    public void SetChasing(bool isChasing)
    {
        animator.SetBool(PARAM_IS_CHASING, isChasing);
    }
    
    public void SetAttacking(bool isAttacking)
    {
        animator.SetBool(PARAM_IS_ATTACKING, isAttacking);
    }
    
    public void SetDead()
    {
        animator.SetBool(PARAM_IS_DEAD, true);
    }
    
    public void SetIdle(bool isIdle)
    {
        animator.SetBool(PARAM_IS_IDLE, isIdle);
    }
    
    public void TriggerHurt()
    {
        animator.SetTrigger(PARAM_HURT_TRIGGER);
    }
    
    // Optional: Update animator speed based on NavMeshAgent velocity
    public void UpdateAnimatorSpeed(float velocity)
    {
        SetSpeed(velocity);
    }
}