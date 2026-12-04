using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class Market71VisualPass
{
    const string ScenePath = "Assets/Scenes/EstacionDelMercado.unity";
    const string Art = "Assets/LastRailV3/Art/Mercado/";
    const string Tiles = "Assets/LastRailV3/Tiles/Mercado/";

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var root = scene.GetRootGameObjects().Single(go => go.name.StartsWith("Mercado 7.1")).transform;
        if (root.Find("Acabado Mercado"))
        {
            SeatScenery(root);
            Save(scene);
            return;
        }
        var rail = root.GetChild(0);
        var shops = root.GetChild(1);
        var depot = root.GetChild(2);
        var track = rail.Find("via_recta").GetComponent<SpriteRenderer>();
        foreach (var name in new[] { "locomotive", "medical_car" })
        {
            var car = rail.Find(name).GetComponent<SpriteRenderer>();
            var position = car.transform.position;
            position.y = track.bounds.max.y - VisibleBottom(car) * car.transform.lossyScale.y;
            car.transform.position = position;
            var color = car.color;
            car.color = color * new Color(.83f, .86f, .87f, 1);
        }

        var pharmacy = shops.Find("wall_panel").GetComponent<SpriteRenderer>();
        var pharmacyBounds = pharmacy.bounds;
        pharmacy.enabled = false;
        Hide(shops, "toldo_roto", "shelf", "counter");
        Place(shops, "Botica · fachada", Art + "tienda_toldo.png",
            pharmacyBounds.center.x, pharmacyBounds.min.y, 7.3f, 11, pharmacy.sharedMaterial);
        var sign = shops.Cast<Transform>().Single(child => child.name.StartsWith("BOTICA"));
        sign.position = new Vector3(sign.position.x, pharmacyBounds.min.y + 3.8f, 0);

        var flatWall = depot.Find("wall_base").GetComponent<SpriteRenderer>();
        float ground = flatWall.bounds.min.y;
        flatWall.enabled = false;
        Hide(depot, "toldo_roto", "beam");
        var grid = new GameObject("Acabado Mercado", typeof(Grid)).transform;
        grid.SetParent(root, false);
        var wall = CreateMap(grid, "Depósito · ladrillo", new Vector3(46.5f, ground), 5, flatWall.sharedMaterial);
        var masonry = Enumerable.Range(0, 3).Select(i => LoadTile("muro_variante_" + i)).ToArray();
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 13; x++)
                wall.SetTile(new Vector3Int(x, y), masonry[(x * 13 + y * 7 + x / 4) % masonry.Length]);
        wall.color = new Color(.64f, .57f, .50f);
        Place(depot, "Depósito · cubierta y pórtico", Art + "galeria_madera.png",
            53, ground, 13, 10, flatWall.sharedMaterial);
        var depotSign = depot.Cast<Transform>().Single(child => child.name.StartsWith("DEPÓSITO 03"));
        depotSign.position = new Vector3(53, ground + 4.55f, 0);

        var platformTiles = new[] { LoadTile("plataforma_izq"), LoadTile("plataforma_centro"), LoadTile("plataforma_der") };
        foreach (var box in depot.GetComponentsInChildren<BoxCollider2D>())
        {
            var bounds = box.bounds;
            int count = Mathf.Max(2, Mathf.RoundToInt(bounds.size.x));
            var deck = CreateMap(grid, box.name + " · borde de piedra",
                new Vector3(bounds.min.x, bounds.max.y - 1f), 25, flatWall.sharedMaterial);
            deck.transform.localScale = new Vector3(bounds.size.x / count, 1, 1);
            for (int x = 0; x < count; x++)
                deck.SetTile(new Vector3Int(x, 0), platformTiles[x == 0 ? 0 : x == count - 1 ? 2 : 1]);
        }
        SeatScenery(root);
        Save(scene);
    }

    static void Save(UnityEngine.SceneManagement.Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException(ScenePath);
        Debug.Log("MERCADO_VISUAL_SAVED");
    }

    static void SeatScenery(Transform root)
    {
        var rail = root.GetChild(0);
        foreach (var item in new[] {
            (name: "locomotive", guid: "b69d4354baa95627bbbb1c696e0f1540", x: -12.9f, scale: .983908f),
            (name: "medical_car", guid: "07cfbd6c96f858f7a65a91f3ae37597f", x: -8.25f, scale: 1.088f) })
        {
            var car = rail.Find(item.name).GetComponent<SpriteRenderer>();
            car.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(item.guid));
            car.color = new Color(.91f, .88f, .83f);
            car.transform.localScale = new Vector3(item.scale, item.scale, 1);
            car.transform.position = new Vector3(item.x, -4.42f - VisibleBottom(car) * item.scale,
                car.transform.position.z);
        }
        var shop = root.GetChild(1);
        var stall = shop.Find("puesto_ruina").GetComponent<SpriteRenderer>();
        var pavement = shop.Find("Botica · fachada").GetComponent<SpriteRenderer>().bounds.min.y;
        stall.transform.position += Vector3.up * (pavement - stall.bounds.min.y);
        var backing = root.GetChild(2).Find("wall_base").GetComponent<SpriteRenderer>();
        backing.sortingOrder = 4;
        backing.color = new Color(.48f, .40f, .34f);
        backing.enabled = true;
    }

    static float VisibleBottom(SpriteRenderer renderer)
    {
        var sprite = renderer.sprite;
        var source = new Texture2D(2, 2);
        try
        {
            if (!source.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite))))
                return sprite.bounds.min.y;
            var pixels = source.GetPixels32();
            var rect = sprite.rect;
            int left = Mathf.RoundToInt(rect.xMin);
            int right = Mathf.Min(source.width, Mathf.RoundToInt(rect.xMax));
            int bottom = Mathf.RoundToInt(rect.yMin);
            int top = Mathf.Min(source.height, Mathf.RoundToInt(rect.yMax));
            for (int y = bottom; y < top; y++)
            {
                int count = 0;
                for (int x = left; x < right; x++)
                    if (pixels[y * source.width + x].a > 128) count++;
                if (count >= 4)
                    return (y - bottom - sprite.pivot.y) / sprite.pixelsPerUnit;
            }
            return sprite.bounds.min.y;
        }
        finally { Object.DestroyImmediate(source); }
    }

    static TileBase LoadTile(string name) =>
        AssetDatabase.LoadAssetAtPath<TileBase>(Tiles + name + ".asset")
        ?? throw new FileNotFoundException(name);

    static void Hide(Transform parent, params string[] names)
    {
        foreach (Transform child in parent)
            if (names.Contains(child.name))
                child.GetComponent<SpriteRenderer>().enabled = false;
    }

    static Tilemap CreateMap(Transform parent, string name, Vector3 position, int order, Material material)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        var renderer = go.GetComponent<TilemapRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingLayerName = "Buildings";
        renderer.sortingOrder = order;
        return go.GetComponent<Tilemap>();
    }

    static void Place(Transform parent, string name, string path, float x, float y,
        float width, int order, Material material)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(parent, false);
        float scale = width / sprite.bounds.size.x;
        go.transform.localScale = new Vector3(scale, scale, 1);
        go.transform.position = new Vector3(x - sprite.bounds.center.x * scale, y - sprite.bounds.min.y * scale);
        var renderer = go.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.sortingLayerName = "Buildings";
        renderer.sortingOrder = order;
        renderer.color = new Color(.87f, .81f, .73f);
    }
}
