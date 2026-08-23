using Firebase;
using Firebase.Extensions;
using UnityEngine;

public class FirebaseManager : MonoBehaviour
{
    private FirebaseApp app;

    private void Start()
    {
        FirebaseApp.CheckAndFixDependenciesAsync()
            .ContinueWithOnMainThread(task =>
            {
                DependencyStatus status = task.Result;

                if (status == DependencyStatus.Available)
                {
                    app = FirebaseApp.DefaultInstance;

                    Debug.Log("Firebase initialized!");
                }
                else
                {
                    Debug.LogError(
                        "Firebase initialization failed: " + status
                    );
                }
            });
    }
}