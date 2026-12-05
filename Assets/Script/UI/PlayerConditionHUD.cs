using OUTBREAK.Game;
using UnityEngine;
using UnityEngine.UI;

public sealed class PlayerConditionHUD : MonoBehaviour
{
    [SerializeField] private CanvasGroup downedGroup;
    [SerializeField] private Text downedTimer;
    [SerializeField] private Image hitFlash;
    [SerializeField] private ConditionIconView[] slots;
    [SerializeField] private StatusEffectCatalog catalog;
    public static PlayerConditionHUD LocalInstance { get; private set; }
    public PlayerState Source { get; private set; }
    private int _sequence = -1;
    private float _hitUntil;
    private Color _hitColor;
    private static readonly TemporaryStatusEffect[] Effects =
        { TemporaryStatusEffect.Fever, TemporaryStatusEffect.Incubation, TemporaryStatusEffect.Exhaustion, TemporaryStatusEffect.Paralysis };

    private void Awake()
    {
        if (downedGroup != null)
        {
            foreach (Text label in downedGroup.GetComponentsInChildren<Text>(true))
            {
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
            }
        }
    }

    public static PlayerConditionHUD Create(PlayerState source)
    {
        var prefab = Resources.Load<PlayerConditionHUD>("UI/PlayerConditionHUD");
        if (prefab == null) { Debug.LogError("Missing UI/PlayerConditionHUD prefab."); return null; }
        var result = Instantiate(prefab);
        result.Source = source;
        LocalInstance = result;
        return result;
    }

    public void Refresh(float downedBlend)
    {
        bool valid = Source != null && Source.Object != null && Source.Object.IsValid && Source.HasInputAuthority;
        downedGroup.alpha = valid ? downedBlend : 0f;
        downedGroup.blocksRaycasts = false;
        if (!valid) { HideSlots(); hitFlash.color = Color.clear; return; }
        if (downedTimer != null)
            downedTimer.text = $"TRANSFORMING INTO INFECTED  —  {Mathf.Max(0f, Source.IncapacitationTimer):F1}s";
        bool hit = _sequence >= 0 && _sequence != Source.StatusHitSequence;
        _sequence = Source.StatusHitSequence;
        if (hit && !Source.IsInfected)
        {
            _hitUntil = Time.unscaledTime + 0.35f;
            _hitColor = StatusEffectCatalog.Accent(Source.LastStatusHit);
        }
        _hitColor.a = Mathf.Clamp01((_hitUntil - Time.unscaledTime) / 0.35f) * 0.45f;
        hitFlash.color = Source.IsInfected ? Color.clear : _hitColor;
        if (Source.IsInfected) { HideSlots(); return; }
        int used = 0;
        if (Source.CurrentDisease != DiseaseType.None)
        {
            StatusTier tier = Source.GetCurrentTierData(out int index);
            if (index >= 0)
            {
                var view = slots[used++];
                view.gameObject.SetActive(true);
                string label = Source.CurrentDisease switch { DiseaseType.Weakness => "WEAKENED", DiseaseType.Paralysis => "PARALYZED", DiseaseType.Bleeding => "BLEEDING", _ => "AGITATED" };
                view.Refresh(100 + (int)Source.CurrentDisease, tier.icon, label, index + 1,
                    new Color(1f, 0.45f, 0.25f), true, 0f, 0f, hit && Source.LastStatusHit == TemporaryStatusEffect.None);
            }
        }
        foreach (var effect in Effects)
        {
            int level = Source.GetTemporaryLevel(effect);
            if (level <= 0 || used >= slots.Length) continue;
            bool active = Source.HasTemporaryStatus(effect) && Source.GetTemporaryStatusRemaining(effect) > 0f;
            if (effect == TemporaryStatusEffect.Incubation && !active && Source.GetTemporaryLevel(TemporaryStatusEffect.Exhaustion) > 0) continue;
            var entry = catalog != null ? catalog.Find(effect) : null;
            if (entry == null) continue;
            var view = slots[used++];
            view.gameObject.SetActive(true);
            view.Refresh((int)effect, entry.Icon(level), entry.label, level, entry.color, active,
                active ? Source.GetTemporaryStatusRemaining(effect) : Source.GetExposureRemaining(effect),
                active ? Source.GetTemporaryStatusDuration(effect) : Source.ExposureMemorySeconds, hit && Source.LastStatusHit == effect);
        }

        // --- NEW STATUS SYSTEM INTEGRATION ---
        var statusManager = Source.GetComponent<OUTBREAK.Game.PlayerStatusManager>();
        if (statusManager != null && statusManager.allStatuses != null)
        {
            for (int i = 0; i < statusManager.ActiveStatuses.Length; i++)
            {
                if (used >= slots.Length) break; // Hết slot UI để vẽ
                
                string sId = statusManager.ActiveStatuses[i].ToString();
                if (!string.IsNullOrEmpty(sId))
                {
                    var data = statusManager.allStatuses.Find(x => x.statusId == sId);
                    if (data != null)
                    {
                        var view = slots[used++];
                        view.gameObject.SetActive(true);
                        Color color = data.type == Outbreak.Game.Status.StatusType.Buff ? Color.green : new Color(1f, 0.45f, 0.25f);
                        // Refresh(id, icon, label, level, color, active, remaining, duration, hit)
                        view.Refresh(200 + i, data.icon, data.statusName, 1, color, true, 0f, 0f, false);
                    }
                }
            }
        }
        // -------------------------------------

        for (int i = used; i < slots.Length; i++) slots[i].gameObject.SetActive(false);
    }

    private void HideSlots() { foreach (var slot in slots) slot.gameObject.SetActive(false); }
    private void OnDestroy() { if (LocalInstance == this) LocalInstance = null; }
}
