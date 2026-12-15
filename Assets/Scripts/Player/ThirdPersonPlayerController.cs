using System.Collections;
using MedievalSimulator.Monster;
using MedievalSimulator.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MedievalSimulator.Player
{
    /// <summary>
    /// Simple third-person character controller using CharacterController and Unity Input System.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonPlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float sprintSpeed = 13.5f;
        [SerializeField] private float staminaDrainPerSecond = 12f;
        [SerializeField] private float sprintAnimSpeed = 1.65f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float jumpHeight = 1.5f;
        [SerializeField] private float sprintJumpBoostSpeed = 20f;
        [SerializeField] private float sprintJumpHeightMultiplier = 1.45f;
        [SerializeField] private float sprintJumpStaminaCost = 0f;
        [SerializeField] private float gravity = -18f;

        [Header("Camera Orbit")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float cameraDistance = 2.8f;
        [SerializeField] private float cameraPivotHeight = 1.45f;
        [SerializeField] private float mouseSensitivity = 0.15f;
        [SerializeField] private float minPitch = -15f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private bool lockCursorOnStart = true;

        [Header("Combat")]
        [SerializeField] private float attackCooldown = 0.6f;
        [SerializeField] private float attackMoveLockDuration = 0.5f;
        [SerializeField] private float attackDamage = 40f;
        [SerializeField] private float attackRange = 2.6f;
        [SerializeField] private float attackHitDelay = 0.25f;

        [Header("Dodge / Roll")]
        [SerializeField] private Key dodgeKey = Key.LeftAlt;
        [SerializeField] private float dodgeDuration = 0.65f;
        [SerializeField] private float dodgeSpeed = 10.5f;
        [SerializeField] private float dodgeAnimationSpeed = 1.4f;
        [SerializeField] private float dodgeCooldown = 0.85f;
        [SerializeField] private float dodgeStaminaCost = 30f;
        [SerializeField] private float dodgeIFrameDuration = 0.42f;

        [Header("Lock-On")]
        [SerializeField] private Key lockOnKey = Key.Tab;
        [SerializeField] private Key switchTargetKey = Key.Q;
        [SerializeField] private float lockOnRange = 22f;
        [SerializeField] private float lockOnCameraTurnSpeed = 8f;

        [Header("Map Bounds")]
        [SerializeField] private float mapEdgeMargin = 2f;

        private CharacterController _controller;
        private Animator _animator;
        private PlayerHealth _playerHealth;
        private Vector3 _velocity;
        private float _nextAttackTime;
        private float _attackLockEndTime;
        private bool _isDead;
        private bool _isDodging;
        private float _dodgeEndTime;
        private float _nextDodgeTime;
        private Vector3 _dodgeDirection;
        private MonsterController _lockedTarget;
        private bool _isSprinting;
        private bool _isSprintLeaping;
        private Vector3 _airLeapVelocity;
        private float _yaw;
        private float _pitch = 18f;
        private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
        private static readonly int JumpHash = Animator.StringToHash("Jump");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int DodgeHash = Animator.StringToHash("Dodge");

        public bool IsSprinting => _isSprinting;
        public bool IsDodging => _isDodging;
        public MonsterController LockedTarget => _lockedTarget;
        public bool IsLockedOn => _lockedTarget != null && !_lockedTarget.IsDead;

        public void SetDead(bool dead)
        {
            _isDead = dead;
            _isSprinting = false;
            _isDodging = false;
            _lockedTarget = null;
            if (_animator != null)
            {
                _animator.speed = 1f;
            }
            if (_playerHealth != null)
            {
                _playerHealth.SetInvulnerable(false);
            }
            if (dead)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void OnDisable()
        {
            _isDodging = false;
            if (_animator != null)
            {
                _animator.speed = 1f;
            }
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _animator = GetComponentInChildren<Animator>();
            if (_animator != null)
            {
                _animator.applyRootMotion = false;
            }
            _playerHealth = GetComponent<PlayerHealth>();
            _yaw = transform.eulerAngles.y;
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        private void Start()
        {
            if (lockCursorOnStart)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            if (InventoryUI.IsInventoryOpen || WorldMapUI.IsWorldMapOpen)
            {
                if (_animator != null)
                {
                    _animator.SetBool(IsRunningHash, false);
                    _animator.speed = 1f;
                }
                return;
            }

            UpdateCursorAndCameraInput();

            if (_isDead)
            {
                if (_controller != null && _controller.enabled)
                {
                    if (_controller.isGrounded && _velocity.y < 0f)
                    {
                        _velocity.y = -2f;
                    }
                    _velocity.y += gravity * Time.deltaTime;
                    _controller.Move(_velocity * Time.deltaTime);
                }
                return;
            }

            bool isAttackLocked = Time.time < _attackLockEndTime;

            UpdateLockOnInputAndValidation();

            if (_isDodging)
            {
                if (Time.time >= _dodgeEndTime)
                {
                    _isDodging = false;
                    if (_animator != null)
                    {
                        _animator.speed = 1f;
                    }
                }
                else
                {
                    Vector3 dodgeMove = ClampHorizontalMoveToTerrain(_dodgeDirection * (dodgeSpeed * Time.deltaTime));
                    _controller.Move(dodgeMove);

                    if (_controller.isGrounded && _velocity.y < 0f)
                    {
                        _velocity.y = -2f;
                    }
                    _velocity.y += gravity * Time.deltaTime;
                    _controller.Move(_velocity * Time.deltaTime);

                    if (_animator != null)
                    {
                        _animator.SetBool(IsRunningHash, false);
                        _animator.speed = dodgeAnimationSpeed;
                    }
                    return;
                }
            }

            Vector2 input = isAttackLocked ? Vector2.zero : ReadMovementInput();
            Vector3 inputDir = new Vector3(input.x, 0f, input.y);
            Vector3 moveDir = inputDir.sqrMagnitude > 0.01f
                ? (Quaternion.Euler(0f, _yaw, 0f) * inputDir).normalized
                : Vector3.zero;

            if (_controller.isGrounded && !isAttackLocked && Keyboard.current != null && Keyboard.current[dodgeKey].wasPressedThisFrame && Time.time >= _nextDodgeTime)
            {
                if (_playerHealth == null || _playerHealth.HasEnoughStamina(dodgeStaminaCost))
                {
                    if (_playerHealth != null)
                    {
                        _playerHealth.ConsumeStamina(dodgeStaminaCost);
                    }
                    StartDodge(moveDir);
                    return;
                }
                else
                {
                    _playerHealth.NotifyInsufficientStamina();
                }
            }

            bool wantsSprint = !isAttackLocked
                && moveDir.sqrMagnitude > 0.01f
                && Keyboard.current != null
                && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

            if (_controller.isGrounded)
            {
                _isSprinting = wantsSprint && (_playerHealth == null || _playerHealth.ConsumeStamina(staminaDrainPerSecond * Time.deltaTime));
            }
            else
            {
                _isSprinting = wantsSprint && (_playerHealth == null || _playerHealth.CurrentStamina > 0.01f);
            }
            float activeSpeed = _isSprinting ? sprintSpeed : moveSpeed;

            if (moveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }
            else if (IsLockedOn)
            {
                Vector3 toLocked = _lockedTarget.transform.position - transform.position;
                toLocked.y = 0f;
                if (toLocked.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toLocked.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
                }
            }

            if (_controller.isGrounded && _velocity.y < 0f)
            {
                _velocity.y = -2f;
                _isSprintLeaping = false;
                _airLeapVelocity = Vector3.zero;
            }

            Vector3 horizontalVelocity = _isSprintLeaping
                ? _airLeapVelocity
                : moveDir * activeSpeed;

            if (_isSprintLeaping)
            {
                _airLeapVelocity = Vector3.Lerp(_airLeapVelocity, moveDir * sprintJumpBoostSpeed, 0.5f * Time.deltaTime);
            }

            Vector3 horizontalMove = ClampHorizontalMoveToTerrain(horizontalVelocity * Time.deltaTime);
            _controller.Move(horizontalMove);

            if (_controller.isGrounded && !isAttackLocked && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                bool canSprintLeap = wantsSprint && (_playerHealth == null || sprintJumpStaminaCost <= 0f || _playerHealth.ConsumeStamina(sprintJumpStaminaCost));
                float activeJumpHeight = canSprintLeap ? jumpHeight * sprintJumpHeightMultiplier : jumpHeight;
                _velocity.y = Mathf.Sqrt(activeJumpHeight * -2f * gravity);

                if (canSprintLeap)
                {
                    Vector3 leapDir = moveDir.sqrMagnitude > 0.01f ? moveDir : transform.forward;
                    _airLeapVelocity = leapDir * sprintJumpBoostSpeed;
                    _isSprintLeaping = true;
                }

                if (_animator != null)
                {
                    _animator.ResetTrigger(JumpHash);
                    _animator.CrossFadeInFixedTime("Jumping", 0.05f, 0);
                }
            }

            if (Time.time >= _nextAttackTime && IsAttackPressed())
            {
                _nextAttackTime = Time.time + attackCooldown;
                _attackLockEndTime = Time.time + attackMoveLockDuration;
                if (_animator != null)
                {
                    _animator.SetTrigger(AttackHash);
                }
                StartCoroutine(PerformMeleeHitAfterDelay());
            }

            _velocity.y += gravity * Time.deltaTime;
            _controller.Move(_velocity * Time.deltaTime);

            if (_animator != null)
            {
                bool isRunning = moveDir.sqrMagnitude > 0.01f;
                _animator.SetBool(IsRunningHash, isRunning);
                _animator.speed = isRunning && _isSprinting ? sprintAnimSpeed : 1f;
            }
        }

        private void LateUpdate()
        {
            if (cameraTransform == null) return;

            if (IsLockedOn && !_isDead)
            {
                Vector3 toTarget = _lockedTarget.transform.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.01f)
                {
                    float targetYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
                    _yaw = Mathf.LerpAngle(_yaw, targetYaw, lockOnCameraTurnSpeed * Time.deltaTime);
                }
            }

            Quaternion camRotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = transform.position + Vector3.up * cameraPivotHeight;
            Vector3 desiredPos = pivot - (camRotation * Vector3.forward) * cameraDistance;

            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                float minCamY = terrain.SampleHeight(desiredPos) + terrain.transform.position.y + 0.35f;
                if (desiredPos.y < minCamY)
                {
                    desiredPos.y = minCamY;
                }
            }

            cameraTransform.position = desiredPos;
            cameraTransform.LookAt(pivot);
        }

        private void UpdateCursorAndCameraInput()
        {
            if (lockCursorOnStart && Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                return;
            }

            if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                _yaw += delta.x * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
            }
        }

        private IEnumerator PerformMeleeHitAfterDelay()
        {
            yield return new WaitForSeconds(attackHitDelay);
            if (_isDead) yield break;

            Vector3 hitCenter = transform.position + transform.forward * 1.15f + Vector3.up * 1.0f;
            Collider[] hits = Physics.OverlapSphere(hitCenter, attackRange * 0.7f);
            var hitMonsters = new System.Collections.Generic.HashSet<MonsterController>();
            Vector3 eyeOrigin = transform.position + Vector3.up * 1.1f;
            foreach (Collider hit in hits)
            {
                MonsterController monster = hit.GetComponentInParent<MonsterController>();
                if (monster != null && !monster.IsDead && hitMonsters.Add(monster))
                {
                    Vector3 targetPoint = hit.bounds.center;
                    if (!IsBlockedByObstacle(eyeOrigin, targetPoint, monster.transform))
                    {
                        monster.TakeDamage(attackDamage);
                    }
                }
            }
        }

        private void StartDodge(Vector3 moveDir)
        {
            _isDodging = true;
            _isSprinting = false;
            _dodgeEndTime = Time.time + dodgeDuration;
            _nextDodgeTime = Time.time + dodgeCooldown;
            _dodgeDirection = moveDir.sqrMagnitude > 0.01f ? moveDir.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(_dodgeDirection, Vector3.up);

            if (_animator != null)
            {
                _animator.ResetTrigger(AttackHash);
                _animator.speed = dodgeAnimationSpeed;
                _animator.SetTrigger(DodgeHash);
            }

            StartCoroutine(DodgeIFrameRoutine());
        }

        private IEnumerator DodgeIFrameRoutine()
        {
            if (_playerHealth == null || dodgeIFrameDuration <= 0f) yield break;
            _playerHealth.SetInvulnerable(true);
            yield return new WaitForSeconds(dodgeIFrameDuration);
            _playerHealth.SetInvulnerable(false);
        }

        private void UpdateLockOnInputAndValidation()
        {
            if (_lockedTarget != null)
            {
                float maxDist = lockOnRange * 1.25f;
                if (_lockedTarget.IsDead || !_lockedTarget.gameObject.activeInHierarchy ||
                    (_lockedTarget.transform.position - transform.position).sqrMagnitude > maxDist * maxDist)
                {
                    _lockedTarget = null;
                }
            }

            if (Keyboard.current == null) return;

            if (Keyboard.current[lockOnKey].wasPressedThisFrame)
            {
                if (IsLockedOn)
                {
                    _lockedTarget = null;
                }
                else
                {
                    _lockedTarget = FindBestLockOnTarget(null);
                }
            }
            else if (IsLockedOn && Keyboard.current[switchTargetKey].wasPressedThisFrame)
            {
                MonsterController next = FindBestLockOnTarget(_lockedTarget);
                if (next != null)
                {
                    _lockedTarget = next;
                }
            }
        }

        private MonsterController FindBestLockOnTarget(MonsterController exclude)
        {
            MonsterController[] monsters = FindObjectsByType<MonsterController>(FindObjectsSortMode.None);
            MonsterController best = null;
            float bestSqrDist = lockOnRange * lockOnRange;
            Vector3 eyeOrigin = transform.position + Vector3.up * 1.4f;

            foreach (MonsterController monster in monsters)
            {
                if (monster == null || monster == exclude || monster.IsDead || !monster.gameObject.activeInHierarchy)
                {
                    continue;
                }

                float sqrDist = (monster.transform.position - transform.position).sqrMagnitude;
                if (sqrDist > bestSqrDist) continue;

                Vector3 targetPoint = monster.transform.position + Vector3.up * 1.2f;
                if (IsBlockedByObstacle(eyeOrigin, targetPoint, monster.transform)) continue;

                bestSqrDist = sqrDist;
                best = monster;
            }

            return best;
        }

        private bool IsBlockedByObstacle(Vector3 origin, Vector3 targetPoint, Transform targetRoot)
        {
            Vector3 dir = targetPoint - origin;
            float dist = dir.magnitude;
            if (dist <= 0.1f) return false;

            RaycastHit[] hits = Physics.RaycastAll(origin, dir / dist, dist, ~0, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in hits)
            {
                Transform t = hit.transform;
                if (t == transform || t.IsChildOf(transform)) continue;
                if (targetRoot != null && (t == targetRoot || t.IsChildOf(targetRoot))) continue;
                return true;
            }
            return false;
        }

        private Vector3 ClampHorizontalMoveToTerrain(Vector3 horizontalMove)
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null || terrain.terrainData == null) return horizontalMove;

            Vector3 terrainPos = terrain.transform.position;
            Vector3 terrainSize = terrain.terrainData.size;

            float minX = terrainPos.x + mapEdgeMargin;
            float maxX = terrainPos.x + terrainSize.x - mapEdgeMargin;
            float minZ = terrainPos.z + mapEdgeMargin;
            float maxZ = terrainPos.z + terrainSize.z - mapEdgeMargin;

            Vector3 pos = transform.position;
            float clampedX = Mathf.Clamp(pos.x + horizontalMove.x, minX, maxX);
            float clampedZ = Mathf.Clamp(pos.z + horizontalMove.z, minZ, maxZ);

            return new Vector3(clampedX - pos.x, horizontalMove.y, clampedZ - pos.z);
        }

        private static Vector2 ReadMovementInput()
        {
            if (Keyboard.current == null) return Vector2.zero;

            float x = 0f;
            float y = 0f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) y -= 1f;
            return new Vector2(x, y);
        }

        private static bool IsAttackPressed()
        {
            bool mouseAttack = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool keyAttack = Keyboard.current != null && (Keyboard.current.jKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame);
            return mouseAttack || keyAttack;
        }
    }
}
