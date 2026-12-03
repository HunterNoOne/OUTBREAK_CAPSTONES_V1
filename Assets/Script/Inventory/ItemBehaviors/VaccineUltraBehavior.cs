using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    public class VaccineUltraBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_vaccine_ultra";
        public string ItemId => ItemIdValue;

        public const float InjectionRange = 1.8f;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            Ray ray = Camera.main != null
                ? Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
                : new Ray(user.transform.position + Vector3.up * 1.4f, user.transform.forward);

            if (!Physics.Raycast(ray, out RaycastHit hit, InjectionRange, ~0, QueryTriggerInteraction.Ignore))
            {
                ItemToastNotificationUI.ShowNotification("No infected target within range (1.8m)!");
                return false;
            }

            var targetState = hit.collider.GetComponentInParent<PlayerState>();
            var targetInfectedAbility = hit.collider.GetComponentInParent<InfectedAbilityController>();
            var targetInfectedCtrl = hit.collider.GetComponentInParent<Outbreak.Infected.InfectedController>();

            bool isInfectedTarget = (targetState != null && targetState.IsInfected)
                                 || (targetInfectedAbility != null)
                                 || (targetInfectedCtrl != null);

            if (!isInfectedTarget)
            {
                ItemToastNotificationUI.ShowNotification("Target ahead is not an infected entity!");
                return false;
            }

            if (targetState != null && targetState.IsInfected)
            {
                targetState.CureInfected();
            }

            if (targetInfectedCtrl != null)
            {
                targetInfectedCtrl.ApplyKnockback(Vector3.up * 2f, 5f);
            }

            PlayInjectionSFX(user);

            int activeInfectedCount = 0;
            var playerStates = Object.FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            foreach (var ps in playerStates)
            {
                if (ps != null && ps.gameObject.activeInHierarchy && ps.gameObject != hit.collider.gameObject && ps.IsInfected)
                {
                    activeInfectedCount++;
                }
            }

            var remainingInfectedList = Object.FindObjectsByType<InfectedAbilityController>(FindObjectsSortMode.None);
            foreach (var inf in remainingInfectedList)
            {
                if (inf != null && inf.gameObject.activeInHierarchy && inf.gameObject != hit.collider.gameObject && inf.GetComponent<PlayerState>() == null)
                {
                    activeInfectedCount++;
                }
            }

            if (activeInfectedCount <= 0)
            {
                var taskMgr = Outbreak.Game.TaskManager.Instance;
                if (taskMgr != null)
                {
                    taskMgr.TriggerGameWin();
                }
                else
                {
                    WinScreenUI.GetOrCreate().Show(MatchOutcome.ContainmentWin);
                }

                ItemToastNotificationUI.ShowNotification("🎉 MASTER VACCINE ADMINISTERED: FACILITY LIBERATED! VICTORY!");
            }
            else
            {
                ItemToastNotificationUI.ShowNotification($"💉 Purified 1 infected entity! Remaining: {activeInfectedCount}");
            }

            ItemToastNotificationUI.ShowToast("Used Master Vaccine!", itemData != null ? itemData.icon : null);
            return true;
        }

        private void PlayInjectionSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>();
            if (audioSource == null) audioSource = user.AddComponent<AudioSource>();

            var clip = Resources.Load<AudioClip>("Audio/Injection") ?? Resources.Load<AudioClip>("Dùng Băng Gạc");
            if (clip != null) audioSource.PlayOneShot(clip);
        }
    }
}
