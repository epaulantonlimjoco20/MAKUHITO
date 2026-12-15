using UnityEngine;
using UnityEngine.UI;

namespace CozyPet
{
    public static class PetUIComponents
    {
        public static CanvasRenderer EnsureRenderer(GameObject gameObject)
        {
            CanvasRenderer renderer = gameObject.GetComponent<CanvasRenderer>();
            return renderer != null ? renderer : gameObject.AddComponent<CanvasRenderer>();
        }

        public static T GetOrAdd<T>(GameObject gameObject) where T : Component
        {
            // Supply the renderer before a Graphic can register with masks or rebuild its mesh.
            if (typeof(Graphic).IsAssignableFrom(typeof(T))) EnsureRenderer(gameObject);
            T component = gameObject.GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }
    }
}
