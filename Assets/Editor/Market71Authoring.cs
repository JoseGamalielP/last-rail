using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-time authoring of the campaign scene; never runs in the player.
public static class Market71Authoring
{
    public static void Despacho(){var scene=EditorSceneManager.OpenScene("Assets/Scenes/EstacionDelMercado.unity");var fuel=LastRailScene.All<SupplyPickup>(scene).Single(s=>s.name=="Combustible");var p=fuel.transform.position;fuel.transform.position=new Vector3(60.2f,p.y,p.z);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
    const string M="Assets/LastRailV3/Art/Mercado/", P="Assets/LastRailV6/ProductionKit/Sprites/Props/mercado_props/", T="Assets/LastRailV6/ProductionKit/Sprites/Tiles/mercado_64/";
    public static void Apply()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/EstacionDelMercado.unity");
        if(GameObject.Find("Mercado 7.1 · Lonja ferroviaria"))throw new InvalidOperationException("Ya construido");
        var route=LastRailScene.Find<V65Route>(scene);var ground=route.GetComponentsInChildren<EdgeCollider2D>().Single();var pts=ground.points.Select(v=>(Vector2)ground.transform.TransformPoint(v+ground.offset)).ToArray();
        float Y(float x){for(int i=1;i<pts.Length;i++)if(x<=pts[i].x)return Mathf.Lerp(pts[i-1].y,pts[i].y,Mathf.InverseLerp(pts[i-1].x,pts[i].x,x));return pts[pts.Length-1].y;}
        var art=GameObject.Find("V7 · Dirección artística");foreach(Transform t in art.transform)if(t.name.StartsWith("01")||t.name.StartsWith("03"))t.gameObject.SetActive(false);
        // Hide only the old frontage art. Keep collision, secrets and the original upper route.
        var frontage=route.transform.Find("05 Arquitectura y mobiliario");foreach(var sr in frontage.GetComponentsInChildren<SpriteRenderer>())if(!sr.GetComponent<Collider2D>()&&!sr.GetComponentInParent<V3Mechanism>())sr.enabled=false;
        Transform Group(Transform parent,string name){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
        var root=Group(null,"Mercado 7.1 · Lonja ferroviaria");var rail=Group(root,"01 · Andén y triaje");var shops=Group(root,"02 · Lonja y viviendas");var depot=Group(root,"03 · Depósito de expedición");
        var mat=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("a97c105638bdf8b4a8650670310a4cd3"));var muted=new Color(.69f,.64f,.59f);var warm=new Color(.90f,.85f,.75f);
        SpriteRenderer Draw(Transform parent,string path,float x,float y,float w,int order,Color tint,float h=0){var sp=AssetDatabase.LoadAssetAtPath<Sprite>(path+".png");if(!sp)throw new Exception(path);var t=Group(parent,System.IO.Path.GetFileName(path));float k=w/sp.bounds.size.x,ky=h==0?k:h/sp.bounds.size.y;t.localScale=new Vector3(k,ky,1);t.position=new Vector3(x-sp.bounds.center.x*k,y-sp.bounds.min.y*ky,0);var sr=t.gameObject.AddComponent<SpriteRenderer>();sr.sprite=sp;sr.sharedMaterial=mat;sr.sortingLayerName="Buildings";sr.sortingOrder=order;sr.color=tint;return sr;}
        void Sign(Transform parent,string text,float x,float y,float width){var go=new GameObject(text,typeof(RectTransform));go.transform.SetParent(parent,false);go.transform.position=new Vector3(x,y,0);var tm=go.AddComponent<TextMeshPro>();tm.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");tm.text=text;tm.fontSize=2.25f;tm.alignment=TextAlignmentOptions.Center;tm.rectTransform.sizeDelta=new Vector2(width,.65f);tm.color=new Color(1,.91f,.72f);tm.renderer.sortingLayerName="Buildings";tm.renderer.sortingOrder=38;}
        void Deck(Transform parent,string name,float x,float top,float width){Draw(parent,T+"beam",x,top-.22f,width,25,warm,.22f);var t=Group(parent,name);t.position=new Vector3(x,top-.09f);t.gameObject.layer=LayerMask.NameToLayer("LR Platform");var c=t.gameObject.AddComponent<BoxCollider2D>();c.size=new Vector2(width,.18f);c.usedByEffector=true;t.gameObject.AddComponent<PlatformEffector2D>();foreach(float dx in new[]{-.43f,.43f}){float xx=x+dx*width;float h=top-Y(xx)-.18f;if(h>.1f)Draw(parent,T+"column",xx,Y(xx),.17f,19,muted,h);}}
        // Track on the rear side of the passenger platform; the return trigger stays at its door.
        for(int i=0;i<4;i++)Draw(rail,M+"Vias/via_recta",-14+i*3.6f,Y(-11)+.03f,3.65f,4,muted,.22f);
        Draw(rail,"Assets/Art/Catalog/Frames/Train/locomotive",-14,Y(-11)+.19f,6.5f,8,warm);Draw(rail,"Assets/Art/Catalog/Frames/Train/medical_car",-8,Y(-11)+.19f,5.5f,8,warm);
        Draw(rail,M+"galeria_arcos",-4,Y(-4),9,10,muted);Draw(rail,M+"toldo_roto",-4.8f,Y(-4)+2.1f,4.8f,21,warm);Draw(rail,P+"medical_cabinet",-6.6f,Y(-6.6f),.85f,23,Color.white);Draw(rail,P+"bed",-3.4f,Y(-3.4f),1.8f,23,warm);Draw(rail,M+"farol",-5.9f,Y(-6)+1.1f,.42f,27,Color.white);Sign(rail,"+  PUESTO DE SOCORRO",-4.8f,Y(-5)+2.2f,5);Sign(rail,"←  ANDÉN FÉNIX",-10.8f,Y(-11)+2.5f,4);
        Draw(shops,M+"arco_roto",3,Y(3),5.1f,12,warm);Draw(shops,M+"muro_hiedra",6.8f,Y(6.8f),3.8f,10,muted);Draw(shops,M+"puesto_cerrado",10,Y(10),3.7f,12,warm);
        // Pharmacy in cutaway: cupboards recessed behind the playable sill and awning.
        Draw(shops,T+"wall_panel",16,Y(16),7.2f,7,muted,3.2f);Draw(shops,P+"shelf",14,Y(14),1.35f,13,warm);Draw(shops,P+"counter",17.8f,Y(17.8f),2,14,warm);Draw(shops,M+"toldo_roto",16,Y(16)+2.8f,7.6f,18,warm);Sign(shops,"BOTICA  /  RESERVA",16,Y(16)+2.55f,5);
        Draw(shops,M+"puesto_ruina",22,Y(22),4,9,muted);Draw(shops,M+"galeria_madera",32,Y(32),9.2f,10,warm);Draw(shops,M+"balcon",33,Y(32)+1.14f,7.5f,14,warm);Draw(shops,M+"puesto_tela",36.9f,Y(37),3.2f,13,warm);Draw(shops,M+"muro_roto",41,Y(41),3,9,muted);
        // Loading hall: two floors open towards camera. Lower aisle stays clear from end to end.
        float floor=Y(53);Draw(depot,T+"wall_base",53,floor,13,5,muted,3.4f);for(int i=0;i<3;i++)Draw(depot,T+"window",49+i*4,floor+1.65f,1.8f,8,warm,1.1f);
        Draw(depot,P+"shelf",50.2f,floor,2,12,warm);Draw(depot,M+"barriles",57.8f,floor,1.8f,13,warm);Draw(depot,M+"cajas",53.8f,floor,1.6f,13,warm);
        Deck(depot,"Primer descansillo",45.8f,floor+.58f,1.5f);Deck(depot,"Pasarela de pesaje",47.2f,floor+1.15f,1.7f);Deck(depot,"Entrepiso del depósito",51.7f,floor+1.82f,7.6f);Deck(depot,"Descenso de estiba",56.7f,floor+1.1f,2.1f);Deck(depot,"Muelle bajo",58.2f,floor+.55f,1.5f);
        Draw(depot,P+"desk",51,floor+1.82f,1.5f,28,warm);Draw(depot,P+"document",52.4f,floor+1.82f,.37f,29,Color.white);Draw(depot,M+"toldo_roto",52.5f,floor+3.9f,12.4f,20,warm);Sign(depot,"DEPÓSITO 03  /  EXPEDICIÓN",53,floor+3.45f,7);Draw(depot,M+"fachada_persiana",62,Y(62),5.5f,12,muted);
        EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("No guardado");
    }
}
