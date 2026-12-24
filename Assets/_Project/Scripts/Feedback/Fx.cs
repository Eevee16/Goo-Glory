using UnityEngine;
using UnityEngine.Rendering;

namespace GooGlory
{
    /// <summary>Unlit placeholder materials for slime shots and impact flashes (built-in Sprites/Default shader).</summary>
    public static class FxMaterials
    {
        static Shader shader;

        public static Material Create(Color color)
        {
            if (shader == null) shader = Shader.Find("Sprites/Default");
            return new Material(shader) { color = color };
        }
    }

    /// <summary>Expanding ring on the ground where a reaction goes off.</summary>
    public static class ImpactVfx
    {
        /// <param name="inward">true = ring shrinks toward the center (used for the pull/vortex reaction).</param>
        public static void Spawn(Vector3 groundPoint, float radius, Color color, bool inward = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "ImpactFlash";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = groundPoint + Vector3.up * 0.08f;

            var mat = FxMaterials.Create(color);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            go.AddComponent<ImpactFlash>().Init(radius, color, mat, inward);
        }
    }

    class ImpactFlash : MonoBehaviour
    {
        const float Duration = 0.3f;

        float radius;
        Color color;
        Material mat;
        bool inward;
        float age;

        public void Init(float radius, Color color, Material mat, bool inward)
        {
            this.radius = radius;
            this.color = color;
            this.mat = mat;
            this.inward = inward;
            Apply(0f);
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / Duration);
            Apply(t);
            if (t >= 1f) Destroy(gameObject);
        }

        void Apply(float t)
        {
            float eased = 1f - (1f - t) * (1f - t);
            float size = inward ? Mathf.Lerp(1f, 0.25f, eased) : Mathf.Lerp(0.3f, 1f, eased);
            float d = radius * 2f * size;
            transform.localScale = new Vector3(d, 0.01f, d);
            mat.color = new Color(color.r, color.g, color.b, 0.55f * (1f - t));
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }
    }
}
