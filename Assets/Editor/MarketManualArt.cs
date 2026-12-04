using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class MarketManualArt
{
    const string ScenePath = "Assets/Scenes/EstacionDelMercado.unity";
    const string Destination = "Assets/LastRailV3/Art/Mercado/AgregadosManuales";
    const string AtlasA = "agregados manuales/1def2d2e-7f5e-484c-a6e5-15b1b70564ff.png";
    const string AtlasB = "agregados manuales/29979767-5118-4c9c-82fa-4a98fb24a427.png";
    const string Request = "Temp/MercadoManualArt.request";
    const string Evidence = "Verificacion_Mercado_Manual";

    [InitializeOnLoadMethod]
    static void OnLoad()
    {
        if (File.Exists(Request)) EditorApplication.delayCall += RequestedRun;
    }

    static void RequestedRun()
    {
        if (!File.Exists(Request)) return;
        File.Delete(Request);
        try { Apply(); }
        catch (Exception exception)
        {
            Directory.CreateDirectory(Evidence);
            File.WriteAllText(Path.Combine(Evidence, "error.txt"), exception.ToString());
            Debug.LogException(exception);
        }
    }

    [MenuItem("Tools/LAST RAIL/Integrar arte nuevo de Mercado")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Detén Play Mode antes de integrar los sprites.");
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.isDirty) throw new InvalidOperationException("Guarda los cambios abiertos en Unity primero.");
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
        var market = scene.GetRootGameObjects().Single(go => go.name.StartsWith("Mercado 7.1")).transform;
        var currentArt = market.Find("Arte manual de Mercado");
        Directory.CreateDirectory(Evidence);
        string backup = Path.Combine(Evidence, "Mercado_antes_manual.unity.bak");
        if (!File.Exists(backup)) File.Copy(ScenePath, backup);
        Directory.CreateDirectory(Destination);

        var shelter = Import(AtlasB, "marquesina_anden", 751, 38, 1072, 263);
        var gallery = Import(AtlasB, "galeria_locales", 1086, 70, 1448, 252);
        var blueStall = Import(AtlasA, "puesto_azul", 1144, 89, 1264, 200);
        var lamp = Import(AtlasA, "farola_curva", 227, 623, 309, 737);
        var flag = Import(AtlasA, "banderines", 1077, 634, 1237, 710);
        var bench = Import(AtlasA, "banca_anden", 141, 530, 282, 600);
        var crates = Import(AtlasA, "cajas_apiladas", 452, 365, 533, 442);
        var sacks = Import(AtlasA, "costales_deposito", 1292, 365, 1438, 434);

        var station = market.GetChild(0);
        var shops = market.GetChild(1);
        var depot = market.GetChild(2);
        var terrain = LastRailScene.Find<V65Route>(scene).GetComponentsInChildren<EdgeCollider2D>().Single();
        var points = terrain.points.Select(point => (Vector2)terrain.transform.TransformPoint(point + terrain.offset)).ToArray();
        float Ground(float x)
        {
            for (int i = 1; i < points.Length; i++)
                if (x <= points[i].x)
                    return Mathf.Lerp(points[i - 1].y, points[i].y, Mathf.InverseLerp(points[i - 1].x, points[i].x, x));
            return points[^1].y;
        }

        var material = station.Find("locomotive").GetComponent<SpriteRenderer>().sharedMaterial;
        if (currentArt)
        {
            if (!currentArt.Find("Depósito/estante_mercado"))
            {
                var shelf = Import(AtlasA, "estante_mercado", 867, 437, 970, 524);
                Hide(depot, "shelf");
                Place(currentArt.Find("Depósito"), shelf, 50.2f, Ground(50.2f), 1.72f, 16, Color.white, material);
                foreach (var obj in new[] { currentArt.Find("Calle comercial/puesto_azul"), shops.Find("muro_roto") })
                {
                    if (!obj || obj.GetComponent<Collider2D>()) continue;
                    var bounds = obj.GetComponent<SpriteRenderer>().bounds;
                    obj.position += Vector3.up * (Ground(bounds.max.x - .15f) - bounds.min.y);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
            }
            if (!currentArt.Find("Ampliación de ambientación"))
            {
                var prior = Path.Combine(Evidence, "Mercado_antes_ampliacion.unity.bak");
                if (!File.Exists(prior)) File.Copy(ScenePath, prior);
                AddStreetDetails(currentArt, Ground, material);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
            }
            var garland = currentArt.Find("Ampliación de ambientación/Patio de vendedores/guirnalda_luces");
            var garlandRenderer = garland.GetComponent<SpriteRenderer>();
            float garlandBottom = Ground(8.45f) + 1.43f;
            if (Mathf.Abs(garlandRenderer.bounds.min.y - garlandBottom) > .01f)
            {
                garland.position += Vector3.up * (garlandBottom - garlandRenderer.bounds.min.y);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
            }
            SessionState.SetFloat("MercadoManual.PatioY", Ground(7.4f) + .65f);
            SessionState.SetFloat("MercadoManual.AccesoY", Ground(43f) + .65f);
            BeginPlayPreview();
            return;
        }
        var art = new GameObject("Arte manual de Mercado").transform;
        art.SetParent(market, false);
        var platform = Group(art, "Andén");
        var commerce = Group(art, "Calle comercial");
        var warehouse = Group(art, "Depósito");
        Place(platform, shelter, -12, Ground(-12), 6.5f, 6, new Color(.78f,.75f,.71f), material);
        Place(platform, lamp, -10.45f, Ground(-10.45f), 1.05f, 13, Color.white, material);
        Place(platform, bench, -.8f, Ground(-.8f), 1.72f, 17, new Color(.9f,.86f,.82f), material);
        Hide(shops, "galeria_madera");
        Hide(shops, "balcon");
        Hide(shops, "puesto_tela");
        Place(commerce, gallery, 32, Ground(32), 9.4f, 12, Color.white, material);
        Place(commerce, blueStall, 37.9f, Ground(37.9f), 2.8f, 15, Color.white, material);
        Place(commerce, flag, 32.0f, Ground(32) + 2.55f, 2.75f, 20, new Color(.87f,.83f,.78f), material);
        Hide(depot, "cajas");
        Place(warehouse, crates, 53.8f, Ground(53.8f), .96f, 16, new Color(.9f,.85f,.8f), material);
        Place(warehouse, sacks, 58.6f, Ground(58.6f), 1.5f, 16, new Color(.9f,.85f,.8f), material);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
        File.WriteAllText(Path.Combine(Evidence, "integracion.txt"),
            "Mercado guardado. Ocho sprites de dos atlas manuales. Arte decorativo sin colliders.");
        try { Capture(Ground); }
        catch (Exception exception) { Debug.LogWarning(exception); }
        Debug.Log("MERCADO_MANUAL_SAVED");
    }

    static void AddStreetDetails(Transform parent, Func<float,float> ground, Material material)
    {
        var root = Group(parent, "Ampliación de ambientación");
        var patio = Group(root, "Patio de vendedores");
        var tracks = Group(root, "Equipamiento ferroviario");
        var loading = Group(root, "Patio de carga");
        var inside = Group(root, "Almacén y entrepiso");
        var brown = new Color(.88f, .83f, .77f);
        var neutral = Color.white;

        void Item(Transform group, string atlas, string name, RectInt cut, float x, float width, int order,
            float lift = 0, bool warm = false)
        {
            var sprite = Import(atlas, name, cut.xMin, cut.yMin, cut.xMax, cut.yMax);
            Place(group, sprite, x, ground(x) + lift, width, order, warm ? brown : neutral, material);
        }

        Item(tracks, AtlasA, "senal_ferroviaria", new RectInt(789,821,64,93), -11.55f, .65f, 16);
        Item(tracks, AtlasA, "equipo_de_via", new RectInt(233,843,89,70), -16.25f, 1.0f, 12, warm: true);
        Item(tracks, AtlasA, "carro_de_servicio", new RectInt(418,846,126,62), -1.75f, 1.8f, 18);
        Item(tracks, AtlasA, "botiquin_de_pared", new RectInt(535,372,68,60), -5.65f, .62f, 24, 1.45f);

        Item(patio, AtlasA, "puesto_carniceria", new RectInt(849,69,150,130), 6.25f, 3.85f, 17);
        Item(patio, AtlasA, "puesto_fruteria", new RectInt(1005,73,135,125), 9.1f, 3.15f, 18);
        Item(patio, AtlasA, "caja_de_frutas", new RectInt(24,450,91,70), 7.65f, .71f, 21);
        Item(patio, AtlasA, "mesa_de_puesto", new RectInt(360,449,113,71), 11.35f, 1.28f, 21);
        Item(patio, AtlasA, "guirnalda_luces", new RectInt(931,634,144,88), 8.45f, 2.45f, 22, 1.43f);

        Item(loading, AtlasB, "caseta_anden_carga", new RectInt(750,38,321,224), 43.8f, 4.65f, 8, -.3f, true);
        Item(loading, AtlasA, "carretilla_madera", new RectInt(544,834,180,82), 44.55f, 2.05f, 20);
        Item(loading, AtlasA, "tablon_ferroviario", new RectInt(16,736,130,95), 41.15f, 1.55f, 12, -.43f, true);
        Item(loading, AtlasA, "farol_de_carga", new RectInt(317,628,83,105), 45.25f, .85f, 23);

        Item(inside, AtlasA, "barriles_madera", new RectInt(867,352,113,83), 47.7f, 1.02f, 20);
        Item(inside, AtlasA, "mesa_de_embalaje", new RectInt(560,530,105,70), 54.75f, 1.4f, 28, 1.82f);
        Item(inside, AtlasA, "contenedor_de_estiba", new RectInt(303,359,86,75), 56.25f, 1.05f, 20);
    }

    static Sprite Import(string source, string name, int left, int top, int right, int bottom)
    {
        var path = Destination + "/" + name + ".png";
        var atlas = new Texture2D(2, 2);
        Texture2D crop = null;
        try
        {
            if (!atlas.LoadImage(File.ReadAllBytes(source))) throw new IOException(source);
            int width = right - left, height = bottom - top;
            var pixels = atlas.GetPixels(left, atlas.height - bottom, width, height);
            int x0 = width, y0 = height, x1 = 0, y1 = 0;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int i = y * width + x;
                    if (pixels[i].a < .08f) { pixels[i] = Color.clear; continue; }
                    if (pixels[i].a < .45f) continue;
                    x0 = Mathf.Min(x0,x); y0 = Mathf.Min(y0,y);
                    x1 = Mathf.Max(x1,x); y1 = Mathf.Max(y1,y);
                }
            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            if (w <= 0 || h <= 0) throw new InvalidDataException(name);
            var trimmed = new Color[w*h];
            for (int y = 0; y < h; y++)
                Array.Copy(pixels, (y0+y)*width+x0, trimmed, y*w, w);
            crop = new Texture2D(w, h, TextureFormat.RGBA32, false);
            crop.SetPixels(trimmed);
            crop.Apply();
            File.WriteAllBytes(path, crop.EncodeToPNG());
        }
        finally
        {
            Object.DestroyImmediate(atlas);
            if (crop) Object.DestroyImmediate(crop);
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 64;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Transform Group(Transform parent, string name)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    static void Hide(Transform parent, string name)
    {
        var renderer = parent.Find(name)?.GetComponent<SpriteRenderer>();
        if (renderer) renderer.enabled = false;
    }

    static void Place(Transform parent, Sprite sprite, float x, float y, float width, int order, Color color, Material material)
    {
        var child = Group(parent, sprite.name);
        float scale = width / sprite.bounds.size.x;
        child.localScale = new Vector3(scale, scale, 1);
        child.position = new Vector3(x - sprite.bounds.center.x*scale, y - sprite.bounds.min.y*scale);
        var renderer = child.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.color = color;
        renderer.sortingLayerName = "Buildings";
        renderer.sortingOrder = order;
    }

    static void Capture(Func<float,float> ground)
    {
        var camera = Camera.main;
        if (!camera) return;
        var position = camera.transform.position;
        var active = RenderTexture.active;
        var previous = camera.targetTexture;
        var target = RenderTexture.GetTemporary(1120, 630, 24);
        var frame = new Texture2D(1120,630,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture = target;
            foreach (var view in new[] { ("anden", -9f), ("galeria", 34f), ("deposito", 53f) })
            {
                camera.transform.position = new Vector3(view.Item2, ground(view.Item2)+1.9f, position.z);
                camera.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0,0,1120,630),0,0);
                frame.Apply();
                File.WriteAllBytes(Path.Combine(Evidence, view.Item1 + ".jpg"), frame.EncodeToJPG(92));
            }
        }
        finally
        {
            camera.transform.position = position;
            camera.targetTexture = previous;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(frame);
        }
    }

    const string PreviewKey = "MercadoManualArt.Preview";
    static int previewFrame;
    static Vector2[] PreviewPositions => new[] {
        new Vector2(-9,-4.30f),
        new Vector2(7.4f,SessionState.GetFloat("MercadoManual.PatioY",-3f)),
        new Vector2(34,-.9f),
        new Vector2(43f,SessionState.GetFloat("MercadoManual.AccesoY",-3f)),
        new Vector2(52,-2.50f) };

    static void BeginPlayPreview()
    {
        SessionState.SetBool(PreviewKey, true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void BindPreview()
    {
        EditorApplication.update += PreviewTick;
    }

    static void PreviewTick()
    {
        if (!SessionState.GetBool(PreviewKey,false) || !Application.isPlaying || Time.time < 1)
            return;
        var player = Object.FindFirstObjectByType<PlayerController>();
        var camera = Camera.main;
        if (!player || !camera) return;
        int index = previewFrame / 30;
        var position = PreviewPositions[index];
        if (previewFrame % 30 == 0)
        {
            var body = player.GetComponent<Rigidbody2D>();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            var follow = camera.GetComponent<CameraFollow>();
            if (follow) follow.enabled = false;
            camera.transform.position = new Vector3(position.x, position.y+(index == 2 ? .4f : 1.5f), -10);
        }
        if (previewFrame % 30 == 29)
        {
            var label = new[] {"anden","patio","galeria","carga","deposito"}[index];
            var target = RenderTexture.GetTemporary(1120,630,24);
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            var frame = new Texture2D(1120,630,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0,0,1120,630),0,0);
                frame.Apply();
                File.WriteAllBytes(Path.Combine(Evidence, label + "_play.jpg"), frame.EncodeToJPG(92));
            }
            finally
            {
                camera.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(frame);
            }
        }
        if (++previewFrame == 150)
        {
            previewFrame = 0;
            SessionState.SetBool(PreviewKey,false);
            EditorApplication.ExitPlaymode();
        }
    }
}
