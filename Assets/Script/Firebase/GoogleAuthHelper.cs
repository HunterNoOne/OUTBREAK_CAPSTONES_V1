using System;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Helper class for handling Google Sign-In on Windows PC in Unity.
/// Uses a local HttpListener loopback to seamlessly receive the OAuth callback.
/// </summary>
public class GoogleAuthHelper : MonoBehaviour
{
    private static GoogleAuthHelper _instance;
    public static GoogleAuthHelper Instance
    {
        get
        {
            if (_instance == null)
            {
#if UNITY_2023_1_OR_NEWER
                _instance = FindFirstObjectByType<GoogleAuthHelper>(FindObjectsInactive.Include);
#else
                _instance = FindObjectOfType<GoogleAuthHelper>(true);
#endif
                if (_instance == null)
                {
                    var go = new GameObject("GoogleAuthHelper (AutoCreated)");
                    _instance = go.AddComponent<GoogleAuthHelper>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
        private set => _instance = value;
    }

    [Header("OAuth Configuration")]
    [Tooltip("Client ID from google-services.json (Web OAuth client)")]
    [SerializeField] private string googleClientId = "932828475300-o8d62e3ouami8cs7vj6nh2j7qc5tsq6h.apps.googleusercontent.com";

    private const int CallbackPort = 5127;
    private const string RedirectUri = "http://localhost:5127/callback/";

    private HttpListener _listener;
    private TaskCompletionSource<string> _tokenSource;

    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        transform.SetParent(null); // must be root before DontDestroyOnLoad
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// Starts the Google Sign-In flow:
    /// 1. Starts a local loopback listener on port 5127.
    /// 2. Opens the default browser to Google OAuth.
    /// 3. Returns the acquired Google ID Token / Auth code asynchronously.
    /// </summary>
    public async Task<string> StartGoogleSignInAsync()
    {
        _tokenSource = new TaskCompletionSource<string>();

        try
        {
            // Build Google OAuth2 URL (OpenID Connect id_token flow)
            string authUrl = $"https://accounts.google.com/o/oauth2/v2/auth?" +
                             $"client_id={Uri.EscapeDataString(googleClientId)}" +
                             $"&redirect_uri={Uri.EscapeDataString(RedirectUri)}" +
                             $"&response_type=id_token" +
                             $"&scope={Uri.EscapeDataString("openid email profile")}" +
                             $"&nonce={Guid.NewGuid():N}";

            Debug.Log($"[GoogleAuthHelper] Opening browser for Google Sign-In: {authUrl}");
            
            // Start listener before or right around browser open
            StartLocalListener();

            // Open browser
            Application.OpenURL(authUrl);

            // Wait for user to complete login in browser (with 2 minute timeout)
            var completedTask = await Task.WhenAny(_tokenSource.Task, Task.Delay(120000));
            if (completedTask == _tokenSource.Task)
            {
                return await _tokenSource.Task;
            }
            else
            {
                Debug.LogWarning("[GoogleAuthHelper] Google Sign-In timed out (2 minutes).");
                StopLocalListener();
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GoogleAuthHelper] Google Sign-In failed: {ex.Message}");
            StopLocalListener();
            return null;
        }
    }

    private void StartLocalListener()
    {
        StopLocalListener();

        try
        {
            _listener = new HttpListener();
            _listener.Prefixes.Add($"http://localhost:{CallbackPort}/");
            _listener.Start();
            Task.Run(ListenForCallback);
            Debug.Log($"[GoogleAuthHelper] LocalListener started on http://localhost:{CallbackPort}/");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[GoogleAuthHelper] Failed localhost prefix: {ex.Message}. Trying 127.0.0.1...");
            try
            {
                StopLocalListener();
                _listener = new HttpListener();
                _listener.Prefixes.Add($"http://127.0.0.1:{CallbackPort}/");
                _listener.Start();
                Task.Run(ListenForCallback);
                Debug.Log($"[GoogleAuthHelper] LocalListener started on http://127.0.0.1:{CallbackPort}/");
            }
            catch (Exception ex2)
            {
                Debug.LogError($"[GoogleAuthHelper] Failed to start HttpListener: {ex2.Message}");
            }
        }
    }

    private async Task ListenForCallback()
    {
        try
        {
            while (_listener != null && _listener.IsListening)
            {
                var context = await _listener.GetContextAsync();
                var req = context.Request;
                var res = context.Response;

                // Handle GET callback
                string idToken = req.QueryString["id_token"];

                // Since OAuth Implicit flow puts id_token in URL hash (#id_token=...),
                // send a tiny HTML page that extracts hash and redirects as query param
                if (string.IsNullOrEmpty(idToken) && req.Url.AbsolutePath.Contains("callback"))
                {
                    string scriptHtml = @"<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>OUTBREAK - Google Login</title>
    <style>
        body { font-family: Arial, sans-serif; background: #121212; color: #fff; text-align: center; padding: 50px; }
        .box { background: #1e1e1e; padding: 30px; border-radius: 8px; max-width: 400px; margin: auto; border: 1px solid #333; }
        h2 { color: #2A9D8F; }
    </style>
</head>
<body>
    <div class='box'>
        <h2>☣️ OUTBREAK ☣️</h2>
        <p id='msg'>Đang chuyển tiếp mã xác thực về game...</p>
    </div>
    <script>
        const hash = window.location.hash.substring(1);
        const params = new URLSearchParams(hash);
        const token = params.get('id_token');
        if (token) {
            window.location.href = '/callback/?id_token=' + token;
        } else {
            const queryParams = new URLSearchParams(window.location.search);
            if (queryParams.has('id_token')) {
                document.getElementById('msg').innerHTML = '✅ Đăng nhập thành công! Bạn có thể đóng tab này và quay lại game.';
            } else {
                document.getElementById('msg').innerHTML = '❌ Không tìm thấy mã xác thực.';
            }
        }
    </script>
</body>
</html>";
                    byte[] buffer = Encoding.UTF8.GetBytes(scriptHtml);
                    res.ContentType = "text/html; charset=utf-8";
                    res.ContentLength64 = buffer.Length;
                    await res.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                    res.OutputStream.Close();
                }
                else if (!string.IsNullOrEmpty(idToken))
                {
                    string successHtml = "<!DOCTYPE html><html><body style='background:#121212;color:#fff;text-align:center;font-family:sans-serif;padding:50px;'><h2 style='color:#2A9D8F;'>✅ Đăng nhập Google thành công!</h2><p>Vui lòng quay trở lại game OUTBREAK.</p></body></html>";
                    byte[] buffer = Encoding.UTF8.GetBytes(successHtml);
                    res.ContentType = "text/html; charset=utf-8";
                    res.ContentLength64 = buffer.Length;
                    await res.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                    res.OutputStream.Close();

                    _tokenSource?.TrySetResult(idToken);
                    StopLocalListener();
                    break;
                }
            }
        }
        catch { /* listener stopped */ }
    }

    private void StopLocalListener()
    {
        try
        {
            if (_listener != null && _listener.IsListening)
            {
                _listener.Stop();
                _listener.Close();
            }
        }
        catch { }
        finally
        {
            _listener = null;
        }
    }

    private void OnDestroy()
    {
        StopLocalListener();
    }
}
