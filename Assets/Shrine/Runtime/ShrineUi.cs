using UnityEngine;

namespace Palebell
{
    internal sealed class ShrineUi
    {
        internal enum Type { Label, Title, Heading, Copy, Center, Small, SmallCenter, Button, DarkButton, MutedButton, TitleCenter, CopyCenter }

        private const float Width = 960f;
        private const float Height = 540f;
        public static readonly Color Ink = new Color32(17, 22, 30, 250);
        public static readonly Color Gold = new Color32(235, 187, 111, 255);
        public static readonly Color Bone = new Color32(246, 238, 216, 255);
        public static readonly Color Teal = new Color32(125, 225, 203, 255);
        public static readonly Color Rose = new Color32(248, 121, 127, 255);
        private static readonly Color Border = new Color32(94, 103, 116, 255);
        private static readonly Color Muted = new Color32(180, 190, 200, 255);
        private static readonly Color Track = new Color32(51, 61, 72, 255);
        private static readonly Color MenuBackground = new Color32(13, 19, 28, 255);
        private static readonly Color MenuRule = new Color32(44, 58, 68, 255);
        private GUIStyle[] styles;
        private Texture2D diamondTexture;
        private Matrix4x4 originalMatrix;

        private static float Scale => Mathf.Min(Mathf.Max(1f, Screen.width) / Width, Mathf.Max(1f, Screen.height) / Height);

        public static Rect Viewport
        {
            get
            {
                var width = Width * Scale / Mathf.Max(1f, Screen.width);
                var height = Height * Scale / Mathf.Max(1f, Screen.height);
                return new Rect((1f - width) / 2f, (1f - height) / 2f, width, height);
            }
        }

        public void Begin(bool coverScreen)
        {
            if (styles == null)
                CreateStyles();

            var scale = Scale;
            originalMatrix = GUI.matrix;
            if (coverScreen)
            {
                GUI.matrix = Matrix4x4.identity;
                Box(0, 0, Screen.width, Screen.height, MenuBackground);
            }
            GUI.matrix = Matrix4x4.TRS(
                new Vector3((Screen.width - Width * scale) / 2f, (Screen.height - Height * scale) / 2f, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));
            GUI.BeginGroup(new Rect(0, 0, Width, Height));
        }

        public void Finish()
        {
            GUI.EndGroup();
            GUI.matrix = originalMatrix;
        }

        public void Dispose()
        {
            if (diamondTexture != null)
                Object.Destroy(diamondTexture);
        }

        private void CreateStyles()
        {
            var sans = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 18) ?? GUI.skin.font;
            var serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman" }, 42) ?? sans;
            styles = new[]
            {
                Style(sans, 14, Gold, TextAnchor.MiddleLeft, true),
                Style(serif, 42, Bone, TextAnchor.MiddleLeft),
                Style(sans, 25, Bone, TextAnchor.MiddleLeft, true),
                Style(sans, 18, Bone, TextAnchor.MiddleLeft, wrap: true),
                Style(sans, 18, Bone, TextAnchor.MiddleCenter, true),
                Style(sans, 15, Muted, TextAnchor.MiddleLeft),
                Style(sans, 15, Muted, TextAnchor.MiddleCenter),
                Style(sans, 16, Bone, TextAnchor.MiddleCenter, true),
                Style(sans, 16, Ink, TextAnchor.MiddleCenter, true),
                Style(sans, 16, Muted, TextAnchor.MiddleCenter),
                Style(serif, 56, Bone, TextAnchor.MiddleCenter),
                Style(sans, 18, Muted, TextAnchor.MiddleCenter, wrap: true)
            };
        }

        private static GUIStyle Style(Font font, int size, Color foreground, TextAnchor alignment,
            bool bold = false, bool wrap = false)
        {
            var style = new GUIStyle
            {
                font = font, fontSize = size, alignment = alignment,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, wordWrap = wrap,
                clipping = TextClipping.Clip
            };
            style.normal.textColor = foreground;
            return style;
        }

        public void Text(float x, float y, float w, float h, string content, Type type)
        {
            GUI.Label(new Rect(x, y, w, h), content, styles[(int)type]);
        }

        public void Panel(Rect rect, Color? color = null)
        {
            Box(rect.x + 3, rect.y + 4, rect.width, rect.height, new Color(0, 0, 0, 0.4f));
            Box(rect.x, rect.y, rect.width, rect.height, Border);
            Box(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2, color ?? Ink);
        }

        public void Shade()
        {
            Box(0, 0, Width, Height, new Color(0.01f, 0.02f, 0.04f, 0.72f));
        }

        public void TitleBackdrop()
        {
            Box(42, 33, Width - 84, 1, MenuRule);
            Box(42, Height - 34, Width - 84, 1, MenuRule);
            Box(42, 33, 1, Height - 66, MenuRule);
            Box(Width - 43, 33, 1, Height - 66, MenuRule);
            Box(304, 102, 129, 1, MenuRule);
            Box(527, 102, 129, 1, MenuRule);
            Diamond(new Vector2(480, 102), 34, MenuRule);
            Diamond(new Vector2(480, 102), 32, MenuBackground);
            Box(470, 85, 20, 25, Gold);
            Box(465, 107, 30, 4, Gold);
            Diamond(new Vector2(480, 116), 4, Gold);
        }

        public void Box(float x, float y, float w, float h, Color fill)
        {
            if (Event.current.type != EventType.Repaint || w <= 0 || h <= 0)
                return;
            DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, fill);
        }

        private static void DrawTexture(Rect area, Texture2D texture, Color fill)
        {
            var previous = GUI.color;
            GUI.color = fill;
            GUI.DrawTexture(area, texture);
            GUI.color = previous;
        }

        public bool Button(float x, float y, float w, float h, string label, bool primary = false, bool enabled = true)
        {
            var rect = new Rect(x, y, w, h);
            var hover = enabled && rect.Contains(Event.current.mousePosition);
            var previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            var pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            GUI.enabled = previous;

            Box(x, y, w, h, primary && enabled ? Gold : Border);
            var fill = enabled && primary ? (hover ? Bone : Gold) : (hover ? Border : Track);
            Box(x + 1, y + 1, w - 2, h - 2, fill);
            Text(x, y, w, h, label, enabled ? (primary ? Type.DarkButton : Type.Button) : Type.MutedButton);
            return pressed;
        }

        public void Bar(float x, float y, float w, float h, float value, Color fill)
        {
            Box(x, y, w, h, Track);
            Box(x, y, w * Mathf.Clamp01(value), h, fill);
        }

        public void DrawDivider(float x, float y, float w)
        {
            Box(x, y, w, 1, Track);
        }

        public void Arena(Rect rect)
        {
            Box(rect.x - 2, rect.y - 2, rect.width + 4, rect.height + 4, Border);
            Box(rect.x, rect.y, rect.width, rect.height, new Color32(10, 15, 23, 255));
            Box(rect.center.x - 0.5f, rect.y, 1, rect.height, Track);
            Box(rect.x, rect.center.y - 0.5f, rect.width, 1, Track);
        }

        public void Diamond(Vector2 center, float radius, Color fill)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            if (diamondTexture == null)
                diamondTexture = CreateDiamondTexture();
            DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2, radius * 2), diamondTexture, fill);
        }

        private static Texture2D CreateDiamondTexture()
        {
            const int size = 32;
            const float center = (size - 1) / 2f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "UI diamond",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
                if (Mathf.Abs(center - x) + Mathf.Abs(center - y) <= size / 2f)
                    pixels[y * size + x] = Color.white;

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
