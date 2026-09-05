using UnityEngine;


public sealed class PlayerHUDBootstrap : MonoBehaviour
{
    public static PlayerHUDBootstrap Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
}
