using Fusion;
using UnityEngine;
using Outbreak.Interaction;
using System.Collections.Generic;

namespace Outbreak.Infected
{
    public class InfectedInteractionDetector : NetworkBehaviour
    {
        [Header("Sniff Settings")]
        [SerializeField] private float sniffRadius = 30f;
        [SerializeField] private float sniffCooldown = 15f;
        [SerializeField] private float sniffDuration = 5f;
        [SerializeField] private LayerMask playerLayer;

        [Networked] private TickTimer sniffTimer { get; set; }
        
        private Animator _animator;
        private static readonly int AnimSniffHash = Animator.StringToHash("Sniff");

        private float localSniffRemaining = 0f;
        private List<InteractableOutline> currentlyOutlinedPlayers = new List<InteractableOutline>();

        private void Awake()
        {
            _animator = InfectedAnimatorResolver.Find(gameObject);
        }

        public override void FixedUpdateNetwork()
        {
            if (!GetInput(out NetworkInputData inputData)) return;

            if (!HasStateAuthority) return;

            // Dùng nút Tương tác (E) làm kỹ năng Sniff
            if (inputData.Interact && sniffTimer.ExpiredOrNotRunning(Runner))
            {
                sniffTimer = TickTimer.CreateFromSeconds(Runner, sniffCooldown);
                if (_animator != null) _animator.SetTrigger(AnimSniffHash);
                
                // Yêu cầu Client kích hoạt viền sáng
                RPC_TriggerSniffVision();
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_TriggerSniffVision()
        {
            // Chỉ người cầm Infe này mới thấy hiệu ứng
            if (HasInputAuthority)
            {
                localSniffRemaining = sniffDuration;
            }
        }

        private static Collider[] _sniffOverlapBuffer = new Collider[32];

        private void Update()
        {
            if (localSniffRemaining > 0f)
            {
                localSniffRemaining -= Time.deltaTime;
                
                // Highlight liên tục những người trong bán kính mà không cấp phát GC mỗi frame
                int hitCount = Physics.OverlapSphereNonAlloc(transform.position, sniffRadius, _sniffOverlapBuffer, playerLayer);
                if (hitCount >= _sniffOverlapBuffer.Length)
                {
                    _sniffOverlapBuffer = new Collider[_sniffOverlapBuffer.Length * 2];
                    hitCount = Physics.OverlapSphereNonAlloc(transform.position, sniffRadius, _sniffOverlapBuffer, playerLayer);
                }

                for (int i = 0; i < hitCount; i++)
                {
                    Collider hit = _sniffOverlapBuffer[i];
                    if (hit == null) continue;
                    if (hit.gameObject == gameObject) continue;
                    if (hit.transform.IsChildOf(transform)) continue;
                    
                    var outline = hit.GetComponentInParent<InteractableOutline>();
                    if (outline == null) outline = hit.GetComponentInChildren<InteractableOutline>(true);

                    if (outline != null && !currentlyOutlinedPlayers.Contains(outline))
                    {
                        outline.EnableOutline();
                        currentlyOutlinedPlayers.Add(outline);
                    }
                }

                if (localSniffRemaining <= 0f)
                {
                    ClearAllOutlines();
                }
            }
        }

        private void ClearAllOutlines()
        {
            foreach (var outline in currentlyOutlinedPlayers)
            {
                if (outline != null)
                {
                    outline.DisableOutline();
                }
            }
            currentlyOutlinedPlayers.Clear();
        }

        private void OnDisable()
        {
            ClearAllOutlines();
        }
    }
}
