using UnityEngine;


public static class SceneFind
{
    // Во всей сцене
    public static Transform ByName(string name)
    {
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        foreach (var t in all)
            if (t != null && t.name == name) return t;
        return null;
    }

    public static Transform Child(Transform root, string name)
    {
        if (root == null) return null;

        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t != root && t.name == name) return t;
        return null;
    }

    public static T ChildComponent<T>(Transform root, string name) where T : Component
    {
        var t = Child(root, name);
        return t != null ? t.GetComponent<T>() : null;
    }
}
