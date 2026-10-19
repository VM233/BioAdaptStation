using System.Collections.Generic;
using BioAdaptStation.Domain;
using UnityEngine;

namespace BioAdaptStation.Presentation
{
    public sealed class BoardEffects : MonoBehaviour
    {
        [SerializeField] Material effectMaterial;
        readonly List<Effect> effects = new List<Effect>();
        bool paused;
        sealed class Effect
        {
            public OrganicGraphic Graphic;
            public RectTransform Rect;
            public Vector2 Velocity;
            public float Age;
            public float Lifetime;
            public float Growth;
            public int Style;
            public float Seed;
        }
        public void Configure(Material material) { effectMaterial = material; }
        public void SetPaused(bool value) { paused = value; }
        public void Clear()
        {
            foreach (var effect in effects) if (effect.Graphic != null) Destroy(effect.Graphic.gameObject);
            effects.Clear();
        }
        void OnDisable() { Clear(); }
        public void Wave(IReadOnlyList<int> rows, IReadOnlyList<int> columns, float cellSize, int size, int chain)
        {
            float extent = cellSize * size;
            foreach (int row in rows) Add(new Vector2(0, extent * .5f - (row + .5f) * cellSize), new Vector2(extent + 10, cellSize * .85f), 3, .42f, 0, Vector2.zero, row + chain);
            foreach (int col in columns)
            {
                var effect = Add(new Vector2(-extent * .5f + (col + .5f) * cellSize, 0), new Vector2(extent + 10, cellSize * .85f), 3, .42f, 0, Vector2.zero, col + chain);
                effect.Rect.localRotation = Quaternion.Euler(0, 0, 90);
            }
        }
        public void Burst(Vector2 center, float cellSize, int seed, bool spore)
        {
            Add(center, Vector2.one * cellSize * .52f, spore ? 6 : 4, .62f, cellSize * 3.2f, Vector2.zero, seed);
            int count = spore ? 7 : 4;
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2 / count + seed * .67f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Add(center + direction * cellSize * .12f, Vector2.one * (spore ? 10 : 5), spore ? 7 : 5, .5f + i * .03f, 0, direction * cellSize * (spore ? 1.2f : .65f), seed + i);
            }
        }
        public void Infection(Vector2 center, float cellSize, int seed)
        {
            Add(center, Vector2.one * cellSize * .8f, 6, .68f, cellSize * .45f, Vector2.zero, seed);
        }
        public void Result(float extent, bool won) { Add(Vector2.zero, Vector2.one * extent, 4, 1.8f, 240, Vector2.zero, won ? 1 : 9); }
        Effect Add(Vector2 position, Vector2 size, int style, float lifetime, float growth, Vector2 velocity, int seed)
        {
            var go = new GameObject("Reaction", typeof(RectTransform), typeof(CanvasRenderer), typeof(OrganicGraphic)); go.transform.SetParent(transform, false);
            var graphic = go.GetComponent<OrganicGraphic>(); graphic.raycastTarget = false; graphic.material = effectMaterial;
            var rect = (RectTransform)go.transform; rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f; rect.anchoredPosition = position; rect.sizeDelta = size;
            var effect = new Effect { Graphic = graphic, Rect = rect, Lifetime = lifetime, Growth = growth, Velocity = velocity, Style = style, Seed = seed };
            graphic.SetData(new Vector4(style, seed, size.x / Mathf.Max(size.y, 1), 0), Vector4.zero); effects.Add(effect); return effect;
        }
        void Update()
        {
            if (paused) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                var effect = effects[i]; effect.Age += dt;
                if (effect.Age >= effect.Lifetime) { Destroy(effect.Graphic.gameObject); effects.RemoveAt(i); continue; }
                float t = effect.Age / effect.Lifetime;
                effect.Rect.anchoredPosition += effect.Velocity * dt; effect.Velocity *= Mathf.Exp(-dt * 2);
                effect.Rect.sizeDelta += Vector2.one * effect.Growth * dt;
                var tint = effect.Style == 6 || effect.Style == 7 ? new Color(1, .36f, .48f) : new Color(.68f, 1, .3f);
                tint.a = Mathf.Pow(1 - t, 1.5f);
                effect.Graphic.color = tint;
                effect.Graphic.SetData(new Vector4(effect.Style, effect.Seed, effect.Rect.sizeDelta.x / Mathf.Max(effect.Rect.sizeDelta.y, 1), 0), new Vector4(t, 0, 0, 0));
            }
        }
    }
}
