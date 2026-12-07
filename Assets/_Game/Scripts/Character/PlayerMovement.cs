using System;
using AbyssHunter.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AbyssHunter.Character
{
    [DefaultExecutionOrder(-20)]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [SerializeField, Min(0f)] private float rotationSpeed = 12f;
        [SerializeField] private Transform cameraTransform;

        [Header("Dodge")]
        [SerializeField, Min(0f)] private float dodgeSpeed = 12f;
        [SerializeField, Min(0.01f)] private float dodgeDuration = 0.2f;
        [SerializeField, Min(0.01f)] private float dodgeCooldown = 0.8f;
        [SerializeField, Min(0f)] private float dodgeInputBuffer = 0.15f;
        private const float PerfectDodgeWindow = .12f;

        [Header("Gravity")]
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float groundedVelocity = -2f;

        [Header("Fall Recovery")]
        [SerializeField] private float fallThreshold = -10f;

        private CharacterController characterController;
        private Health health;
        private Vector3 spawnPosition;
        private Vector3 lastMoveDirection;
        private Vector3 dodgeDirection;
        private float verticalVelocity;
        private float dodgeEndTime;
        private float dodgeTravelRemaining;
        private float nextDodgeTime;
        private bool isDodging;
        private float queuedDodgeUntil = float.NegativeInfinity;

        public event Action DodgeStarted;
        public bool IsDodging => isDodging;
        public float DodgeReadiness => Mathf.Clamp01(1f - (nextDodgeTime - Time.time) / dodgeCooldown);

        private PlayerMeleeAttack attack;
        private void Awake()
        {
            attack = GetComponent<PlayerMeleeAttack>();
            characterController = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            spawnPosition = transform.position;
            lastMoveDirection = transform.forward;

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        private void Update()
        {
            if ((health != null && health.IsDead) || AbyssHunter.UI.MatchResult.HasEnded)
            {
                ResetDodge();
                return;
            }
            if (AbyssHunter.UI.GamePresentation.BlocksGameplay)
            {
                queuedDodgeUntil = float.NegativeInfinity;
                return;
            }
            if (transform.position.y < fallThreshold)
            {
                RespawnAfterFall();
                return;
            }

            Vector2 input = ReadMovementInput();
            Vector3 moveDirection = GetCameraRelativeDirection(input);

            if (moveDirection.sqrMagnitude > 0.001f)
            {
                lastMoveDirection = moveDirection;
            }

            if (ReadDodgeInput()) queuedDodgeUntil = Time.time + dodgeInputBuffer;
            if (!isDodging && Time.time <= queuedDodgeUntil && Time.time >= nextDodgeTime)
            {
                queuedDodgeUntil = float.NegativeInfinity;
                StartDodge();
            }

            ApplyGravity();

            if (isDodging)
            {
                UpdateDodge();
                return;
            }

            Move(moveDirection, attack != null && attack.IsCharging ? moveSpeed * .45f : moveSpeed, Time.deltaTime);
            if (attack == null || !attack.HoldsAttackFacing) Rotate(moveDirection);
        }

        private static Vector2 ReadMovementInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            float horizontal = 0f;
            float vertical = 0f;

            if (keyboard.aKey.isPressed) horizontal -= 1f;
            if (keyboard.dKey.isPressed) horizontal += 1f;
            if (keyboard.sKey.isPressed) vertical -= 1f;
            if (keyboard.wKey.isPressed) vertical += 1f;

            return Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
        }

        private static bool ReadDodgeInput()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
        }

        private Vector3 GetCameraRelativeDirection(Vector2 input)
        {
            if (cameraTransform == null)
            {
                return new Vector3(input.x, 0f, input.y);
            }

            Vector3 forward = cameraTransform.forward;
            Vector3 right = cameraTransform.right;
            forward.y = 0f;
            right.y = 0f;

            forward.Normalize();
            right.Normalize();
            return Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
        }

        private void ApplyGravity()
        {
            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = groundedVelocity;
                return;
            }

            verticalVelocity += gravity * Time.deltaTime;
        }

        private void Move(Vector3 moveDirection, float speed, float horizontalTime)
        {
            Vector3 displacement = moveDirection * speed * horizontalTime;
            displacement.y = verticalVelocity * Time.deltaTime;
            characterController.Move(displacement);
        }

        private void StartDodge()
        {
            isDodging = true;
            dodgeDirection = lastMoveDirection.normalized;
            dodgeTravelRemaining = dodgeDuration;
            dodgeEndTime = Time.time + dodgeDuration;
            nextDodgeTime = Time.time + dodgeCooldown;
            health?.BeginDodge(Mathf.Min(PerfectDodgeWindow, dodgeDuration));
            DodgeStarted?.Invoke();
        }

        private void UpdateDodge()
        {
            // The input frame moves immediately, so cap travel separately from the invulnerability timer.
            float travelStep = Mathf.Min(Time.deltaTime, dodgeTravelRemaining);
            Move(dodgeDirection, dodgeSpeed, travelStep);
            Rotate(dodgeDirection);
            dodgeTravelRemaining -= travelStep;

            if (Time.time >= dodgeEndTime)
            {
                isDodging = false;
                health?.SetInvulnerable(false);
            }
        }

        private void OnDisable()
        {
            ResetDodge();
        }

        private void ResetDodge()
        {
            queuedDodgeUntil = float.NegativeInfinity;
            isDodging = false;
            health?.SetInvulnerable(false);
        }

        private void RespawnAfterFall()
        {
            characterController.enabled = false;
            transform.position = spawnPosition;
            characterController.enabled = true;

            verticalVelocity = 0f;
            ResetDodge();
        }

        private void Rotate(Vector3 moveDirection)
        {
            if (moveDirection.sqrMagnitude < 0.001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
        }
    }
}
