using System;
using System.Threading;
using UnityEngine;

public class Tag_Mechanic : MonoBehaviour
{
    [SerializeField] private int playerNumber;

    void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.tag == "Player")
        {
            Transform self = transform;
            Transform otherTransform = other.transform;

            Vector3 toOther = (otherTransform.position - self.position).normalized;
            Vector3 toSelf = -toOther;

            float selfLookingAtOther = Vector3.Dot(self.forward, toOther);
            float otherLookingAtSelf = Vector3.Dot(otherTransform.forward, toSelf);

            Debug.Log($"Me looking at them: {selfLookingAtOther}, Them looking at me: {otherLookingAtSelf}");

            if (selfLookingAtOther > otherLookingAtSelf)
            {
                GameManager.Instance.AddScore(playerNumber);
            }
            else
            {
                Debug.Log("They tagged me!");
                // They hit me
            }
        }
    }   
}