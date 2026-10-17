using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Game
{
    public sealed class ChemicalTaskUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text instructionsText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text sequenceText;
        [SerializeField] private RawImage formulaImage;
        [SerializeField] private GameObject formulaControls;
        [SerializeField] private GameObject stationControls;
        [SerializeField] private Button collectPageButton;
        [SerializeField] private Button formulaCloseButton;
        [SerializeField] private Button reagentAButton;
        [SerializeField] private Button reagentBButton;
        [SerializeField] private Button reagentCButton;
        [SerializeField] private Button clearSelectionButton;
        [SerializeField] private Button mixButton;
        [SerializeField] private Button roleActionButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text roleActionLabel;

        private ChemicalMixingStation _station;
        private bool _isStationView;

        private void Awake()
        {
            collectPageButton.onClick.AddListener(CollectMissingPage);
            formulaCloseButton.onClick.AddListener(Close);
            reagentAButton.onClick.AddListener(() => SelectReagent(0));
            reagentBButton.onClick.AddListener(() => SelectReagent(1));
            reagentCButton.onClick.AddListener(() => SelectReagent(2));
            clearSelectionButton.onClick.AddListener(ClearSelection);
            mixButton.onClick.AddListener(Mix);
            roleActionButton.onClick.AddListener(UseRoleAction);
            closeButton.onClick.AddListener(Close);
        }

        public void ShowFormula(
            ChemicalMixingStation station,
            Texture2D texture,
            string title,
            string instructions,
            bool canCollectPage)
        {
            _station = station;
            _isStationView = false;
            titleText.text = title;
            instructionsText.text = string.IsNullOrWhiteSpace(instructions)
                ? "Đọc nội dung trên phiếu để ghi nhớ công thức."
                : instructions;
            formulaImage.texture = texture;
            formulaImage.transform.parent.gameObject.SetActive(texture != null);
            formulaImage.gameObject.SetActive(texture != null);
            AspectRatioFitter aspectFitter = formulaImage.GetComponent<AspectRatioFitter>();
            if (aspectFitter != null && texture != null)
                aspectFitter.aspectRatio = (float)texture.width / texture.height;
            statusText.text = string.Empty;
            sequenceText.text = string.Empty;
            statusText.gameObject.SetActive(false);
            sequenceText.gameObject.SetActive(false);
            formulaControls.SetActive(true);
            collectPageButton.gameObject.SetActive(canCollectPage);
            stationControls.SetActive(false);
        }

        public void ShowStation(ChemicalMixingStation station)
        {
            _station = station;
            _isStationView = true;
            titleText.text = "NV8 - PHA CHẾ MẪU VACCINE";
            statusText.gameObject.SetActive(true);
            sequenceText.gameObject.SetActive(true);
            formulaImage.transform.parent.gameObject.SetActive(false);
            formulaImage.gameObject.SetActive(false);
            formulaControls.SetActive(false);
            stationControls.SetActive(true);
            _station.RefreshChemicalUI(this);
        }

        public void RefreshStation(
            string instructions,
            string status,
            string sequence,
            bool canSelectReagents,
            bool canMix,
            bool showRoleAction,
            bool canUseRoleAction,
            string roleActionText)
        {
            if (!_isStationView) return;
            instructionsText.text = instructions;
            statusText.text = status;
            sequenceText.text = sequence;
            reagentAButton.interactable = canSelectReagents;
            reagentBButton.interactable = canSelectReagents;
            reagentCButton.interactable = canSelectReagents;
            clearSelectionButton.interactable = canSelectReagents;
            mixButton.interactable = canMix;
            roleActionButton.gameObject.SetActive(showRoleAction);
            roleActionButton.interactable = canUseRoleAction;
            roleActionLabel.text = roleActionText;
        }

        private void SelectReagent(int index)
        {
            if (_station != null) _station.SelectReagent(index);
        }

        private void ClearSelection()
        {
            if (_station != null) _station.ClearSelection();
        }

        private void Mix()
        {
            if (_station != null) _station.SubmitMix();
        }

        private void UseRoleAction()
        {
            if (_station != null) _station.UseRoleAction();
        }

        private void CollectMissingPage()
        {
            if (_station != null) _station.CollectMissingPage();
        }

        private void Close()
        {
            if (_station != null) _station.CloseLocal();
        }
    }
}
