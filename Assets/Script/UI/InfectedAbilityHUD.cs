using OUTBREAK.Game;
using Outbreak.Game;
using UnityEngine;
using UnityEngine.UI;

public sealed class InfectedAbilityHUD : MonoBehaviour
{
    public const string ResourcePath = "UI/InfectedAbilityHUD";
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform safeArea;
    [SerializeField] private Text scentText;
    [SerializeField] private InfectedAbilitySlotUI feverSlot;
    [SerializeField] private InfectedAbilitySlotUI incubationSlot;
    [SerializeField] private InfectedAbilitySlotUI paralysisSlot;
    [SerializeField] private InfectedAbilitySlotUI outbreakSlot;
    [SerializeField] private Image[] outbreakEdges;

    private InfectedAbilityController _source;
    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;
    private readonly System.Collections.Generic.List<GameObject> _noisePulses = new();

    public static InfectedAbilityHUD Create(InfectedAbilityController source)
    {
        InfectedAbilityHUD prefab = Resources.Load<InfectedAbilityHUD>(ResourcePath);
        if (prefab == null)
        {
            Debug.LogError("Missing Resources/UI/InfectedAbilityHUD prefab. Run OUTBREAK/Setup/Rebuild Infected HUD Prefab.");
            return null;
        }
        InfectedAbilityHUD hud = Instantiate(prefab);
        hud.name = "[Infected Ability HUD]";
        hud._source = source;
        hud.feverSlot.SetIcon(source.FeverIcon);
        hud.incubationSlot.SetIcon(source.IncubationIcon);
        hud.paralysisSlot.SetIcon(source.ParalysisIcon);
        hud.outbreakSlot.SetIcon(source.OutbreakIcon);
        hud.SetVisible(false);
        return hud;
    }

    private void OnEnable() => NoiseManager.OnNoiseReceived += HandleNoiseReceived;

    private void OnDisable()
    {
        NoiseManager.OnNoiseReceived -= HandleNoiseReceived;
        ClearPulses();
    }

    private void Update()
    {
        Rect screenSafeArea = Screen.safeArea;
        Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
        if (safeArea != null && Screen.width > 0 && Screen.height > 0
            && (screenSafeArea != _lastSafeArea || screenSize != _lastScreenSize))
        {
            _lastSafeArea = screenSafeArea;
            _lastScreenSize = screenSize;
            safeArea.anchorMin = new Vector2(screenSafeArea.xMin / Screen.width, screenSafeArea.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(screenSafeArea.xMax / Screen.width, screenSafeArea.yMax / Screen.height);
        }
    }

    public void SetVisible(bool visible)
    {
        if (canvasGroup == null) return;
        if (!visible && canvasGroup.alpha > 0f) ClearPulses();
        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    public void Refresh(InfectedAbilityController source)
    {
        if (source == null) return;
        scentText.text = source.TrackRemaining > 0f ? "KHỨU GIÁC  ·  LẦN THEO DẤU VẾT"
            : source.ScentRevealRemaining > 0f ? "KHỨU GIÁC  ·  KHÔNG PHÁT HIỆN"
            : $"KHỨU GIÁC  ·  {source.ScentCooldownRemaining:0}s";
        feverSlot.Refresh(source.FeverCooldownRemaining, source.FeverCooldown,
            source.SelectedAbility == InfectedAbilitySelection.FeverShot);
        incubationSlot.Refresh(source.IncubationRemaining, source.IncubationInterval, false);
        paralysisSlot.Refresh(source.ParalysisCooldownRemaining, source.ParalysisCooldown,
            source.SelectedAbility == InfectedAbilitySelection.ParalysisStrike);
        outbreakSlot.Refresh(source.OutbreakCooldownRemaining, source.OutbreakCooldown,
            source.IsOutbreakActive, source.OutbreakActiveRemaining / Mathf.Max(0.1f, source.OutbreakDuration));
        float alpha = source.IsOutbreakActive ? 0.12f + Mathf.Sin(Time.unscaledTime * 5f) * 0.04f : 0f;
        foreach (Image edge in outbreakEdges)
        {
            if (edge == null) continue;
            Color color = edge.color;
            color.a = alpha;
            edge.color = color;
        }
    }

    private void HandleNoiseReceived(NoiseEvent noise)
    {
        if (_source == null || _source.Object == null || !_source.Object.IsValid
            || !_source.HasInputAuthority || canvasGroup.alpha < 0.5f) return;
        _noisePulses.RemoveAll(pulse => pulse == null);
        Color color = noise.Type == NoiseType.GeneratorRepairing ? new Color(1f, 0.8f, 0.2f)
            : noise.Type == NoiseType.DoorInteract ? new Color(1f, 0.45f, 0.1f) : new Color(1f, 0.18f, 0.1f);
        _noisePulses.Add(InfectedAbilityVisuals.CreatePulse(noise.Position, color, 2f,
            Mathf.Lerp(1.5f, 3.5f, noise.Intensity)));
    }

    private void ClearPulses()
    {
        foreach (GameObject pulse in _noisePulses) if (pulse != null) Destroy(pulse);
        _noisePulses.Clear();
    }
}
