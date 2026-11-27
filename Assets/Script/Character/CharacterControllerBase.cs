using Fusion;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Character
{
    /// <summary>
    /// Shared Fusion-networked base class for PlayerController and InfectedController.
    /// Encapsulates cached character components, knockback/stun/detention state,
    /// gravity/grounded helpers, and the NPC detention IMGUI panel.
    /// </summary>
    public abstract class CharacterControllerBase : NetworkBehaviour
    {
        // ── Shared Physics & Knockback Settings ──────────────────────────
        [SerializeField] protected float gravity = -18f;
        [SerializeField, Min(0f)] protected float knockbackImmunityDuration = 0.25f;

        // ── Shared Networked Locomotion & Status State ───────────────────
        [Networked] protected float verticalVelocity { get; set; }
        [Networked] protected Vector3 _knockbackVelocity { get; set; }
        [Networked] protected float _stunTimeRemaining { get; set; }
        [Networked] protected float _npcStunPanelTimeRemaining { get; set; }
        [Networked] protected float _npcDetentionPanelTimeRemaining { get; set; }
        [Networked] protected TickTimer _knockbackImmunityTimer { get; set; }

        public virtual bool IsStunned => _stunTimeRemaining > 0f;
        public float NPCStunPanelTimeRemaining => _npcStunPanelTimeRemaining;
        public float NPCDetentionPanelTimeRemaining => _npcDetentionPanelTimeRemaining;

        // ── Cached Character Components ──────────────────────────────────
        protected CharacterController characterController;
        protected PlayerStamina playerStamina;
        protected PlayerState _playerState;
        protected PlayerStats _playerStats;

        protected virtual void Awake()
        {
            characterController = GetComponent<CharacterController>();
            playerStamina = GetComponent<PlayerStamina>();
            _playerState = GetComponent<PlayerState>();
            _playerStats = GetComponent<PlayerStats>();
        }

        public override void Spawned()
        {
            if (characterController != null)
                characterController.enabled = HasStateAuthority;
        }

        /// <summary>Decrements networked stun and NPC detention panel timers.</summary>
        protected void TickStatusTimers(float deltaTime)
        {
            if (_stunTimeRemaining > 0f)
                _stunTimeRemaining = Mathf.Max(0f, _stunTimeRemaining - deltaTime);
            if (_npcStunPanelTimeRemaining > 0f)
                _npcStunPanelTimeRemaining = Mathf.Max(0f, _npcStunPanelTimeRemaining - deltaTime);
            if (_npcDetentionPanelTimeRemaining > 0f)
                _npcDetentionPanelTimeRemaining = Mathf.Max(0f, _npcDetentionPanelTimeRemaining - deltaTime);
        }

        /// <summary>Damps horizontal knockback velocity towards zero.</summary>
        protected void DecayKnockbackVelocity(float deltaTime, bool isStunned)
        {
            float decayRate = isStunned ? 3f : 20f;
            _knockbackVelocity = Vector3.Lerp(_knockbackVelocity, Vector3.zero, deltaTime * decayRate);
            if (_knockbackVelocity.magnitude < 0.05f)
                _knockbackVelocity = Vector3.zero;
        }

        /// <summary>
        /// Ensures the CharacterController is enabled on authority, checks grounded state,
        /// and clamps downward vertical velocity when grounded.
        /// </summary>
        protected bool EnsureCharacterControllerGrounded()
        {
            if (characterController != null && !characterController.enabled)
                characterController.enabled = true;

            bool isGrounded = characterController != null
                ? characterController.isGrounded
                : transform.position.y <= 0.05f;

            if (isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;

            return isGrounded;
        }

        /// <summary>Integrates gravity into vertical velocity.</summary>
        protected void ApplyGravity(float deltaTime)
        {
            verticalVelocity += gravity * deltaTime;
        }

        /// <summary>Safely teleports a CharacterController-driven character.</summary>
        protected void TeleportCharacter(Vector3 position)
        {
            if (characterController != null)
                characterController.enabled = false;

            transform.position = position;
            verticalVelocity = 0f;

            if (characterController != null)
                characterController.enabled = true;
        }

        /// <summary>Draws the shared IMGUI countdown panel when detained by an NPC.</summary>
        protected void DrawNPCDetentionPanel(string title = "BỊ TRÓI")
        {
            if (NPCDetentionPanelTimeRemaining <= 0f) return;

            const float width = 380f;
            const float height = 98f;
            Rect panel = new Rect((Screen.width - width) * 0.5f, 76f, width, height);

            Color previousColor = GUI.color;
            GUI.color = new Color(0.28f, 0.04f, 0.04f, 0.94f);
            GUI.Box(panel, GUIContent.none);
            GUI.color = previousColor;

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 23,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.4f, 0.25f) }
            };
            GUI.Label(new Rect(panel.x, panel.y + 10f, panel.width, 34f), title, titleStyle);

            GUIStyle timerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                normal = { textColor = Color.white }
            };
            GUI.Label(new Rect(panel.x, panel.y + 49f, panel.width, 30f),
                $"Được thả sau: {Mathf.CeilToInt(NPCDetentionPanelTimeRemaining)} giây", timerStyle);
        }
    }
}
