using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Krakatuk
{
    public enum FeelTier { Small, Medium, Large }

    /// <summary>
    /// Feedback layer (see game-feel skill): trauma shake, hit-stop, screen flash, debris.
    /// Visual only — never touches the session. Shake/flash run on unscaled time so they keep
    /// decaying through hit-stop; debris uses scaled time so it freezes with the impact.
    /// </summary>
    public sealed class Juice : MonoBehaviour
    {
        const string ShakeKey = "shake";

        const float Decay = 1.4f;
        static readonly Vector2 MaxOffset = new(0.35f, 0.25f);
        const float MaxRoll = 1.5f;          // degrees

        Camera cam;
        Vector3 camBase;
        float trauma, tension, t;
        int hitStopId;

        Image flash;
        float flashAlpha;
        Color flashColor;

        readonly List<Shard> shards = new();
        Transform debrisRoot;

        struct Shard
        {
            public SpriteRenderer Sr;
            public Vector2 Vel;
            public float Spin, Life, MaxLife;
        }

        /// <summary>While the pause menu is open a finishing hit-stop must not restart time.</summary>
        public static bool Paused;

        /// <summary>Player setting 0..1 (0 = no camera motion).</summary>
        public static float ShakeStrength
        {
            get => PlayerPrefs.GetFloat(ShakeKey, 1f);
            set { PlayerPrefs.SetFloat(ShakeKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public void Init(Camera camera, Transform canvas)
        {
            cam = camera;
            camBase = cam.transform.position;

            var panel = Ui.Panel("Flash", canvas, Color.clear);
            flash = panel.GetComponent<Image>();
            flash.raycastTarget = false;

            debrisRoot = new GameObject("Debris").transform;
            debrisRoot.SetParent(transform, false);
        }

        /// <summary>One call per event keeps all feedback proportional.</summary>
        public void Feedback(FeelTier tier, Vector2 pos, Color debrisColor, bool bad = false)
        {
            switch (tier)
            {
                case FeelTier.Small:
                    AddTrauma(0.15f);
                    Burst(pos, 3, debrisColor, 3f);
                    break;
                case FeelTier.Medium:
                    AddTrauma(0.45f);
                    HitStop(0.06f);
                    Flash(bad ? new Color(0.8f, 0.1f, 0.1f) : new Color(1f, 0.95f, 0.8f), 0.25f);
                    Burst(pos, 10, debrisColor, 6f);
                    break;
                case FeelTier.Large:
                    AddTrauma(0.9f);
                    HitStop(0.12f);
                    Flash(bad ? new Color(0.8f, 0.1f, 0.1f) : new Color(1f, 0.9f, 0.5f), 0.45f);
                    Burst(pos, 28, debrisColor, 9f);
                    break;
            }
        }

        /// <summary>Move the resting camera position (the room screen frames the room off-centre).</summary>
        public void SetCameraX(float x)
        {
            camBase.x = x;
            if (cam != null) cam.transform.position = camBase;
        }

        public void SetCameraY(float y)
        {
            camBase.y = y;
            if (cam != null) cam.transform.position = camBase;
        }

        public void AddTrauma(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        /// <summary>Continuous tremble while the gauge is near the top (0..1).</summary>
        public void SetTension(float amount) => tension = Mathf.Clamp01(amount);

        public void HitStop(float duration, float slow = 0.05f) => StartCoroutine(HitStopRoutine(duration, slow));

        IEnumerator HitStopRoutine(float duration, float slow)
        {
            int id = ++hitStopId;
            Time.timeScale = slow;
            yield return new WaitForSecondsRealtime(duration);
            if (id == hitStopId && !Paused) Time.timeScale = 1f;   // only the newest stop restores
        }

        public void ResetAll()
        {
            hitStopId++;
            Time.timeScale = 1f;
            trauma = tension = 0f;
            flashAlpha = 0f;
            foreach (var s in shards) s.Sr.enabled = false;
        }

        void Flash(Color color, float alpha)
        {
            flashColor = color;
            flashAlpha = Mathf.Max(flashAlpha, alpha);
        }

        void Burst(Vector2 pos, int count, Color color, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                var dir = Random.insideUnitCircle.normalized;
                dir.y = Mathf.Abs(dir.y) * 0.8f + 0.3f;   // mostly upward, then gravity
                var shard = new Shard
                {
                    Sr = GetShardRenderer(),
                    Vel = dir * speed * Random.Range(0.5f, 1f),
                    Spin = Random.Range(-720f, 720f),
                    MaxLife = Random.Range(0.5f, 0.9f),
                };
                shard.Life = shard.MaxLife;
                shard.Sr.enabled = true;
                shard.Sr.color = color * Random.Range(0.8f, 1.1f);
                var tf = shard.Sr.transform;
                tf.position = pos + Random.insideUnitCircle * 0.3f;
                float size = Random.Range(0.12f, 0.3f);
                tf.localScale = new Vector3(size, size * Random.Range(0.5f, 1f), 1f);
                Add(shard);
            }
        }

        void Add(Shard s)
        {
            for (int i = 0; i < shards.Count; i++)
                if (shards[i].Sr == s.Sr) { shards[i] = s; return; }
            shards.Add(s);
        }

        SpriteRenderer GetShardRenderer()
        {
            foreach (var s in shards)
                if (!s.Sr.enabled) return s.Sr;
            return Shapes.Rect("Shard", debrisRoot, Color.white, Vector2.one * 0.2f, Vector2.zero, 25);
        }

        void LateUpdate()
        {
            float realDt = Time.unscaledDeltaTime;
            UpdateShake(realDt);
            UpdateFlash(realDt);
            UpdateDebris(Time.deltaTime);
        }

        void UpdateShake(float realDt)
        {
            if (cam == null) return;
            trauma = Mathf.Max(0f, trauma - Decay * realDt);
            float amount = Mathf.Max(trauma, tension * 0.35f);
            float shake = amount * amount * ShakeStrength;
            if (shake <= 0f)
            {
                cam.transform.SetPositionAndRotation(camBase, Quaternion.identity);
                return;
            }
            t += realDt * 30f;
            // Summed sines at unrelated rates: smooth, never per-frame random buzz.
            var offset = new Vector3(MaxOffset.x * Mathf.Sin(t * 1.7f), MaxOffset.y * Mathf.Sin(t * 2.3f), 0f) * shake;
            cam.transform.SetPositionAndRotation(camBase + offset,
                Quaternion.Euler(0f, 0f, MaxRoll * shake * Mathf.Sin(t * 1.1f)));
        }

        void UpdateFlash(float realDt)
        {
            if (flash == null) return;
            flashAlpha = Mathf.Max(0f, flashAlpha - realDt * 2.5f);
            var c = flashColor;
            c.a = flashAlpha;
            flash.color = c;
        }

        void UpdateDebris(float dt)
        {
            for (int i = 0; i < shards.Count; i++)
            {
                var s = shards[i];
                if (!s.Sr.enabled) continue;
                s.Life -= dt;
                if (s.Life <= 0f) { s.Sr.enabled = false; shards[i] = s; continue; }
                s.Vel.y -= 18f * dt;
                var tf = s.Sr.transform;
                tf.position += (Vector3)(s.Vel * dt);
                tf.Rotate(0f, 0f, s.Spin * dt);
                var c = s.Sr.color;
                c.a = Mathf.Clamp01(s.Life / s.MaxLife * 2f);
                s.Sr.color = c;
                shards[i] = s;
            }
        }
    }
}
