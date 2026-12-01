using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Never look up actors from another loaded scene.
public static class LastRailScene
{
    public static T[] All<T>(Scene scene, bool includeInactive = false) where T : Component
    {
        var results = new List<T>();
        if (!scene.IsValid() || !scene.isLoaded) return results.ToArray();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var component in root.GetComponentsInChildren<T>(includeInactive))
                if (includeInactive || component.gameObject.activeInHierarchy) results.Add(component);
        return results.ToArray();
    }

    public static T Find<T>(Scene scene, bool includeInactive = false) where T : Component
    {
        if (!scene.IsValid() || !scene.isLoaded) return null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var value = root.GetComponentInChildren<T>(includeInactive);
            if (value != null && (includeInactive || value.gameObject.activeInHierarchy)) return value;
        }
        return null;
    }

    public static GameObject Named(Scene scene, string name)
    {
        foreach (var t in All<Transform>(scene, true))
            if (t.name == name) return t.gameObject;
        return null;
    }
}
