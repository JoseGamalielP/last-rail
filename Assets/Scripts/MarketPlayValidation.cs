#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Editor-only integration run. Uses actual keyboard events and the live 2D physics world.
public sealed class MarketPlayValidation : MonoBehaviour
{
    private Keyboard keyboard;
    private PlayerController player;
    private LastRailPrototype game;
    private EnemyController enemy;
    private readonly List<string> results = new();
    private readonly List<string> errors = new();
    private void OnEnable() { Application.logMessageReceived += Log; }
    private void OnDisable()
    {
        Application.logMessageReceived -= Log;
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
    }
    private void Log(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message + "\n" + stack);
    }
    private void Check(bool condition, string name) { results.Add((condition ? "PASS " : "FAIL ") + name); }
    private T Field<T>(string name) => (T)typeof(LastRailPrototype).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(game);
    private IEnumerator Keys(float seconds, params Key[] keys)
    {
        float end = Time.time + seconds;
        do { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); yield return null; } while (Time.time < end);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }
    private void Place(float x, float y = -4.34f)
    {
        var body = player.GetComponent<Rigidbody2D>();
        body.position = new Vector2(x, y); body.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
    }
    private IEnumerator Start()
    {
        keyboard = InputSystem.AddDevice<Keyboard>();
        player = FindFirstObjectByType<PlayerController>();
        game = FindFirstObjectByType<LastRailPrototype>();
        enemy = FindFirstObjectByType<EnemyController>();
        results.Add("RUN " + System.DateTime.Now.ToString("O") + " Unity " + Application.unityVersion);
        yield return Keys(1);
        Check(player.IsGrounded, "Marco apoyado sobre la banqueta");
        Check(Mathf.Abs(player.GetComponent<SpriteRenderer>().bounds.min.y + 4.35f) < 0.08f, "Pies de Marco alineados con suelo");
        Check(Mathf.Abs(enemy.GetComponent<Collider2D>().bounds.min.y + 4.35f) < 0.08f, "Infectado apoyado físicamente en suelo");
        var background = Camera.main.GetComponent<CameraFollow>().FarBackground;
        Vector3 backgroundPosition = Camera.main.WorldToViewportPoint(background.bounds.center);
        var facade = GameObject.Find("Fachada - pharmacy");
        Vector3 facadePosition = facade.transform.position;
        Vector3 scale = player.transform.localScale;
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("Validation/EstacionDelMercado-Game.png"));
        yield return Keys(0.3f);
        float start = player.transform.position.x;
        yield return Keys(0.35f, Key.D);
        Check(player.transform.position.x > start + 0.7f, "D movimiento hacia la derecha");
        Check(player.GetComponent<SpriteRenderer>().flipX, "Pose original izquierda: D invierte hacia derecha");
        Check(player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Walk"), "Animator Walk");
        yield return Keys(0.35f, Key.LeftArrow);
        Check(player.transform.position.x < start + 0.3f, "Flecha izquierda movimiento");
        Check(!player.GetComponent<SpriteRenderer>().flipX, "Flecha izquierda orienta sprite hacia izquierda");
        yield return Keys(0.2f, Key.A);
        Check(player.transform.position.x < start - 0.4f, "A mantiene control de movimiento");
        yield return Keys(0.2f, Key.RightArrow);
        Check(player.transform.position.x > start - 0.4f, "Flecha derecha mantiene control de movimiento");
        foreach (var key in new[] { Key.Space, Key.W, Key.UpArrow })
        {
            yield return Keys(0.7f);
            yield return Keys(0.14f, key);
            Check(player.transform.position.y > -3.8f, key + " salto");
            Check(player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Jump"), key + " Animator Jump");
        }
        float velocity = player.GetComponent<Rigidbody2D>().linearVelocity.y;
        yield return Keys(0.02f);
        yield return Keys(0.05f, Key.Space);
        Check(player.GetComponent<Rigidbody2D>().linearVelocity.y < velocity, "Pulsar salto en el aire no agrega impulso");
        yield return Keys(0.8f);
        Check(player.transform.localScale == scale, "Animaciones conservan escala");
        Check(player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Idle"), "Animator vuelve a Idle al aterrizar");
        Place(-7.1f);
        yield return Keys(0.2f);
        Check(Field<TMPro.TMP_Text>("promptText").gameObject.activeInHierarchy && !Field<TMPro.TMP_Text>("promptText").isTextOverflowing, "Indicador E visible y legible junto a Elena");
        yield return Keys(0.1f, Key.E);
        Check(Field<int>("missionStage") == 1, "E inicia misión con Elena");
        foreach (var supply in FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None).Where(s => s.Kind != SupplyKind.Parts))
        {
            Place(supply.transform.position.x);
            yield return Keys(0.15f);
            yield return Keys(0.1f, Key.E);
            Check(supply.Collected && !supply.gameObject.activeSelf, "Recoger " + supply.name);
            int count = Field<int>("collectedSupplies");
            yield return Keys(0.1f, Key.E);
            Check(Field<int>("collectedSupplies") == count, "No recoger dos veces " + supply.name);
        }
        Check(Field<int>("missionStage") == 2, "Tres suministros activan regreso");
        Place(-7.1f);
        yield return Keys(0.2f);
        yield return Keys(0.1f, Key.E);
        Check(Field<int>("missionStage") == 3, "Entrega a Elena completa la misión");
        float completedFuel = Field<float>("fuel");
        yield return Keys(0.1f);
        yield return Keys(0.1f, Key.E);
        Check(Field<int>("missionStage") == 3 && Field<float>("fuel") == completedFuel, "Entrega repetida no duplica recompensa");
        var parts = FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None).FirstOrDefault(s => s.Kind == SupplyKind.Parts);
        if (parts != null)
        {
        Place(parts.transform.position.x);
        yield return Keys(0.15f);
        yield return Keys(0.1f, Key.E);
        Check(parts.Collected && game.MechanicalParts == 1 && Field<int>("missionStage") == 3, "Piezas extra no reabren misión completada");
        foreach (var kind in new[] { MarketInteraction.Door, MarketInteraction.Generator, MarketInteraction.Radio, MarketInteraction.Map, MarketInteraction.Workbench, MarketInteraction.Door })
        {
            var item = FindObjectsByType<MarketInteractive>(FindObjectsSortMode.None).First(i => i.Kind == kind);
            Place(item.transform.position.x - (kind == MarketInteraction.Door ? 0.6f : 0));
            yield return Keys(0.2f);
            yield return Keys(0.1f, Key.E);
            string dialogue = Field<TMPro.TMP_Text>("dialogueText").text;
            string expected = kind switch {
                MarketInteraction.Generator => "Generador encendido",
                MarketInteraction.Radio => "Radio: Tren Fénix",
                MarketInteraction.Map => "Ruta: Mercado",
                MarketInteraction.Workbench => "Reparación completada",
                _ => item.Activated ? "Puerta abierta" : "Puerta bloqueada"
            };
            Check(dialogue.Contains(expected), "Interacción " + kind);
        }
        Check(game.MechanicalParts == 0, "Banco consume piezas");
        var door = FindObjectsByType<MarketInteractive>(FindObjectsSortMode.None).First(i => i.Kind == MarketInteraction.Door);
        Check(door.Activated && !door.GetComponent<Collider2D>().enabled, "Generador habilita apertura de puerta");
        }
        else results.Add("NOT PRESENT Piezas, generador, radio, mapa, banco y puerta: prefabs históricos fuera de la escena actual; no se califican como probados.");
        Place(10.8f);
        yield return Keys(1);
        float halfWidth = Camera.main.orthographicSize * Camera.main.aspect;
        Check(Camera.main.transform.position.x > 2 && Camera.main.transform.position.x + halfWidth <= 13.01f, "Cámara sigue y respeta borde derecho visible");
        Check(Vector3.Distance(backgroundPosition, Camera.main.WorldToViewportPoint(background.bounds.center)) < 0.001f, "Fondo estático respecto a cámara");
        Check(facade.transform.position == facadePosition, "Fachadas permanecen en coordenadas del mundo");
        Place(-10.8f);
        yield return Keys(1.5f);
        Check(Camera.main.transform.position.x < -2 && Camera.main.transform.position.x - halfWidth >= -13.01f, "Cámara respeta borde izquierdo visible");
        Place(0.3f);
        yield return Keys(0.15f);
        yield return Keys(0.6f, Key.D);
        var barricade = GameObject.Find("Barricada oxidada").GetComponent<Collider2D>();
        Check(player.GetComponent<Collider2D>().bounds.max.x <= barricade.bounds.min.x + 0.03f, "Barricada bloquea caminar");
        results.Add($"INFO antes de salto barricada: {player.transform.position}, grounded={player.IsGrounded}, velocity={player.GetComponent<Rigidbody2D>().linearVelocity}");
        yield return Keys(0.65f, Key.D, Key.Space);
        Check(player.transform.position.x > 2.5f, $"Salto supera barricada (posición {player.transform.position}, grounded={player.IsGrounded})");
        Place(-0.2f);
        enemy.GetComponent<Rigidbody2D>().position = new Vector2(4, -4.35f);
        yield return Keys(2);
        float stopped = enemy.transform.position.x;
        yield return Keys(0.7f);
        Check(enemy.GetComponent<Collider2D>().bounds.min.x > barricade.bounds.max.x && Mathf.Abs(enemy.transform.position.x - stopped) < 0.1f, "Infectado persigue y se detiene ante barricada");
        // Keep this fixture outside attack range while checking the walking animation.
        Place(6.5f);
        enemy.GetComponent<Rigidbody2D>().position = new Vector2(4.5f, -4.35f);
        float before = enemy.transform.position.x;
        yield return Keys(0.3f);
        Check(enemy.transform.position.x > before, "Infectado sigue a Marco");
        Check(enemy.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Walk"), "Infectado Animator Walk");
        Place(enemy.transform.position.x + 0.9f);
        float health = Field<float>("health");
        yield return Keys(1.6f);
        Check(Field<float>("health") < health, "Ataque del infectado causa daño");
        Place(3.5f);
        enemy.GetComponent<Rigidbody2D>().position = new Vector2(4.7f, -4.35f);
        yield return Keys(0.2f);
        yield return Keys(0.65f, Key.Space, Key.D);
        Check(player.transform.position.x > enemy.transform.position.x + 0.4f, "Marco salta por encima del infectado");
        Place(enemy.transform.position.x + 0.85f);
        yield return Keys(0.2f);
        for (int i = 0; i < 3; i++) { yield return Keys(0.1f, Key.F); yield return Keys(0.4f); }
        Check(enemy.IsDefeated && enemy.gameObject.activeSelf && !enemy.GetComponent<Collider2D>().enabled, "F derrota infectado y conserva animación visible");
        Check(enemy.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Defeated"), "Infectado Animator Defeated");
        Check(enemy.GetComponent<SpriteRenderer>().bounds.size.y < 0.7f, "Pose de derrota conserva tamaño de pixel, sin agrandar cadáver");
        Place(6.7f);
        yield return Keys(0.2f);
        yield return Keys(0.5f, Key.D);
        var rubble = GameObject.Find("Montón de escombros").GetComponent<Collider2D>();
        Check(player.GetComponent<Collider2D>().bounds.max.x <= rubble.bounds.min.x + 0.03f, "Escombros bloquean caminar");
        yield return Keys(0.65f, Key.D, Key.Space);
        Check(player.GetComponent<Collider2D>().bounds.min.x > rubble.bounds.max.x, "Marco supera escombros saltando");
        Place(11.1f);
        yield return Keys(0.5f, Key.D);
        Check(player.GetComponent<Collider2D>().bounds.max.x <= 11.62f, "Límite físico derecho");
        Place(-11.1f);
        yield return Keys(0.5f, Key.A);
        Check(player.GetComponent<Collider2D>().bounds.min.x >= -11.62f, "Límite físico izquierdo");
        Place(10.35f);
        health = Field<float>("health");
        yield return Keys(1.8f);
        Check(Field<float>("health") < health, "Esporas dañan por contacto");
        foreach (var text in FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsSortMode.None))
            Check(!text.isTextOverflowing, "HUD texto sin recorte: " + text.name);
        Check(errors.Count == 0, "Sin errores de consola durante Play");
        File.WriteAllLines("Validation/PlayMode.txt", results.Concat(errors));
        Debug.Log("LAST RAIL VALIDATION\n" + string.Join("\n", results));
        UnityEditor.EditorApplication.isPlaying = false;
    }
}
#endif
