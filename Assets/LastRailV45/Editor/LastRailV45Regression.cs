using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>Read-only scene audit and graphical Play Mode regression for the campaign scenes.</summary>
[InitializeOnLoad]
public static class LastRailV45Regression
{
    private const string Session = "LastRail.V45.Regression.";
    private static bool Args(string arg) => Array.IndexOf(Environment.GetCommandLineArgs(), arg) >= 0;
    private static int Width => Args("-rem720") ? 1280 : 1920;
    private static int Height => Args("-rem720") ? 720 : 1080;
    private const float WalkDistance = 2f;
    private static readonly string[] Names = new[] { LastRailCampaign.MenuScene }
        .Concat(LastRailCampaign.Scenes).Concat(new[] { LastRailCampaign.TrainScene }).ToArray();
    private static readonly int[] CameraPoints = { 25, 50, 75 };
    private static PlayRun run;

    static LastRailV45Regression()
    {
        EditorApplication.playModeStateChanged += OnPlayState;
        AssemblyReloadEvents.beforeAssemblyReload += () =>
        {
            if (run != null) Finish("FAIL", "Recarga de scripts durante la captura.", true);
        };
    }

    [MenuItem("LAST RAIL/V45/Validar estructura")]
    public static void ValidateStructure()
    {
        RequireEditMode();
        int failures = Audit(NewFolder("estructura"));
        if (failures > 0 && Application.isBatchMode)
            throw new InvalidOperationException($"V45: {failures} comprobaciones estructurales fallidas.");
    }

    [MenuItem("LAST RAIL/V45/Capturar regresión en Play")]
    public static void CapturePlay()
    {
        RequireEditMode();
        if (Application.isBatchMode || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            throw new InvalidOperationException("V45 requiere el editor gráfico.");

        string folder = NewFolder("play");
        if (Audit(folder) != 0) return;
        SetResolution();

        File.WriteAllText(Path.Combine(folder, "Play.tsv"), "escena\ttipo\testado\tdetalle\tarchivo\n");
        var previousStart = EditorSceneManager.playModeStartScene;
        SessionState.SetString(Session + "PreviousStart", previousStart ? AssetDatabase.GetAssetPath(previousStart) : "");
        SessionState.SetString(Session + "Folder", folder);
        SessionState.SetBool(Session + "Finished", false);
        try
        {
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(PathFor(Names[0]));
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e)
        {
            try { Finish("FAIL", e.Message, false); }
            finally { RestoreStartScene(); }
            throw;
        }
    }

    private static void SetResolution()
    {
        var assembly = typeof(Editor).Assembly;
        var database = assembly.GetType("UnityEditor.GameViewSizes");
        var singleton = typeof(ScriptableSingleton<>).MakeGenericType(database);
        var sizes = singleton.GetProperty("instance").GetValue(null);
        var group = database.GetMethod("GetGroup").Invoke(sizes, new[]{ Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeGroupType"), "Standalone") });
        var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), Enum.ToObject(assembly.GetType("UnityEditor.GameViewSizeType"), 1), Width, Height, "Nitro 1080p");
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[]{size});
        var gameType = assembly.GetType("UnityEditor.GameView");
        var game = EditorWindow.GetWindow(gameType);
        gameType.GetProperty("selectedSizeIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .SetValue(game, (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1);
        game.Show(); game.Focus();
    }

    private static void RequireEditMode()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !string.IsNullOrEmpty(SessionState.GetString(Session + "Folder", "")))
            throw new InvalidOperationException("V45: ejecuta el comando fuera de Play Mode.");
    }

    private static string PathFor(string name) => $"Assets/Scenes/{name}.unity";

    private static string NewFolder(string kind)
    {
        string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
        string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), Args("-v6Tour") ? "Documentacion_V6/Validacion" : "Verificacion_V45", $"{stamp}-{kind}");
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static T[] InScene<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

    private static T[] Active<T>(Scene scene) where T : Behaviour => InScene<T>(scene)
        .Where(component => component.isActiveAndEnabled).ToArray();

    private static Camera[] MainCameras(Scene scene) => Active<Camera>(scene).Where(c => c.CompareTag("MainCamera")).ToArray();

    private static int Audit(string folder)
    {
        var rows = new List<string> { "escena\ttipo\testado\tdetalle\tarchivo" };
        int failures = 0;
        for (int i = 0; i < Names.Length; i++)
        {
            string name = Names[i], path = PathFor(name);
            void Check(bool ok, string detail)
            {
                if (!ok) failures++;
                rows.Add(Row(name, "ESTRUCTURA", ok ? "PASS" : "FAIL", detail));
            }

            Check(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == path), "Escena habilitada en Build Settings");
            Scene scene = default;
            try
            {
                scene = EditorSceneManager.OpenPreviewScene(path);
                if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("No se pudo abrir la escena de vista previa.");
                var cameras = MainCameras(scene);
                Check(cameras.Length == 1 && cameras[0].orthographic, $"Una MainCamera ortográfica activa: {cameras.Length}");
                var transforms = InScene<Transform>(scene);
                int missing = transforms.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                Check(missing == 0, $"Scripts ausentes: {missing}");
                if (i == 0)
                    Check(Active<LastRailMenu>(scene).Length == 1, "Un LastRailMenu activo");
                else if (name == LastRailCampaign.TrainScene)
                {
                    var trains = Active<TrainJourney>(scene);
                    var model = trains.Length == 1 ? new SerializedObject(trains[0]) : null;
                    Check(model != null && LocalRef(model, "consist", scene) && LocalArray(model, "rails", scene)
                        && LocalArray(model, "serviceCars", scene), "TrainJourney con convoy, vías y coches de servicio enlazados");
                }
                else
                    AuditStation(scene, i, cameras.Length == 1 ? cameras[0] : null, transforms, Check);
            }
            catch (Exception e) { Check(false, e.Message); }
            finally { if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene); }
        }

        string report = Path.Combine(folder, "Estructura.tsv");
        File.WriteAllLines(report, rows);
        if (failures == 0) Debug.Log($"LAST RAIL V45: estructura PASS ({Names.Length} escenas). {report}");
        else Debug.LogError($"LAST RAIL V45: {failures} fallos de estructura. {report}");
        return failures;
    }

    private static void AuditStation(Scene scene, int index, Camera camera, Transform[] transforms, Action<bool, string> check)
    {
        var players = Active<PlayerController>(scene);
        var player = players.Length == 1 ? players[0] : null;
        check(player && player.TryGetComponent<Rigidbody2D>(out _) && player.TryGetComponent<Collider2D>(out _),
            "Un jugador activo con Rigidbody2D y Collider2D");
        var follow = camera ? camera.GetComponent<CameraFollow>() : null;
        check(follow && follow.isActiveAndEnabled && player && follow.Target == player.transform
            && follow.LevelRight > follow.LevelLeft && follow.MaxX > follow.MinX, "CameraFollow del jugador y límites horizontales válidos");
        check(Active<Tilemap>(scene).Length > 0 && Active<TilemapCollider2D>(scene).Length > 0, "Terreno modular con colisión Tilemap");
        var rooms = transforms.Where(t => t.gameObject.activeInHierarchy && t.name.StartsWith("Interior ·", StringComparison.Ordinal)).ToArray();
        check(rooms.Length == 7 && rooms.All(room =>
        {
            var cache = room.Find("Auxilio de exploración [E]");
            return cache && cache.TryGetComponent<V3Mechanism>(out var mechanism) && mechanism.isActiveAndEnabled;
        }), $"Siete interiores activos con auxilio enlazado: {rooms.Length}");
        int parallax = Active<V3Parallax>(scene).Length;
        int authoredParallax = InScene<V3Parallax>(scene).Count(c => c.gameObject.activeInHierarchy);
        check(authoredParallax == 5 && parallax >= 3, $"Parallax: {authoredParallax} capas serializadas, {parallax} habilitadas");

        int supplyCount = Active<SupplyPickup>(scene).Length;
        if (index == 1)
            check(Active<LastRailPrototype>(scene).Length == 1 && Active<Canvas>(scene).Length > 0 && supplyCount >= 3,
                $"Controlador, Canvas de HUD y suministros del Mercado: {supplyCount}");
        else
        {
            var stations = Active<CampaignStation>(scene);
            var model = stations.Length == 1 ? new SerializedObject(stations[0]) : null;
            int required = model?.FindProperty("required")?.intValue ?? 0;
            check(model != null && model.FindProperty("station")?.intValue == index && LocalRef(model, "contact", scene)
                && LocalRef(model, "exit", scene) && required > 0 && supplyCount >= required,
                $"Controlador de estación {index}, contacto, salida y suministros: {supplyCount}/{required}");
        }
    }

    private static bool LocalRef(SerializedObject model, string field, Scene scene) =>
        IsLocal(model.FindProperty(field)?.objectReferenceValue, scene);

    private static bool LocalArray(SerializedObject model, string field, Scene scene)
    {
        var items = model.FindProperty(field);
        if (items == null || !items.isArray || items.arraySize == 0) return false;
        for (int i = 0; i < items.arraySize; i++)
            if (!IsLocal(items.GetArrayElementAtIndex(i).objectReferenceValue, scene)) return false;
        return true;
    }

    private static bool IsLocal(UnityEngine.Object value, Scene scene) => value is Component c && c && c.gameObject.scene == scene;

    private static void OnPlayState(PlayModeStateChange change)
    {
        string folder = SessionState.GetString(Session + "Folder", "");
        if (string.IsNullOrEmpty(folder)) return;
        if (change == PlayModeStateChange.EnteredPlayMode)
        {
            try
            {
                run = new PlayRun(folder);
                EditorApplication.update += Tick;
            }
            catch (Exception e) { Finish("FAIL", e.Message, true); }
        }
        else if (change == PlayModeStateChange.ExitingPlayMode && run != null)
            Finish("CANCELADO", "Play Mode detenido antes de completar el recorrido.", false);
        else if (change == PlayModeStateChange.EnteredEditMode)
        {
            try
            {
                if (!SessionState.GetBool(Session + "Finished", false))
                    Finish("CANCELADO", "La solicitud de Play Mode no se completó.", false);
            }
            finally { RestoreStartScene(); }
        }
    }

    private static void RestoreStartScene()
    {
        string previous = SessionState.GetString(Session + "PreviousStart", "");
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        SessionState.EraseString(Session + "PreviousStart");
        SessionState.EraseString(Session + "Folder");
        SessionState.EraseBool(Session + "Finished");
    }

    private static void Tick()
    {
        try
        {
            if (!run.Step()) Finish(run.Failed ? "FAIL" : "PASS", "Secuencia de captura completada.", true);
        }
        catch (Exception e) { Finish("FAIL", e.Message, true); }
    }

    private static string Clean(string value) => value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
    private static string Row(string scene, string type, string result, string detail, string file = "") =>
        $"{scene}\t{type}\t{result}\t{Clean(detail)}\t{file}";

    private static void Finish(string result, string detail, bool exitPlay)
    {
        EditorApplication.update -= Tick;
        var completed = run;
        run = null;
        string folder = SessionState.GetString(Session + "Folder", "");
        SessionState.SetBool(Session + "Finished", true);
        try
        {
            completed?.Dispose();
            File.AppendAllText(Path.Combine(folder, "Play.tsv"), Row(SceneManager.GetActiveScene().name, "TOTAL", result, detail) + "\n");
            string message = $"LAST RAIL V45: {result}. {detail} {folder}";
            if (result == "PASS") Debug.Log(message);
            else Debug.LogWarning(message);
        }
        catch (Exception e) { Debug.LogException(e); }
        finally
        {
            if (exitPlay && EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            if (Args("-v6Quit")) EditorApplication.delayCall += () => EditorApplication.Exit(result == "PASS" ? 0 : 1);
        }
    }

    private sealed class PlayRun : IDisposable
    {
        private readonly string folder;
        private readonly Keyboard keyboard;
        private readonly IEnumerator<int> sequence;
        private bool walk;
        private Key[] keys = Array.Empty<Key>();
        private CameraFollow positionedFollow;
        private Vector3 originalCameraPosition;
        public bool Failed { get; private set; }

        public PlayRun(string folder)
        {
            this.folder = folder;
            keyboard = InputSystem.AddDevice<Keyboard>();
            sequence = CaptureSequence().GetEnumerator();
            InputSystem.onBeforeUpdate += Feed;
            Application.logMessageReceived += OnLog;
        }

        public bool Step() => sequence.MoveNext();

        private void Feed()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, walk ? new KeyboardState(Key.D) : new KeyboardState(keys));
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (Args("-v6Tour") && stack.Contains("UnityEditor.Search.SearchInit"))
            { Note(SceneManager.GetActiveScene().name,"EDITOR","AVISO",message); return; }
            if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
                Note(SceneManager.GetActiveScene().name, "UNITY", "FAIL", $"{type}: {message}");
        }

        private void Note(string name, string type, string status, string detail, string file = "")
        {
            if (status == "FAIL") Failed = true;
            File.AppendAllText(Path.Combine(folder, "Play.tsv"), Row(name, type, status, detail, file) + "\n");
        }

        private IEnumerable<int> CaptureSequence()
        {
            foreach (string name in Names)
            {
                string path = PathFor(name);
                if (SceneManager.GetActiveScene().path != path)
                    EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                foreach (int frame in WaitFor(() => SceneManager.GetActiveScene().path == path, $"cargar {name}")) yield return frame;
                int startFrame = Time.frameCount;
                float ready = Time.unscaledTime + .6f;
                foreach (int frame in WaitFor(() => Time.frameCount >= startFrame + 3 && Time.unscaledTime >= ready
                    && Screen.width == Width && Screen.height == Height, $"estabilizar {name}; usa Game a {Width}x{Height}")) yield return frame;

                var scene = SceneManager.GetActiveScene();
                var camera = MainCameras(scene).Single();
                var player = Active<PlayerController>(scene).SingleOrDefault();
                if (name == LastRailCampaign.Scenes[0] && Args("-remControl")) RemasteredVisuals.RestoreNitroScopeForControl(scene);
                string idle = name == LastRailCampaign.MenuScene ? "portada" : name == LastRailCampaign.TrainScene ? "anden" : "inicio";
                foreach (int frame in Shot(name, "ENCUADRE_NATIVO", idle, camera, player, "Sin desplazamiento forzado")) yield return frame;
                if (name == LastRailCampaign.Scenes[0])
                {
                    string file = Path.Combine(folder, $"{name}_ENCUADRE_NATIVO_inicio.png");
                    MeasureMarketSky(file, Args("-remControl"));
                    if (Args("-remControl"))
                    {
                        var nitro = RemasteredVisuals.Nitro(scene);
                        if (!nitro) throw new InvalidOperationException("No se encontró el grupo Nitro para el control.");
                        var lights = nitro.GetComponentsInChildren<UnityEngine.Rendering.Universal.Light2D>(false);
                        var wasEnabled = lights.Select(l => l.enabled).ToArray();
                        foreach (var l in lights) l.enabled = false;
                        foreach (int frame in Shot(name, "CONTROL", "lucesNitroApagadas", camera, player, "Única variable: Light2D de Nitro")) yield return frame;
                        MeasureMarketSky(Path.Combine(folder, $"{name}_CONTROL_lucesNitroApagadas.png"), false);
                        for (int i=0;i<lights.Length;i++) lights[i].enabled = wasEnabled[i];
                        yield break;
                    }
                }
                if (name == LastRailCampaign.MenuScene || name == LastRailCampaign.TrainScene) continue;
                if (!player) throw new InvalidOperationException($"{name}: falta el jugador en Play.");

                if (Args("-v6Tour"))
                {
                    foreach(int frame in Tour(name,camera,player)) yield return frame;
                    continue;
                }

                var body = player.GetComponent<Rigidbody2D>();
                float startX = body.position.x;
                double deadline = EditorApplication.timeSinceStartup + 3;
                walk = true;
                while (player.ControlEnabled && body.position.x - startX < WalkDistance && EditorApplication.timeSinceStartup < deadline)
                    yield return 0;
                walk = false;
                float dx = body.position.x - startX;
                string movement = FormattableString.Invariant($"D desde x={startX:F2}; dx={dx:F2}; objetivo={WalkDistance:F2}");
                if (dx >= WalkDistance && player.ControlEnabled)
                {
                    foreach (int frame in Shot(name, "NAVEGACION", "avance", camera, player, movement)) yield return frame;
                }
                else Note(name, "NAVEGACION", "FAIL", movement);

                var follow = camera.GetComponent<CameraFollow>();
                if (!follow || !follow.isActiveAndEnabled) throw new InvalidOperationException($"{name}: CameraFollow no está activo en Play.");
                float half = camera.orthographicSize * camera.aspect;
                float left = Mathf.Max(follow.MinX, follow.LevelLeft + half);
                float right = Mathf.Min(follow.MaxX, follow.LevelRight - half);
                if (!(right > left)) throw new InvalidOperationException($"{name}: no hay margen de cámara dentro del nivel.");
                positionedFollow = follow;
                originalCameraPosition = camera.transform.position;
                follow.enabled = false;
                foreach (int point in CameraPoints)
                {
                    float x = Mathf.Lerp(left, right, point / 100f);
                    camera.transform.position = new Vector3(x, follow.CenterY, originalCameraPosition.z);
                    foreach (int frame in Shot(name, "CAMARA_POSICIONADA", $"p{point}", camera, player,
                        $"{point}% del recorrido útil de cámara; no acredita navegación")) yield return frame;
                }
                RestoreFollow();
            }
        }

        private IEnumerable<int> Tour(string name, Camera camera, PlayerController player)
        {
            var entrance=GameObject.Find("V6 · Entrada de sector");
            var exit=GameObject.Find("V6 · Regreso a la estación");
            var cache=GameObject.Find("V6 · Alijo de reserva");
            var door=GameObject.Find("V6 · Puerta de reserva");
            var relay=GameObject.Find("V6 · Corriente auxiliar");
            float side=Mathf.Sign(door.transform.position.x-exit.transform.position.x);
            var inventory=player.GetComponent<LastRailV6.Combat.ExpeditionInventory>();
            if (name==LastRailCampaign.Scenes[0])
            {
                int ammo=inventory.State.Count("ammo");
                foreach(int f in Push(Key.J))yield return f;
                foreach(int f in Push(Key.K))yield return f;
                foreach(int f in WaitFor(()=>inventory.State.Count("ammo")==ammo-1,"disparo y recarga"))yield return f;
                Note(name,"COMBATE","PASS","J gasta un cartucho, K repone desde reserva");
                foreach(int f in Push(Key.P))yield return f;
                foreach(int f in WaitFor(()=>Time.timeScale==0,"pausa"))yield return f;
                foreach(int f in Shot(name,"V6","pausa",camera,player,"Pulsación P"))yield return f;
                foreach(int f in Push(Key.P))yield return f;
                foreach(int f in WaitFor(()=>Time.timeScale>0,"reanudar"))yield return f;
                Note(name,"PAUSA","PASS","P detiene y reanuda el reloj");
            }
            foreach(int f in WalkTo(player,entrance.transform.position.x-.32f))yield return f;
            foreach(int f in Shot(name,"V6","entrada",camera,player,"Llegada física al acceso"))yield return f;
            foreach(int f in Push(Key.E))yield return f;
            foreach(int f in WaitFor(()=>player.transform.position.y>25f,"abrir acceso mediante E"))yield return f;
            foreach(int f in Shot(name,"V6","interior",camera,player,"Ingreso por el portal del juego, sin recolocar al actor en QA"))yield return f;

            // The Market/industrial modules have a narrow toe; backtrack slightly to stand on the lowest tread.
            float rampToe=entrance.transform.position.x+side*(-1f-2f*(Mathf.Round(door.transform.position.y)-32f));
            if (side*(player.transform.position.x-rampToe) > .04f)
                foreach(int f in WalkTo(player,rampToe-side*.23f))yield return f;
            if(relay)
            {
                foreach(int f in WalkTo(player,relay.transform.position.x-side*.47f))yield return f;
                foreach(int f in Push(Key.E))yield return f;
                foreach(int f in WaitFor(()=>!door.GetComponent<Collider2D>().enabled,"restablecer corriente"))yield return f;
            }
            else
            {
                foreach(int f in WalkTo(player,door.transform.position.x-side*.60f))yield return f;
                foreach(int f in Push(Key.E))yield return f;
                foreach(int f in WaitFor(()=>!door.GetComponent<Collider2D>().enabled,"abrir la puerta de reserva"))yield return f;
            }
            if(player.transform.position.y<door.transform.position.y-.23f)throw new InvalidOperationException("No se alcanzó la segunda planta del sector.");
            foreach(int f in WalkTo(player,cache.transform.position.x))yield return f;
            var cacheImage=cache.GetComponent<SpriteRenderer>(); var closed=cacheImage.sprite;
            foreach(int f in Push(Key.E))yield return f;
            foreach(int f in WaitFor(()=>cacheImage.sprite!=closed,"recoger el alijo reservado"))yield return f;
            foreach(int f in Shot(name,"V6","reserva",camera,player,"Altillo y alijo registrado"))yield return f;
            foreach(int f in WalkTo(player,exit.transform.position.x+side*.28f))yield return f;
            foreach(int f in WaitFor(()=>player.IsGrounded && player.transform.position.y<32.2f,"bajar al umbral"))yield return f;
            foreach(int f in Push(Key.E))yield return f;
            foreach(int f in WaitFor(()=>player.transform.position.y<0f && camera.GetComponent<CameraFollow>().enabled,"retorno a la estación"))yield return f;
            Note(name,"SECTOR","PASS","Entrada, escalera, puerta, alijo y regreso con teclado");
        }

        private IEnumerable<int> Push(Key key)
        {
            int until=Time.frameCount+3;
            keys=new[]{key}; while(Time.frameCount<until)yield return 0;
            keys=Array.Empty<Key>();until=Time.frameCount+3;while(Time.frameCount<until)yield return 0;
        }

        private IEnumerable<int> WalkTo(PlayerController player,float target)
        {
            bool east=player.transform.position.x<target;
            keys=new[]{east?Key.D:Key.A};
            foreach(int f in WaitFor(()=>east?player.transform.position.x>=target:player.transform.position.x<=target,$"caminar a {target:F2} desde {player.transform.position:F2}"))yield return f;
            keys=Array.Empty<Key>();yield return 0;yield return 0;
        }

        private void MeasureMarketSky(string path, bool expectedBlack)
        {
            var image = new Texture2D(2, 2);
            try
            {
                if (!image.LoadImage(File.ReadAllBytes(path))) throw new InvalidOperationException("PNG de control inválido");
                var pixels = image.GetPixels32();
                int nearBlack = 0, count = 0;
                // Sample only unobstructed sky below the HUD at native spawn, relative to the image dimensions.
                for (int y = (int)(image.height * .68f); y < image.height * .77f; y += 2)
                    for (int x = (int)(image.width * .33f); x < image.width * .67f; x += 2)
                    {
                        var c = pixels[y * image.width + x];
                        if (Math.Max(c.r, Math.Max(c.g, c.b)) < 12) nearBlack++;
                        count++;
                    }
                float ratio = (float) nearBlack / count;
                bool passed = expectedBlack ? ratio > .90f : ratio < .10f;
                Note("EstacionDelMercado", "ROI_CIELO", passed ? "PASS" : "FAIL", FormattableString.Invariant($"Casi negro={ratio:P2}; esperado negro={expectedBlack}"), Path.GetFileName(path));
            }
            finally { UnityEngine.Object.Destroy(image); }
        }

        private IEnumerable<int> Shot(string name, string type, string point, Camera camera, PlayerController player, string detail)
        {
            int readyFrame = Time.frameCount + 2; // Allow CameraFollow, parallax and UI to see the new pose.
            foreach (int frame in WaitFor(() => Time.frameCount >= readyFrame, $"preparar {name}/{point}")) yield return frame;
            if (SceneManager.GetActiveScene().path != PathFor(name) || !camera || Screen.width != Width || Screen.height != Height)
                throw new InvalidOperationException($"{name}/{point}: se perdió la escena, cámara o resolución de Game.");

            var pos = camera.transform.position;
            detail += FormattableString.Invariant($"; cámara=({pos.x:F2},{pos.y:F2}); tamaño ortográfico={camera.orthographicSize:F2}");
            if (player) detail += FormattableString.Invariant($"; jugador=({player.transform.position.x:F2},{player.transform.position.y:F2})");
            string file = $"{name}_{type}_{point}.png";
            string path = Path.Combine(folder, file);
            ScreenCapture.CaptureScreenshot(path);
            foreach (int frame in WaitFor(() => CompletePng(path), $"escribir {file}; mantén visible la pestaña Game")) yield return frame;
            Note(name, type, "PASS", detail + $"; {Width}x{Height}", file);
        }

        private static bool CompletePng(string path)
        {
            if (!File.Exists(path)) return false;
            try
            {
                using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new BinaryReader(stream);
                if (stream.Length < 45) return false;
                stream.Seek(-8, SeekOrigin.End);
                if (reader.ReadUInt64() != 0x826042AE444E4549UL) return false; // IEND and its CRC.
                stream.Position = 16; // IHDR width and height, big endian.
                int ReadDimension() => (reader.ReadByte() << 24) | (reader.ReadByte() << 16) | (reader.ReadByte() << 8) | reader.ReadByte();
                int width = ReadDimension(), height = ReadDimension();
                if (width != Width || height != Height)
                    throw new InvalidOperationException($"{Path.GetFileName(path)} salió a {width}x{height}; se esperaba {Width}x{Height}.");
                return true;
            }
            catch (IOException) { return false; } // Unity may still have the output file open.
        }

        private static IEnumerable<int> WaitFor(Func<bool> condition, string context)
        {
            double deadline = EditorApplication.timeSinceStartup + 15;
            while (!condition())
            {
                if (EditorApplication.timeSinceStartup >= deadline) throw new TimeoutException($"V45: tiempo de espera agotado al {context}.");
                yield return 0;
            }
        }

        private void RestoreFollow()
        {
            if (positionedFollow)
            {
                positionedFollow.transform.position = originalCameraPosition;
                positionedFollow.enabled = true;
            }
            positionedFollow = null;
        }

        public void Dispose()
        {
            Application.logMessageReceived -= OnLog;
            InputSystem.onBeforeUpdate -= Feed;
            InputSystem.RemoveDevice(keyboard);
            RestoreFollow();
            sequence.Dispose();
        }
    }

}
