using UnityEngine;

namespace OUTBREAK.Core
{
    public enum BackendEnvironment
    {
        Local = 0,
        Production = 1,
        Custom = 2,
        Development = 3
    }

    [CreateAssetMenu(fileName = "BackendConfig", menuName = "OUTBREAK/Backend Config")]
    public class BackendConfig : ScriptableObject
    {
        [SerializeField] private BackendEnvironment environment = BackendEnvironment.Local;
        [SerializeField] private string localBaseUrl = "http://localhost:5126";
        [SerializeField] private string productionBaseUrl = "https://outbreak-api.onrender.com";
        [SerializeField] private string developmentBaseUrl = "https://outbreak-capstones-v1-dev.onrender.com";
        [SerializeField] private string customBaseUrl = "";

        private static BackendConfig _cached;

        public BackendEnvironment Environment
        {
            get => environment;
            set => environment = value;
        }

        public string BaseUrl
        {
            get
            {
                string rawUrl = environment switch
                {
                    BackendEnvironment.Production => productionBaseUrl,
                    BackendEnvironment.Development => developmentBaseUrl,
                    BackendEnvironment.Custom => string.IsNullOrWhiteSpace(customBaseUrl) ? localBaseUrl : customBaseUrl,
                    _ => localBaseUrl
                };

                return string.IsNullOrWhiteSpace(rawUrl)
                    ? "http://localhost:5126"
                    : rawUrl.Trim().TrimEnd('/');
            }
        }

        public static BackendConfig Current
        {
            get
            {
                if (_cached == null)
                {
                    _cached = Resources.Load<BackendConfig>("BackendConfig");
                }
                return _cached;
            }
        }

        public static string ActiveBaseUrl
        {
            get
            {
                BackendConfig config = Current;
                return config != null ? config.BaseUrl : "http://localhost:5126";
            }
        }
    }
}
