using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LastRailMenu : MonoBehaviour
{
    private string message = "2047 · Cinco estaciones · Una última conexión";
    private bool confirmNew;
    private void Update()
    {
        if (LastRailUI.Pressed(Key.Enter)) StartNew();
        if (LastRailUI.Pressed(Key.C) && LastRailCampaign.HasSave && !LastRailCampaign.ContinueGame()) message = "El guardado no se pudo recuperar.";
        if (LastRailUI.Pressed(Key.Escape)) Application.Quit();
    }
    private void StartNew()
    {
        if (LastRailCampaign.HasSave && !confirmNew) { confirmNew = true; message = "Se sustituirá el punto de guardado anterior."; }
        else LastRailCampaign.NewGame();
    }
    private void OnGUI()
    {
        var old = LastRailUI.Begin();
        LastRailUI.Panel(new Rect(60,100,490,490));
        LastRailUI.Title(new Rect(92,130,425,65), "LAST RAIL");
        LastRailUI.Text(new Rect(92,195,425,60), "El último viaje del Tren Fénix. " + message);
        if (LastRailUI.Button(new Rect(92,285,425,54), confirmNew ? "Confirmar nueva partida [Enter]" : "Nueva partida [Enter]"))
        {
            StartNew();
        }
        if (LastRailUI.Button(new Rect(92,353,425,54), "Continuar [C]", LastRailCampaign.HasSave))
            if (!LastRailCampaign.ContinueGame()) message = "El guardado no se pudo recuperar.";
        if (LastRailUI.Button(new Rect(92,421,425,54), "Salir [Esc]")) Application.Quit();
        LastRailUI.Text(new Rect(92,491,425,70), "A/D o flechas: mover · Espacio: salto\nE: interactuar · F: ataque · R: reintentar", true);
        LastRailUI.End(old);
    }
}
