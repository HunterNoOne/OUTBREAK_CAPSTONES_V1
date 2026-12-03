using Firebase.Firestore;
using UnityEngine;

public class FirestoreManager : MonoBehaviour
{
    private void Start()
    {
        _ = FirebaseFirestore.DefaultInstance;

        Debug.Log("Firestore initialized!");
    }
}