using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyAccountHistoryController : MonoBehaviour
    {
        [Header("List & Prefab")]
        [SerializeField] private Transform contentRoot;
        [SerializeField] private AccountTransactionRowUI rowPrefab;
        [SerializeField] private GameObject emptyStateObj;

        [Header("Filter Buttons (Optional)")]
        [SerializeField] private Button btnFilterAll;
        [SerializeField] private Button btnFilterTopUp;
        [SerializeField] private Button btnFilterPurchase;

        [Header("Collapsible Accordion")]
        [SerializeField] private Button btnToggleExpand;
        [SerializeField] private TMPro.TextMeshProUGUI txtToggleIcon;
        [SerializeField] private GameObject bodyContainer;
        [SerializeField] private LayoutElement sectionLayoutElement;
        [SerializeField] private float collapsedHeight = 48f;
        [SerializeField] private float expandedHeight = 290f;
        [SerializeField] private bool startExpanded = false;

        private readonly List<AccountTransactionRowUI> _spawnedRows = new List<AccountTransactionRowUI>();
        private readonly List<AccountTransactionItem> _allItems = new List<AccountTransactionItem>();
        private string _activeFilter = "all";
        private bool _isExpanded;
        private bool _hasLoadedOnce;

        private void OnEnable()
        {
            if (btnFilterAll != null) btnFilterAll.onClick.AddListener(FilterAll);
            if (btnFilterTopUp != null) btnFilterTopUp.onClick.AddListener(FilterTopUp);
            if (btnFilterPurchase != null) btnFilterPurchase.onClick.AddListener(FilterPurchase);
            if (btnToggleExpand != null) btnToggleExpand.onClick.AddListener(ToggleExpand);

            SetExpanded(startExpanded, forceRefresh: startExpanded);
        }

        private void OnDisable()
        {
            if (btnFilterAll != null) btnFilterAll.onClick.RemoveListener(FilterAll);
            if (btnFilterTopUp != null) btnFilterTopUp.onClick.RemoveListener(FilterTopUp);
            if (btnFilterPurchase != null) btnFilterPurchase.onClick.RemoveListener(FilterPurchase);
            if (btnToggleExpand != null) btnToggleExpand.onClick.RemoveListener(ToggleExpand);
        }

        public void ToggleExpand()
        {
            SetExpanded(!_isExpanded, forceRefresh: !_isExpanded);
        }

        private void SetExpanded(bool expanded, bool forceRefresh)
        {
            _isExpanded = expanded;
            if (bodyContainer != null) bodyContainer.SetActive(expanded);
            if (txtToggleIcon != null) txtToggleIcon.text = expanded ? "HIDE  -" : "SHOW  +";
            float h = expanded ? expandedHeight : collapsedHeight;
            if (sectionLayoutElement != null)
            {
                sectionLayoutElement.minHeight = h;
                sectionLayoutElement.preferredHeight = h;
            }

            if (transform is RectTransform rt)
            {
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
            }

            if (transform.parent is RectTransform parentRt)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
            }

            if (expanded && (forceRefresh || !_hasLoadedOnce))
            {
                _hasLoadedOnce = true;
                RefreshHistory();
            }
        }

        public void FilterAll() { _activeFilter = "all"; RenderList(); }
        public void FilterTopUp() { _activeFilter = "topup"; RenderList(); }
        public void FilterPurchase() { _activeFilter = "purchase"; RenderList(); }

        public void RefreshHistory()
        {
            if (!gameObject.activeInHierarchy) return;
            StartCoroutine(FetchHistoryCoroutine());
        }

        private IEnumerator FetchHistoryCoroutine()
        {
            if (ApiManager.Instance == null || !ApiManager.HasValidServerSession)
            {
                _allItems.Clear();
                RenderList();
                yield break;
            }

            var tokenTask = ApiManager.Instance.EnsureFreshIdTokenAsync();
            while (!tokenTask.IsCompleted) yield return null;

            string url = $"{ApiManager.Instance.GetBaseUrl().TrimEnd('/')}/api/shop/account-history?limit=50";
            using var req = UnityWebRequest.Get(url);
            ApiManager.ApplyAuthAndCertConfig(req, 15, includeAuth: true);

            yield return req.SendWebRequest();

            _allItems.Clear();
            if (req.result == UnityWebRequest.Result.Success)
            {
                string wrapped = "{\"items\":" + req.downloadHandler.text + "}";
                var data = JsonUtility.FromJson<AccountTransactionListWrapper>(wrapped);
                if (data?.items != null)
                {
                    _allItems.AddRange(data.items);
                }
            }
            else
            {
                Debug.LogWarning($"[AccountHistory] Failed to load history: {req.error}");
            }

            RenderList();
        }

        private void RenderList()
        {
            for (int i = 0; i < _spawnedRows.Count; i++)
            {
                if (_spawnedRows[i] != null) Destroy(_spawnedRows[i].gameObject);
            }
            _spawnedRows.Clear();

            if (contentRoot == null || rowPrefab == null) return;

            int shown = 0;
            for (int i = 0; i < _allItems.Count; i++)
            {
                var item = _allItems[i];
                if (item == null) continue;
                if (_activeFilter != "all" && !string.Equals(item.type, _activeFilter, StringComparison.OrdinalIgnoreCase))
                    continue;

                var row = Instantiate(rowPrefab, contentRoot);
                row.gameObject.SetActive(true);
                row.Bind(item.type, item.title, item.coinsDelta, item.amountVnd, item.status, item.createdAt);
                _spawnedRows.Add(row);
                shown++;
            }

            if (emptyStateObj != null)
            {
                emptyStateObj.SetActive(shown == 0);
            }
        }

        [Serializable]
        private class AccountTransactionListWrapper
        {
            public AccountTransactionItem[] items;
        }

        [Serializable]
        private class AccountTransactionItem
        {
            public string id;
            public string type;
            public string title;
            public int coinsDelta;
            public int amountVnd;
            public string status;
            public string createdAt;
        }
    }
}
