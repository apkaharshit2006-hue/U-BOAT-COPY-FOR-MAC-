using UnityEngine;

namespace SubSim.Runtime
{
    /// <summary>Small runtime helpers for building the procedural prototype scene.</summary>
    public static class Tweak
    {
        public static GameObject Primitive(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 scale, Color color, bool removeCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (removeCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = color;
                mat.SetFloat("_Smoothness", 0.35f);
                mat.SetFloat("_Metallic", 0.2f);
                rend.material = mat;
            }
            return go;
        }

        public static void Collider(GameObject go, bool enabled)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) c.enabled = enabled;
        }

        public static GameObject Empty(string name, Vector3 position, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go;
        }
    }
}
