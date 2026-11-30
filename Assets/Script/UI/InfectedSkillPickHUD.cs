using OUTBREAK.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class InfectedSkillPickHUD : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text prompt;
    [SerializeField] private GameObject adaptPanel;
    [SerializeField] private GameObject mutatePanel;
    [SerializeField] private GameObject apexPanel;
    [SerializeField] private GameObject feverMutationPanel;

    public static bool IsChoosingSkill { get; private set; }

    private PlayerState _source;
    private bool _wired;

    public void Bind(PlayerState source)
    {
        _source = source;
        WireButtons();
        Refresh();
    }

    private void Update()
    {
        Refresh();
    }

    private void OnDisable()
    {
        if (IsChoosingSkill)
            IsChoosingSkill = false;
    }

    private void WireButtons()
    {
        if (_wired)
            return;
        _wired = true;
        Wire("BtnFever", 1, 1);
        Wire("BtnIncubation", 1, 2);
        Wire("BtnParalysis", 1, 3);
        Wire("BtnBranchA", 3, 1);
        Wire("BtnBranchB", 3, 2);
        Wire("BtnRespiratoryBurst", 3, 1);
        Wire("BtnExhaustionLunge", 3, 2);
        Wire("BtnSecondLeft", 2, 0);
        Wire("BtnSecondRight", 2, 0);
        Wire("BtnSecondBranchA", 4, 1);
        Wire("BtnSecondBranchB", 4, 2);
        Wire("BtnRage", 5, 1);
        Wire("BtnTide", 5, 2);
    }

    private void Wire(string buttonName, byte kind, byte value)
    {
        Transform target = FindDeep(transform, buttonName);
        Button button = target != null ? target.GetComponent<Button>() : null;
        if (button == null)
            return;
        button.onClick.AddListener(() => Submit(kind, value, button));
    }

    private void Submit(byte kind, byte value, Button button)
    {
        if (_source == null)
            return;
        if (kind == 2)
            value = RemainingSkill(button != null && button.name == "BtnSecondRight");
        _source.SubmitSkillPick(kind, value);
    }

    private byte RemainingSkill(bool second)
    {
        if (_source == null)
            return 0;
        int found = 0;
        for (byte skill = 1; skill <= 3; skill++)
        {
            if ((InfectedSkillId)skill == _source.PrimarySkill)
                continue;
            if (found == (second ? 1 : 0))
                return skill;
            found++;
        }
        return 0;
    }

    private void Refresh()
    {
        bool show = _source != null && _source.Object != null && _source.Object.IsValid
            && _source.HasInputAuthority && _source.IsInfected && _source.NeedsSkillPick
            && !UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Contains("Lobby");
        IsChoosingSkill = show;
        bool feverMutation = show && feverMutationPanel != null
            && (InfectedEvolutionStage)_source.PendingPickStage == InfectedEvolutionStage.Mutated
            && _source.PrimarySkill == InfectedSkillId.Fever
            && _source.PrimaryBranch == 0;
        if (feverMutationPanel != null)
            feverMutationPanel.SetActive(feverMutation);
        Transform card = transform.Find("Card");
        if (card != null)
            card.gameObject.SetActive(!feverMutation);
        if (canvasGroup != null)
        {
            canvasGroup.alpha = show ? 1f : 0f;
            canvasGroup.interactable = show;
            canvasGroup.blocksRaycasts = show;
        }
        if (!show)
            return;

        InfectedEvolutionStage stage = (InfectedEvolutionStage)_source.PendingPickStage;
        if (adaptPanel != null) adaptPanel.SetActive(stage == InfectedEvolutionStage.Adapted);
        if (mutatePanel != null) mutatePanel.SetActive(stage == InfectedEvolutionStage.Mutated);
        if (apexPanel != null) apexPanel.SetActive(stage == InfectedEvolutionStage.Apex);
        if (title != null)
            title.text = InfectedEvolutionTable.Get(stage).Title;
        if (prompt != null)
            prompt.text = Prompt(stage);
        LayoutChoices(stage);
        ApplySkillIcons();
    }

    private void LayoutChoices(InfectedEvolutionStage stage)
    {
        if (stage == InfectedEvolutionStage.Adapted)
        {
            ShowOnly(adaptPanel, "BtnFever", "BtnIncubation", "BtnParalysis");
            return;
        }

        if (stage == InfectedEvolutionStage.Mutated)
        {
            bool branch = _source == null || _source.PrimaryBranch == 0;
            if (branch)
                ShowOnly(mutatePanel, "BtnBranchA", "BtnBranchB");
            else
                ShowOnly(mutatePanel, "BtnSecondLeft", "BtnSecondRight");
            return;
        }

        if (stage == InfectedEvolutionStage.Apex)
        {
            bool branch = _source == null || _source.SecondaryBranch == 0;
            if (branch)
                ShowOnly(apexPanel, "BtnSecondBranchA", "BtnSecondBranchB");
            else
                ShowOnly(apexPanel, "BtnRage", "BtnTide");
        }
    }

    private static void ShowOnly(GameObject panel, params string[] names)
    {
        if (panel == null)
            return;
        for (int i = 0; i < panel.transform.childCount; i++)
        {
            Transform child = panel.transform.GetChild(i);
            bool show = false;
            for (int n = 0; n < names.Length; n++)
            {
                if (child.name == names[n])
                {
                    show = true;
                    break;
                }
            }
            child.gameObject.SetActive(show);
        }
    }

    private void ApplySkillIcons()
    {
        if (_source == null)
            return;
        InfectedAbilityController abilities = _source.GetComponent<InfectedAbilityController>();
        if (abilities == null)
            return;
        SetButtonFace("BtnFever", abilities.FeverIcon, "Fever", "Spit venom causing Fever. CD 12s");
        SetButtonFace("BtnIncubation", abilities.IncubationIcon, "Blight Trail", "6s pathogen trail. CD 22s");
        SetButtonFace("BtnParalysis", abilities.ParalysisIcon, "Paralyze", "Next strike slows target. CD 16s");
        Sprite primaryIcon = IconFor(abilities, _source.PrimarySkill);
        SetButtonFace("BtnBranchA", primaryIcon, BranchTitle(_source.PrimarySkill, true), BranchText(_source.PrimarySkill, true));
        SetButtonFace("BtnBranchB", primaryIcon, BranchTitle(_source.PrimarySkill, false), BranchText(_source.PrimarySkill, false));
        byte left = RemainingSkill(false);
        byte right = RemainingSkill(true);
        SetButtonFace("BtnSecondLeft", IconFor(abilities, (InfectedSkillId)left), SkillName(left), "Secondary Skill");
        SetButtonFace("BtnSecondRight", IconFor(abilities, (InfectedSkillId)right), SkillName(right), "Secondary Skill");
        Sprite secondIcon = IconFor(abilities, _source.SecondarySkill);
        SetButtonFace("BtnSecondBranchA", secondIcon, BranchTitle(_source.SecondarySkill, true), BranchText(_source.SecondarySkill, true));
        SetButtonFace("BtnSecondBranchB", secondIcon, BranchTitle(_source.SecondarySkill, false), BranchText(_source.SecondarySkill, false));
        SetButtonFace("BtnRage", abilities.OutbreakIcon, "Outbreak", "10s hunt mode. Charge 100");
        SetButtonFace("BtnTide", abilities.OutbreakIcon, "Outbreak", "10s hunt mode. Charge 100");
    }

    private static Sprite IconFor(InfectedAbilityController abilities, InfectedSkillId skill)
    {
        return skill switch
        {
            InfectedSkillId.Fever => abilities.FeverIcon,
            InfectedSkillId.Incubation => abilities.IncubationIcon,
            InfectedSkillId.Paralysis => abilities.ParalysisIcon,
            _ => null
        };
    }

    private static string BranchTitle(InfectedSkillId skill, bool strong)
    {
        if (skill == InfectedSkillId.Fever)
            return strong ? "Respiratory Burst" : "Exhaustion Lunge";
        string name = skill switch
        {
            InfectedSkillId.Fever => "Fever",
            InfectedSkillId.Incubation => "Blight Trail",
            InfectedSkillId.Paralysis => "Paralyze",
            _ => "Skill"
        };
        return strong ? name + " · Heavy" : name + " · Light";
    }

    private static string BranchText(InfectedSkillId skill, bool strong)
    {
        return skill switch
        {
            InfectedSkillId.Fever => strong
                ? "6m pulse, 55° cone. 5 DMG. CD 15s"
                : "3.5m lunge. 12 DMG. CD 16s",
            InfectedSkillId.Incubation => "6s trail, lasts 10s. CD 22s",
            InfectedSkillId.Paralysis => "Applies slow. CD 16s",
            _ => strong ? "Branch A" : "Branch B"
        };
    }

    private void SetButtonFace(string buttonName, Sprite icon, string titleText, string effect)
    {
        Transform target = FindDeep(transform, buttonName);
        if (target == null)
            return;

        Image iconImage = target.Find("Icon")?.GetComponent<Image>();
        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
        }

        TMP_Text text = target.Find("Label")?.GetComponent<TMP_Text>();
        if (text == null)
            return;
        text.text = string.IsNullOrEmpty(effect) ? titleText : $"<b>{titleText}</b>\n<size=78%>{effect}</size>";
    }

    private string Prompt(InfectedEvolutionStage stage)
    {
        if (stage == InfectedEvolutionStage.Adapted)
            return "Choose first skill";
        if (stage == InfectedEvolutionStage.Mutated)
            return _source != null && _source.PrimaryBranch != 0
                ? "Choose secondary skill"
                : "Choose primary skill branch";
        if (stage == InfectedEvolutionStage.Apex)
            return _source != null && _source.SecondaryBranch != 0
                ? "Choose Outbreak form"
                : "Choose secondary skill branch";
        return string.Empty;
    }

    private static string SkillName(byte skill)
    {
        return skill switch
        {
            1 => "Fever",
            2 => "Blight Trail",
            3 => "Paralyze",
            _ => string.Empty
        };
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeep(root.GetChild(i), name);
            if (found != null)
                return found;
        }
        return null;
    }
}
