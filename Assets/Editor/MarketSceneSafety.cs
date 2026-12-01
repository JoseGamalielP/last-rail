using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class MarketSceneSafety
{
    public const string ScenePath = "Assets/Scenes/EstacionDelMercado.unity";
    public static Scene OpenPreservingChanges()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play antes de editar el mercado.");
        // Old repair tools use global searches and may apply shared prefab changes. Refuse multi-scene operations.
        if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Abre únicamente EstacionDelMercado.unity. Cierra otras escenas guardando tus cambios antes de ejecutar herramientas históricas del Mercado.");
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "V3 | Escenario modular")
                throw new InvalidOperationException("La escena ya utiliza V3. No ejecutes reparaciones históricas del Mercado sobre este diseño.");
        Directory.CreateDirectory("Backups");
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        File.Copy(ScenePath, "Backups/Market-disk-" + stamp + ".unity");
        if (scene.isDirty && !EditorSceneManager.SaveScene(scene, "Backups/Market-open-" + stamp + ".unity", true))
            throw new IOException("No se pudo respaldar el Mercado; operación cancelada.");
        return scene;
    }
}
