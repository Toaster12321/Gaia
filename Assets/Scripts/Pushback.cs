using UnityEngine;

public class Pushback : MonoBehaviour
{
    //script used to push a player back to a earlier position if a trigger requirement isn't met
    [HideInInspector]public Vector3 playerPosition; //used for storing position directly before a cutscene trigger

    private void OnTriggerEnter(Collider other)
    {
        Player _player = other.GetComponent<Player>();

        if (_player == null)
            return;

        playerPosition = FirstPersonController.instance.transform.position;
            
    }
}
