using Outbreak.Interaction;
using OUTBREAK.Lobby.QuizBattle;
using UnityEngine;

namespace OUTBREAK.Interaction
{
    [RequireComponent(typeof(Collider))]
    public class LobbyQuizBattleInteractable : MonoBehaviour, ILocalClientInteractable
    {
        [SerializeField] private int stationIndex = 0;
        [SerializeField] private string interactionPrompt = "Open Quiz Battle";
        [SerializeField] private QuizBattleController quizBattleController;

        public int StationIndex => stationIndex;
        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        public string GetInteractionPrompt(PlayerController player)
        {
            return CanInteract(player) ? interactionPrompt : string.Empty;
        }

        public bool CanInteract(PlayerController player)
        {
            var ctrl = ResolveController();
            if (ctrl == null || ctrl.gameObject.activeInHierarchy) return false;
            var bridge = QuizBattleNetworkBridge.Instance;
            return bridge == null || !bridge.IsStationOccupied(stationIndex);
        }

        public void OnInteract(PlayerController player) => OpenQuizBattle(player);
        public void OnLocalInteract(PlayerController player) => OpenQuizBattle(player);
        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }

        private void OpenQuizBattle(PlayerController player)
        {
            var ctrl = ResolveController();
            if (ctrl != null) ctrl.Open(player, stationIndex);
        }

        private QuizBattleController ResolveController()
        {
            if (quizBattleController == null)
                quizBattleController = FindAnyObjectByType<QuizBattleController>(FindObjectsInactive.Include);
            return quizBattleController;
        }
    }
}
