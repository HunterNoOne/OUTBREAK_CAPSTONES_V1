using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby.QuizBattle
{
    /// <summary>
    /// Frame-by-frame 2D sprite VFX + floating combat text for Age of War x Quiz.
    /// Supports 1-Click Auto-Fill in Inspector from Assets/Resources/UI/QuizBattle/Vfx/.
    /// </summary>
    public class QuizBattleVfx : MonoBehaviour
    {
        [SerializeField] private QuizBattleController controller;
        [SerializeField] private RectTransform vfxLayer;
        [SerializeField] private TMP_FontAsset vfxFont;

        [Header("Frame-by-Frame VFX Sprites (Right-click -> Auto-Fill VFX Frames)")]
        [SerializeField] private Sprite[] hitFrames;       // Explosion
        [SerializeField] private Sprite[] healFrames;      // Explosion_blue_circle
        [SerializeField] private Sprite[] turretHitFrames; // Explosion_blue_oval
        [SerializeField] private Sprite[] poisonFrames;    // Explosion_gas
        [SerializeField] private Sprite[] toxicFrames;     // Explosion_gas_circle
        [SerializeField] private Sprite[] specialFrames;   // Nuclear_explosion

        private sealed class VfxNode
        {
            public RectTransform Rect;
            public Graphic Graphic;
            public Image Image;
            public Sprite[] Frames;
            public Vector2 StartPos;
            public Vector2 EndPos;
            public float StartScale;
            public float EndScale;
            public float Elapsed;
            public float Duration;
            public bool BouncePop;
        }

        private readonly List<VfxNode> _nodes = new List<VfxNode>();

        private void Awake()
        {
            if (controller == null) controller = GetComponent<QuizBattleController>();
            EnsureFramesLoaded();
        }

        private void OnEnable()
        {
            if (controller == null) return;
            controller.OnCombatVfx += HandleCombatVfx;
            controller.OnTurretShotVfx += HandleTurretShot;
            controller.OnSpecialVisualTriggered += HandleSpecialBeams;
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.OnCombatVfx -= HandleCombatVfx;
                controller.OnTurretShotVfx -= HandleTurretShot;
                controller.OnSpecialVisualTriggered -= HandleSpecialBeams;
            }
            ClearAll();
        }

        private void Update()
        {
            if (_nodes.Count == 0) return;
            float dt = Time.deltaTime;

            for (int i = _nodes.Count - 1; i >= 0; i--)
            {
                var n = _nodes[i];
                if (n.Rect == null) { _nodes.RemoveAt(i); continue; }

                n.Elapsed += dt;
                float t = Mathf.Clamp01(n.Elapsed / n.Duration);

                if (n.Frames != null && n.Frames.Length > 0 && n.Image != null)
                {
                    int idx = Mathf.Clamp(Mathf.FloorToInt(t * n.Frames.Length), 0, n.Frames.Length - 1);
                    n.Image.sprite = n.Frames[idx];
                }
                else
                {
                    float easeOut = 1f - (1f - t) * (1f - t);
                    n.Rect.anchoredPosition = Vector2.Lerp(n.StartPos, n.EndPos, easeOut);

                    float s = n.BouncePop
                        ? (t < 0.25f ? Mathf.Lerp(0.55f, 1.2f, t / 0.25f) : Mathf.Lerp(1.2f, 0.95f, (t - 0.25f) / 0.75f))
                        : Mathf.Lerp(n.StartScale, n.EndScale, easeOut);
                    n.Rect.localScale = new Vector3(s, s, 1f);

                    if (n.Graphic != null)
                    {
                        Color c = n.Graphic.color;
                        c.a = t < 0.7f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.7f) / 0.3f);
                        n.Graphic.color = c;
                    }
                }

                if (t >= 1f)
                {
                    Destroy(n.Rect.gameObject);
                    _nodes.RemoveAt(i);
                }
            }
        }

        private void HandleCombatVfx(float xNorm, string label, Color color, bool spawnBurst)
        {
            if (vfxLayer == null) return;
            float x = xNorm * Mathf.Max(400f, vfxLayer.rect.width);
            float baseY = -4f;

            SpawnFloatingText(new Vector2(x, baseY + 38f), label, color);

            if (!string.IsNullOrEmpty(label) && label.StartsWith("+"))
                SpawnAnim("Vfx_Heal", healFrames, new Vector2(x, baseY), new Vector2(110f, 110f), 0.50f);
            else if (!string.IsNullOrEmpty(label) && label.Contains("POISON"))
                SpawnAnim("Vfx_Poison", poisonFrames, new Vector2(x, baseY), new Vector2(120f, 120f), 0.52f);
            else if (spawnBurst)
                SpawnAnim("Vfx_Toxic", toxicFrames, new Vector2(x, baseY), new Vector2(115f, 115f), 0.48f);
            else
                SpawnAnim("Vfx_Hit", hitFrames, new Vector2(x, baseY), new Vector2(96f, 96f), 0.42f);
        }

        private void HandleTurretShot(bool isSelf, float targetXNorm)
        {
            if (vfxLayer == null) return;
            float w = Mathf.Max(400f, vfxLayer.rect.width);
            Vector2 impactPos = new Vector2(targetXNorm * w, -4f);
            SpawnAnim("Vfx_TurretHit", turretHitFrames, impactPos, new Vector2(120f, 90f), 0.44f);
        }

        private void HandleSpecialBeams(bool isSelf)
        {
            if (vfxLayer == null) return;
            float w = Mathf.Max(400f, vfxLayer.rect.width);

            for (int i = 0; i < 4; i++)
            {
                float x = Mathf.Lerp(-w * 0.34f, w * 0.34f, i / 3f);
                SpawnAnim("Vfx_Special", specialFrames, new Vector2(x, 22f), new Vector2(210f, 210f), 0.75f);
            }
        }

        private void SpawnAnim(string name, Sprite[] frames, Vector2 pos, Vector2 size, float duration)
        {
            if (frames == null || frames.Length == 0 || frames[0] == null) return;

            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(vfxLayer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var img = go.GetComponent<Image>();
            img.sprite = frames[0];
            img.preserveAspect = true;
            img.color = Color.white;
            img.raycastTarget = false;

            _nodes.Add(new VfxNode
            {
                Rect = rt,
                Image = img,
                Graphic = img,
                Frames = frames,
                Duration = duration
            });
        }

        private void SpawnFloatingText(Vector2 pos, string label, Color color)
        {
            var go = new GameObject("Vfx_Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Outline));
            go.transform.SetParent(vfxLayer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(180f, 38f);

            var txt = go.GetComponent<TextMeshProUGUI>();
            if (vfxFont != null) txt.font = vfxFont;
            txt.text = label;
            txt.fontSize = 20f;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = color;
            txt.raycastTarget = false;

            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            float jitter = Random.Range(-14f, 14f);
            _nodes.Add(new VfxNode
            {
                Rect = rt,
                Graphic = txt,
                StartPos = new Vector2(pos.x + jitter, pos.y),
                EndPos = new Vector2(pos.x + jitter, pos.y + 56f),
                StartScale = 1f,
                EndScale = 1f,
                Duration = 0.85f,
                BouncePop = true
            });
        }

        private void EnsureFramesLoaded()
        {
            if (hitFrames == null || hitFrames.Length == 0) hitFrames = LoadSeq("Explosion");
            if (healFrames == null || healFrames.Length == 0) healFrames = LoadSeq("Explosion_blue_circle");
            if (turretHitFrames == null || turretHitFrames.Length == 0) turretHitFrames = LoadSeq("Explosion_blue_oval");
            if (poisonFrames == null || poisonFrames.Length == 0) poisonFrames = LoadSeq("Explosion_gas");
            if (toxicFrames == null || toxicFrames.Length == 0) toxicFrames = LoadSeq("Explosion_gas_circle");
            if (specialFrames == null || specialFrames.Length == 0) specialFrames = LoadSeq("Nuclear_explosion");
        }

        private static Sprite[] LoadSeq(string folder)
        {
            var list = new List<Sprite>(10);
            for (int i = 1; i <= 10; i++)
            {
                var sp = Resources.Load<Sprite>($"UI/QuizBattle/Vfx/{folder}/{folder}{i}");
                if (sp != null) list.Add(sp);
            }
            return list.ToArray();
        }

        private void ClearAll()
        {
            for (int i = 0; i < _nodes.Count; i++)
                if (_nodes[i].Rect != null) Destroy(_nodes[i].Rect.gameObject);
            _nodes.Clear();
        }

#if UNITY_EDITOR
        [ContextMenu("Auto-Fill VFX Frames (1-Click)")]
        private void AutoFillVfxFrames()
        {
            hitFrames = LoadSeq("Explosion");
            healFrames = LoadSeq("Explosion_blue_circle");
            turretHitFrames = LoadSeq("Explosion_blue_oval");
            poisonFrames = LoadSeq("Explosion_gas");
            toxicFrames = LoadSeq("Explosion_gas_circle");
            specialFrames = LoadSeq("Nuclear_explosion");
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log("[QuizBattleVfx] Auto-filled all 6 VFX sequences (60 frames).");
        }
#endif
    }
}
