using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// Throwaway world-space overlay: health bars and launcher charges over hunters, health bars over enemies,
    /// the downed / revive prompt, and the boss's health and defiance bars at the top of the screen.
    /// Drawn with OnGUI so there are no UI assets to set up.
    /// </summary>
    public class WorldHUD : MonoBehaviour
    {
        GUIStyle small, big;

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;

            small ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            big ??= new GUIStyle(small) { fontSize = 16 };

            DrawBoss();
            DrawReticles();

            var rig = IsometricCameraRig.Instance;
            Camera cam = rig != null ? rig.Camera : Camera.main;
            if (cam == null) return;

            foreach (var p in PlayerController.All) DrawHunter(cam, p);
            foreach (var e in EnemyBase.All) DrawEnemy(cam, e);
        }

        // ---------------------------------------------------------------- hunters

        void DrawHunter(Camera cam, PlayerController p)
        {
            var hp = p.GetComponent<PlayerHealth>();
            if (hp == null || !TryScreen(cam, p.transform.position + Vector3.up * 2.6f, out Vector2 pos)) return;

            if (p.IsDowned)
            {
                Label(new Rect(pos.x - 90f, pos.y - 26f, 180f, 18f), "DOWNED", new Color(1f, 0.3f, 0.3f), small);
                Bar(new Rect(pos.x - 35f, pos.y - 6f, 70f, 8f), p.ReviveProgress, new Color(0.4f, 0.95f, 0.5f));
                Label(new Rect(pos.x - 110f, pos.y + 4f, 220f, 18f), RevivePrompt(p), Color.white, small);
                return;
            }

            Label(new Rect(pos.x - 40f, pos.y - 22f, 80f, 16f), $"P{p.PlayerIndex + 1}", p.BaseColor, small);
            Bar(new Rect(pos.x - 35f, pos.y - 6f, 70f, 8f), hp.Current / hp.Max, new Color(0.35f, 0.85f, 0.4f));

            var launcher = p.Launcher;
            if (launcher != null) DrawCharges(launcher, pos.x, pos.y + 6f);
        }

        /// <summary>One pip per launcher charge, filled by how much of it is available.</summary>
        static void DrawCharges(SlimeLauncher launcher, float centerX, float y)
        {
            int pips = Mathf.CeilToInt(launcher.MaxCharges);
            const float size = 9f, gap = 3f;
            float x = centerX - (pips * size + (pips - 1) * gap) * 0.5f;

            for (int i = 0; i < pips; i++)
            {
                float fill = Mathf.Clamp01(launcher.Charges - i);
                var r = new Rect(x + i * (size + gap), y, size, size);
                var prev = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.7f);
                GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), Texture2D.whiteTexture);
                GUI.color = fill >= 1f ? new Color(0.4f, 0.9f, 1f) : new Color(0.25f, 0.55f, 0.65f);
                GUI.DrawTexture(new Rect(r.x, r.y + r.height * (1f - fill), r.width, r.height * fill), Texture2D.whiteTexture);
                GUI.color = prev;
            }
        }

        // ---------------------------------------------------------------- enemies

        void DrawEnemy(Camera cam, EnemyBase e)
        {
            if (e is BossController) return;   // the boss has its own bar at the top
            if (e.IsDefeated || !TryScreen(cam, e.transform.position + Vector3.up * 2.6f, out Vector2 pos)) return;

            Label(new Rect(pos.x - 60f, pos.y - 22f, 120f, 16f), e.DisplayName, new Color(1f, 0.8f, 0.5f), small);
            Bar(new Rect(pos.x - 30f, pos.y - 6f, 60f, 7f), e.Health / e.MaxHealth, new Color(0.95f, 0.35f, 0.3f));
            if (e.IsStunned)
                Label(new Rect(pos.x - 40f, pos.y + 2f, 80f, 14f), "STUNNED", new Color(1f, 0.95f, 0.4f), small);
        }

        void DrawBoss()
        {
            var boss = BossController.Active;
            if (boss == null || !boss.IsEngaged) return;

            float w = Mathf.Min(560f, Screen.width - 40f);
            float x = (Screen.width - w) * 0.5f;
            float y = 124f;   // below the wave counter

            Label(new Rect(x, y - 24f, w, 22f), boss.DisplayName.ToUpper(), Color.white, big);
            Bar(new Rect(x, y, w, 16f), boss.Health / boss.MaxHealth, new Color(0.9f, 0.25f, 0.25f));

            if (boss.IsStaggered)
            {
                Bar(new Rect(x, y + 22f, w, 10f), boss.StaggerRemaining01, new Color(1f, 0.9f, 0.2f));
                Label(new Rect(x, y + 34f, w, 22f), "WEAK POINT EXPOSED - hit it with slime reactions!", new Color(1f, 0.9f, 0.2f), big);
            }
            else
            {
                Bar(new Rect(x, y + 22f, w, 10f), boss.Defiance01, new Color(0.35f, 0.65f, 1f));
                Label(new Rect(x, y + 34f, w, 18f), "defiance - drain it with control reactions (slow, stun, pull)", new Color(0.7f, 0.85f, 1f), small);
            }
        }

        // ---------------------------------------------------------------- prompts and cursor

        /// <summary>Tells the rescuer which button to hold, using THEIR device's name for it.</summary>
        static string RevivePrompt(PlayerController downed)
        {
            foreach (var other in PlayerController.All)
                if (other != downed && !other.IsDowned) return $"Hold {other.Prompt("Interact")} to revive";
            return "Waiting for a partner...";
        }

        /// <summary>A small crosshair at the mouse cursor for each keyboard + mouse hunter (in that hunter's color).</summary>
        void DrawReticles()
        {
            foreach (var p in PlayerController.All)
            {
                if (p.IsDowned || TuningPanel.PointerOverUi || !p.TryGetPointerScreenPosition(out Vector2 sp)) continue;
                var center = new Vector2(sp.x, Screen.height - sp.y);   // GUI space has y pointing down

                var prev = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.8f);
                Ticks(center, 7f, 17f, 4f);
                GUI.color = p.BaseColor;
                Ticks(center, 8f, 16f, 2f);
                GUI.color = prev;
            }
        }

        static void Ticks(Vector2 c, float inner, float outer, float thickness)
        {
            float len = outer - inner, half = thickness * 0.5f;
            GUI.DrawTexture(new Rect(c.x - outer, c.y - half, len, thickness), Texture2D.whiteTexture);   // left
            GUI.DrawTexture(new Rect(c.x + inner, c.y - half, len, thickness), Texture2D.whiteTexture);   // right
            GUI.DrawTexture(new Rect(c.x - half, c.y - outer, thickness, len), Texture2D.whiteTexture);   // top
            GUI.DrawTexture(new Rect(c.x - half, c.y + inner, thickness, len), Texture2D.whiteTexture);   // bottom
        }

        // ---------------------------------------------------------------- helpers

        static bool TryScreen(Camera cam, Vector3 world, out Vector2 gui)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            gui = new Vector2(sp.x, Screen.height - sp.y);
            return sp.z > 0f;
        }

        static void Label(Rect r, string text, Color c, GUIStyle style)
        {
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, style);
            GUI.color = c;
            GUI.Label(r, text, style);
            GUI.color = prev;
        }

        static void Bar(Rect r, float fill, Color c)
        {
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), Texture2D.whiteTexture);
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}
