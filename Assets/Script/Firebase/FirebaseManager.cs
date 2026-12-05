using System.Threading.Tasks;
using Firebase;
using Firebase.Extensions;
using UnityEngine;

public class FirebaseManager : MonoBehaviour
{
    private static readonly object _initLock = new object();
    private static Task<DependencyStatus> _dependenciesTask;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        lock (_initLock)
        {
            _dependenciesTask = null;
        }
    }

    public static Task<DependencyStatus> EnsureDependenciesAsync()
    {
        lock (_initLock)
        {
            if (_dependenciesTask == null || _dependenciesTask.IsFaulted || _dependenciesTask.IsCanceled)
            {
                _dependenciesTask = FirebaseApp.CheckAndFixDependenciesAsync();
            }
            return _dependenciesTask;
        }
    }

    private void Start()
    {
        EnsureDependenciesAsync()
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsCompletedSuccessfully && task.Result == DependencyStatus.Available)
                {
                    _ = FirebaseApp.DefaultInstance;

                    Debug.Log("Firebase initialized!");
                }
                else
                {
                    Debug.LogError(
                        "Firebase initialization failed: " +
                        (task.IsFaulted ? task.Exception?.GetBaseException().Message : task.Result.ToString())
                    );
                }
            });
    }
}