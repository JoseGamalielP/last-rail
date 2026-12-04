using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
internal sealed class LastRailPause : MonoBehaviour
{
    private readonly LastRailSettingsPanel settings = new();
    private readonly HashSet<Keyboard> suspendedKeyboards = new();
    private readonly HashSet<Keyboard> pauseKeysDown = new();
    private GUI.WindowFunction drawWindow;
    private bool canPause, paused, resumeRequested;
    private float previousTimeScale;
    private bool previousAudioPause;
    private int focus;
    private readonly HashSet<Key> uiHeld=new();
    private static readonly Key[] MenuKeys={Key.Tab,Key.DownArrow,Key.UpArrow,Key.LeftArrow,Key.RightArrow,Key.Enter,Key.Space,Key.Escape};
    private readonly Queue<Key> pending=new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (Application.isBatchMode) return;
        var host = new GameObject("Last Rail · Pausa");
        DontDestroyOnLoad(host);
        host.AddComponent<LastRailPause>();
    }

    private void OnEnable()
    {
        drawWindow = DrawWindow;
        UpdateScene(SceneManager.GetActiveScene());
        SceneManager.activeSceneChanged += OnSceneChanged;
        InputSystem.onEvent += OnInputEvent;
        InputSystem.onDeviceChange += OnDeviceChange;
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnSceneChanged;
        InputSystem.onEvent -= OnInputEvent;
        InputSystem.onDeviceChange -= OnDeviceChange;
        Resume();
        pauseKeysDown.Clear();
    }

    private void OnSceneChanged(Scene previous, Scene next)
    {
        Resume();
        UpdateScene(next);
    }

    private void UpdateScene(Scene scene)
    {
        canPause = scene.name == LastRailCampaign.TrainScene || Array.IndexOf(LastRailCampaign.Scenes, scene.name) >= 0;
        resumeRequested = false;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused) return;
        pauseKeysDown.Clear();
        resumeRequested = false;
    }

    private void OnInputEvent(InputEventPtr input, InputDevice device)
    {
        // Backend events still arrive while keyboard state is muted for gameplay.
        if (InputState.currentUpdateType == InputUpdateType.Editor || device is not Keyboard keyboard ||
            (!input.IsA<StateEvent>() && !input.IsA<DeltaStateEvent>())) return;

        if (keyboard.pKey.ReadValueFromEvent(input, out float value))
        {
            if (value < 0.5f) pauseKeysDown.Remove(keyboard);
            else if (pauseKeysDown.Add(keyboard) && canPause)
            {
                // Keep the rest of the input batch muted before resuming.
                if (paused) resumeRequested = true;
                else if (keyboard.enabled) Pause();
            }
        }

        // Frontend-only suppression can still process raw state updates in
        // this Input System version. Direct Keyboard.current reads need neutral state.
        if (paused)
        {
            foreach(var k in MenuKeys)if(keyboard[k].ReadValueFromEvent(input,out float v)){if(v<.5f)uiHeld.Remove(k);else if(uiHeld.Add(k))pending.Enqueue(k);}
            foreach (var key in keyboard.allKeys) key.WriteValueIntoEvent(0f, input);
        }
    }

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (device is not Keyboard keyboard) return;
        if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected)
        {
            pauseKeysDown.Remove(keyboard);
            suspendedKeyboards.Remove(keyboard);
        }
        if (paused && (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected ||
            change == InputDeviceChange.Enabled)) Suspend(keyboard);
    }

    private void Update()
    {
        if (resumeRequested) Resume();
        while(paused&&pending.Count>0){var k=pending.Dequeue();bool next=k==Key.Tab||k==Key.DownArrow, back=k==Key.UpArrow, submit=k==Key.Enter||k==Key.Space;
            if(settings.IsOpen){if(next||back)settings.Navigate(back?-1:1);else if(submit)settings.Submit();else if(k==Key.Escape)settings.Close();else if(k==Key.LeftArrow||k==Key.RightArrow)settings.Adjust(k==Key.LeftArrow?-.05f:.05f);}
            else if(next||back)focus=1-focus;else if(submit){if(focus==0)Resume();else settings.Open();}}
    }

    private void Pause()
    {
        paused = true;
        focus=0;
        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        // Update still runs at timeScale 0. Mute the keyboards so the scene's
        // existing direct keyboard reads cannot interact, use services or leave.
        foreach (var device in InputSystem.devices)
            if (device is Keyboard keyboard) Suspend(keyboard);
    }

    private void Suspend(Keyboard keyboard)
    {
        if (!keyboard.enabled) return;
        suspendedKeyboards.Add(keyboard);
        InputSystem.DisableDevice(keyboard, keepSendingEvents: true);
    }

    private void Resume()
    {
        resumeRequested = false;
        if (!paused) return;
        paused = false;
        uiHeld.Clear();pending.Clear();
        settings.Close();
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
        foreach (var keyboard in suspendedKeyboards)
            if (keyboard.added) InputSystem.EnableDevice(keyboard);
        suspendedKeyboards.Clear();
    }

    private void OnGUI()
    {
        if (!canPause) return;
        int previousDepth = GUI.depth;
        GUI.depth = -100;
        try
        {
            if (!paused)
            {
                var old = LastRailUI.Begin();
                try
                {
                    if (LastRailUI.CompactButton(new Rect(1120, 116, 136, 34), "Pausa [P]")) Pause();
                }
                finally { LastRailUI.End(old); }
                return;
            }

            Color oldColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = oldColor;

            GUI.ModalWindow(GetInstanceID(), new Rect(0,0,Screen.width,Screen.height), drawWindow, GUIContent.none, GUIStyle.none);
        }
        finally { GUI.depth = previousDepth; }
    }

    private void DrawWindow(int id)
    {
        var old = LastRailUI.Begin();
        GUI.BeginGroup(new Rect((1280f-LastRailSettingsPanel.Width)/2f,(720f-LastRailSettingsPanel.Height)/2f,LastRailSettingsPanel.Width,LastRailSettingsPanel.Height));
        try
        {
            if (settings.IsOpen)
            {
                settings.Draw(0, 0);
                return;
            }

            LastRailUI.Panel(new Rect(0, 0, LastRailSettingsPanel.Width, LastRailSettingsPanel.Height));
            LastRailUI.Title(new Rect(28, 24, 504, 48), "PAUSA");
            LastRailUI.Text(new Rect(28, 90, 504, 52), "La partida está en pausa. Pulsa P para reanudar.");
            if (LastRailUI.Plate(new Rect(28, 164, 504, 54), "Reanudar [P]",true,true,focus==0)) Resume();
            if (LastRailUI.Plate(new Rect(28, 238, 504, 54), "Ajustes",true,false,focus==1)) settings.Open();
        }
        finally { GUI.EndGroup(); LastRailUI.End(old); }
    }
}
