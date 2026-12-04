using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
public static class V65CollisionAudit
{
    const string Toggle = "LAST RAIL/V6.5/Mostrar colisiones en Scene View";
    static bool visible;
    static V65CollisionAudit() => SceneView.duringSceneGui += Draw;

    [MenuItem(Toggle)]
    private static void Switch()
    {
        visible=!visible;Menu.SetChecked(Toggle,visible);SceneView.RepaintAll();
    }

    private static void Draw(SceneView view)
    {
        if(!visible||Event.current.type!=EventType.Repaint)return;
        foreach(var c in UnityEngine.Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if(!c.enabled)continue;
            int layer=c.gameObject.layer;
            Handles.color=c.isTrigger?new Color(1,.48f,.17f):layer==LayerMask.NameToLayer("LR Actor")?Color.cyan:
                layer==LayerMask.NameToLayer("LR Enemy")?new Color(1f,.24f,.27f):layer==LayerMask.NameToLayer("LR Platform")?Color.yellow:Color.green;
            if(c is EdgeCollider2D edge)
            {
                var vertices=edge.points.Select(v=>edge.transform.TransformPoint(v+edge.offset)).ToArray();
                Handles.DrawAAPolyLine(4,vertices);
            }
            else if(c is BoxCollider2D box)
            {
                var h=box.size/2f;var t=box.transform;
                Handles.DrawAAPolyLine(3,new[]{new Vector2(-h.x,-h.y),new Vector2(h.x,-h.y),new Vector2(h.x,h.y),new Vector2(-h.x,h.y),new Vector2(-h.x,-h.y)}.Select(v=>t.TransformPoint(v+box.offset)).ToArray());
            }
            else if(c is CapsuleCollider2D capsule)
            {
                var t=capsule.transform;
                bool vertical=capsule.direction==CapsuleDirection2D.Vertical;
                float radius=(vertical?capsule.size.x:capsule.size.y)*.5f;
                float extent=Mathf.Max(0,(vertical?capsule.size.y:capsule.size.x)*.5f-radius);
                var points=Enumerable.Range(0,33).Select(n=>{
                    float a=n*Mathf.PI/16;var xy=new Vector2(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius);
                    xy.y+=Mathf.Sign(Mathf.Sin(a))*extent;if(!vertical)xy=new Vector2(xy.y,xy.x);
                    return t.TransformPoint(xy+capsule.offset);
                }).ToArray();
                Handles.DrawAAPolyLine(3,points);
            }
            else
            {
                var b=c.bounds; Handles.DrawWireCube(b.center,b.size);
            }
        }
    }

    // Orthographic Editor render with world-space physics overlaid at their actual projected positions.
    [MenuItem("LAST RAIL/V6.5/Capturar colisiones de campaña")]
    public static void Capture()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Sal de Play Mode.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var setup=EditorSceneManager.GetSceneManagerSetup();
        Directory.CreateDirectory("Documentacion_V65/Colisiones");
        try
        {
            foreach(var name in LastRailCampaign.Scenes)
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
                var tour=LastRailScene.Find<V65Route>(scene);var cam=LastRailScene.Find<Camera>(scene);
                var target=tour.VisitTargets[1].position;
                var old=cam.transform.position;
                var saved=cam.targetTexture;var previous=RenderTexture.active;
                var rt=RenderTexture.GetTemporary(1280,720,24);var frame=new Texture2D(1280,720,TextureFormat.RGB24,false);
                var positions=LastRailScene.All<V3Parallax>(scene).Where(p=>p.TryGetComponent<SpriteRenderer>(out var r)&&r.sortingLayerName=="BackgroundFar").Select(p=>(p.transform,p.transform.position)).ToArray();
                try
                {
                    cam.transform.position=new Vector3(target.x,target.y+1.4f,-10f);cam.targetTexture=rt;
                    foreach(var (t,pos) in positions)t.position=new Vector3(target.x,t.position.y+target.y-old.y,t.position.z);
                    cam.Render();RenderTexture.active=rt;frame.ReadPixels(new Rect(0,0,1280,720),0,0);
                    foreach(var c in LastRailScene.All<Collider2D>(scene).Where(c=>c.enabled))
                    {
                        var col=c.isTrigger?new Color(1,.43f,.12f):c.gameObject.layer==LayerMask.NameToLayer("LR Platform")?Color.yellow:
                          c.gameObject.layer==LayerMask.NameToLayer("LR Actor")?Color.cyan:c.gameObject.layer==LayerMask.NameToLayer("LR Enemy")?Color.red:Color.green;
                        if(c is EdgeCollider2D edge)
                        {
                            var vertices=edge.points;
                            for(int i=1;i<vertices.Length;i++)Line(edge.transform.TransformPoint(vertices[i-1]+edge.offset),edge.transform.TransformPoint(vertices[i]+edge.offset),col);
                        }
                        else
                        {
                            var b=c.bounds;Vector3 a=b.min,d=b.max;
                            var left=new Vector3(a.x,d.y);var right=new Vector3(d.x,a.y);
                            Line(a,right,col);Line(right,d,col);Line(d,left,col);Line(left,a,col);
                        }
                    }
                    frame.Apply();File.WriteAllBytes($"Documentacion_V65/Colisiones/{name}-auditoria.png",frame.EncodeToPNG());
                }
                finally
                {
                    foreach(var (t,pos) in positions)t.position=pos;
                    cam.transform.position=old;cam.targetTexture=saved;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(frame);
                }

                void Line(Vector3 from,Vector3 to,Color color)
                {
                    var a=cam.WorldToViewportPoint(from); var b=cam.WorldToViewportPoint(to);
                    if(Mathf.Max(a.x,b.x)<0||Mathf.Min(a.x,b.x)>1||Mathf.Max(a.y,b.y)<0||Mathf.Min(a.y,b.y)>1)return;
                    var span=Vector2.Scale((Vector2)(b-a),new Vector2(1280,720));
                    int count=Mathf.Clamp(Mathf.CeilToInt(span.magnitude),1,24000);
                    for(int i=0;i<=count;i++)
                    {
                        var p=Vector2.Lerp(a,b,(float)i/count);int x=(int)(p.x*1280),y=(int)(p.y*720);
                        if(x<1||y<1||x>1278||y>718)continue;
                        frame.SetPixel(x,y,color);frame.SetPixel(x+1,y,color);frame.SetPixel(x,y+1,color);
                    }
                }
            }
        }
        finally {if(setup.Any(s=>s.isActive&&s.isLoaded&&!string.IsNullOrEmpty(s.path)))EditorSceneManager.RestoreSceneManagerSetup(setup);}
        Debug.Log("V65: cinco renders de auditoría de colisión.");
    }

    [MenuItem("LAST RAIL/V6.5/Auditar escenas y capas")]
    public static void Inspect()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Sal de Play Mode.");
        var setup=EditorSceneManager.GetSceneManagerSetup();
        if(setup.Any(x=>EditorSceneManager.GetSceneByPath(x.path).isDirty))throw new InvalidOperationException("Guarda los cambios antes de auditar.");
        var folder=Path.GetFullPath("Documentacion_V65/Colisiones");Directory.CreateDirectory(folder);
        using var report=new StreamWriter(Path.Combine(folder,"Estructura.tsv"));
        report.WriteLine("escena\tactores\tobjetivos\tEdgeCollider2D\tBoxCollider2D\tCapsuleCollider2D\tTilemapCollider2D\tCompositeCollider2D\tPlatformEffector2D\tRigidbody2D\ttriggers\tmissing");
        try
        {
            foreach(var name in LastRailCampaign.Scenes)
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
                int Missing()=>LastRailScene.All<Transform>(scene,true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                int N<T>()where T:Component=>LastRailScene.All<T>(scene).Length;
                int C<T>()where T:Collider2D=>LastRailScene.All<T>(scene).Count(c=>c.enabled);
                int m=Missing();int targets=N<SupplyPickup>();int actors=N<PlayerController>();
                report.WriteLine($"{name}\t{actors}\t{targets}\t{C<EdgeCollider2D>()}\t{C<BoxCollider2D>()}\t{C<CapsuleCollider2D>()}\t{C<TilemapCollider2D>()}\t{C<CompositeCollider2D>()}\t{N<PlatformEffector2D>()}\t{N<Rigidbody2D>()}\t{LastRailScene.All<Collider2D>(scene).Count(c=>c.enabled&&c.isTrigger)}\t{m}");
                if(m!=0||targets!=3||actors!=1||C<EdgeCollider2D>()==0)throw new InvalidOperationException("Estructura inesperada en "+name);
            }
        }
        finally
        {
            if(setup.Any(s=>s.isActive&&s.isLoaded&&!string.IsNullOrEmpty(s.path)))EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
        using var matrix=new StreamWriter(Path.Combine(folder,"Matriz.tsv"));
        var layers=Enumerable.Range(0,32).Where(n=>LayerMask.LayerToName(n).StartsWith("LR ")).ToArray();
        matrix.WriteLine("capa\t"+string.Join("\t",layers.Select(LayerMask.LayerToName)));
        foreach(var a in layers)matrix.WriteLine(LayerMask.LayerToName(a)+"\t"+string.Join("\t",layers.Select(b=>Physics2D.GetIgnoreLayerCollision(a,b)?"ignorar":"contacto")));
        Debug.Log("V65 auditoría estructural: cinco escenas con trazado, Marco, tres objetivos y cero scripts ausentes.");
    }
}
