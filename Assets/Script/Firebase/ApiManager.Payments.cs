using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class CoinPackageData
{
    public string packageId;
    public string name;
    public int amountVnd;
    public int coins;
}

[Serializable]
public class CreatePayOsLinkRequestData
{
    public string packageId;
}

[Serializable]
public class CreatePayOsLinkResponseData
{
    public long orderCode;
    public string packageId;
    public int amountVnd;
    public int coins;
    public string qrImageUrl;
    public string checkoutUrl;
    public string accountNumber;
    public string accountName;
    public string description;
}

[Serializable]
public class PayOsOrderStatusData
{
    public long orderCode;
    public string status;
    public int amountVnd;
    public int coins;
    public int currentCoins;
    public string createdAt;
    public string paidAt;
}

public partial class ApiManager
{
    public async Task<CreatePayOsLinkResponseData> CreatePayOsLinkAsync(string packageId)
    {
        string url = $"{GetBaseUrl()}/api/payments/payos/create-link";
        string body = JsonUtility.ToJson(new CreatePayOsLinkRequestData { packageId = packageId });

        using var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
        req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        AttachPaymentAuthHeaders(req);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        req.certificateHandler = new AcceptAllCertificates();
#endif
        req.timeout = 15;

        var op = req.SendWebRequest();
        while (!op.isDone) await Task.Yield();

        if (req.result == UnityWebRequest.Result.Success)
            return JsonUtility.FromJson<CreatePayOsLinkResponseData>(req.downloadHandler.text);

        Debug.LogWarning($"[ApiManager] CreatePayOsLink failed ({req.responseCode}): {req.downloadHandler?.text}");
        return null;
    }

    public async Task<PayOsOrderStatusData> GetPayOsOrderStatusAsync(long orderCode)
    {
        string url = $"{GetBaseUrl()}/api/payments/payos/{orderCode}/status";
        using var req = UnityWebRequest.Get(url);
        AttachPaymentAuthHeaders(req);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        req.certificateHandler = new AcceptAllCertificates();
#endif
        req.timeout = 10;

        var op = req.SendWebRequest();
        while (!op.isDone) await Task.Yield();

        if (req.result == UnityWebRequest.Result.Success)
            return JsonUtility.FromJson<PayOsOrderStatusData>(req.downloadHandler.text);

        return null;
    }

    private static void AttachPaymentAuthHeaders(UnityWebRequest req)
    {
        if (GameSession.CurrentUser != null && !string.IsNullOrEmpty(GameSession.CurrentUser.uid))
            req.SetRequestHeader("X-User-Uid", GameSession.CurrentUser.uid);

        if (!string.IsNullOrEmpty(GameSession.SessionId))
            req.SetRequestHeader("X-Session-Id", GameSession.SessionId);

        if (!string.IsNullOrEmpty(GameSession.FirebaseIdToken))
            req.SetRequestHeader("Authorization", $"Bearer {GameSession.FirebaseIdToken}");
    }
}
