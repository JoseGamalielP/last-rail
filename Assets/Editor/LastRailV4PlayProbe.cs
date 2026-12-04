#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Graphical Play Mode smoke test; uses normal physics and keyboard input, never teleports the player.</summary>
public static class LastRailV4PlayProbe
{
    private static Keyboard keyboard;
    private static PlayerController player;
    private static LastRailPrototype level;
    private static readonly List<string> results = new();
    private static readonly List<string> errors = new();
    private static double started;
    private static Vector3 startPosition;
    private static bool startedPlay;
    private static bool initialChecked, movementChecked, movementCaptured, jumpChecked, groundedChecked, doorChecked;

    [MenuItem("LAST RAIL/V4/Play smoke test + captures")]
    public static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory("Documentacion_V4/Capturas_Despues");
        EditorSceneManager.OpenScene("Assets/Scenes/EstacionDelMercado.unity", OpenSceneMode.Single);
        SetGameResolution(1920, 1080);
        results.Clear(); errors.Clear(); startedPlay = false;
        initialChecked = movementChecked = movementCaptured = jumpChecked = groundedChecked = doorChecked = false;
        Application.logMessageReceived += CaptureErrors;
        EditorApplication.playModeStateChanged += OnPlayState;
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayState(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            EditorApplication.playModeStateChanged -= OnPlayState;
            keyboard = InputSystem.AddDevice<Keyboard>();
            player = Object.FindFirstObjectByType<PlayerController>();
            level = Object.FindFirstObjectByType<LastRailPrototype>();
            started = EditorApplication.timeSinceStartup;
            startedPlay = true;
            EditorApplication.update += Tick;
        }
    }

    private static void SetGameResolution(int width, int height)
    {
        var assembly = typeof(Editor).Assembly;
        var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        if (sizesType == null) return;
        var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes = singleton.GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { System.Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeGroupType"), "Standalone") });
        var sizeType = assembly.GetType("UnityEditor.GameViewSize");
        var modeType = assembly.GetType("UnityEditor.GameViewSizeType");
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { System.Activator.CreateInstance(sizeType, new object[] { System.Enum.ToObject(modeType, 1), width, height, "LAST RAIL V4 capture" }) });
        int count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
        var viewType = assembly.GetType("UnityEditor.GameView");
        var view = EditorWindow.GetWindow(viewType);
        viewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(view, count - 1);
        view.Show(); view.Focus();
    }

    private static void CaptureErrors(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(type + ": " + message);
    }

    private static void Check(bool condition, string description) => results.Add((condition ? "PASS " : "FAIL ") + description);

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || !startedPlay) return;
        double elapsed = EditorApplication.timeSinceStartup - started;
        if (elapsed < 1.2) return;
        if (!initialChecked && elapsed >= 1.2)
        {
            initialChecked = true;
            Check(player != null && level != null, "Mercado inicia con jugador y controlador de misión");
            Check(Object.FindObjectsByType<SupplyPickup>(FindObjectsSortMode.None).Length >= 3, "Escena conserva tres o más suministros de misión");
            Check(Object.FindObjectsByType<V3Mechanism>(FindObjectsSortMode.None).Length >= 21 && GameObject.Find("Aviso del mercado") != null, "Mecanismos V3, dos alijos y aviso V4 cargados en Play");
            if (player == null || level == null) { Finish(); return; }
            startPosition = player.transform.position;
            ScreenCapture.CaptureScreenshot(Path.GetFullPath("Documentacion_V4/Capturas_Despues/Mercado_Play_inicio.png"));
        }

        if (elapsed < 2.0) InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
        else
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            if (!movementChecked && elapsed >= 2.0)
            {
                Check(player.transform.position.x > startPosition.x + .5f, "Movimiento a la derecha usa entrada normal y física 2D");
                movementChecked = true;
            }
            if (!movementCaptured && elapsed > 2.1)
            {
                ScreenCapture.CaptureScreenshot(Path.GetFullPath("Documentacion_V4/Capturas_Despues/Mercado_Play_movimiento.png"));
                movementCaptured = true;
            }
        }

        if (elapsed >= 2.3 && elapsed < 2.42) InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
        else if (!jumpChecked && elapsed >= 2.42)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Check(player.GetComponent<Rigidbody2D>() != null && player.GetComponent<Rigidbody2D>().linearVelocity.y > 0f, "Salto responde a Espacio");
            jumpChecked = true;
        }
        if (!doorChecked && elapsed >= 2.55)
        {
            var gate = GameObject.Find("Compuerta de acceso opcional");
            var mechanism = gate != null ? gate.GetComponent<V3Mechanism>() : null;
            var collider = gate != null ? gate.GetComponent<Collider2D>() : null;
            Check(mechanism != null && collider != null && collider.enabled, "Compuerta opcional usa el mecanismo reversible de puerta");
            if (mechanism != null && collider != null)
            {
                mechanism.SendMessage("OpenGate", SendMessageOptions.DontRequireReceiver);
                Check(!collider.enabled, "El interruptor enlazado abre la puerta y libera el collider");
            }
            doorChecked = true;
        }
        if (!groundedChecked && elapsed >= 3.35)
        {
            Check(player.IsGrounded, "Personaje vuelve a apoyar tras el salto");
            Check(errors.Count == 0, "Sin errores o excepciones de Unity durante el smoke test");
            groundedChecked = true;
            Finish();
        }
    }

    private static void Finish()
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= CaptureErrors;
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        Directory.CreateDirectory("Documentacion_V4");
        File.WriteAllLines("Documentacion_V4/PlaySmoke_V4.txt", results.Concat(errors));
        Debug.Log("LAST RAIL V4 Play smoke\n" + string.Join("\n", results));
        startedPlay = false;
        EditorApplication.isPlaying = false;
    }
}
#endif
