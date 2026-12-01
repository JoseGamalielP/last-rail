using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class MarketLevelPolish
{
    static MarketLevelPolish() { EditorApplication.update += Poll; }
    private static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        bool validate = File.Exists("Tools/market-friction.request");
        if (!File.Exists("Tools/market-polish.request") && !validate) return;
        File.Delete("Tools/market-polish.request");
        File.Delete("Tools/market-friction.request");
        var scene = MarketSceneSafety.OpenPreservingChanges();
        const string materialPath = "Assets/Level1/MarcoMovement.physicsMaterial2D";
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(materialPath);
        if (material == null)
        {
            material = new PhysicsMaterial2D("MarcoMovement") { friction = 0, bounciness = 0 };
            AssetDatabase.CreateAsset(material, materialPath);
        }
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        player.GetComponent<Collider2D>().sharedMaterial = material;
        if (PrefabUtility.IsPartOfPrefabInstance(player)) PrefabUtility.ApplyPrefabInstance(player.gameObject, InteractionMode.AutomatedAction);
        var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        foreach (var image in canvas.GetComponentsInChildren<Image>(true))
        {
            if (image.GetComponent<Outline>() != null && image.name != "Barra fondo")
            {
                image.GetComponent<Outline>().enabled = false;
                image.color = new Color(0.015f, 0.035f, 0.045f, 0.96f);
            }
            if (image.name == "Barra valor") image.sprite = Resources.Load<Sprite>("LastRail/Generated/white_pixel");
        }
        foreach (var rect in canvas.GetComponentsInChildren<RectTransform>(true))
            if (rect.name == "Acción" || (rect.GetComponent<TMP_Text>() != null && rect.anchorMin.y == 0 && rect.anchoredPosition.y > 60))
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, rect.name == "Acción" ? 240 : 243);
        foreach (var text in UnityEngine.Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            text.fontSize = 14;
            text.transform.localScale = Vector3.one * 0.12f / text.transform.parent.lossyScale.x;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            if (PrefabUtility.IsPartOfPrefabInstance(text)) PrefabUtility.ApplyPrefabInstance(text.transform.root.gameObject, InteractionMode.AutomatedAction);
        }
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        if (validate)
        {
            File.WriteAllText("Tools/market-play-only.request", "Validate friction correction");
            File.WriteAllText("Tools/market-validate.request", "Run Play checks");
        }
    }
}
