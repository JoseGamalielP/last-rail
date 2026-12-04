using UnityEngine;

public enum MarketInteraction { Generator, Radio, Map, Workbench, Door, Container, Document, Lift }

public static class MarketInteractionInput
{
    private static int lastInteractFrame = -1;
    private static int lastBreakFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetFrames() { lastInteractFrame = lastBreakFrame = -1; }

    public static bool TryConsume(bool attack)
    {
        ref int claimedFrame = ref (attack ? ref lastBreakFrame : ref lastInteractFrame);
        if (claimedFrame == Time.frameCount) return false;
        claimedFrame = Time.frameCount;
        return true;
    }
}

public sealed class MarketInteractive : MonoBehaviour
{
    public MarketInteraction Kind;
    public string Label;
    public bool Activated;
    [SerializeField] private Transform movingPlatform;
    [SerializeField] private float liftHeight = 2.4f;
    [SerializeField] private float liftSpeed = 1.6f;
    private float liftDestination;
    private bool liftMoving;
    private bool liftRaised;

    private void Update()
    {
        if (!liftMoving || movingPlatform == null) return;
        Vector3 position = movingPlatform.position;
        position.y = Mathf.MoveTowards(position.y, liftDestination, liftSpeed * Time.deltaTime);
        movingPlatform.position = position;
        liftMoving = !Mathf.Approximately(position.y, liftDestination);
    }

    public static MarketInteractive FindNearby(Vector2 position, UnityEngine.SceneManagement.Scene scene)
    {
        return FindNearby(position, LastRailScene.All<MarketInteractive>(scene));
    }

    public static MarketInteractive FindNearby(Vector2 position, MarketInteractive[] items)
    {
        MarketInteractive nearest = null;
        float distance = 1.3f;
        if (items == null) return null;
        foreach (var item in items)
        {
            if (item == null || !item.isActiveAndEnabled) continue;
            float next = Vector2.Distance(position, item.transform.position);
            if (next < distance) { nearest = item; distance = next; }
        }
        return nearest;
    }

    public string Interact(LastRailPrototype game)
    {
        switch (Kind)
        {
            case MarketInteraction.Generator:
                Activated = true;
                return "Generador encendido. La puerta del mercado tiene energía.";
            case MarketInteraction.Radio:
                return "Radio: Tren Fénix en espera. Elena necesita tres suministros.";
            case MarketInteraction.Map:
                return "Ruta: Mercado → Campos de Trigo → Distrito Ferretero → Central → Génesis.";
            case MarketInteraction.Workbench:
                return game.SpendPart() ? "Reparación completada: piezas usadas, salud +30." : "Necesitas piezas mecánicas para reparar tu equipo.";
            case MarketInteraction.Door:
                foreach (var item in LastRailScene.All<MarketInteractive>(gameObject.scene))
                    if (item.Kind == MarketInteraction.Generator && item.Activated)
                    {
                        // Keep the route reversible; never trap Marco on the far side.
                        bool opening = !Activated;
                        if (TryGetComponent<Collider2D>(out var collider))
                        {
                            var player = LastRailScene.Find<PlayerController>(gameObject.scene);
                            if (opening && player != null && collider.bounds.Contains(player.transform.position))
                                return "Apártate del umbral para abrir la puerta.";
                            collider.enabled = !opening;
                        }
                        Activated = opening;
                        if (TryGetComponent<SpriteRenderer>(out var sprite)) sprite.color = Activated ? new Color(1, 1, 1, 0.38f) : Color.white;
                        return Activated ? "Puerta abierta. El acceso queda libre." : "Puerta cerrada. Puedes volver a abrirla.";
                    }
                return "Puerta bloqueada: activa el generador.";
            case MarketInteraction.Container:
                if (Activated) return "El contenedor ya está vacío.";
                Activated = true;
                bool recovered = game.AwardPart();
                if (TryGetComponent<SpriteRenderer>(out var containerSprite)) containerSprite.color = new Color(0.55f, 0.55f, 0.55f, 1f);
                return recovered ? "Has encontrado piezas mecánicas." : "Has registrado el contenedor; no queda nada útil.";
            case MarketInteraction.Document:
                return Label;
            case MarketInteraction.Lift:
                if (movingPlatform == null) return "El mecanismo de elevación está fuera de servicio.";
                liftRaised = !liftRaised;
                liftDestination = movingPlatform.position.y + (liftRaised ? liftHeight : -liftHeight);
                liftMoving = true;
                return liftRaised ? "Ascensor en movimiento ascendente." : "Ascensor en movimiento descendente.";
        }
        return string.Empty;
    }
}
