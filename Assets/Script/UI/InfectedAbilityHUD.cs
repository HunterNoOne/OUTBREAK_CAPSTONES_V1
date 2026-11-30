using OUTBREAK.Game;
using Outbreak.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class InfectedAbilityHUD : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform safeArea;
    [SerializeField] private Text scentText;
    [SerializeField] private Sprite scentIcon;
    [SerializeField] private InfectedAbilitySlotUI scentSlot;
    [SerializeField] private InfectedAbilitySlotUI feverSlot;
    [SerializeField] private InfectedAbilitySlotUI incubationSlot;
    [SerializeField] private InfectedAbilitySlotUI paralysisSlot;
    [SerializeField] private InfectedAbilitySlotUI outbreakSlot;
    [SerializeField] private Image[] outbreakEdges;

    private InfectedAbilityController _source;
    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;
    private RectTransform _panel;
    private bool _layoutReady;
    private bool _scentReady;
    private TMP_Text _notice;
    private float _noticeUntil;
    private readonly System.Collections.Generic.List<GameObject> _noisePulses = new();
    [SerializeField, Range(0.3f, 1.5f)] private float slotScale = 0.75f;
    [SerializeField, Range(0.2f, 1.2f)] private float innateScale = 0.5f;

    private float SlotScale => slotScale;
    private float InnateScale => innateScale;

    private const float SlotWidth = 148f;
    private const float SlotHeight = 176f;
    private const float SlotGap = 8f;

    public static InfectedAbilityHUD Create(InfectedAbilityController source, InfectedAbilityHUD prefab)
    {
        if (prefab == null)
        {
            Debug.LogError("Missing Infected Ability HUD prefab on the infected character.");
            return null;
        }
        InfectedAbilityHUD hud = Instantiate(prefab);
        hud.name = "[Infected Ability HUD]";
        hud._source = source;
        hud.feverSlot.SetIcon(source.FeverIcon);
        hud.incubationSlot.SetIcon(source.IncubationIcon);
        hud.paralysisSlot.SetIcon(source.ParalysisIcon);
        hud.outbreakSlot.SetIcon(source.OutbreakIcon);
        hud.HideLockedSlots();
        hud.FitPanel(0);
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

        if (_notice != null && _notice.gameObject.activeSelf && Time.unscaledTime >= _noticeUntil)
            _notice.gameObject.SetActive(false);
    }

    public void ShowNotice(string message)
    {
        ShowNotice(message, new Color(1f, 0.78f, 0.7f, 1f));
    }

    public void ShowNotice(string message, Color color)
    {
        EnsureNotice();
        _notice.text = message;
        _notice.color = color;
        _notice.alpha = 1f;
        _notice.gameObject.SetActive(true);
        _noticeUntil = Time.unscaledTime + 2.6f;
    }

    private void EnsureNotice()
    {
        if (_notice != null)
            return;

        Transform parent = safeArea != null ? safeArea : transform;
        GameObject noticeObject = new GameObject("ScentNotice", typeof(RectTransform));
        noticeObject.transform.SetParent(parent, false);
        RectTransform rect = noticeObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 292f);
        rect.sizeDelta = new Vector2(720f, 42f);

        _notice = noticeObject.AddComponent<TextMeshProUGUI>();
        _notice.fontSize = 24;
        _notice.fontStyle = FontStyles.Bold;
        _notice.alignment = TextAlignmentOptions.Center;
        _notice.color = new Color(1f, 0.78f, 0.7f, 1f);
        _notice.raycastTarget = false;
        _notice.textWrappingMode = TextWrappingModes.NoWrap;
        _notice.outlineWidth = 0.16f;
        _notice.outlineColor = new Color(0.15f, 0.02f, 0.02f, 0.9f);
        noticeObject.SetActive(false);
    }

    public void SetVisible(bool visible)
    {
        if (canvasGroup == null) return;
        if (!visible && canvasGroup.alpha > 0f) ClearPulses();
        bool choosing = InfectedSkillPickHUD.IsChoosingSkill;
        canvasGroup.alpha = !visible ? 0f : choosing ? 0.16f : 1f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    public void Refresh(InfectedAbilityController source)
    {
        if (source == null) return;
        EnsureScentSlot();
        bool fever = source.ShowFever;
        bool incubation = source.ShowIncubation;
        bool paralysis = source.ShowParalysis;
        bool outbreak = source.ShowOutbreak;
        int skills = (fever ? 1 : 0) + (incubation ? 1 : 0) + (paralysis ? 1 : 0) + (outbreak ? 1 : 0);
        float width = FitPanel(skills);
        float skillSpan = SlotWidth * SlotScale + SlotGap;
        float innateSpan = SlotWidth * InnateScale + SlotGap;
        float cursor = width - 12f - (skills * skillSpan + innateSpan - SlotGap);
        if (PlaceSlot(feverSlot, fever, ref cursor, SlotScale))
        {
            feverSlot.SetIcon(source.FeverIcon);
            feverSlot.SetCaption(source.FeverDisplayName);
            // Manual branch upgrades are paused while the branch kit is unfinished.
            bool offerUpgrade = false;
            feverSlot.SetUpgradeHint(offerUpgrade, source.RequestFeverUpgrade);
            if (canvasGroup != null)
            {
                canvasGroup.interactable = offerUpgrade;
                canvasGroup.blocksRaycasts = offerUpgrade;
            }
            if (source.FeverForm == 0 && source.FeverArmed)
                feverSlot.Refresh(source.FeverReadyRemaining, 5f, true);
            else
                feverSlot.Refresh(source.FeverCooldownRemaining, source.FeverCooldown, source.IsFeverCasting);
        }
        if (PlaceSlot(incubationSlot, incubation, ref cursor, SlotScale))
        {
            incubationSlot.SetCaption("Blight Trail");
            incubationSlot.SetIcon(source.IncubationIcon);
            incubationSlot.Refresh(source.ContaminateCooldownRemaining, source.ContaminateCooldown, source.TrailCasting);
        }
        if (PlaceSlot(paralysisSlot, paralysis, ref cursor, SlotScale))
        {
            paralysisSlot.SetCaption("Paralyze");
            if (source.ParalysisArmed)
                paralysisSlot.Refresh(source.ParalysisReadyRemaining, 4f, true);
            else
                paralysisSlot.Refresh(source.ParalysisCooldownRemaining, source.ParalysisCooldown, false);
        }
        if (PlaceSlot(outbreakSlot, outbreak, ref cursor, SlotScale))
        {
            outbreakSlot.SetCaption("Outbreak");
            if (source.IsOutbreakActive)
                outbreakSlot.Refresh(source.OutbreakActiveRemaining, source.OutbreakDuration, true,
                    source.OutbreakActiveRemaining / Mathf.Max(0.1f, source.OutbreakDuration));
            else if (source.OutbreakCooldownRemaining > 0f)
                outbreakSlot.Refresh(source.OutbreakCooldownRemaining, source.OutbreakCooldown, false);
            else
                outbreakSlot.Refresh(0f, 0f, source.OutbreakGauge >= 100f, source.OutbreakGauge / 100f,
                    $"{Mathf.RoundToInt(source.OutbreakGauge)}");
        }
        if (PlaceSlot(scentSlot, true, ref cursor, InnateScale))
        {
            bool tracking = source.TrackRemaining > 0f || source.ScentRevealRemaining > 0f;
            scentSlot.Refresh(source.ScentCooldownRemaining, source.ScentScanInterval, tracking);
        }
        float alpha = source.IsOutbreakActive ? 0.16f : 0f;
        foreach (Image edge in outbreakEdges)
        {
            if (edge == null) continue;
            Color color = edge.color;
            color.a = alpha;
            edge.color = color;
        }
    }

    private void EnsurePanel()
    {
        if (_layoutReady)
            return;
        if (safeArea != null)
            _panel = safeArea.Find("AbilityPanel") as RectTransform;
        if (_panel != null)
        {
            Transform role = _panel.Find("Role");
            if (role != null)
                role.gameObject.SetActive(false);
        }
        _layoutReady = _panel != null;
    }

    private void HideLockedSlots()
    {
        if (feverSlot != null) feverSlot.gameObject.SetActive(false);
        if (incubationSlot != null) incubationSlot.gameObject.SetActive(false);
        if (paralysisSlot != null) paralysisSlot.gameObject.SetActive(false);
        if (outbreakSlot != null) outbreakSlot.gameObject.SetActive(false);
    }

    private bool PlaceSlot(InfectedAbilitySlotUI slot, bool show, ref float cursor, float scale)
    {
        if (slot == null)
            return false;
        slot.gameObject.SetActive(show);
        if (!show)
            return false;

        RectTransform rect = slot.transform as RectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.localScale = new Vector3(scale, scale, 1f);
        rect.anchoredPosition = new Vector2(cursor, 22f);
        cursor += SlotWidth * scale + SlotGap;
        return true;
    }

    private float FitPanel(int skills)
    {
        EnsurePanel();
        PinRight();
        float skillSpan = SlotWidth * SlotScale + SlotGap;
        float innateSpan = SlotWidth * InnateScale + SlotGap;
        float slotsWidth = 24f + skills * skillSpan + innateSpan - SlotGap;
        float width = Mathf.Max(innateSpan + 16f, slotsWidth);
        float height = 28f + SlotHeight * (skills > 0 ? SlotScale : InnateScale);
        if (scentText != null)
            scentText.gameObject.SetActive(false);
        if (_panel != null)
        {
            _panel.sizeDelta = new Vector2(width, height);
            Image background = _panel.GetComponent<Image>();
            if (background != null)
                background.enabled = false;
        }
        return width;
    }

    private void EnsureScentSlot()
    {
        if (_scentReady || scentSlot == null)
            return;
        _scentReady = true;
        scentSlot.UseAsInnate(scentIcon);
    }

    private void PinRight()
    {
        if (_panel == null)
            return;
        _panel.anchorMin = new Vector2(1f, 0f);
        _panel.anchorMax = new Vector2(1f, 0f);
        _panel.pivot = new Vector2(1f, 0f);
        _panel.anchoredPosition = new Vector2(-28f, 24f);
    }

    private void HandleNoiseReceived(NoiseEvent noise)
    {
        if (_source == null || _source.Object == null || !_source.Object.IsValid
            || !_source.HasInputAuthority || canvasGroup.alpha < 0.5f) return;
        _noisePulses.RemoveAll(pulse => pulse == null);
        bool powerBack = noise.Type == NoiseType.PowerRestored;
        Color color = powerBack || noise.Type == NoiseType.GeneratorRepairing ? new Color(1f, 0.86f, 0.25f)
            : noise.Type == NoiseType.DoorInteract ? new Color(1f, 0.45f, 0.1f) : new Color(1f, 0.18f, 0.1f);
        if (powerBack)
            ShowNotice("Power restored", color);
        _noisePulses.Add(InfectedAbilityVisuals.CreatePulse(noise.Position, color, 2f,
            Mathf.Lerp(1.5f, 3.5f, noise.Intensity)));
    }

    private void ClearPulses()
    {
        foreach (GameObject pulse in _noisePulses) if (pulse != null) Destroy(pulse);
        _noisePulses.Clear();
    }
}
