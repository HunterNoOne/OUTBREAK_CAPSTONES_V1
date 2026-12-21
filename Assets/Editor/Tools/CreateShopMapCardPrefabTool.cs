using OUTBREAK.Lobby;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Editor
{
    public static class CreateShopMapCardPrefabTool
    {
        private const string CharPrefabPath = "Assets/Prefabs/UI/ShopCharacterCard.prefab";
        private const string MapPrefabPath = "Assets/Prefabs/UI/ShopMapCard.prefab";

        [MenuItem("Outbreak/Tools/Unify Shop Cards & Grid From ShopCharacterCard", false, 22)]
        public static void UnifyShopFromCharacterCard()
        {
            var shopManager = Object.FindAnyObjectByType<LobbyShopManager>(FindObjectsInactive.Include);
            if (shopManager == null)
            {
                Debug.LogError("[ShopUnify] LobbyShopManager not found in active scene.");
                return;
            }

            GameObject charPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharPrefabPath);
            if (charPrefab == null)
            {
                Debug.LogError($"[ShopUnify] Could not find {CharPrefabPath}.");
                return;
            }

            var shopSo = new SerializedObject(shopManager);
            var map2Card = shopSo.FindProperty("map2Card")?.objectReferenceValue as LobbyShopMapCard;
            var mapsContainer = shopSo.FindProperty("cardContainer")?.objectReferenceValue as Transform;
            var charsContainerObj = shopSo.FindProperty("charactersTabContent")?.objectReferenceValue as GameObject;

            if (map2Card != null)
            {
                // Apply ShopCharacterCard's frame, thumbnail rect, and title/price layout onto Map2Card (keeping PREVIEW + BUY buttons intact!)
                ApplyFrameFromCharacterPrefab(charPrefab, map2Card);
                GameObject savedMapPrefab = PrefabUtility.SaveAsPrefabAsset(map2Card.gameObject, MapPrefabPath);
                if (savedMapPrefab != null)
                {
                    shopSo.FindProperty("mapCardPrefab").objectReferenceValue = savedMapPrefab.GetComponent<LobbyShopMapCard>();
                }
            }

            shopSo.FindProperty("characterCardPrefab").objectReferenceValue = charPrefab.GetComponent<LobbyShopCharacterCard>();

            // Sync GridLayoutGroup between Card Container (MAPS) and CharactersTabContainer (CHARACTERS)
            if (mapsContainer != null && charsContainerObj != null)
            {
                SyncGridLayout(mapsContainer.gameObject, charsContainerObj);
            }

            shopSo.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[ShopUnify] Unified Map & Character Shop cards (keeping Map's PREVIEW+BUY and Character's BUY) and synced 4-column GridLayoutGroup!");
        }

        private static void ApplyFrameFromCharacterPrefab(GameObject charPrefab, LobbyShopMapCard mapCard)
        {
            var charCard = charPrefab.GetComponent<LobbyShopCharacterCard>();
            if (charCard == null) return;

            var charSo = new SerializedObject(charCard);
            var mapSo = new SerializedObject(mapCard);

            Undo.RecordObject(mapCard.gameObject, "Unify Map Card Frame");
            CopySize(charPrefab.GetComponent<RectTransform>(), mapCard.GetComponent<RectTransform>());
            CopyImageStyle(charPrefab.GetComponent<Image>(), mapCard.GetComponent<Image>());

            var charThumb = charSo.FindProperty("imgThumbnail")?.objectReferenceValue as Image;
            var mapThumb = mapSo.FindProperty("imgThumbnail")?.objectReferenceValue as Image;
            if (charThumb != null && mapThumb != null) CopyRect(charThumb.rectTransform, mapThumb.rectTransform);

            var charName = charSo.FindProperty("txtCharacterName")?.objectReferenceValue as TextMeshProUGUI;
            var mapName = mapSo.FindProperty("txtMapName")?.objectReferenceValue as TextMeshProUGUI;
            if (charName != null && mapName != null)
            {
                CopyRect(charName.rectTransform, mapName.rectTransform);
                mapName.fontSize = charName.fontSize;
            }

            var charPrice = charSo.FindProperty("txtPrice")?.objectReferenceValue as TextMeshProUGUI;
            var mapPrice = mapSo.FindProperty("txtPrice")?.objectReferenceValue as TextMeshProUGUI;
            if (charPrice != null && mapPrice != null)
            {
                CopyRect(charPrice.rectTransform, mapPrice.rectTransform);
                mapPrice.fontSize = charPrice.fontSize;
            }
        }

        private static void SyncGridLayout(GameObject srcContainer, GameObject dstContainer)
        {
            var srcGrid = srcContainer.GetComponent<GridLayoutGroup>();
            if (srcGrid == null) return;

            var oldHlg = dstContainer.GetComponent<HorizontalLayoutGroup>();
            if (oldHlg != null) Undo.DestroyObjectImmediate(oldHlg);

            var dstGrid = dstContainer.GetComponent<GridLayoutGroup>() ?? Undo.AddComponent<GridLayoutGroup>(dstContainer);
            dstGrid.cellSize = srcGrid.cellSize;
            dstGrid.spacing = srcGrid.spacing;
            dstGrid.startCorner = srcGrid.startCorner;
            dstGrid.startAxis = srcGrid.startAxis;
            dstGrid.childAlignment = srcGrid.childAlignment;
            dstGrid.constraint = srcGrid.constraint;
            dstGrid.constraintCount = srcGrid.constraintCount;
            dstGrid.padding = srcGrid.padding;
        }

        private static void CopySize(RectTransform src, RectTransform dst)
        {
            if (src == null || dst == null) return;
            dst.sizeDelta = src.sizeDelta;
        }

        private static void CopyRect(RectTransform src, RectTransform dst)
        {
            if (src == null || dst == null) return;
            dst.anchorMin = src.anchorMin;
            dst.anchorMax = src.anchorMax;
            dst.pivot = src.pivot;
            dst.anchoredPosition = src.anchoredPosition;
            dst.sizeDelta = src.sizeDelta;
        }

        private static void CopyImageStyle(Image src, Image dst)
        {
            if (src == null || dst == null) return;
            dst.sprite = src.sprite;
            dst.type = src.type;
            dst.color = src.color;
            dst.pixelsPerUnitMultiplier = src.pixelsPerUnitMultiplier;
        }
    }
}
