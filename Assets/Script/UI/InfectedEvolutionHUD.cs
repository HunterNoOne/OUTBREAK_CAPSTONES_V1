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
            && !InLobby()
            && !InfectedSkillPickHUD.IsChoosingSkill;
        if (canvasGroup != null)
        {
            canvasGroup.alpha = show ? 1f : 0f;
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
        float span = hasNext ? Mathf.Max(1f, next.PointsToEnter - current.PointsToEnter) : 1f;
        float into = hasNext ? Mathf.Clamp(_source.EvolutionPoints - current.PointsToEnter, 0f, span) : span;
        if (evolutionFill != null)
            evolutionFill.fillAmount = hasNext ? into / span : 1f;
        if (pointsText != null)
            pointsText.text = hasNext
                ? $"{Mathf.FloorToInt(_source.EvolutionPoints)} / {Mathf.FloorToInt(next.PointsToEnter)} EP"
                : $"{Mathf.FloorToInt(_source.EvolutionPoints)} EP";
        if (nextText != null)
            nextText.text = hasNext ? $"Tiếp theo  ·  {next.Title}" : "Đã đạt Chủng Trội";

        bool ready = hasNext && _source.CanAdvanceEvolution(out _);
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
