using System.Collections;
using UnityEngine;
using TMPro;
using OUTBREAK.Core;
using OUTBREAK.Game;
using OUTBREAK.DCA;

namespace Outbreak.PasswordDoor
{
    /// <summary>
    /// Hiển thị cảnh báo đột nhập cho phe Infected khi Survivor nhập sai mã Morse.
    /// Theo GDD: "Sai -> còi báo động, Infected thấy vị trí cửa 5 giây".
    /// </summary>
    public class SecretDoorAlarmIndicator : MonoBehaviour
    {
        [Header("Visual Marker Setup")]
        [Tooltip("Prefab hoặc GameObject Marker báo hiệu hiển thị vị trí cửa cho Infected")]
        [SerializeField] private GameObject alertMarkerPrefab;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sfxInfectedAlertChime;

        private GameObject _activeMarker;
        private Coroutine _alertCoroutine;

        private void OnEnable()
        {
            BioAutoDoorController.OnPasswordAlarmTriggered += HandleDoorAlarm;
        }

        private void OnDisable()
        {
            BioAutoDoorController.OnPasswordAlarmTriggered -= HandleDoorAlarm;
            if (_alertCoroutine != null)
            {
                StopCoroutine(_alertCoroutine);
                _alertCoroutine = null;
            }
            if (_activeMarker != null)
            {
                Destroy(_activeMarker);
            }
        }

        private void HandleDoorAlarm(Vector3 doorPosition, float duration)
        {
            // Kiểm tra xem Local Player có phải là Infected không
            PlayerState localPlayer = null;
            var allPlayers = PlayerState.AllPlayers;
            for (int i = 0; i < allPlayers.Count; i++)
            {
                var ps = allPlayers[i];
                if (ps != null && ps.Object != null && ps.Object.IsValid && ps.HasInputAuthority)
                {
                    localPlayer = ps;
                    break;
                }
            }

            if (localPlayer == null)
            {
                var runner = FindAnyObjectByType<Fusion.NetworkRunner>();
                if (runner != null)
                {
                    localPlayer = PlayerState.FindLocalPlayer(runner);
                }
            }

            bool isInfected = (localPlayer != null && localPlayer.IsInfected);

            if (!isInfected) return;

            if (_alertCoroutine != null)
            {
                StopCoroutine(_alertCoroutine);
            }

            _alertCoroutine = StartCoroutine(ShowAlarmForInfected(doorPosition, duration));
        }

        private IEnumerator ShowAlarmForInfected(Vector3 doorPosition, float duration)
        {
            if (_activeMarker == null)
            {
                if (alertMarkerPrefab != null)
                {
                    _activeMarker = Instantiate(alertMarkerPrefab, doorPosition + Vector3.up * 2f, Quaternion.identity);
                }
                else
                {
                    // Tự tạo Marker 3D nếu chưa có Prefab
                    _activeMarker = CreateProceduralAlarmMarker(doorPosition + Vector3.up * 2.2f);
                }
            }
            else
            {
                _activeMarker.transform.position = doorPosition + Vector3.up * 2.2f;
                _activeMarker.SetActive(true);
            }

            if (audioSource != null && sfxInfectedAlertChime != null)
            {
                audioSource.PlayOneShot(sfxInfectedAlertChime);
            }

            Debug.Log($"<color=red>[Infected Alert] Còi báo động Kho Mật hú! Thấy vị trí cửa trong {duration} giây!</color>");

            float timer = duration;
            Camera mainCam = Camera.main;
            while (timer > 0f)
            {
                if (mainCam == null || !mainCam.isActiveAndEnabled)
                    mainCam = Camera.main;
                if (_activeMarker != null && mainCam != null)
                {
                    // Hướng marker về phía camera người chơi (Billboard)
                    _activeMarker.transform.rotation = Quaternion.LookRotation(_activeMarker.transform.position - mainCam.transform.position);
                }

                timer -= Time.deltaTime;
                yield return null;
            }

            if (_activeMarker != null)
            {
                _activeMarker.SetActive(false);
            }

            _alertCoroutine = null;
        }

        private GameObject CreateProceduralAlarmMarker(Vector3 pos)
        {
            GameObject marker = new GameObject("[Infected_SecretDoor_Marker]");
            marker.transform.position = pos;

            // Hình cầu phát sáng đỏ
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.transform.SetParent(marker.transform, false);
            sphere.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);

            var col = sphere.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var rend = sphere.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = Color.red;
                if (rend.material.HasProperty("_EmissionColor"))
                {
                    rend.material.SetColor("_EmissionColor", Color.red * 2.5f);
                }
            }

            // Chữ cảnh báo TextMeshPro 3D
            GameObject textObj = new GameObject("Txt_Alert");
            textObj.transform.SetParent(marker.transform, false);
            textObj.transform.localPosition = new Vector3(0f, 0.6f, 0f);

            var tmp = textObj.AddComponent<TextMeshPro>();
            tmp.text = "ALERT: SECRET VAULT!";
            tmp.fontSize = 4;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.red;

            return marker;
        }
    }
}
