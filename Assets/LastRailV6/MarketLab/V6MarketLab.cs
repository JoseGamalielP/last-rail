using UnityEngine;
using UnityEngine.InputSystem;

// Test-session adapter: the real campaign owns mission completion and persistence.
public sealed class V6MarketLab : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private SupplyPickup[] packages;
    [SerializeField] private V3Mechanism[] mechanisms;
    [SerializeField] private AudioSource sound;
    [SerializeField] private AudioClip pickup, door, box;
    private string prompt, feedback;
    private float feedbackUntil;
    public int PackagesRead { get; private set; }
    public bool Returned { get; private set; }

    private void Update()
    {
        if (!player || !player.ControlEnabled) return;
        float distance = 1.1f;
        SupplyPickup target = null;
        foreach (var item in packages)
        {
            if (item.Collected) continue;
            float next = Vector2.Distance(player.transform.position, item.transform.position);
            if (next < distance) { distance = next; target = item; }
        }
        if (!target) distance = float.PositiveInfinity;
        var mechanism = V3Mechanism.NearestUse(mechanisms, player.transform.position, ref distance);
        bool home = !target && !mechanism && PackagesRead == packages.Length && player.transform.position.x < -7f;
        prompt = mechanism ? mechanism.Prompt : target ? "E · Recoger " + target.name : home ? "E · Cerrar el recorrido de prueba" : "";
        if (Keyboard.current?.eKey.wasPressedThisFrame != true) return;
        if (mechanism)
        {
            string message = mechanism.Use();
            if (string.IsNullOrEmpty(message)) return;
            if (mechanism.name == "Puerta de calle" && (message == "Puerta abierta." || message == "Puerta cerrada.")) sound.PlayOneShot(door);
            if (mechanism.name == "Alijo opcional") { sound.PlayOneShot(box); message = "Alijo del taller registrado; opcional para este recorrido."; }
            Show(message);
        }
        else if (target)
        {
            target.Collected = true;
            target.gameObject.SetActive(false);
            PackagesRead++;
            sound.PlayOneShot(pickup);
        }
        else if (home) { Returned = true; Show("Recorrido completo · las tres piezas regresaron al punto de partida."); }
    }

    private void Show(string message) { feedback = message; feedbackUntil = Time.unscaledTime + 4f; }

    private void OnGUI()
    {
        var previous = LastRailUI.Begin();
        LastRailUI.Panel(new Rect(24,20,244,60));
        LastRailUI.Text(new Rect(36,27,222,20),"MERCADO  /  PRUEBA V6",true);
        LastRailUI.Text(new Rect(36,51,222,20),$"Suministros {PackagesRead}/{packages.Length}",true);
        LastRailUI.Panel(new Rect(932,20,324,56));
        LastRailUI.Text(new Rect(944,26,302,44), Returned ? "PRUEBA COMPLETADA" : "A/D · Mover      Espacio · Saltar      E · Usar", true);
        if (!string.IsNullOrEmpty(prompt))
        {
            LastRailUI.Panel(new Rect(450,658,380,41));
            LastRailUI.Text(new Rect(464,664,352,26),prompt,true);
        }
        if (Time.unscaledTime < feedbackUntil)
        {
            LastRailUI.Panel(new Rect(335,603,610,43));
            LastRailUI.Text(new Rect(348,610,584,29),feedback,true);
        }
        LastRailUI.End(previous);
    }
}
