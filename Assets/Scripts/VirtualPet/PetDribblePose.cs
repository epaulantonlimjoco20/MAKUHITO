using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CozyPet
{
    // Track the hand in the original frames. This component never changes the
    // sprite, separates a limb, or deforms the character's artwork.
    [DefaultExecutionOrder(5), DisallowMultipleComponent]
    public sealed class PetDribblePose : MonoBehaviour
    {
        [SerializeField] private PetController pet;
        [SerializeField] private Image source;
        private readonly Dictionary<Sprite, PoseFrame> cache = new Dictionary<Sprite, PoseFrame>();
        private PoseFrame current;
        private sealed class PoseFrame
        {
            public RectInt glove;
            public int width, height;
        }
        public Vector2 HandPosition { get; private set; }
        public Vector2 CatchHandPosition { get; private set; }
        public float HandHeight { get; private set; }
        public float CatchHandHeight { get; private set; }
        public bool HasHand => current != null && pet != null && pet.Activity == PetActivity.Play;
        public bool IsDribbling => HasHand && pet.IsDribbling;

        private void OnEnable() { if (source != null) source.enabled = true; }
        private void LateUpdate()
        {
            if (source == null && pet != null) source = pet.Character;
            if (source == null || pet == null) return;
            source.enabled = true;
            current = FindHand(source.sprite);
            if (current == null) return;
            float height = source.rectTransform.rect.height;
            HandPosition = Position(current, height);
            HandHeight = current.glove.height * height / current.height;
            PoseFrame catchFrame = FindHand(pet.DribbleCatchSprite) ?? current;
            CatchHandPosition = Position(catchFrame, height);
            CatchHandHeight = catchFrame.glove.height * height / catchFrame.height;
        }
        private Vector2 Position(PoseFrame frame, float height)
        {
            float scale = height / frame.height;
            Vector2 pivot = source.rectTransform.pivot;
            return source.rectTransform.anchoredPosition + new Vector2(
                (frame.glove.center.x - frame.width * pivot.x) * scale,
                (frame.glove.center.y - frame.height * pivot.y) * scale);
        }
        private PoseFrame FindHand(Sprite sprite)
        {
            if (sprite == null || !sprite.texture.isReadable) return null;
            if (!cache.TryGetValue(sprite, out PoseFrame frame))
            {
                frame = LocateGlove(sprite);
                cache[sprite] = frame;
            }
            return frame;
        }
        private static PoseFrame LocateGlove(Sprite sprite)
        {
            int w = Mathf.RoundToInt(sprite.rect.width), h = Mathf.RoundToInt(sprite.rect.height);
            Color32[] texture = sprite.texture.GetPixels32();
            int originX = Mathf.RoundToInt(sprite.rect.x), originY = Mathf.RoundToInt(sprite.rect.y);
            bool[] seen = new bool[w * h];
            List<int> largest = new List<int>();
            int left = Mathf.RoundToInt(w * 0.62f), right = Mathf.RoundToInt(w * 0.96f);
            int bottom = Mathf.RoundToInt(h * 0.18f), top = Mathf.RoundToInt(h * 0.72f);
            for (int y = bottom; y < top; y++)
                for (int x = left; x < right; x++)
                {
                    int first = y * w + x;
                    if (seen[first] || !Gray(x, y)) continue;
                    Queue<int> pending = new Queue<int>();
                    List<int> group = new List<int>();
                    pending.Enqueue(first); seen[first] = true;
                    while (pending.Count > 0)
                    {
                        int index = pending.Dequeue(); group.Add(index);
                        int gx = index % w, gy = index / w;
                        Add(gx - 1, gy); Add(gx + 1, gy); Add(gx, gy - 1); Add(gx, gy + 1);
                        void Add(int nx, int ny)
                        {
                            if (nx < left || nx >= right || ny < bottom || ny >= top) return;
                            int next = ny * w + nx;
                            if (seen[next] || !Gray(nx, ny)) return;
                            seen[next] = true; pending.Enqueue(next);
                        }
                    }
                    if (group.Count > largest.Count) largest = group;
                }
            if (largest.Count < 12) return null;
            int minX = w, minY = h, maxX = 0, maxY = 0;
            foreach (int i in largest)
            {
                minX = Mathf.Min(minX, i % w); maxX = Mathf.Max(maxX, i % w);
                minY = Mathf.Min(minY, i / w); maxY = Mathf.Max(maxY, i / w);
            }
            minX = Mathf.Max(0, minX - 2); minY = Mathf.Max(0, minY - 2);
            maxX = Mathf.Min(w - 1, maxX + 2); maxY = Mathf.Min(h - 1, maxY + 2);
            return new PoseFrame { width = w, height = h,
                glove = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1) };

            bool Gray(int x, int y)
            {
                Color32 p = texture[(originY + y) * sprite.texture.width + originX + x];
                return p.a > 128 && Mathf.Min(p.r, Mathf.Min(p.g, p.b)) > 28
                    && Mathf.Max(p.r, Mathf.Max(p.g, p.b)) < 120
                    && Mathf.Abs(p.r - p.g) < 10 && p.b >= p.r - 3;
            }
        }

        private void OnDisable() { if (source != null) source.enabled = true; }
    }
}
