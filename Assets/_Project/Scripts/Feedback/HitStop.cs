using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// Brief time freeze for impact ("hit-stop"). Combat code calls HitStop.Freeze(0.06f) on a hit.
    /// Uses real time, so overlapping freezes just extend the current one.
    /// </summary>
    public static class HitStop
    {
        static Runner runner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            runner = null;
            Time.timeScale = 1f;
        }

        /// <param name="duration">Real-time seconds to hold the freeze.</param>
        /// <param name="timeScale">0 = full stop. Use e.g. 0.1 for a slow-motion crunch instead.</param>
        public static void Freeze(float duration, float timeScale = 0f)
        {
            if (duration <= 0f) return;

            if (runner == null)
            {
                var go = new GameObject("[HitStop]") { hideFlags = HideFlags.HideInHierarchy };
                Object.DontDestroyOnLoad(go);
                runner = go.AddComponent<Runner>();
            }
            runner.Begin(duration, timeScale);
        }

        class Runner : MonoBehaviour
        {
            float endRealtime;

            public void Begin(float duration, float scale)
            {
                endRealtime = Mathf.Max(endRealtime, Time.unscaledTime + duration);
                Time.timeScale = scale;
            }

            void Update()
            {
                if (Time.unscaledTime < endRealtime) return;
                Time.timeScale = 1f;
                Destroy(gameObject);
            }

            void OnDestroy() => Time.timeScale = 1f;
        }
    }
}
