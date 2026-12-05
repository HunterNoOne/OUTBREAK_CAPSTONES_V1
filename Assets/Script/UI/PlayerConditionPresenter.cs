using OUTBREAK.Game;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public sealed class PlayerConditionPresenter : MonoBehaviour
{
    private PlayerState _source;
    private Camera _camera;
    private Volume _volume;
    private VolumeProfile _profile;
    private PlayerConditionHUD _hud;
    private float _downedBlend;
    public float DownedBlend => _downedBlend;

    public void Bind(PlayerState source, Camera camera)
    {
        _source = source;
        _camera = camera;
        if (_hud == null) _hud = PlayerConditionHUD.Create(source);
        if (_volume != null) return;
        HDAdditionalCameraData hd = camera.GetComponent<HDAdditionalCameraData>();
        Transform anchor = hd != null && hd.volumeAnchorOverride != null ? hd.volumeAnchorOverride : camera.transform;
        GameObject localVolume = new GameObject("[Local downed camera volume]");
        localVolume.transform.SetParent(anchor, false);
        // A tiny local volume follows this camera's volume anchor. No global profile is edited.
        localVolume.layer = 0;
        if (hd != null)
        {
            int mask = hd.volumeLayerMask.value;
            for (int i = 0; i < 32; i++) if ((mask & (1 << i)) != 0) { localVolume.layer = i; break; }
        }
        SphereCollider bounds = localVolume.AddComponent<SphereCollider>();
        bounds.isTrigger = true;
        bounds.radius = 0.025f;
        _volume = localVolume.AddComponent<Volume>();
        _volume.isGlobal = false;
        _volume.blendDistance = 0f;
        _volume.priority = 200f;
        _volume.weight = 0f;
        _profile = ScriptableObject.CreateInstance<VolumeProfile>();
        DepthOfField blur = _profile.Add<DepthOfField>(true);
        blur.focusMode.Override(DepthOfFieldMode.Manual);
        blur.nearFocusStart.Override(0f);
        blur.nearFocusEnd.Override(0f);
        blur.farFocusStart.Override(1.5f);
        blur.farFocusEnd.Override(10f);
        blur.quality.value = 3; // Custom quality: cap the blur radius instead of inheriting a heavy map preset.
        blur.farMaxBlur = 4f;
        blur.nearMaxBlur = 0f;
        blur.resolution = DepthOfFieldResolution.Half;
        ColorAdjustments color = _profile.Add<ColorAdjustments>(true);
        color.saturation.Override(-25f);
        _volume.sharedProfile = _profile;
    }

    private void Update()
    {
        bool valid = _source != null && _source.Object != null && _source.Object.IsValid && _source.HasInputAuthority;
        bool downed = valid && !_source.IsInfected && _source.IsIncapacitated;
        _downedBlend = Mathf.MoveTowards(_downedBlend, downed ? 1f : 0f, Time.unscaledDeltaTime / 0.3f);
        if (_volume != null) _volume.weight = _downedBlend;
        if (_hud != null) _hud.Refresh(_downedBlend * (downed ? 0.92f + 0.08f * Mathf.Sin(Time.unscaledTime * 2.5f) : 1f));
    }

    private void OnDisable()
    {
        _downedBlend = 0f;
        if (_volume != null) _volume.weight = 0f;
        if (_hud != null) _hud.gameObject.SetActive(false);
    }
    private void OnEnable() { if (_hud != null) _hud.gameObject.SetActive(true); }
    private void OnDestroy()
    {
        if (_hud != null) Destroy(_hud.gameObject);
        if (_volume != null) Destroy(_volume.gameObject);
        if (_profile != null) Destroy(_profile);
    }
}
