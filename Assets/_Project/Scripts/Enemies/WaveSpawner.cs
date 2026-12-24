using System;
using System.Collections.Generic;
using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// Spawns waves of enemies around the arena. A wave starts after a short delay, the next one starts a few
    /// seconds after the previous is cleared, and when the last wave dies the area counts as cleared
    /// (which can open a gate, e.g. wake the boss). Resets when the encounter retries.
    /// </summary>
    public class WaveSpawner : MonoBehaviour, IResettable
    {
        [Serializable]
        public struct Wave
        {
            public int chasers;
            public int spitters;
        }

        public EnemyBase chaserPrefab;
        public EnemyBase spitterPrefab;
        public Transform[] spawnPoints;

        [SerializeField] Wave[] waves =
        {
            new Wave { chasers = 3 },
            new Wave { chasers = 2, spitters = 2 },
            new Wave { chasers = 4, spitters = 2 }
        };
        [SerializeField, Tooltip("Seconds before the first wave.")] float startDelay = 3f;
        [SerializeField, Tooltip("Seconds between clearing a wave and the next one.")] float delayBetweenWaves = 3f;

        readonly List<EnemyBase> alive = new List<EnemyBase>();
        int nextWave;
        bool waveActive;
        float nextSpawnTime;
        GUIStyle style;

        public bool IsCleared { get; private set; }
        public event Action AllWavesCleared;

        void OnEnable() => EncounterManager.Register(this);
        void OnDisable() => EncounterManager.Unregister(this);
        void Start() => StartRun();

        public void ResetForRetry() => StartRun();

        void StartRun()
        {
            DestroySpawned();
            nextWave = 0;
            waveActive = false;
            IsCleared = waves == null || waves.Length == 0;
            nextSpawnTime = Time.time + startDelay;
        }

        void Update()
        {
            if (IsCleared) return;

            if (waveActive)
            {
                alive.RemoveAll(e => e == null || e.IsDefeated);
                if (alive.Count > 0) return;

                waveActive = false;
                if (nextWave >= waves.Length)
                {
                    IsCleared = true;
                    AllWavesCleared?.Invoke();
                    Debug.Log("Area cleared.");
                }
                else
                {
                    nextSpawnTime = Time.time + delayBetweenWaves;
                }
            }
            else if (Time.time >= nextSpawnTime)
            {
                SpawnWave(waves[nextWave++]);
            }
        }

        void SpawnWave(Wave wave)
        {
            for (int i = 0; i < wave.chasers; i++) Spawn(chaserPrefab);
            for (int i = 0; i < wave.spitters; i++) Spawn(spitterPrefab);
            waveActive = true;
            Debug.Log($"Wave {nextWave}/{waves.Length} spawned ({wave.chasers} chasers, {wave.spitters} spitters).");
        }

        void Spawn(EnemyBase prefab)
        {
            if (prefab == null) return;

            Vector3 pos = spawnPoints != null && spawnPoints.Length > 0
                ? spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Length)].position
                : transform.position;
            Vector2 jitter = UnityEngine.Random.insideUnitCircle * 1.5f;
            pos += new Vector3(jitter.x, 0f, jitter.y);

            var enemy = Instantiate(prefab, pos, Quaternion.identity);
            enemy.ManagedBySpawner = true;
            alive.Add(enemy);
        }

        void DestroySpawned()
        {
            foreach (var e in alive)
                if (e != null) Destroy(e.gameObject);
            alive.Clear();
        }

        void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            string text;
            if (IsCleared) text = "Area cleared! The boss awakens.";
            else if (waveActive) text = $"Wave {nextWave}/{waves.Length}  -  {alive.Count} left";
            else text = $"Wave {nextWave + 1}/{waves.Length} in {Mathf.Max(0f, nextSpawnTime - Time.time):0}s";

            GUI.Label(new Rect(0, 56, Screen.width, 28), text, style);
        }
    }
}
