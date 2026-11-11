using UnityEngine;
using UnityEngine.UI;

public class SecurityCameraPoint : MonoBehaviour
{
    [Header("Camera Info")]
    public int cameraIndex;
    public string cameraCode = "CAM 01";
    public string roomName = "Main Hall";

    [Header("World TV (Optional)")]
    [Tooltip("Kéo RawImage của màn hình TV 3D trong phòng vào đây.\nCamera này sẽ LUÔN chiếu hình lên TV đó, bất kể DCA có mở Dashboard hay không.")]
    public RawImage worldTVTarget;

    /// <summary>true nếu camera này được gán vào một TV vật lý 3D trong scene.</summary>
    public bool IsWorldTV => worldTVTarget != null;

    [SerializeField] private Camera camComponent;

    public Camera CamComponent
    {
        get
        {
            if (camComponent == null)
            {
                camComponent = GetComponent<Camera>();
                if (camComponent == null)
                    camComponent = GetComponentInChildren<Camera>(true);
            }
            return camComponent;
        }
        set => camComponent = value;
    }

    private void Awake()
    {
        if (camComponent == null)
        {
            camComponent = GetComponent<Camera>();
            if (camComponent == null)
                camComponent = GetComponentInChildren<Camera>(true);
        }
    }
}
