using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LastRailMenu : MonoBehaviour
{
    private string message = "2047 · Cinco estaciones · Una última conexión";
    private bool confirmNew;
    private int focus;
    private readonly LastRailSettingsPanel settings = new();

    private void Update()
    {
        if (settings.IsOpen)
        {
            if (LastRailUI.Pressed(Key.Escape)) settings.Close();
            else if(LastRailUI.Pressed(Key.Tab)||LastRailUI.Pressed(Key.DownArrow))settings.Navigate(1);
            else if(LastRailUI.Pressed(Key.UpArrow))settings.Navigate(-1);
            else if(LastRailUI.Pressed(Key.LeftArrow))settings.Adjust(-.05f);
            else if(LastRailUI.Pressed(Key.RightArrow))settings.Adjust(.05f);
            else if(LastRailUI.Pressed(Key.Enter)||LastRailUI.Pressed(Key.Space))settings.Submit();
            return;
        }
        bool hasSave=LastRailCampaign.HasSave;
        if(focus==1&&!hasSave) focus=0;
        bool backwards=LastRailUI.Pressed(Key.UpArrow)
            || (LastRailUI.Pressed(Key.Tab) && Keyboard.current.shiftKey.isPressed);
        int move=backwards?-1:LastRailUI.Pressed(Key.DownArrow)||LastRailUI.Pressed(Key.Tab)?1:0;
        if(move!=0)
        {
            do { focus=(focus+move+4)%4; } while(focus==1&&!hasSave);
        }
        if (LastRailUI.Pressed(Key.Enter)||LastRailUI.Pressed(Key.NumpadEnter)||LastRailUI.Pressed(Key.Space))
        {
            Activate(focus);
            return;
        }
        if (LastRailUI.Pressed(Key.C) && LastRailCampaign.HasSave && !LastRailCampaign.ContinueGame()) message = "El guardado no se pudo recuperar.";
        if (LastRailUI.Pressed(Key.Escape)) Application.Quit();
    }
    private void Activate(int index){switch(index){case 0:StartNew();break;case 1:if(LastRailCampaign.HasSave&&!LastRailCampaign.ContinueGame())message="El guardado no se pudo recuperar.";break;case 2:settings.Open();break;case 3:Application.Quit();break;}}
    private void StartNew()
    {
        if (LastRailCampaign.HasSave && !confirmNew) { confirmNew = true; message = "Se sustituirá el punto de guardado anterior."; }
        else LastRailCampaign.NewGame();
    }
    private void OnGUI()
    {
        var old = LastRailUI.Begin();
        try
        {
            if (settings.IsOpen)
            {
                settings.Draw((1280f - LastRailSettingsPanel.Width) / 2f,
                    (720f - LastRailSettingsPanel.Height) / 2f);
                return;
            }

            LastRailUI.Panel(new Rect(60, 84, 490, 552));
            GUI.DrawTexture(new Rect(60,84,490,552),RailInterfaceTheme.Current.panel);
            LastRailUI.Text(new Rect(92,99,425,22),"FERROCARRIL FÉNIX   /   DESPACHO 01",true);
            LastRailUI.Title(new Rect(92, 114, 425, 65), "LAST RAIL");
            LastRailUI.Text(new Rect(92, 179, 425, 60), "El último viaje del Tren Fénix. " + message);
            for(int i=0;i<4;i++){string label=i switch{0=>confirmNew?"Confirmar nueva partida":"Nueva partida",1=>"Continuar  [C]",2=>"Ajustes",_=>"Salir  [Esc]"};if(LastRailUI.Plate(new Rect(92,253+66*i,425,54),label,i!=1||LastRailCampaign.HasSave,i==0,i==focus)){focus=i;Activate(i);}}
            LastRailUI.Text(new Rect(92, 521, 425, 88), "A/D o flechas: mover · Espacio: salto\nE: interactuar · F: ataque · R: reintentar\nP: pausar o reanudar", true);
        }
        finally { LastRailUI.End(old); }
    }
}
