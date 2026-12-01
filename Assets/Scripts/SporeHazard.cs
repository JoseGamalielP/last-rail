using UnityEngine;

public sealed class SporeHazard : MonoBehaviour
{
    private float cooldown;
    private LastRailPrototype market;
    private CampaignStation station;
    private void Start() { market = LastRailScene.Find<LastRailPrototype>(gameObject.scene); station = LastRailScene.Find<CampaignStation>(gameObject.scene); }
    private void OnTriggerStay2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (Time.time < cooldown || player == null || !player.ControlEnabled) return;
        cooldown = Time.time + 1.5f;
        if (market != null) market.TakeDamage(5f);
        else station?.TakeDamage(5f);
    }
}
