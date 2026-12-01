using UnityEngine;

public enum MarketInteraction { Generator, Radio, Map, Workbench, Door }

public sealed class MarketInteractive : MonoBehaviour
{
    public MarketInteraction Kind;
    public string Label;
    public bool Activated;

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
                        Activated = true;
                        if (TryGetComponent<Collider2D>(out var collider)) collider.enabled = false;
                        if (TryGetComponent<SpriteRenderer>(out var sprite)) sprite.color = new Color(1, 1, 1, 0.3f);
                        return "Puerta abierta. Acceso al extremo del mercado habilitado.";
                    }
                return "Puerta bloqueada: activa el generador.";
        }
        return string.Empty;
    }
}
