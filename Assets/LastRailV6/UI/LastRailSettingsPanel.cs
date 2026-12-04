using System.Collections.Generic;
using UnityEngine;

internal sealed class LastRailSettingsPanel
{
    internal const float Width = 560f;
    internal const float Height = 380f;

    private List<Vector2Int> sizes;
    private int sizeIndex;
    private bool fullscreen;
    private float volume;
    private string status;
    private int focus;

    internal bool IsOpen { get; private set; }

    internal void Open()
    {
        sizes = LastRailSettings.AvailableSizes();
        sizeIndex = Mathf.Max(0, sizes.IndexOf(LastRailSettings.PreferredSize(sizes)));
        fullscreen = LastRailSettings.Fullscreen;
        volume = LastRailSettings.Volume;
        status = string.Empty;
        focus=4;
        IsOpen = true;
    }

    internal void Close() => IsOpen = false;
    private bool Available(int i)=>i switch {1=>LastRailSettings.CanSetVideo&&sizeIndex>0,2=>LastRailSettings.CanSetVideo&&sizeIndex<sizes.Count-1,3=>LastRailSettings.CanSetVideo,_=>true};
    internal void Navigate(int direction){do{focus=(focus+direction+6)%6;}while(!Available(focus));}
    internal void Adjust(float delta){if(focus==0){volume=Mathf.Clamp01(volume+delta);status=string.Empty;}}
    internal void Submit(){switch(focus){case 1:case 2:if(Available(focus))sizeIndex+=focus==1?-1:1;break;case 3:if(Available(3))fullscreen=!fullscreen;break;case 4:Close();break;case 5:LastRailSettings.Save(volume,sizes[sizeIndex],fullscreen);status="Ajustes guardados.";break;}if(!Available(focus))Navigate(1);}

    internal void Draw(float x, float y)
    {
        GUI.BeginGroup(new Rect(x, y, Width, Height));
        try
        {
            LastRailUI.Panel(new Rect(0, 0, Width, Height));
            LastRailUI.Title(new Rect(28, 24, 504, 48), "AJUSTES");
            LastRailUI.Text(new Rect(28, 82, 504, 28), (focus==0?"›  ":"")+$"Volumen general: {Mathf.RoundToInt(volume * 100f)} %");
            float nextVolume = GUI.HorizontalSlider(new Rect(28, 118, 504, 28), volume, 0f, 1f);
            if (nextVolume != volume) { volume = nextVolume; status = string.Empty; }

            bool video = LastRailSettings.CanSetVideo;
            LastRailUI.Text(new Rect(28, 152, 176, 40), "Resolución");
            if (LastRailUI.Plate(new Rect(212, 152, 42, 40), "‹", video && sizeIndex > 0,false,focus==1))
            { sizeIndex--; status = string.Empty; }
            Vector2Int size = sizes[sizeIndex];
            LastRailUI.Text(new Rect(276, 152, 190, 40), $"{size.x} × {size.y}");
            if (LastRailUI.Plate(new Rect(490, 152, 42, 40), "›", video && sizeIndex < sizes.Count - 1,false,focus==2))
            { sizeIndex++; status = string.Empty; }

            LastRailUI.Text(new Rect(28, 208, 176, 42), "Modo de pantalla");
            if (LastRailUI.Plate(new Rect(212, 208, 320, 42), fullscreen ? "Pantalla completa sin bordes" : "Ventana", video,false,focus==3))
            { fullscreen = !fullscreen; status = string.Empty; }

            string hint = string.IsNullOrEmpty(status) ? "Pulsa Aplicar para guardar los cambios." : status;
            if (!video) hint += "\nLos ajustes de pantalla solo están disponibles en el ejecutable de escritorio.";
            LastRailUI.Text(new Rect(28, 256, 504, 44), hint, true);

            if (LastRailUI.Plate(new Rect(28, 310, 244, 46), "Volver",true,false,focus==4)) Close();
            if (LastRailUI.Plate(new Rect(288, 310, 244, 46), "Aplicar",true,true,focus==5))
            {
                LastRailSettings.Save(volume, sizes[sizeIndex], fullscreen);
                status = "Ajustes guardados.";
            }
        }
        finally { GUI.EndGroup(); }
    }
}
