using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TrainJourney : MonoBehaviour
{
    [SerializeField] private Transform consist;
    private string message = "Organiza los recursos del tren antes de salir.";
    private bool moving;
    private float remaining, total;
    [SerializeField] private Transform[] rails;
    [SerializeField] private SpriteRenderer[] serviceCars;
    private Vector3[] railOrigins;
    private Vector3 origin;
    private float distance;
    private void Awake() {
        LastRailCampaign.EnsureTrain();
        if(consist) origin=consist.localPosition;
        railOrigins=new Vector3[rails.Length];
        for(int i=0;i<rails.Length;i++) railOrigins[i]=rails[i].localPosition;
    }
    private void Update()
    {
        if (moving)
        {
            remaining -= Time.deltaTime;
            float phase=Mathf.Clamp01(1-remaining/total);
            distance+=Time.deltaTime*Mathf.Lerp(0,7,Mathf.SmoothStep(0,1,phase*3));
            if(consist) consist.localPosition=origin+Vector3.right*(1.05f*Mathf.SmoothStep(0,1,phase));
            for(int i=0;i<rails.Length;i++) rails[i].localPosition=railOrigins[i]-Vector3.right*Mathf.Repeat(distance,7f);
            if (remaining <= 0) { moving = false; LastRailCampaign.Arrive(); }
        }
        else
        {
            if (LastRailUI.Pressed(Key.Escape)) LastRailCampaign.ToMenu();
            else if (LastRailUI.Pressed(Key.Enter)) Depart(Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed));
            else if (LastRailUI.Pressed(Key.Digit1)) message = LastRailCampaign.Heal() ? "Elena atendió a Marco." : "No se pudo curar.";
            else if (LastRailUI.Pressed(Key.Digit2)) message = LastRailCampaign.Eat() ? "Provisión consumida." : "No se pudo comer.";
            else if (LastRailUI.Pressed(Key.Digit3)) message = LastRailCampaign.Repair() ? "Integridad recuperada." : "No se pudo reparar.";
            else if (LastRailUI.Pressed(Key.Digit4)) message = LastRailCampaign.EmergencyFuel() ? "Combustible +20; integridad -10." : "No se pudo repostar.";
            else if (LastRailUI.Pressed(Key.Digit5)) message = LastRailCampaign.RequestAid() ? "La colonia prestó ayuda. Reputación -1." : "No se necesita ayuda.";
        }
    }
    private void Depart(bool fast)
    {
        if (moving) return;
        if (!LastRailCampaign.CommitJourney(fast)) { message = "No hay combustible o integridad suficiente."; return; }
        total = remaining = fast ? 2.7f : 4.5f;
        moving = true;
        message = "El Tren Fénix está en camino. Próxima parada: " + LastRailCampaign.Titles[LastRailCampaign.Station - 1];
    }
    private void OnGUI()
    {
        var old = LastRailUI.Begin();
        for(int i=0;i<serviceCars.Length;i++) if(serviceCars[i]) serviceCars[i].color=!moving && new Rect(44+238*i,558,228,43).Contains(Event.current.mousePosition)?new Color(1,.88f,.55f):Color.white;
        LastRailUI.Panel(new Rect(24,18,1232,150));
        LastRailUI.Title(new Rect(44,32,770,40), "TREN FÉNIX  /  BASE MÓVIL");
        LastRailUI.Text(new Rect(44,76,1180,35), $"Próximo destino: {LastRailCampaign.Titles[LastRailCampaign.Station - 1]}  ·  Salud {LastRailCampaign.Health:0}  ·  Combustible {LastRailCampaign.Fuel:0}  ·  Integridad {LastRailCampaign.Integrity}%");
        LastRailUI.Text(new Rect(44,114,1180,32), $"Pasajeros: {LastRailCampaign.Passengers}   ·   Piezas: {LastRailCampaign.Parts}   ·   Provisiones: {LastRailCampaign.Provisions}   ·   Botiquines: {LastRailCampaign.Medical}   ·   Reputación: {LastRailCampaign.Reputation}", true);
        LastRailUI.Panel(new Rect(24,500,1232,198));
        LastRailUI.Text(new Rect(44,507,1180,42), message);
        if (moving) { LastRailUI.Bar(new Rect(44,568,1192,15), 1 - remaining/total, new Color(.35f,.9f,.8f)); }
        else
        {
            if (LastRailUI.Button(new Rect(44,558,228,43), "1 · Médico: curar", LastRailCampaign.Medical > 0 && LastRailCampaign.Health < 100)) message = LastRailCampaign.Heal() ? "Elena atendió a Marco." : "No se pudo curar.";
            if (LastRailUI.Button(new Rect(282,558,228,43), "2 · Carga: comer", LastRailCampaign.Provisions > 0 && LastRailCampaign.Health < 100)) message = LastRailCampaign.Eat() ? "Provisión consumida." : "No se pudo comer.";
            if (LastRailUI.Button(new Rect(520,558,228,43), "3 · Taller: reparar", LastRailCampaign.Parts > 0 && LastRailCampaign.Integrity < 100)) message = LastRailCampaign.Repair() ? "Integridad recuperada." : "No se pudo reparar.";
            if (LastRailUI.Button(new Rect(758,558,228,43), "4 · Repostar", LastRailCampaign.Fuel < 12 && LastRailCampaign.Integrity > 10)) message = LastRailCampaign.EmergencyFuel() ? "Combustible +20; integridad -10." : "No se pudo repostar.";
            if (LastRailUI.Button(new Rect(996,558,228,43), "5 · Radio: apoyo", LastRailCampaign.Integrity <= 10 || LastRailCampaign.Fuel < 12)) message = LastRailCampaign.RequestAid() ? "La colonia prestó ayuda. Reputación -1." : "No se necesita ayuda.";
            if (LastRailUI.Button(new Rect(44,622,420,50), "Partir [Enter] · 12 combustible", LastRailCampaign.Fuel >= 12 && LastRailCampaign.Integrity > 0)) Depart(false);
            if (LastRailUI.Button(new Rect(478,622,420,50), "Acelerar [Shift+Enter] · 18", LastRailCampaign.Fuel >= 18 && LastRailCampaign.Integrity > 0)) Depart(true);
            if (LastRailUI.Button(new Rect(912,622,312,50), "Menú")) LastRailCampaign.ToMenu();
        }
        LastRailUI.End(old);
    }
}
