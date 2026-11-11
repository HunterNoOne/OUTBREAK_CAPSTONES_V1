using UnityEngine;

/// <summary>VFX runtime đơn giản: ba vòng vàng xoay trên đầu người đang bị choáng.</summary>
public class StunVFX : MonoBehaviour
{
    private float _until;
    private Transform[] _rings;

    public static void Show(PlayerController player, float duration)
    {
        if (player == null) return;
        Show(player as MonoBehaviour, duration);
    }

    public static void Show(Outbreak.Infected.InfectedController infected, float duration)
    {
        if (infected == null) return;
        Show(infected as MonoBehaviour, duration);
    }

    private static void Show(MonoBehaviour target, float duration)
    {
        if (target == null) return;
        StunVFX vfx = target.GetComponent<StunVFX>();
        if (vfx == null) vfx = target.gameObject.AddComponent<StunVFX>();
        vfx._until = Mathf.Max(vfx._until, Time.time + duration);
    }

    private void Awake()
    {
        _rings = new Transform[3];
        for (int i = 0; i < _rings.Length; i++)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "VFX_Stun_Ring";
            ring.transform.SetParent(transform, false);
            ring.transform.localScale = new Vector3(0.36f, 0.025f, 0.36f);
            ring.transform.localPosition = new Vector3(0f, 2f + i * 0.2f, 0f);
            Collider collider = ring.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            Renderer renderer = ring.GetComponent<Renderer>();
            if (renderer != null) renderer.material.color = new Color(1f, 0.82f, 0.05f);
            _rings[i] = ring.transform;
        }
    }

    private void Update()
    {
        if (Time.time >= _until) { Destroy(this); return; }
        for (int i = 0; i < _rings.Length; i++)
        {
            if (_rings[i] == null) continue;
            _rings[i].Rotate(0f, 180f * Time.deltaTime * (i % 2 == 0 ? 1f : -1f), 0f);
        }
    }

    private void OnDestroy()
    {
        if (_rings == null) return;
        foreach (Transform ring in _rings) if (ring != null) Destroy(ring.gameObject);
    }
}
