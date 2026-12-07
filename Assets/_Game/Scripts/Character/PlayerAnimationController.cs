using AbyssHunter.Combat;
using UnityEngine;

namespace AbyssHunter.Character
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerMeleeAttack))]
    [RequireComponent(typeof(Health))]
    public sealed class PlayerAnimationController : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int DodgeHash = Animator.StringToHash("Dodge");
        private static readonly int HitHash = Animator.StringToHash("Hit");
        private static readonly int DieHash = Animator.StringToHash("Die");

        [SerializeField] private Animator animator;

        private CharacterController characterController;
        private PlayerMovement movement;
        private PlayerMeleeAttack meleeAttack;
        private Health health;
        private bool posingCharge;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            movement = GetComponent<PlayerMovement>();
            meleeAttack = GetComponent<PlayerMeleeAttack>();
            health = GetComponent<Health>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        private void OnEnable()
        {
            movement.DodgeStarted += PlayDodge;
            meleeAttack.Attacked += PlayAttack;
            health.Damaged += PlayHit;
            health.Died += PlayDeath;
        }

        private void OnDisable()
        {
            movement.DodgeStarted -= PlayDodge;
            meleeAttack.Attacked -= PlayAttack;
            health.Damaged -= PlayHit;
            health.Died -= PlayDeath;
        }

        private void Update()
        {
            if (animator == null)
            {
                return;
            }

            Vector3 velocity = characterController.velocity;
            velocity.y = 0f;
            animator.SetFloat(SpeedHash, velocity.magnitude);
            if (meleeAttack.IsCharging)
            {
                animator.PlayInFixedTime("Base Layer.SwordSweep", 0, meleeAttack.ChargeProgress * PlayerMeleeAttack.HeavyWindupPose);
                posingCharge = true;
            }
            else if (posingCharge)
            {
                posingCharge = false;
                if (!health.IsDead && !movement.IsDodging) animator.CrossFadeInFixedTime("Base Layer.Idle_A", .06f);
            }
        }

        private void PlayAttack()
        {
            posingCharge = false;
            if (meleeAttack.IsHeavySwing) animator.PlayInFixedTime("Base Layer.SwordSweep", 0, PlayerMeleeAttack.HeavyWindupPose);
            else if (meleeAttack.UsesCrossbow) animator.CrossFadeInFixedTime("Base Layer.CrossbowShot", .035f, 0, 0);
            else if (meleeAttack.UsesAxe) animator.CrossFadeInFixedTime("Base Layer.AxeSweep", .04f, 0, 0);
            else if (meleeAttack.SwordStep == 2) animator.CrossFadeInFixedTime("Base Layer.SwordSweep", .04f, 0, 0);
            else if (meleeAttack.SwordStep == 3) animator.CrossFadeInFixedTime("Base Layer.SwordThrust", .04f, 0, 0);
            else animator?.SetTrigger(AttackHash);
        }

        private void PlayDodge()
        {
            animator?.ResetTrigger(AttackHash);
            animator?.SetTrigger(DodgeHash);
        }

        private void PlayHit()
        {
            posingCharge = false;
            if (!health.IsDead)
            {
                animator?.SetTrigger(HitHash);
            }
        }

        private void PlayDeath()
        {
            animator?.SetTrigger(DieHash);
        }
    }
}
