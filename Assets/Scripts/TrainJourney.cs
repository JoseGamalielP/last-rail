using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TrainJourney : MonoBehaviour
{
    [SerializeField] private Transform consist;
    [SerializeField] private Transform[] rails;
    [SerializeField] private SpriteRenderer[] serviceCars;

    private const int StandardFuel = 12, ExpressFuel = 18;
    private static readonly Key[] ServiceKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
    private static readonly string[] ServiceNames = { "Curar", "Comer", "Reparar", "Repostar", "Pedir ayuda" };
    private static readonly string[] ServiceEffects =
    {
        "−1 botiquín · hasta +35 salud",
        "−1 provisión · hasta +15 salud",
        "−1 pieza · hasta +30 integridad",
        "+20 combustible · −10 integridad",
        "12 comb. / 25 integ. mín. · −1 rep."
    };
    private static readonly Color Healthy = new Color(.35f, .9f, .8f);
    private static readonly Color Warning = new Color(1f, .66f, .35f);
    private static readonly Color Highlight = new Color(1f, .88f, .55f);

    private string message = "Organiza los recursos del tren antes de salir.";
    private bool moving;
    private float remaining, total;
    private Vector3[] railOrigins;
    private Vector3 origin;
    private float distance;
    private Color[] carColors;
    private int highlightedCar = -1;
    private TrainInterior interior;

    private string Destination => LastRailCampaign.Titles[LastRailCampaign.Station - 1];
    private float Progress => Mathf.Clamp01(1f - remaining / total);
    private bool Inside => interior && interior.IsShowing;

    private void Awake()
    {
        LastRailCampaign.EnsureTrain();
        if (consist) origin = consist.localPosition;
        rails = rails ?? Array.Empty<Transform>();
        railOrigins = new Vector3[rails.Length];
        for (int i = 0; i < rails.Length; i++)
            if (rails[i]) railOrigins[i] = rails[i].localPosition;

        serviceCars = serviceCars ?? Array.Empty<SpriteRenderer>();
        carColors = new Color[serviceCars.Length];
        for (int i = 0; i < serviceCars.Length; i++)
            if (serviceCars[i]) carColors[i] = serviceCars[i].color;
    }

    private void Start()
    {
        var asset = Resources.Load<GameObject>(TrainInterior.ResourcePath);
        if (!asset) return; // The original exterior and HUD also work before prefab authoring.
        if (!asset.TryGetComponent<TrainInterior>(out var prefab) || !prefab.IsConfigured())
        {
            Debug.LogWarning("Tren Fénix: el prefab del interior no es válido.", this);
            return;
        }

        // Keep the original exterior in place; only move its camera while stopped.
        interior = Instantiate(prefab, new Vector3(1000f, 0f, 0f), Quaternion.identity, transform);
        interior.gameObject.SetActive(false);
        ShowInterior();
    }

    private void OnEnable() => ShowInterior();

    private void ShowInterior()
    {
        if (moving || !interior || Inside) return;
        var view = Camera.main;
        if (view && view.orthographic && view.gameObject.scene == gameObject.scene)
            interior.Show(view);
    }

    private void Update()
    {
        if (moving)
        {
            AdvanceJourney();
            return;
        }

        var keyboard = Keyboard.current;
        if (LastRailUI.Pressed(Key.Escape)) LastRailCampaign.ToMenu();
        else if (LastRailUI.Pressed(Key.Enter) || LastRailUI.Pressed(Key.NumpadEnter))
            Depart(ShiftHeld(keyboard));
        else
        {
            for (int i = 0; i < ServiceKeys.Length; i++)
                if (LastRailUI.Pressed(ServiceKeys[i])) { UseService(i); return; }

            if (!Inside || keyboard == null) return;
            if (LastRailUI.Pressed(Key.E)) { Interact(ShiftHeld(keyboard)); return; }
            bool left = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
            bool right = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
            interior.Walk((right ? 1 : 0) - (left ? 1 : 0), Time.deltaTime);
        }
    }

    private static bool ShiftHeld(Keyboard keyboard) => keyboard != null &&
        (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);

    private void LateUpdate()
    {
        if (Inside) interior.Follow(Time.deltaTime);
    }

    private void Interact(bool fast)
    {
        var stop = interior.Nearby();
        if (stop == null) return;
        switch (stop.Kind)
        {
            case TrainInterior.Action.Rest:
                interior.ToggleRest(stop);
                message = interior.Resting ? "Marco descansa mientras el tren está detenido." : "Marco vuelve al pasillo.";
                break;
            case TrainInterior.Action.Depart: Depart(fast); break;
            default: UseService((int)stop.Kind); break;
        }
    }

    private void AdvanceJourney()
    {
        if (remaining <= 0f) return;
        float step = Mathf.Min(Time.deltaTime, remaining);
        remaining -= step;
        float phase = Progress;
        distance += step * Mathf.Lerp(0f, 7f, Mathf.SmoothStep(0f, 1f, phase * 3f));
        if (consist) consist.localPosition = origin + Vector3.right * (1.05f * Mathf.SmoothStep(0f, 1f, phase));
        Vector3 railOffset = Vector3.right * Mathf.Repeat(distance, 7f);
        for (int i = 0; i < rails.Length; i++)
            if (rails[i]) rails[i].localPosition = railOrigins[i] - railOffset;
        if (remaining <= 0f) LastRailCampaign.Arrive();
    }

    private static string ServiceBlockReason(int service)
    {
        switch (service)
        {
            case 0:
                return LastRailCampaign.Health >= 100f ? "Salud al máximo" :
                    LastRailCampaign.Medical <= 0 ? "Sin botiquines" : null;
            case 1:
                return LastRailCampaign.Health >= 100f ? "Salud al máximo" :
                    LastRailCampaign.Provisions <= 0 ? "Sin provisiones" : null;
            case 2:
                return LastRailCampaign.Integrity >= 100 ? "Integridad al máximo" :
                    LastRailCampaign.Parts <= 0 ? "Sin piezas" : null;
            case 3:
                return LastRailCampaign.Fuel >= StandardFuel ? $"Solo con combustible < {StandardFuel}" :
                    LastRailCampaign.Integrity <= 10 ? "Requiere integridad > 10" : null;
            case 4:
                return LastRailCampaign.Fuel >= StandardFuel && LastRailCampaign.Integrity > 10 ? "Solo en emergencia" : null;
            default:
                return "Servicio no disponible";
        }
    }

    private void UseService(int service)
    {
        if (moving) return;
        string reason = ServiceBlockReason(service);
        if (reason != null) { message = $"{service + 1} · {ServiceNames[service]}: {reason}."; return; }

        const string failed = "No se pudo usar el servicio.";
        switch (service)
        {
            case 0: message = LastRailCampaign.Heal() ? "Elena atendió a Marco." : failed; break;
            case 1: message = LastRailCampaign.Eat() ? "Provisión consumida." : failed; break;
            case 2: message = LastRailCampaign.Repair() ? "Integridad recuperada." : failed; break;
            case 3: message = LastRailCampaign.EmergencyFuel() ? "Combustible +20; integridad −10." : failed; break;
            case 4: message = LastRailCampaign.RequestAid() ? "La colonia prestó ayuda. Reputación −1." : failed; break;
        }
    }

    private static string DepartureBlockReason(int fuelCost)
    {
        if (LastRailCampaign.Integrity <= 0) return "Tren sin integridad";
        return LastRailCampaign.Fuel < fuelCost ? $"Requiere {fuelCost} de combustible" : null;
    }

    private void Depart(bool fast)
    {
        if (moving) return;
        string reason = DepartureBlockReason(fast ? ExpressFuel : StandardFuel);
        if (reason != null) { message = reason + "."; return; }
        if (!LastRailCampaign.CommitJourney(fast)) { message = "No se pudo iniciar el viaje."; return; }
        total = remaining = fast ? 2.7f : 4.5f;
        moving = true;
        if (interior) interior.Hide();
        HighlightCar(-1);
    }

    private void HighlightCar(int index)
    {
        if (index == highlightedCar) return;
        if (highlightedCar >= 0 && serviceCars[highlightedCar])
            serviceCars[highlightedCar].color = carColors[highlightedCar];
        highlightedCar = index >= 0 && index < serviceCars.Length && serviceCars[index] ? index : -1;
        if (highlightedCar >= 0)
            serviceCars[highlightedCar].color = carColors[highlightedCar] * Highlight;
    }

    private void OnDisable()
    {
        HighlightCar(-1);
        if (interior) interior.Hide();
    }

    private void OnGUI()
    {
        var old = LastRailUI.Begin();
        try
        {
            DrawHeader();
            if (moving) DrawTransit();
            else DrawServices();
        }
        finally { LastRailUI.End(old); }
    }

    private void DrawHeader()
    {
        float health = LastRailCampaign.Health, fuel = LastRailCampaign.Fuel;
        int integrity = LastRailCampaign.Integrity;
        LastRailUI.Panel(new Rect(24, 18, 1232, 88));
        LastRailUI.Title(new Rect(40, 26, 372, 37), "TREN FÉNIX");
        LastRailUI.Text(new Rect(40, 62, 372, 30), $"Próxima parada: {Destination}");
        LastRailUI.Meter(new Rect(428, 32, 260, 29), $"Salud  {health:0}/100", health / 100f, health <= 25f ? Warning : Healthy);
        LastRailUI.Meter(new Rect(704, 32, 260, 29), $"Combustible  {fuel:0.#}/100", fuel / 100f, fuel < StandardFuel ? Warning : Healthy);
        LastRailUI.Meter(new Rect(980, 32, 260, 29), $"Integridad  {integrity}%", integrity / 100f, integrity <= 10 ? Warning : Healthy);
        LastRailUI.Text(new Rect(428, 67, 812, 26),
            $"Pasajeros: {LastRailCampaign.Passengers}   ·   Piezas: {LastRailCampaign.Parts}   ·   Provisiones: {LastRailCampaign.Provisions}   ·   Botiquines: {LastRailCampaign.Medical}   ·   Reputación: {LastRailCampaign.Reputation}", true);
    }

    private void DrawTransit()
    {
        LastRailUI.Panel(new Rect(24, 638, 1232, 64));
        float progress = Progress;
        LastRailUI.Text(new Rect(40, 644, 1200, 30), $"En ruta a {Destination}  ·  {Mathf.FloorToInt(progress * 100f)}%");
        LastRailUI.Bar(new Rect(40, 680, 1200, 6), progress, Healthy);
    }

    private void DrawServices()
    {
        if (Inside) DrawInterior();
        LastRailUI.Panel(new Rect(24, 565, 1232, 137));
        LastRailUI.Text(new Rect(40, 570, 1200, 28), message, true);
        const float gap = 8f;
        float width = (1200f - gap * (ServiceKeys.Length - 1)) / ServiceKeys.Length;
        int hovered = -1, clicked = -1;
        bool repaint = Event.current.type == EventType.Repaint;
        for (int i = 0; i < ServiceKeys.Length; i++)
        {
            var rect = new Rect(40 + i * (width + gap), 601, width, 42);
            if (repaint && rect.Contains(Event.current.mousePosition)) hovered = i;
            string blocked = ServiceBlockReason(i);
            if (LastRailUI.CompactButton(rect, $"{i + 1} · {ServiceNames[i]}\n{blocked ?? ServiceEffects[i]}", blocked == null)) clicked = i;
        }
        if (repaint) HighlightCar(Inside ? -1 : hovered);

        string standard = DepartureBlockReason(StandardFuel);
        string express = DepartureBlockReason(ExpressFuel);
        bool depart = LastRailUI.CompactButton(new Rect(40, 649, 493, 42),
            $"Partir [Enter]\n{standard ?? $"−{StandardFuel} combustible · −3 integridad"}", standard == null);
        bool accelerate = LastRailUI.CompactButton(new Rect(541, 649, 493, 42),
            $"Acelerar [Shift+Enter]\n{express ?? $"−{ExpressFuel} combustible · −8 integridad"}", express == null);
        bool menu = LastRailUI.CompactButton(new Rect(1042, 649, 198, 42), "Menú [Esc]");

        if (clicked >= 0) UseService(clicked);
        else if (depart || accelerate) Depart(accelerate);
        else if (menu) LastRailCampaign.ToMenu();
    }

    private void DrawInterior()
    {
        var nearby = interior.Nearby();
        if (Event.current.type == EventType.Repaint)
        {
            var toGui = GUI.matrix.inverse;
            foreach (var stop in interior.Stops)
            {
                Vector3 screen = interior.Project(stop);
                Vector3 p = toGui.MultiplyPoint3x4(new Vector3(screen.x, Screen.height - screen.y));
                const float width = 122f;
                if (screen.z <= 0f || p.x < width / 2 || p.x > 1280f - width / 2 || p.y < 124f || p.y > 510f) continue;
                var sign = new Rect(p.x - width / 2, p.y - 12f, width, 24f);
                LastRailUI.Panel(sign);
                LastRailUI.Text(new Rect(sign.x + 6f, sign.y, width - 10f, sign.height),
                    stop == nearby ? $"E · {stop.Label}" : stop.Label, true);
            }
        }

        bool fast = ShiftHeld(Keyboard.current);
        string hint = "Acércate a un puesto para usarlo.";
        if (nearby != null)
        {
            switch (nearby.Kind)
            {
                case TrainInterior.Action.Rest: hint = interior.Resting ? "E · Levantarse" : "E · Descansar"; break;
                case TrainInterior.Action.Depart:
                    hint = fast ? "Shift+E · Acelerar" : "E · Partir  /  Shift+E · Acelerar";
                    string departBlock = DepartureBlockReason(fast ? ExpressFuel : StandardFuel);
                    if (departBlock != null) hint += "  —  " + departBlock;
                    break;
                default:
                    int i = (int)nearby.Kind;
                    hint = $"E · {ServiceNames[i]}  —  {ServiceBlockReason(i) ?? ServiceEffects[i]}";
                    break;
            }
        }

        LastRailUI.Panel(new Rect(24, 532, 1232, 30));
        LastRailUI.Text(new Rect(40, 532, 1200, 30),
            interior.Resting ? hint : $"Interior  ·  A/D o ←/→: caminar     |     {hint}", true);
    }
}
