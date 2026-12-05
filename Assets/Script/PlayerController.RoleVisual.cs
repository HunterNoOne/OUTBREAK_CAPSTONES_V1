using OUTBREAK.Core;
using UnityEngine;

public partial class PlayerController
{
    [Header("Role Visuals")]
    [SerializeField] private GameObject infectedVisualPrefab;
    [SerializeField] private RuntimeAnimatorController infectedAnimatorController;
    [SerializeField, Min(0.1f)] private float infectedVisualWorldScale = 1f;
    [SerializeField] private Vector3 infectedVisualLocalPosition = Vector3.zero;
    [SerializeField] private Vector3 infectedVisualLocalEulerAngles = Vector3.zero;

    private Renderer[] _survivorRenderers;
    private Animator _survivorAnimator;
    private GameObject _infectedVisualInstance;
    private Animator _infectedAnimator;
    private OUTBREAK.Game.InfectedAbilityController _infectedAbilities;
    private PlayerRole _renderedVisualRole = PlayerRole.Unassigned;

    private void InitializeRoleVisuals()
    {
        _survivorAnimator = _animator;
        _survivorRenderers = GetComponentsInChildren<Renderer>(true);
        _infectedAbilities = GetComponent<OUTBREAK.Game.InfectedAbilityController>();
    }

    private void RefreshRoleVisuals(bool force = false)
    {
        if (_playerState == null || !_playerState.IsNetworkReady) return;

        PlayerRole role = _playerState.CurrentRole;
        if (!force && role == _renderedVisualRole) return;

        bool showInfected = role == PlayerRole.Infected;
        if (showInfected)
            EnsureInfectedVisual();

        if (_survivorRenderers != null)
        {
            foreach (Renderer renderer in _survivorRenderers)
            {
                if (renderer != null)
                    renderer.enabled = !showInfected;
            }
        }

        if (_survivorAnimator != null)
        {
            _survivorAnimator.enabled = !showInfected;
            if (!showInfected)
            {
                if (HasInputAuthority)
                {
                    // The local camera culls the body, but held-item sockets still need animated transforms.
                    _survivorAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }

                // Bắt buộc RigBuilder khởi động lại an toàn (Tắt/Bật lại component để tránh lỗi PlayableGraph của Animator)
                var rigBuilder = _survivorAnimator.GetComponent<UnityEngine.Animations.Rigging.RigBuilder>();
                if (rigBuilder != null) 
                {
                    rigBuilder.enabled = false;
                    rigBuilder.enabled = true;
                }
            }
        }

        if (_infectedVisualInstance != null)
            _infectedVisualInstance.SetActive(showInfected);

        if (_infectedAnimator != null)
            _infectedAnimator.enabled = showInfected;

        _animator = showInfected && _infectedAnimator != null
            ? _infectedAnimator
            : _survivorAnimator;
            
        if (_animator != null)
        {
            _animatorHasSpeedParam = HasAnimatorParameterHash(_animator, AnimSpeedHash);
            _animatorHasHandupParam = HasAnimatorParameterHash(_animator, AnimHandupHash);
            _animatorHasItemPoseParam = HasAnimatorParameterHash(_animator, AnimItemPoseHash);
            _animatorHasIsAimingParam = HasAnimatorParameterHash(_animator, AnimIsAimingHash);
            _animatorHasIsCrawlingParam = HasAnimatorParameterHash(_animator, AnimIsCrawlingHash);
            _animatorHasCrawlSpeedParam = HasAnimatorParameterHash(_animator, AnimCrawlSpeedHash);

            _upperBodyLayerIndex = -1;
            _upperBodyDefaultWeight = 1f;
            for (int i = 1; i < _animator.layerCount; i++)
            {
                if (_animator.GetLayerName(i).Trim().Equals("UpperBody", System.StringComparison.OrdinalIgnoreCase))
                {
                    _upperBodyLayerIndex = i;
                    float w = _animator.GetLayerWeight(i);
                    _upperBodyDefaultWeight = w > 0f ? w : 1f;
                    break;
                }
            }
        }

        _renderedVisualRole = role;
    }

    private void EnsureInfectedVisual()
    {
        if (_infectedVisualInstance != null || infectedVisualPrefab == null)
            return;

        _infectedVisualInstance = Instantiate(infectedVisualPrefab, transform, false);
        _infectedVisualInstance.name = "[Infected Visual]";
        _infectedVisualInstance.transform.localPosition = infectedVisualLocalPosition;
        _infectedVisualInstance.transform.localRotation = Quaternion.Euler(infectedVisualLocalEulerAngles);

        Vector3 parentScale = transform.lossyScale;
        float targetScale = Mathf.Approximately(infectedVisualWorldScale, 4f) ? 1f : infectedVisualWorldScale;

        if (Mathf.Approximately(targetScale, 1f))
        {
            _infectedVisualInstance.transform.localScale = infectedVisualPrefab.transform.localScale;
        }
        else
        {
            _infectedVisualInstance.transform.localScale = new Vector3(
                SafeScale(targetScale, parentScale.x),
                SafeScale(targetScale, parentScale.y),
                SafeScale(targetScale, parentScale.z));
        }

        SetLayerRecursively(_infectedVisualInstance.transform, gameObject.layer);

        foreach (Camera modelCamera in _infectedVisualInstance.GetComponentsInChildren<Camera>(true))
            modelCamera.enabled = false;
        foreach (AudioListener listener in _infectedVisualInstance.GetComponentsInChildren<AudioListener>(true))
            listener.enabled = false;
        foreach (Collider modelCollider in _infectedVisualInstance.GetComponentsInChildren<Collider>(true))
            modelCollider.enabled = false;

        _infectedAnimator = Outbreak.Infected.InfectedAnimatorResolver.Find(_infectedVisualInstance, true);
        if (_infectedAnimator == null)
            _infectedAnimator = _infectedVisualInstance.GetComponentInChildren<Animator>(true);
        if (_infectedAnimator != null)
        {
            Transform visualRoot = _infectedAnimator.transform;
            foreach (Renderer renderer in _infectedVisualInstance.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null)
                    continue;
                renderer.enabled = renderer.transform == visualRoot || renderer.transform.IsChildOf(visualRoot);
            }

            _infectedAnimator.applyRootMotion = false;
            if (infectedAnimatorController != null)
                _infectedAnimator.runtimeAnimatorController = infectedAnimatorController;
        }

        _infectedVisualInstance.SetActive(false);
    }

    public void PlayRoleAttackAnimation()
    {
        SetAnimatorTrigger("Attack");
        if (_playerState != null && _playerState.IsInfected)
        {
            PlayerCamera cameraController = GetComponent<PlayerCamera>();
            if (cameraController != null)
                cameraController.PlayInfectedAttackFeedback();
        }
    }

    public void PlayRoleFeverCastAnimation()
    {
        SetAnimatorTrigger("FeverCast");
    }

    public void PlayRoleSniffAnimation()
    {
        SetAnimatorTrigger("Sniff");
    }

    public void PlayRoleOutbreakAnimation()
    {
        SetAnimatorTrigger("Howl");
    }

    public Animator InfectedVisualAnimator => _infectedAnimator;

    public void PlayRoleParalysisAnimation()
    {
        SetAnimatorTrigger("Paralysis");
    }

    public void PlayRoleTrailAnimation()
    {
        SetAnimatorTrigger("Trail");
    }

    private void SetAnimatorTrigger(string parameterName)
    {
        if (_animator == null || !HasAnimatorParameter(_animator, parameterName, AnimatorControllerParameterType.Trigger))
            return;

        _animator.SetTrigger(parameterName);
    }

    private static bool HasAnimatorParameter(
        Animator animator,
        string parameterName,
        AnimatorControllerParameterType parameterType)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.type == parameterType && parameter.name == parameterName)
                return true;
        }

        return false;
    }

    private static bool HasAnimatorParameterHash(Animator animator, int hash)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == hash)
                return true;
        }

        return false;
    }

    private static float SafeScale(float targetWorldScale, float parentScale)
    {
        return Mathf.Abs(parentScale) > 0.0001f ? targetWorldScale / Mathf.Abs(parentScale) : targetWorldScale;
    }

    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        foreach (Transform child in root)
            SetLayerRecursively(child, layer);
    }
}
