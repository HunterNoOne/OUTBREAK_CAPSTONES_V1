using Fusion;
using UnityEngine;

namespace Outbreak.Interaction
{
    public class DoorInteractable : NetworkInteractableObject
    {
        [Header("Door Settings")]
        [SerializeField] private Transform doorHinge;
        [SerializeField] private Transform doorPanel;
        [SerializeField] private Transform doorHandle;
        [SerializeField] private Vector3 openEulerAngles = new Vector3(0f, -90f, 0f);
        [SerializeField] private Vector3 closedEulerAngles = Vector3.zero;
        [SerializeField] private float smoothSpeed = 8f;

        [Networked] public NetworkBool NetworkedIsOpen { get; set; }
        [Networked] public NetworkBool NetworkedIsLocked { get; set; }

        private bool localIsOpen = false;
        private bool localIsLocked = false;
        private bool isHingeSetup = false;

        public bool IsOpen
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsOpen : localIsOpen;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
                        NetworkedIsOpen = value;
                }
                else
                {
                    localIsOpen = value;
                }
            }
        }

        public bool IsLocked
        {
            get => (Object != null && Object.IsValid) ? (bool)NetworkedIsLocked : localIsLocked;
            set
            {
                if (Object != null && Object.IsValid)
                {
                    if (Runner != null && Runner.IsServer)
                        NetworkedIsLocked = value;
                }
                else
                {
                    localIsLocked = value;
                }
            }
        }

        private void Awake()
        {
            interactionType = InteractType.Instant;
            if (maxInteractionDistance < 3.5f)
            {
                maxInteractionDistance = 3.5f;
            }

            SetupHinge();
        }

        public override void Spawned()
        {
            base.Spawned();
            SetupHinge();
        }

        private void SetupHinge()
        {
            if (isHingeSetup) return;

            // 1. Tự động tìm DoorPanel nếu chưa gán
            if (doorPanel == null)
            {
                if (name.IndexOf("doorpanel", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    doorPanel = transform;
                }
                else
                {
                    doorPanel = transform.Find("DoorPanel");
                    if (doorPanel == null)
                    {
                        foreach (Transform t in transform.GetComponentsInChildren<Transform>(true))
                        {
                            if (t != transform && t.name.IndexOf("doorpanel", System.StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                doorPanel = t;
                                break;
                            }
                        }
                    }
                }
            }

            // 2. Tự động tìm DoorHandle nếu chưa gán
            if (doorHandle == null)
            {
                doorHandle = transform.Find("DoorHandle");
                if (doorHandle == null && transform.parent != null)
                {
                    doorHandle = transform.parent.Find("DoorHandle");
                }
                if (doorHandle == null)
                {
                    Transform searchRoot = transform.parent != null ? transform.parent : transform;
                    foreach (Transform t in searchRoot.GetComponentsInChildren<Transform>(true))
                    {
                        if (t != transform && t != doorPanel && t.name.IndexOf("doorhandle", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            doorHandle = t;
                            break;
                        }
                    }
                }
            }

            // 3. Thiết lập bản lề lệch mép bên trái (Hinge Pivot) để cửa chỉ gồm DoorPanel & DoorHandle xoay từ mép trái thay vì xoay giữa
            if (doorPanel != null)
            {
                Transform existingPivot = transform.Find("HingePivot");
                if (existingPivot == null && doorHinge != null && doorHinge.name == "HingePivot")
                {
                    existingPivot = doorHinge;
                }

                if (existingPivot == null)
                {
                    Bounds localBounds = CalculateLocalBounds(doorPanel, transform);

                    float sizeX = localBounds.size.x;
                    float sizeZ = localBounds.size.z;

                    Vector3 pivotLocal;

                    if (sizeX >= sizeZ)
                    {
                        float pivotX = localBounds.min.x;
                        if (doorHandle != null)
                        {
                            Vector3 handleLocal = transform.InverseTransformPoint(doorHandle.position);
                            if (handleLocal.x < localBounds.center.x)
                            {
                                pivotX = localBounds.max.x;
                            }
                            else
                            {
                                pivotX = localBounds.min.x;
                            }
                        }

                        pivotLocal = new Vector3(pivotX, localBounds.min.y, localBounds.center.z);
                    }
                    else
                    {
                        float pivotZ = localBounds.min.z;
                        if (doorHandle != null)
                        {
                            Vector3 handleLocal = transform.InverseTransformPoint(doorHandle.position);
                            if (handleLocal.z < localBounds.center.z)
                            {
                                pivotZ = localBounds.max.z;
                            }
                            else
                            {
                                pivotZ = localBounds.min.z;
                            }
                        }

                        pivotLocal = new Vector3(localBounds.center.x, localBounds.min.y, pivotZ);
                    }

                    GameObject hingeObj = new GameObject("HingePivot");
                    hingeObj.transform.SetParent(transform, false);
                    hingeObj.transform.localPosition = pivotLocal;
                    hingeObj.transform.localRotation = Quaternion.identity;
                    hingeObj.transform.localScale = Vector3.one;

                    doorPanel.SetParent(hingeObj.transform, true);
                    if (doorHandle != null)
                    {
                        doorHandle.SetParent(hingeObj.transform, true);
                    }

                    doorHinge = hingeObj.transform;
                }
                else
                {
                    doorHinge = existingPivot;
                    if (doorHandle != null && doorHandle.parent != doorHinge && doorHandle.parent != doorPanel)
                    {
                        doorHandle.SetParent(doorHinge, true);
                    }
                }
            }
            else
            {
                if (doorHinge == null) doorHinge = transform;
            }

            // 4. Góc mở nghiêng lệch sang trái (-90 độ Y)
            if (openEulerAngles == new Vector3(0f, 90f, 0f))
            {
                openEulerAngles = new Vector3(0f, -90f, 0f);
            }

            // 5. Đảm bảo có Collider để PlayerInteractionDetector luôn nhận diện được khi Player lại gần
            Collider col = GetComponentInChildren<Collider>();
            if (col == null)
            {
                BoxCollider boxCol = gameObject.AddComponent<BoxCollider>();
                if (doorPanel != null)
                {
                    Bounds b = CalculateLocalBounds(doorPanel, transform);
                    boxCol.center = b.center;
                    boxCol.size = new Vector3(
                        Mathf.Max(b.size.x, 0.6f),
                        Mathf.Max(b.size.y, 2.2f),
                        Mathf.Max(b.size.z, 0.6f)
                    );
                }
                else
                {
                    boxCol.size = new Vector3(1.2f, 2.4f, 0.4f);
                    boxCol.center = new Vector3(0f, 1.2f, 0f);
                }
            }

            isHingeSetup = true;
        }

        private Bounds CalculateLocalBounds(Transform target, Transform relativeTo)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Vector3 targetLocal = relativeTo.InverseTransformPoint(target.position);
                return new Bounds(targetLocal, new Vector3(1f, 2f, 0.1f));
            }

            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            foreach (Renderer r in renderers)
            {
                Bounds b = r.bounds;
                Vector3[] corners = new Vector3[8]
                {
                    new Vector3(b.min.x, b.min.y, b.min.z),
                    new Vector3(b.min.x, b.min.y, b.max.z),
                    new Vector3(b.min.x, b.max.y, b.min.z),
                    new Vector3(b.min.x, b.max.y, b.max.z),
                    new Vector3(b.max.x, b.min.y, b.min.z),
                    new Vector3(b.max.x, b.min.y, b.max.z),
                    new Vector3(b.max.x, b.max.y, b.min.z),
                    new Vector3(b.max.x, b.max.y, b.max.z),
                };

                foreach (Vector3 corner in corners)
                {
                    Vector3 localPt = relativeTo.InverseTransformPoint(corner);
                    min = Vector3.Min(min, localPt);
                    max = Vector3.Max(max, localPt);
                }
            }

            Bounds localBounds = new Bounds();
            localBounds.SetMinMax(min, max);
            return localBounds;
        }

        public override string GetInteractionPrompt(PlayerController player)
        {
            if (IsLocked)
                return "Cửa đã bị khóa!";

            return IsOpen ? "[E] Đóng Cửa" : "[E] Mở Cửa";
        }

        public override bool CanInteract(PlayerController player)
        {
            if (IsLocked) return false;
            if (player == null) return false;

            Vector3 playerPos = player.transform.position;
            float minDist = Vector3.Distance(transform.position, playerPos);

            if (doorPanel != null)
            {
                minDist = Mathf.Min(minDist, Vector3.Distance(doorPanel.position, playerPos));
            }
            if (doorHandle != null)
            {
                minDist = Mathf.Min(minDist, Vector3.Distance(doorHandle.position, playerPos));
            }

            Collider[] colliders = GetComponentsInChildren<Collider>();
            foreach (var c in colliders)
            {
                if (c != null && c.enabled)
                {
                    Vector3 closest = c.ClosestPoint(playerPos);
                    minDist = Mathf.Min(minDist, Vector3.Distance(closest, playerPos));
                }
            }

            return minDist <= Mathf.Max(maxInteractionDistance, 3.5f);
        }

        public override void OnInteract(PlayerController player)
        {
            IsOpen = !IsOpen;
            Debug.Log($"[Door] Trạng thái cửa thay đổi: {(IsOpen ? "Mở" : "Đóng")}");

            // Cập nhật UI prompt tức thì khi tương tác
            if (InteractionUI.Instance != null && player != null)
            {
                InteractionUI.Instance.ShowPrompt(GetInteractionPrompt(player), false, 0f);
            }
        }

        public override void Render()
        {
            if (doorHinge == null) return;

            Vector3 targetRot = IsOpen ? openEulerAngles : closedEulerAngles;
            float dt = Runner != null ? Runner.DeltaTime : Time.deltaTime;
            doorHinge.localRotation = Quaternion.Slerp(doorHinge.localRotation, Quaternion.Euler(targetRot), dt * smoothSpeed);
        }
    }
}
