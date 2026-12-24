using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GooGlory
{
    /// <summary>
    /// Join-by-button local co-op (max 2 hunters). Each player chooses their own device:
    ///   Keyboard + mouse:           Space or Enter to join, Backspace to leave
    ///   Controller (Xbox, PlayStation, Switch, any gamepad): A / Cross / Start / Options to join, Select / View / Create to leave
    /// Any mix works (keyboard + controller, or two controllers). Slots fill in the order people join,
    /// and a freed slot can be taken again. Unplugging a controller removes that player.
    /// The keyboard player is also paired with the mouse (if there is one) for click attacks and cursor aiming.
    /// </summary>
    public class LocalPlayerSpawner : MonoBehaviour
    {
        public const string KeyboardMouseScheme = "KeyboardMouse";
        public const string GamepadScheme = "Gamepad";

        public GameObject playerPrefab;
        public Transform[] spawnPoints;
        public int maxPlayers = 2;

        readonly Dictionary<InputDevice, PlayerInput> players = new Dictionary<InputDevice, PlayerInput>();
        GUIStyle promptStyle;

        void OnEnable()  => InputSystem.onDeviceChange += OnDeviceChange;
        void OnDisable() => InputSystem.onDeviceChange -= OnDeviceChange;

        void Update()
        {
            // Handle leaving first so a device can't leave and rejoin in the same frame.
            if (WasLeavePressed(Keyboard.current)) Leave(Keyboard.current);
            foreach (var pad in Gamepad.all)
                if (WasLeavePressed(pad)) Leave(pad);

            if (players.Count >= maxPlayers) return;

            var kb = Keyboard.current;
            if (kb != null && !players.ContainsKey(kb) && WasJoinPressed(kb)) Join(kb, KeyboardMouseScheme);

            foreach (var pad in Gamepad.all)
            {
                if (players.Count >= maxPlayers) break;
                if (!players.ContainsKey(pad) && WasJoinPressed(pad)) Join(pad, GamepadScheme);
            }
        }

        static bool WasJoinPressed(InputDevice d)
        {
            if (d is Keyboard k) return k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame;
            if (d is Gamepad g) return g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame;
            return false;
        }

        bool WasLeavePressed(InputDevice d)
        {
            if (d == null || !players.ContainsKey(d)) return false;
            if (d is Keyboard k) return k.backspaceKey.wasPressedThisFrame;
            if (d is Gamepad g) return g.selectButton.wasPressedThisFrame;
            return false;
        }

        void Join(InputDevice device, string scheme)
        {
            if (playerPrefab == null)
            {
                Debug.LogError("LocalPlayerSpawner has no player prefab assigned.", this);
                return;
            }

            int slot = FirstFreeSlot();
            if (slot < 0) return;

            // The keyboard player takes the mouse too (it is optional in the control scheme).
            InputDevice[] devices = device is Keyboard && Mouse.current != null
                ? new InputDevice[] { device, Mouse.current }
                : new InputDevice[] { device };

            var pi = PlayerInput.Instantiate(playerPrefab, playerIndex: slot,
                controlScheme: scheme, pairWithDevices: devices);
            pi.name = $"Player{slot + 1}";
            pi.GetComponent<PlayerController>().Teleport(GetSpawnPosition(slot));

            players[device] = pi;
            Debug.Log($"{pi.name} joined on {scheme} ({device.displayName}).");
        }

        /// <summary>Where the hunter in the given slot spawns (also used when an encounter retries).</summary>
        public Vector3 GetSpawnPosition(int slot) =>
            spawnPoints != null && slot >= 0 && slot < spawnPoints.Length && spawnPoints[slot] != null
                ? spawnPoints[slot].position
                : Vector3.right * (slot * 3f);

        void Leave(InputDevice device)
        {
            if (device == null || !players.TryGetValue(device, out var pi)) return;
            players.Remove(device);
            if (pi != null)
            {
                Debug.Log($"{pi.name} left.");
                Destroy(pi.gameObject);
            }
        }

        void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected)
                Leave(device);
        }

        int FirstFreeSlot()
        {
            for (int i = 0; i < maxPlayers; i++)
            {
                bool taken = false;
                foreach (var pi in players.Values)
                    if (pi != null && pi.playerIndex == i) { taken = true; break; }
                if (!taken) return i;
            }
            return -1;
        }

        // ---- Join prompt (placeholder UI) ----
        void OnGUI()
        {
            promptStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };

            float w = 900f, h = 28f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height - 40f - maxPlayers * h;
            string joinHint = ControllerGlyphs.JoinHint(ControllerGlyphs.ConnectedStyles());

            for (int slot = 0; slot < maxPlayers; slot++)
            {
                string status = $"P{slot + 1}:  Press Space / Enter (keyboard + mouse) or {joinHint} (controller) to join";
                foreach (var kv in players)
                {
                    if (kv.Value == null || kv.Value.playerIndex != slot) continue;
                    if (kv.Key is Keyboard)
                    {
                        status = $"P{slot + 1}:  Keyboard + mouse   (leave: Backspace)";
                    }
                    else
                    {
                        var style = ControllerGlyphs.StyleOf(kv.Key);
                        status = $"P{slot + 1}:  {ControllerGlyphs.PadName(style)}   (leave: {ControllerGlyphs.LeaveLabel(style)})";
                    }
                    break;
                }
                GUI.Label(new Rect(x, y + slot * h, w, h), status, promptStyle);
            }
        }
    }
}
