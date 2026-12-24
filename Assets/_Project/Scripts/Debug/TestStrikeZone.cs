using System.Collections;
using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// Test hazard for the i-frame window: the floor flashes yellow (telegraph), turns red and damages
    /// anyone inside. Dodge through it during the red moment to verify i-frames.
    /// Select it in the scene to see its hit volume as a red wireframe.
    /// </summary>
    public class TestStrikeZone : MonoBehaviour
    {
        [SerializeField] float startDelay = 1.5f;
        [SerializeField, Tooltip("Pause between strikes.")] float interval = 2.5f;
        [SerializeField, Tooltip("Yellow warning time before the strike.")] float telegraph = 0.6f;
        [SerializeField] float damage = 10f;
        [SerializeField] float knockback = 5f;
        [SerializeField] float hitHeight = 3f;
        [SerializeField] Color idleColor = new Color(0.35f, 0.35f, 0.4f);
        [SerializeField] Color warnColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] Color strikeColor = new Color(1f, 0.15f, 0.15f);

        Renderer rend;
        Material mat;

        void Start()
        {
            rend = GetComponent<Renderer>();
            if (rend != null) mat = rend.material;
            StartCoroutine(Loop());
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }

        IEnumerator Loop()
        {
            SetColor(idleColor);
            yield return new WaitForSeconds(startDelay);
            while (true)
            {
                SetColor(warnColor);
                yield return new WaitForSeconds(telegraph);
                SetColor(strikeColor);
                Strike();
                yield return new WaitForSeconds(0.2f);
                SetColor(idleColor);
                yield return new WaitForSeconds(interval);
            }
        }

        void Strike()
        {
            Vector3 s = transform.lossyScale;
            Vector3 half = new Vector3(s.x * 0.5f, hitHeight * 0.5f, s.z * 0.5f);
            Vector3 center = transform.position + Vector3.up * (hitHeight * 0.5f);

            var info = DamageInfo.Create(damage, Team.Enemy, gameObject, transform.position, knockback);
            Hitbox.Box(center, half, transform.rotation, info);
        }

        void SetColor(Color c) { if (mat != null) mat.color = c; }

        void OnDrawGizmosSelected()
        {
            Vector3 s = transform.lossyScale;
            Gizmos.color = Color.red;
            Gizmos.matrix = Matrix4x4.TRS(transform.position + Vector3.up * (hitHeight * 0.5f),
                transform.rotation, new Vector3(s.x, hitHeight, s.z));
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        }
    }
}
