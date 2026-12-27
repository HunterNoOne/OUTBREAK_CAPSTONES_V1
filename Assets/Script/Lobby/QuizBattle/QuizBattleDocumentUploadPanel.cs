using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby.QuizBattle
{
    /// <summary>
    /// AI Study Document Upload panel for standalone Scene_QuizBattle:
    /// Paste notes OR browse a .txt / .md / .pdf file -> Gemini generates quiz -> play vs Bot.
    /// </summary>
    public class QuizBattleDocumentUploadPanel : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private QuizBattleController controller;
        [SerializeField] private TMP_Dropdown dropdownSubject;
        [SerializeField] private TMP_InputField inputDocumentText;
        [SerializeField] private TMP_Text txtFileStatus;
        [SerializeField] private TMP_Text txtStatus;
        [SerializeField] private Button btnBrowseFile;
        [SerializeField] private Button btnClearFile;
        [SerializeField] private Button btnPlaySaved;
        [SerializeField] private Button btnGenerateEasy;
        [SerializeField] private Button btnGenerateMedium;
        [SerializeField] private Button btnGenerateHard;
        [SerializeField] private Button btnClose;

        private static readonly string[] SubjectKeys = { "it", "english", "health" };

        private string _selectedPdfBase64;
        private string _selectedFileName;
        private bool _isGenerating;

        private void Awake()
        {
            if (controller == null)
                controller = FindFirstObjectByType<QuizBattleController>(FindObjectsInactive.Include);

            if (btnBrowseFile != null) btnBrowseFile.onClick.AddListener(BrowseFile);
            if (btnClearFile != null) btnClearFile.onClick.AddListener(ClearSelectedFile);
            if (btnPlaySaved != null) btnPlaySaved.onClick.AddListener(() => _ = PlaySavedSubjectAsync(1));
            if (btnGenerateEasy != null) btnGenerateEasy.onClick.AddListener(() => _ = GenerateAndPlayAsync(0));
            if (btnGenerateMedium != null) btnGenerateMedium.onClick.AddListener(() => _ = GenerateAndPlayAsync(1));
            if (btnGenerateHard != null) btnGenerateHard.onClick.AddListener(() => _ = GenerateAndPlayAsync(2));
            if (btnClose != null) btnClose.onClick.AddListener(Close);
        }

        public void Open()
        {
            if (controller != null) controller.SetSetupViewVisible(false);
            gameObject.SetActive(true);
            SetStatus("Paste study notes or select a .txt / .md / .pdf file (max 5 MB).");
        }

        public void Close()
        {
            gameObject.SetActive(false);
            if (controller != null && !controller.IsMatchActive)
                controller.SetSetupViewVisible(true);
        }

        private void BrowseFile()
        {
            string path = OpenWindowsFileDialog();
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;

            var info = new FileInfo(path);
            if (info.Length > 5 * 1024 * 1024)
            {
                SetStatus("File too large (max 5 MB).");
                return;
            }

            string ext = info.Extension.ToLowerInvariant();
            _selectedFileName = info.Name;
            if (ext == ".pdf")
            {
                _selectedPdfBase64 = Convert.ToBase64String(File.ReadAllBytes(path));
                if (txtFileStatus != null) txtFileStatus.text = $"PDF: {_selectedFileName} ({info.Length / 1024} KB)";
                SetStatus("PDF loaded! Pick Bot difficulty to generate AI Quiz.");
            }
            else
            {
                _selectedPdfBase64 = null;
                string text = File.ReadAllText(path);
                if (inputDocumentText != null) inputDocumentText.text = text.Length > 12000 ? text.Substring(0, 12000) : text;
                if (txtFileStatus != null) txtFileStatus.text = $"File: {_selectedFileName}";
                SetStatus("Text file loaded! Pick Bot difficulty to generate AI Quiz.");
            }
        }

        private void ClearSelectedFile()
        {
            _selectedPdfBase64 = null;
            _selectedFileName = null;
            if (txtFileStatus != null) txtFileStatus.text = "No file selected";
            if (inputDocumentText != null) inputDocumentText.text = string.Empty;
        }

        private async Task GenerateAndPlayAsync(int botDifficulty)
        {
            if (_isGenerating) return;
            string pastedText = inputDocumentText != null ? inputDocumentText.text : string.Empty;
            if (string.IsNullOrWhiteSpace(pastedText) && string.IsNullOrWhiteSpace(_selectedPdfBase64))
            {
                SetStatus("Please paste study notes or choose a .txt / .md / .pdf file first.");
                return;
            }

            if (ApiManager.Instance == null)
            {
                SetStatus("ApiManager not found.");
                return;
            }

            _isGenerating = true;
            SetButtonsInteractable(false);
            SetStatus("Gemini AI is reading your document and generating quiz questions...");

            try
            {
                string subject = GetSelectedSubject();
                var (session, error) = await ApiManager.Instance.PostGenerateQuizFromDocumentAsync(subject, pastedText, _selectedPdfBase64, 12);
                if (session == null)
                {
                    SetStatus(string.IsNullOrWhiteSpace(error) ? "AI generation failed. Try again." : error);
                    return;
                }

                gameObject.SetActive(false);
                if (controller != null) controller.StartCustomBotMatch(session, botDifficulty);
            }
            finally
            {
                _isGenerating = false;
                SetButtonsInteractable(true);
            }
        }

        private async Task PlaySavedSubjectAsync(int botDifficulty)
        {
            if (_isGenerating || ApiManager.Instance == null) return;
            _isGenerating = true;
            SetButtonsInteractable(false);
            string subject = GetSelectedSubject();
            SetStatus($"Loading your saved {subject.ToUpperInvariant()} questions...");

            try
            {
                var (session, error) = await ApiManager.Instance.GetMyStudyQuizAsync(subject, 20);
                if (session == null)
                {
                    SetStatus(string.IsNullOrWhiteSpace(error) ? "No saved questions found." : error);
                    return;
                }

                gameObject.SetActive(false);
                if (controller != null) controller.StartCustomBotMatch(session, botDifficulty);
            }
            finally
            {
                _isGenerating = false;
                SetButtonsInteractable(true);
            }
        }

        private string GetSelectedSubject()
        {
            int idx = dropdownSubject != null ? Mathf.Clamp(dropdownSubject.value, 0, SubjectKeys.Length - 1) : 0;
            return SubjectKeys[idx];
        }

        private void SetButtonsInteractable(bool state)
        {
            if (btnBrowseFile != null) btnBrowseFile.interactable = state;
            if (btnPlaySaved != null) btnPlaySaved.interactable = state;
            if (btnGenerateEasy != null) btnGenerateEasy.interactable = state;
            if (btnGenerateMedium != null) btnGenerateMedium.interactable = state;
            if (btnGenerateHard != null) btnGenerateHard.interactable = state;
        }

        private void SetStatus(string msg) { if (txtStatus != null) txtStatus.text = msg; }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct OpenFileName
        {
            public int lStructSize;
            public IntPtr hwndOwner;
            public IntPtr hInstance;
            public string lpstrFilter;
            public string lpstrCustomFilter;
            public int nMaxCustFilter;
            public int nFilterIndex;
            public string lpstrFile;
            public int nMaxFile;
            public string lpstrFileTitle;
            public int nMaxFileTitle;
            public string lpstrInitialDir;
            public string lpstrTitle;
            public int Flags;
            public short nFileOffset;
            public short nFileExtension;
            public string lpstrDefExt;
            public IntPtr lCustData;
            public IntPtr lpfnHook;
            public string lpTemplateName;
            public IntPtr pvReserved;
            public int dwReserved;
            public int flagsEx;
        }

        [DllImport("Comdlg32.dll", SetLastError = true, ThrowOnUnmappableChar = true, CharSet = CharSet.Auto)]
        private static extern bool GetOpenFileName([In, Out] ref OpenFileName ofn);

        private static string OpenWindowsFileDialog()
        {
            var ofn = new OpenFileName();
            ofn.lStructSize = Marshal.SizeOf(ofn);
            ofn.lpstrFilter = "Study Files (*.pdf;*.txt;*.md)\0*.pdf;*.txt;*.md\0All Files (*.*)\0*.*\0";
            ofn.lpstrFile = new string('\0', 512);
            ofn.nMaxFile = ofn.lpstrFile.Length;
            ofn.lpstrTitle = "Select Study Document (.pdf / .txt / .md)";
            ofn.Flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008; // EXPLORER | FILEMUSTEXIST | PATHMUSTEXIST | NOCHANGEDIR
            return GetOpenFileName(ref ofn) ? ofn.lpstrFile.TrimEnd('\0') : null;
        }
#else
        private static string OpenWindowsFileDialog() => null;
#endif
    }
}
