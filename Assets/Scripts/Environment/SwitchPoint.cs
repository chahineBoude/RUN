using UnityEngine;

public class SwitchPoint : MonoBehaviour
{
    [Header("Teleport Location")]
    public Transform teleportLocation;

    [Header("Visuals")]
    public GameObject switchZoneHighlight;
    public Behaviour pointLight;

    public void Start()
    {
        if (switchZoneHighlight != null) switchZoneHighlight.SetActive(false);
        if (pointLight != null) pointLight.gameObject.SetActive(false);
    }

    public void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out Player player))
        {
            if (switchZoneHighlight != null) switchZoneHighlight.SetActive(true);
            if (pointLight != null) pointLight.gameObject.SetActive(true);
            player.currentSwitchPoint = this;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent(out Player player))
        {
            if (switchZoneHighlight != null) switchZoneHighlight.SetActive(false);
            if (pointLight != null) pointLight.gameObject.SetActive(false);
            if (player.currentSwitchPoint == this)
            {
                player.currentSwitchPoint = null;
            }
        }
    }

}
