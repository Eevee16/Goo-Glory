using System.Collections.Generic;
using UnityEngine;

namespace GooGlory
{
    /// <summary>Anything that should reset when the hunters retry an encounter (enemies, spawners, hazards, ...).</summary>
    public interface IResettable
    {
        void ResetForRetry();
    }

    /// <summary>
    /// Runs the win and lose conditions. If every hunter is downed, the attempt fails; if the boss is defeated,
    /// the hunt is complete. After a short delay either result resets the encounter (hunters restored at their
    /// spawn points, everything registered as resettable put back), so the pair can go again.
    /// A solo hunter who goes down counts as "everyone down", so solo testing retries too.
    /// </summary>
    public class EncounterManager : MonoBehaviour
    {
        public enum EncounterState { Active, Failed, Complete }

        public static EncounterManager Instance { get; private set; }

        [SerializeField, Tooltip("Seconds between 'all down' and the retry (real time).")]
        float retryDelay = 2.5f;
        [SerializeField, Tooltip("Seconds the 'hunt complete' message shows before the encounter resets (real time).")]
        float completeDelay = 6f;

        static readonly List<IResettable> resettables = new List<IResettable>();

        float resultTime;
        GUIStyle bigStyle;

        public EncounterState State { get; private set; } = EncounterState.Active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            resettables.Clear();
            Instance = null;
        }

        public static void Register(IResettable r)
        {
            if (!resettables.Contains(r)) resettables.Add(r);
        }

        public static void Unregister(IResettable r) => resettables.Remove(r);

        /// <summary>The win condition: called by the boss when it is defeated.</summary>
        public static void NotifyBossDefeated(BossController boss)
        {
            if (Instance != null) Instance.OnBossDefeated();
        }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnBossDefeated()
        {
            if (State != EncounterState.Active) return;
            State = EncounterState.Complete;
            resultTime = Time.unscaledTime;
            Debug.Log("Hunt complete!");
        }

        void Update()
        {
            switch (State)
            {
                case EncounterState.Active:
                    if (AllHuntersDown())
                    {
                        State = EncounterState.Failed;
                        resultTime = Time.unscaledTime;
                        Debug.Log("All hunters down. Retrying shortly...");
                    }
                    break;

                case EncounterState.Failed:
                    if (Time.unscaledTime - resultTime >= retryDelay) Retry();
                    break;

                case EncounterState.Complete:
                    if (Time.unscaledTime - resultTime >= completeDelay) Retry();
                    break;
            }
        }

        static bool AllHuntersDown()
        {
            var players = PlayerController.All;
            if (players.Count == 0) return false;
            foreach (var p in players)
                if (!p.IsDowned) return false;
            return true;
        }

        void Retry()
        {
            var spawner = FindFirstObjectByType<LocalPlayerSpawner>();
            foreach (var p in PlayerController.All)
            {
                Vector3 pos = spawner != null ? spawner.GetSpawnPosition(p.PlayerIndex) : p.transform.position;
                p.ResetForRetry(pos);
            }

            foreach (var r in resettables.ToArray())
            {
                if (r is Object o && o == null) continue;   // destroyed since we copied the list
                r.ResetForRetry();
            }

            State = EncounterState.Active;
            Debug.Log("Encounter reset.");
        }

        void OnGUI()
        {
            if (State == EncounterState.Active) return;
            bigStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 34,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            bool won = State == EncounterState.Complete;
            GUI.Label(new Rect(0, Screen.height * 0.35f, Screen.width, 60), won ? "HUNT COMPLETE" : "ALL HUNTERS DOWN", bigStyle);
            GUI.Label(new Rect(0, Screen.height * 0.35f + 56f, Screen.width, 40),
                won ? "The valley is safe. Starting over..." : "Retrying the encounter...", bigStyle);
        }
    }
}
