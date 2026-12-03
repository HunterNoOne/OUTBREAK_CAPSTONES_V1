using System.Collections;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    public class StrongHealBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_strong_heal";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var playerState = user.GetComponent<PlayerState>() ?? user.GetComponentInChildren<PlayerState>();
            if (playerState == null) return false;

            bool isInjured = playerState.DamagePercentage > 0.01f;
            bool isBleeding = playerState.CurrentDisease == DiseaseType.Bleeding;
            bool hasFever = playerState.HasTemporaryStatus(TemporaryStatusEffect.Fever) || playerState.GetTemporaryLevel(TemporaryStatusEffect.Fever) > 0;
            bool hasInfection = playerState.InfectionExposure > 0.01f || playerState.InfectionLevel > 0;

            if (!isInjured && !isBleeding && !hasFever && !hasInfection)
            {
                ItemToastNotificationUI.ShowNotification("Vital signs are optimal, Advanced Healing Medicine not required!");
                return false;
            }

            float effectiveMultiplier = Mathf.Max(0.78f, playerState.HealingReceivedMultiplier);
            float instantHeal = 70f * effectiveMultiplier;
            playerState.DamagePercentage = Mathf.Max(0f, playerState.DamagePercentage - instantHeal);

            playerState.StopBleeding();
            playerState.ReduceFever(1);
            playerState.ReduceInfectionExposure(40f);

            var coroutineHost = user.GetComponent<MonoBehaviour>();
            if (coroutineHost != null)
            {
                coroutineHost.StartCoroutine(RegenRoutine(playerState, 15f, 2f));
            }

            PlayMedicineSFX(user);

            string toastText = "+ Used Advanced Healing Medicine (+70 HP & Cell Regeneration)";
            ItemToastNotificationUI.ShowNotification(toastText, Color.green);
            ItemToastNotificationUI.ShowToast(toastText, itemData != null ? itemData.icon : null);

            StatusBuffHUD.TriggerRegenBuff(15f);

            return true;
        }

        private static IEnumerator RegenRoutine(PlayerState playerState, float duration, float hpPerSecond)
        {
            float elapsed = 0f;
            float tickInterval = 0.5f;
            var wait = new WaitForSeconds(tickInterval);
            float healPerTick = hpPerSecond * tickInterval;

            while (elapsed < duration)
            {
                yield return wait;
                elapsed += tickInterval;

                if (playerState == null || playerState.IsIncapacitated || playerState.IsInfected)
                    yield break;

                if (playerState.DamagePercentage > 0f)
                {
                    playerState.DamagePercentage = Mathf.Max(0f, playerState.DamagePercentage - healPerTick);
                }
            }
        }

        private void PlayMedicineSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>();
            if (audioSource == null) audioSource = user.AddComponent<AudioSource>();

            var clip = Resources.Load<AudioClip>("Audio/Pills") 
                    ?? Resources.Load<AudioClip>("Audio/Medkit") 
                    ?? Resources.Load<AudioClip>("Dùng Băng Gạc")
                    ?? Resources.Load<AudioClip>("Audio/Injection");

            if (clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
