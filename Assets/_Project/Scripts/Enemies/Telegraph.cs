using UnityEngine;
using UnityEngine.Rendering;

namespace GooGlory
{
    /// <summary>
    /// Ground warning for an attack: a dim outline of the danger zone (disc or cone) with a bright fill that
    /// grows until the strike. Used by every enemy and the boss. Not a MonoBehaviour: owners create it in Awake,
    /// drive it from their update, and call Dispose in OnDestroy.
    /// </summary>
    public class Telegraph
    {
        static readonly Color OutlineColor = new Color(0.55f, 0.15f, 0.15f);
        static readonly Color FillColor = new Color(1f, 0.85f, 0.2f);
        static readonly Color StrikeColor = new Color(1f, 0.15f, 0.15f);

        readonly Mesh mesh;
        readonly GameObject outerGo, innerGo;
        readonly Material outerMat, innerMat;
        float radius = 1f, arc = -1f;

        public Telegraph(Transform owner, Material template)
        {
            mesh = new Mesh { name = "TelegraphFan" };
            outerGo = Make(owner, "TelegraphOuter", 0.04f, OutlineColor, template, out outerMat);
            innerGo = Make(owner, "TelegraphInner", 0.07f, FillColor, template, out innerMat);
            Hide();
        }

        GameObject Make(Transform owner, string name, float y, Color color, Material template, out Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(owner, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            mat = template != null ? new Material(template) { color = color } : FxMaterials.Create(color);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        public bool Visible => outerGo.activeSelf;

        /// <summary>Starts a warning. arcDegrees = 360 for a full disc, less for a cone in front of the owner.</summary>
        public void Show(float radius, float arcDegrees)
        {
            this.radius = radius;
            if (!Mathf.Approximately(arc, arcDegrees))
            {
                arc = arcDegrees;
                BuildFan(mesh, arcDegrees);
            }
            outerGo.transform.localScale = new Vector3(radius, 1f, radius);
            innerMat.color = FillColor;
            outerGo.SetActive(true);
            innerGo.SetActive(true);
            SetProgress(0f);
        }

        public void SetProgress(float t)
        {
            float s = radius * Mathf.Lerp(0.12f, 1f, Mathf.Clamp01(t));
            innerGo.transform.localScale = new Vector3(s, 1f, s);
        }

        /// <summary>The attack lands: fill the zone and turn it red.</summary>
        public void Strike()
        {
            SetProgress(1f);
            innerMat.color = StrikeColor;
        }

        public void Hide()
        {
            outerGo.SetActive(false);
            innerGo.SetActive(false);
        }

        public void Dispose()
        {
            if (outerGo != null) Object.Destroy(outerGo);
            if (innerGo != null) Object.Destroy(innerGo);
            if (outerMat != null) Object.Destroy(outerMat);
            if (innerMat != null) Object.Destroy(innerMat);
            if (mesh != null) Object.Destroy(mesh);
        }

        /// <summary>Flat unit-radius fan facing +Z, lying on the ground.</summary>
        static void BuildFan(Mesh m, float arcDegrees)
        {
            const int segments = 28;
            var verts = new Vector3[segments + 2];
            var normals = new Vector3[segments + 2];
            var tris = new int[segments * 3];
            float half = Mathf.Clamp(arcDegrees, 1f, 360f) * 0.5f * Mathf.Deg2Rad;

            verts[0] = Vector3.zero;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)segments);
                verts[i + 1] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            }
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            for (int i = 0; i < segments; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }

            m.Clear();
            m.vertices = verts;
            m.normals = normals;
            m.triangles = tris;
            m.RecalculateBounds();
        }
    }
}
