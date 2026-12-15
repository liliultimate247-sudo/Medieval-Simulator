using System.Collections;
using MedievalSimulator.UI;
using UnityEngine;

namespace MedievalSimulator.Player
{
    /// <summary>
    /// Tracks player health, plays the death animation when health reaches zero,
    /// and transitions to the DeathScreen scene after a short delay.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth = 100f;

        [Header("Mana")]
        [SerializeField] private float maxMana = 100f;
        [SerializeField] private float currentMana = 100f;
        [SerializeField] private float manaRegenPerSecond = 4f;

        [Header("Stamina")]
        [SerializeField] private float maxStamina = 250f;
        [SerializeField] private float currentStamina = 250f;
        [SerializeField] private float staminaRegenPerSecond = 72f;
        [SerializeField] private float staminaRegenDelay = 0.5f;

        [Header("Death")]
        [SerializeField] private float deathScreenDelay = 2.2f;
        [SerializeField] private bool loadDeathScreenOnDeath = true;

        private Animator _animator;
        private ThirdPersonPlayerController _controller;
        private CharacterController _characterController;
        private bool _isDead;
        private bool _isInvulnerable;
        private float _lastStaminaUseTime = -10f;
        private float _lastInsufficientStaminaTime = -10f;
        private float _deathTime;
        private Transform _hipsBone;
        private static readonly int DieHash = Animator.StringToHash("Die");

        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public float MaxMana => maxMana;
        public float CurrentMana => currentMana;
        public float MaxStamina => maxStamina;
        public float CurrentStamina => currentStamina;
        public bool IsDead => _isDead;
        public bool IsInvulnerable => _isInvulnerable;
        public float LastInsufficientStaminaTime => _lastInsufficientStaminaTime;

        public void SetInvulnerable(bool invulnerable)
        {
            _isInvulnerable = invulnerable;
        }

        public bool HasEnoughStamina(float amount)
        {
            return !_isDead && currentStamina >= amount;
        }

        public void NotifyInsufficientStamina()
        {
            _lastInsufficientStaminaTime = Time.time;
        }

        private void Awake()
        {
            _animator = GetComponentInChildren<Animator>();
            _controller = GetComponent<ThirdPersonPlayerController>();
            _characterController = GetComponent<CharacterController>();
            if (_animator != null && _animator.isHuman)
            {
                _hipsBone = _animator.GetBoneTransform(HumanBodyBones.Hips);
            }
            currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
            currentMana = Mathf.Clamp(currentMana, 0f, maxMana);
            currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
        }

        private void Update()
        {
            if (_isDead) return;

            if (manaRegenPerSecond > 0f && currentMana < maxMana)
            {
                currentMana = Mathf.Min(maxMana, currentMana + manaRegenPerSecond * Time.deltaTime);
            }

            if (staminaRegenPerSecond > 0f && Time.time >= _lastStaminaUseTime + staminaRegenDelay && currentStamina < maxStamina)
            {
                currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenPerSecond * Time.deltaTime);
            }
        }

        public bool ConsumeStamina(float amount)
        {
            if (_isDead || amount <= 0f) return false;
            if (currentStamina <= 0.01f) return false;

            currentStamina = Mathf.Max(0f, currentStamina - amount);
            _lastStaminaUseTime = Time.time;
            return true;
        }

        public bool TryUseMana(float amount)
        {
            if (_isDead || amount <= 0f) return false;
            if (currentMana < amount) return false;

            currentMana = Mathf.Max(0f, currentMana - amount);
            return true;
        }

        public void RestoreMana(float amount)
        {
            if (_isDead || amount <= 0f) return;
            currentMana = Mathf.Min(maxMana, currentMana + amount);
        }

        public void TakeDamage(float amount)
        {
            if (_isDead || _isInvulnerable || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        public void Heal(float amount)
        {
            if (_isDead || amount <= 0f) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        }

        private void Die()
        {
            if (_isDead) return;
            _isDead = true;
            _deathTime = Time.time;

            if (_controller != null)
            {
                _controller.SetDead(true);
            }

            if (_characterController != null)
            {
                _characterController.enabled = false;
            }

            if (_animator != null)
            {
                _animator.speed = 1f;
                _animator.SetTrigger(DieHash);
            }

            if (loadDeathScreenOnDeath)
            {
                StartCoroutine(LoadDeathScreenAfterDelay());
            }
        }

        private void LateUpdate()
        {
            if (!_isDead) return;

            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) return;

            Vector3 pos = transform.position;
            float groundY = terrain.SampleHeight(pos) + terrain.transform.position.y;

            if (pos.y > groundY)
            {
                pos.y = Mathf.MoveTowards(pos.y, groundY, 12f * Time.deltaTime);
            }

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

        private IEnumerator LoadDeathScreenAfterDelay()
        {
            yield return new WaitForSeconds(deathScreenDelay);
            SceneFlowManager.LoadDeathScreen();
        }
    }
}
