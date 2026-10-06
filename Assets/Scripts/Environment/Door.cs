using System.Collections;
using UnityEngine;

public class Door : MonoBehaviour
{
    [Header("Room Setup")]
    [SerializeField] private GameObject darknessOverlay;
    [SerializeField] private GameObject lockedMessageUI;

    public void TryOpen(Player player)
    {
        if (player.hasKey)
        {
            if (darknessOverlay != null) darknessOverlay.SetActive(false);
            gameObject.SetActive(false);
        }
        else StartCoroutine(ShowLockedMessage());
    }

    private IEnumerator ShowLockedMessage()
    {
        lockedMessageUI.SetActive(true);
        yield return new WaitForSeconds(2f); 
        lockedMessageUI.SetActive(false);
    }

}
