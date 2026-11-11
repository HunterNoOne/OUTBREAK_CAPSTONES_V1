using OUTBREAK.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class InfectedEvolutionHUD : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text stageTitle;
    [SerializeField] private TMP_Text fantasyText;
    [SerializeField] private Image evolutionFill;
    [SerializeField] private TMP_Text pointsText;
    [SerializeField] private TMP_Text nextText;
    [SerializeField] private GameObject holdGroup;
    [SerializeField] private Image holdFill;

    private PlayerState _source;

    public void Bind(PlayerState source)
    {
        _source = source;
        Refresh();
    }

    private void Update()
    {
        Refresh();
    }

    private void Refresh()
    {
        bool show = _source != null && _source.Object != null && _source.Object.IsValid
            && _source.IsNetworkReady && _source.IsInfected && _source.HasInputAuthority
            && !InLobby();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = !show ? 0f : InfectedSkillPickHUD.IsChoosingSkill ? 0.16f : 1f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
        if (!show)
            return;

        InfectedEvolutionStep current = InfectedEvolutionTable.Get(_source.EvolutionStage);
        if (stageTitle != null)
            stageTitle.text = current.Title;
        if (fantasyText != null)
            fantasyText.text = current.Fantasy;

        bool hasNext = InfectedEvolutionTable.TryGetNext(_source.EvolutionStage, out InfectedEvolutionStep next);
        if (evolutionFill != null)
            evolutionFill.fillAmount = hasNext
                ? Mathf.Clamp01(_source.EvolutionPoints / Mathf.Max(1f, next.PointsToEnter))
                : 1f;
        bool ready = hasNext && _source.CanAdvanceEvolution(out _);
        if (pointsText != null)
            pointsText.text = hasNext
                ? ready
                    ? $"{Mathf.FloorToInt(_source.EvolutionPoints)} EP · SẴN SÀNG"
                    : $"{Mathf.FloorToInt(_source.EvolutionPoints)} / {Mathf.FloorToInt(next.PointsToEnter)} EP"
                : $"{Mathf.FloorToInt(_source.EvolutionPoints)} EP";
        if (nextText != null)
            nextText.text = hasNext ? $"Tiếp theo  ·  {next.Title}" : "Đã đạt Chủng Trội";

        if (holdGroup != null)
            holdGroup.SetActive(ready);
        if (holdFill != null)
            holdFill.fillAmount = ready ? Mathf.Clamp01(_source.EvolutionHold / InfectedEvolutionTable.HoldSeconds) : 0f;
    }

    private static bool InLobby()
    {
        return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Contains("Lobby");
    }
}
