using System.Collections;
using MedievalSimulator.Items;
using MedievalSimulator.Player;
using UnityEngine;

namespace MedievalSimulator.Monster
{
    /// <summary>
    /// Monster AI and combat controller: idles at a distance, chases the player,
    /// plays attack animations when in range, and plays death animation when health reaches zero.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class MonsterController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Health")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth = 100f;
        [SerializeField] private float destroyAfterDeathDelay = 4.5f;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 3.8f;
        [SerializeField] private float rotationSpeed = 8f;
        [SerializeField] private float detectionRange = 55f;
        [SerializeField] private float stopDistance = 2.0f;
        [SerializeField] private float gravity = -18f;

        [Header("Combat")]
        [SerializeField] private float attackDamage = 15f;
        [SerializeField] private float attackCooldown = 1.5f;

        private CharacterController _controller;
        private Animator _animator;
        private Vector3 _velocity;
        private float _nextTargetSearchTime;
        private float _nextAttackTime;
        private PlayerHealth _targetHealth;
        private bool _isDead;
        private float _deathTime;
        private Transform _hipsBone;

        private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int DieHash = Animator.StringToHash("Die");

        public bool IsDead => _isDead;
        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            _targetHealth = newTarget != null ? newTarget.GetComponent<PlayerHealth>() : null;
        }

        public void TakeDamage(float amount)
        {
            if (_isDead || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _animator = GetComponentInChildren<Animator>();
            currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
            if (GetComponent<MonsterHealthBar>() == null)
            {
                gameObject.AddComponent<MonsterHealthBar>();
            }
            if (_animator != null && _animator.isHuman)
            {
                _hipsBone = _animator.GetBoneTransform(HumanBodyBones.Hips);
            }
            TryFindPlayer();
        }

        private void Update()
        {
            if (_isDead) return;

            if (target == null && Time.time >= _nextTargetSearchTime)
            {
                _nextTargetSearchTime = Time.time + 0.5f;
                TryFindPlayer();
            }

            bool isRunning = false;
            Vector3 moveDir = Vector3.zero;

            if (target != null)
            {
                Vector3 toTarget = target.position - transform.position;
                toTarget.y = 0f;
                float sqrDistance = toTarget.sqrMagnitude;

                if (sqrDistance <= detectionRange * detectionRange && sqrDistance > stopDistance * stopDistance)
                {
                    moveDir = toTarget.normalized;
                    isRunning = true;

                    Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
                }
                else if (sqrDistance <= (stopDistance + 0.5f) * (stopDistance + 0.5f))
                {
                    if (toTarget.sqrMagnitude > 0.001f)
                    {
                        Quaternion targetRot = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
                    }

                    if (_targetHealth == null)
                    {
                        _targetHealth = target.GetComponent<PlayerHealth>();
                    }

                    if (_targetHealth != null && !_targetHealth.IsDead && Time.time >= _nextAttackTime)
                    {
                        _nextAttackTime = Time.time + attackCooldown;
                        if (_animator != null)
                        {
                            _animator.SetTrigger(AttackHash);
                        }
                        _targetHealth.TakeDamage(attackDamage);
                    }
                }
            }

            if (isRunning)
            {
                _controller.Move(moveDir * (moveSpeed * Time.deltaTime));
            }

            if (_controller.isGrounded && _velocity.y < 0f)
            {
                _velocity.y = -2f;
            }

            _velocity.y += gravity * Time.deltaTime;
            _controller.Move(_velocity * Time.deltaTime);

            if (_animator != null)
            {
                _animator.SetBool(IsRunningHash, isRunning);
            }
        }

        private void Die()
        {
            if (_isDead) return;
            _isDead = true;
            _deathTime = Time.time;

            if (_controller != null)
            {
                _controller.enabled = false;
            }

            if (_animator != null)
            {
                _animator.speed = 1f;
                _animator.ResetTrigger(AttackHash);
                _animator.SetBool(IsRunningHash, false);
                _animator.SetTrigger(DieHash);
                _animator.CrossFadeInFixedTime("Death", 0.08f, 0);
            }

            int coinCount = Random.Range(2, 6);
            GoldCoinPickup.SpawnCoins(transform.position + Vector3.up * 1.1f, coinCount);

            if (destroyAfterDeathDelay > 0f)
            {
                StartCoroutine(DestroyAfterDelay());
            }
        }

        private void LateUpdate()
        {
            if (!_isDead) return;

            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) return;

            Vector3 pos = transform.position;
            float groundY = terrain.SampleHeight(pos) + terrain.transform.position.y;

            // Ensure root drops to terrain if monster died mid-air or on a slope
            if (pos.y > groundY)
            {
                pos.y = Mathf.MoveTowards(pos.y, groundY, 12f * Time.deltaTime);
            }

            // After the fall portion of the death animation, ensure hips rest on the ground instead of hovering
            if (Time.time - _deathTime > 0.55f && _hipsBone != null)
            {
                float targetHipY = groundY + 0.14f;
                if (_hipsBone.position.y > targetHipY + 0.04f)
                {
                    float excess = _hipsBone.position.y - targetHipY;
                    pos.y -= Mathf.Min(excess, 6f * Time.deltaTime);
                }
            }

            transform.position = pos;
        }

        private IEnumerator DestroyAfterDelay()
        {
            yield return new WaitForSeconds(destroyAfterDeathDelay);
            Destroy(gameObject);
        }

        private void TryFindPlayer()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj == null)
            {
                playerObj = GameObject.Find("Player");
            }

            if (playerObj != null)
            {
                SetTarget(playerObj.transform);
            }
        }
    }
}
