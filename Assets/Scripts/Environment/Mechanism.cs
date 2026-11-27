using UnityEngine;

public class Mechanism : MonoBehaviour
{
    public Enemy enemyToFree;

    public void Interact(Player player)
    {
        if (player.hasKey)
        {
            enemyToFree.BreakChain();
            player.hasKey = false; 
            gameObject.SetActive(false);
        }
        else
        {
            Debug.Log("You need a key from the Lower World to unlock this!");
        }
    }
}