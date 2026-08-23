using Firebase.Firestore;
using UnityEngine;

public class FirestoreManager : MonoBehaviour
{
    private FirebaseFirestore db;

    private void Start()
    {
        db = FirebaseFirestore.DefaultInstance;

        Debug.Log("Firestore initialized!");
    }
}