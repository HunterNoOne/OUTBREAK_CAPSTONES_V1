using UnityEngine;
public class SecurityCameraPoint : MonoBehaviour
{
    [Header("Camera Info")]
    public int cameraIndex;
    public string cameraCode = "CAM 01";
    public string roomName = "Main Hall";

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
