using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class InfectedVitalsV2Builder
{
    private const string OutputPath = "Assets/Resources/UI/InfectedStaminaSkin.prefab";
    private const string ArtFolder = "Assets/UI/Infected V2/HUD UI Infected V2";
    private const string SolidTexturePath = ArtFolder + "/InfectedV2_Solid.asset";

    [MenuItem("Outbreak/Infected/Rebuild Infected Vitals")]
    public static void Build()
    {
        Sprite hpFrame = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/HP_Infected.png");
        Sprite staminaFrame = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Stamina_Infected.png");
        if (hpFrame == null || staminaFrame == null)
        {
            Debug.LogError("[Infected V2 HUD] Missing HP_Infected or Stamina_Infected sprite.");
            return;
        }

        GameObject root = new GameObject("InfectedVitalsV2", typeof(RectTransform), typeof(InfectedStaminaSkin));
        root.layer = 5;
        try
        {
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.zero;
            rootRect.pivot = Vector2.zero;
            rootRect.sizeDelta = new Vector2(470f, 408f);

            RectTransform health = Window("Health", root.transform, new Vector2(0f, 118f), new Vector2(470f, 290f));
            PlaceArt("HealthArt", health, hpFrame, new Vector2(471f, 471f), new Vector2(0f, -71f));
            RectTransform healthTrack = Node("HealthTrack", health, new Vector2(72f, 148f), new Vector2(330f, 40f));
            Track(healthTrack, new Color(0.025f, 0.005f, 0.008f, 0.98f));
            Image healthFill = Fill("HealthFill", healthTrack, new Color(0.78f, 0.06f, 0.12f, 1f));
            Text healthValue = Label("HealthValue", health, "100 / 100", new Vector2(155f, 196f),
                new Vector2(164f, 28f), 18, new Color(1f, 0.86f, 0.86f));

            RectTransform stamina = Window("Stamina", root.transform, new Vector2(0f, 150f), new Vector2(470f, 142f));
            PlaceArt("StaminaArt", stamina, staminaFrame, new Vector2(471f, 471f), new Vector2(-5f, -165f));
            RectTransform staminaTrack = Node("StaminaTrack", stamina, new Vector2(46f, 70f), new Vector2(377f, 13f));
            Track(staminaTrack, new Color(0.035f, 0.012f, 0.003f, 0.98f));
            Image staminaFill = Fill("StaminaFill", staminaTrack, new Color(1f, 0.48f, 0.08f, 1f));
            Text staminaValue = Label("StaminaValue", stamina, "100 / 100", new Vector2(286f, 86f),
                new Vector2(150f, 22f), 15, new Color(1f, 0.86f, 0.62f));
            Text state = Label("State", stamina, "ĐỨNG YÊN", new Vector2(12f, 4f),
                new Vector2(220f, 22f), 14, new Color(1f, 0.72f, 0.32f));
            state.alignment = TextAnchor.MiddleLeft;

            SerializedObject skin = new SerializedObject(root.GetComponent<InfectedStaminaSkin>());
            skin.FindProperty("staminaFill").objectReferenceValue = staminaFill;
            skin.FindProperty("staminaValueText").objectReferenceValue = staminaValue;
            skin.FindProperty("stateText").objectReferenceValue = state;
            skin.FindProperty("healthFill").objectReferenceValue = healthFill;
            skin.FindProperty("healthValueText").objectReferenceValue = healthValue;
            skin.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, OutputPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Infected V2 HUD] Vitals prefab rebuilt: " + OutputPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static RectTransform Window(string name, Transform parent, Vector2 position, Vector2 size)
    {
        RectTransform rect = Node(name, parent, position, size);
        rect.gameObject.AddComponent<RectMask2D>();
        return rect;
    }

    private static void PlaceArt(string name, Transform window, Sprite sprite, Vector2 size, Vector2 position)
    {
        RectTransform rect = Node(name, window, position, size);
        rect.SetAsFirstSibling();
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = Color.white;
        image.raycastTarget = false;
        image.preserveAspect = false;
    }

    private static void Track(RectTransform track, Color color)
    {
        Image image = track.gameObject.AddComponent<Image>();
        image.sprite = BuiltinSprite();
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        track.gameObject.AddComponent<RectMask2D>();
    }

    private static RectTransform Node(string name, Transform parent, Vector2 position, Vector2 size)
    {
        GameObject node = new GameObject(name, typeof(RectTransform));
        node.layer = 5;
        RectTransform rect = node.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static Image Fill(string name, Transform parent, Color color)
    {
        RectTransform rect = Node(name, parent, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0f, 0.5f);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = BuiltinSprite();
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.fillAmount = 1f;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text Label(string name, Transform parent, string value, Vector2 position,
        Vector2 size, int fontSize, Color color)
    {
        RectTransform rect = Node(name, parent, position, size);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontStyle = FontStyle.Bold;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.text = value;
        text.raycastTarget = false;
        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = Vector2.one;
        return text;
    }

    private static Sprite BuiltinSprite()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(SolidTexturePath);
        foreach (Object asset in assets)
        {
            if (asset is Sprite existing)
                return existing;
        }

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(SolidTexturePath);
        if (texture == null)
        {
            texture = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                name = "InfectedV2_SolidTexture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply();
            AssetDatabase.CreateAsset(texture, SolidTexturePath);
        }

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        sprite.name = "InfectedV2_SolidSprite";
        AssetDatabase.AddObjectToAsset(sprite, texture);
        AssetDatabase.ImportAsset(SolidTexturePath, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAllAssetsAtPath(SolidTexturePath).OfType<Sprite>().First();
    }
}
