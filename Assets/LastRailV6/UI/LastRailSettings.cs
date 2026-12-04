using System.Collections.Generic;
using UnityEngine;

internal static class LastRailSettings
{
    private const string Prefix = "LAST_RAIL_REMASTERED_SETTINGS_V1_";
    private const string VolumeKey = Prefix + "VOLUME";
    private const string WidthKey = Prefix + "WIDTH";
    private const string HeightKey = Prefix + "HEIGHT";
    private const string FullscreenKey = Prefix + "FULLSCREEN";

    // Game View controls its own size; only a desktop player owns its window.
    internal static bool CanSetVideo => !Application.isEditor && !Application.isBatchMode &&
        (Application.platform == RuntimePlatform.WindowsPlayer ||
         Application.platform == RuntimePlatform.OSXPlayer ||
         Application.platform == RuntimePlatform.LinuxPlayer);

    internal static float Volume => NormalizeVolume(PlayerPrefs.GetFloat(VolumeKey, 1f));

    internal static bool Fullscreen => CanSetVideo && PlayerPrefs.HasKey(FullscreenKey)
        ? PlayerPrefs.GetInt(FullscreenKey) == 1
        : Screen.fullScreen;

    private static Vector2Int CurrentSize => new(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));

    internal static List<Vector2Int> AvailableSizes()
    {
        var current = CurrentSize;
        var sizes = new HashSet<Vector2Int> { current };
        if (CanSetVideo)
        {
            foreach (var mode in Screen.resolutions)
                if (mode.width > 0 && mode.height > 0) sizes.Add(new Vector2Int(mode.width, mode.height));
        }

        var sorted = new List<Vector2Int>(sizes);
        sorted.Sort((a, b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
        return sorted;
    }

    internal static Vector2Int PreferredSize(List<Vector2Int> available)
    {
        var current = CurrentSize;
        if (!CanSetVideo) return current;
        var saved = new Vector2Int(PlayerPrefs.GetInt(WidthKey), PlayerPrefs.GetInt(HeightKey));
        return available.Contains(saved) ? saved : current;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyStored()
    {
        if (Application.isBatchMode) return;
        AudioListener.volume = Volume;
        if (CanSetVideo && PlayerPrefs.HasKey(FullscreenKey))
            ApplyVideo(PreferredSize(AvailableSizes()), Fullscreen);
    }

    internal static void Save(float volume, Vector2Int size, bool fullscreen)
    {
        volume = NormalizeVolume(volume);
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat(VolumeKey, volume);
        if (CanSetVideo)
        {
            PlayerPrefs.SetInt(WidthKey, size.x);
            PlayerPrefs.SetInt(HeightKey, size.y);
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            ApplyVideo(size, fullscreen);
        }
        PlayerPrefs.Save();
    }

    private static float NormalizeVolume(float volume) => float.IsNaN(volume) ? 1f : Mathf.Clamp01(volume);

    private static void ApplyVideo(Vector2Int size, bool fullscreen)
    {
        var mode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        if (size != CurrentSize || Screen.fullScreenMode != mode)
            Screen.SetResolution(size.x, size.y, mode);
    }
}
