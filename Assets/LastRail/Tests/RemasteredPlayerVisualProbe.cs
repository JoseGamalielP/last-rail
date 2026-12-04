using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Opt-in smoke test for a standalone player. Normal starts never create this object.
public sealed class RemasteredPlayerVisualProbe : MonoBehaviour
{
    private string folder;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (Application.isEditor) return;
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-remasteredVisualQA");
        if (i < 0 || i + 1 >= args.Length) return;
        var host = new GameObject(nameof(RemasteredPlayerVisualProbe));
        DontDestroyOnLoad(host);
        host.AddComponent<RemasteredPlayerVisualProbe>().folder = Path.GetFullPath(args[i + 1]);
    }

    private IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        if (SceneManager.GetActiveScene().name != LastRailCampaign.MenuScene)
        {
            Debug.LogError("Remastered QA: la build no arrancó en el menú.");
            Application.Quit(3);
            yield break;
        }
        yield return new WaitForSecondsRealtime(1f);
        yield return new WaitForEndOfFrame();
        WriteFrame("Menu", false);
        yield return SceneManager.LoadSceneAsync(LastRailCampaign.Scenes[0]);
        yield return new WaitForSecondsRealtime(1f);
        yield return new WaitForEndOfFrame();
        bool passed = WriteFrame("Mercado", true);
        Application.Quit(passed ? 0 : 4);
    }

    private bool WriteFrame(string name, bool sampleSky)
    {
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            var size = $"{frame.width}x{frame.height}";
            File.WriteAllBytes(Path.Combine(folder, $"{name}_{size}.png"), frame.EncodeToPNG());
            if (!sampleSky) return true;
            var pixels = frame.GetPixels32();
            int total = 0, black = 0;
            for (int y = (int)(frame.height * .68f); y < frame.height * .77f; y += 2)
                for (int x = (int)(frame.width * .33f); x < frame.width * .67f; x += 2)
                {
                    var c = pixels[y * frame.width + x];
                    if (Math.Max(c.r, Math.Max(c.g, c.b)) < 12) black++;
                    total++;
                }
            bool pass = total > 0 && black < total * .10f;
            File.WriteAllText(Path.Combine(folder, "Resultado.txt"), $"{size} | ROI cielo casi negro {black}/{total} | {(pass ? "PASS" : "FAIL")}\n");
            return pass;
        }
        finally { Destroy(frame); }
    }
}
