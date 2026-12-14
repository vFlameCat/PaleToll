using UnityEngine;

namespace Palebell.Editor
{
    internal sealed partial class ShrineScene
    {
        private static readonly Color32 GardenStone = new Color32(57, 91, 87, 255);
        private static readonly Color32 GardenEdge = new Color32(92, 130, 113, 255);
        private static readonly Color32 GardenLight = new Color32(172, 238, 170, 255);
        private static readonly Color32 Bark = new Color32(103, 91, 73, 255);

        private Transform DrawGardenDoor(Transform parent, out GameObject seal, out GameObject light)
        {
            var entrance = Group("Проход в сад", new Vector2(3.15f, 4.02f), parent);
            DrawArch(entrance, GardenStone, GardenEdge);
            var blocked = Group("Каменная печать", Vector2.zero, entrance);
            SolidBox(blocked, new Vector2(0, 0.18f), new Vector2(0.92f, 0.48f));
            Block(blocked, 0, 0.32f, 0.89f, 0.83f, Stone, 5);
            Shape(blocked, diamond, 0, 0.32f, 0.34f, 0.40f, Outline, 6);
            Shape(blocked, diamond, 0, 0.32f, 0.19f, 0.24f, Rose, 7);
            seal = blocked.gameObject;

            var open = Group("Свет открытого прохода", Vector2.zero, entrance);
            Block(open, 0, 0.31f, 0.78f, 0.77f, new Color32(33, 72, 64, 255), 4);
            var sigil = Group("Путеводный огонь", new Vector2(0, 0.22f), open);
            Shape(sigil, diamond, 0, 0, 0.34f, 0.46f, GardenLight, 6);
            Animate(sigil, 0.085f, 0, 0.13f, 2.45f);
            light = open.gameObject;
            light.SetActive(false);
            return entrance;
        }

        private ShrineGarden DrawGarden()
        {
            var root = Group("Сад отзвуков", new Vector2(22, 0));
            Block(root, 0, -0.07f, 12.22f, 8.07f, Outline, -12);
            var moss = new[] { new Color32(26, 48, 47, 255), new Color32(28, 54, 51, 255), new Color32(34, 60, 54, 255) };
            for (var row = 0; row < 8; row++)
            for (var column = 0; column < 12; column++)
                Block(root, column - 5.5f, row - 3.55f, 0.97f, 0.97f, moss[(row + column * 2) % moss.Length], -11);

            Block(root, 0, 3.84f, 12.22f, 0.26f, GardenStone, -7);
            SolidBox(root, new Vector2(0, 3.84f), new Vector2(12.22f, 0.26f));
            for (var side = -1; side <= 1; side += 2)
            {
                var edge = new Vector2(side * 5.98f, -0.1f);
                Block(root, edge.x, edge.y, 0.27f, 7.93f, GardenStone, -7);
                SolidBox(root, edge, new Vector2(0.27f, 7.93f));
                Block(root, side * 3.53f, -4.01f, 5.12f, 0.16f, GardenEdge, -6);
                SolidBox(root, new Vector2(side * 3.53f, -4.01f), new Vector2(5.12f, 0.16f));
                DrawGardenPlant(root, new Vector2(side * 4.64f, 2.64f), side + 1);
                DrawGardenPlant(root, new Vector2(side * 4.77f, -2.41f), side + 3);
                DrawGardenPlant(root, new Vector2(side * 2.52f, 2.26f), side + 5);
            }

            for (var row = 0; row < 9; row++)
                Shape(root, diamond, 0, -2.96f + row * 0.56f, 0.18f, 0.21f, GardenEdge, -8);

            var gate = Group("Обратно в святилище", new Vector2(0, -3.60f), root);
            DrawArch(gate, GardenStone, GardenEdge);
            Shape(gate, diamond, 0, 0.1f, 0.27f, 0.35f, Teal, 6);

            var guide = Group("Каменная табличка", new Vector2(0, -1.32f), root);
            SolidBox(guide, Vector2.zero, new Vector2(0.72f, 0.36f));
            Shadow(guide, 0.92f);
            Block(guide, 0, 0.12f, 0.69f, 0.43f, GardenStone, 3);
            Block(guide, 0, 0.27f, 0.65f, 0.11f, GardenEdge, 4);
            for (var i = 0; i < 3; i++)
                Block(guide, 0.07f - i * 0.06f, 0.18f - i * 0.09f, 0.35f - 0.075f * i, 0.034f, Pale, 5);

            var earth = DrawEchoStone(root, "Камень земли", new Vector2(-3.48f, -0.18f), Gold, 1, out var earthGlow);
            var water = DrawEchoStone(root, "Камень воды", new Vector2(3.48f, -0.18f), Teal, 2, out var waterGlow);
            var sky = DrawEchoStone(root, "Камень неба", new Vector2(0, 1.11f), new Color32(185, 164, 232, 255), 3, out var skyGlow);
            var treeLight = DrawEchoTree(root);
            var garden = root.gameObject.AddComponent<ShrineGarden>();
            garden.Bind(gate, guide, earth, water, sky, new[] { earthGlow, waterGlow, skyGlow }, treeLight);
            return garden;
        }

        private void DrawArch(Transform gate, Color32 baseColor, Color32 edgeColor)
        {
            SolidBox(gate, new Vector2(-0.56f, 0.21f), new Vector2(0.23f, 0.67f));
            SolidBox(gate, new Vector2(0.56f, 0.21f), new Vector2(0.23f, 0.67f));
            Block(gate, 0, 0.23f, 1.46f, 1.23f, Outline, 2);
            Block(gate, -0.56f, 0.28f, 0.25f, 1.04f, baseColor, 3);
            Block(gate, 0.56f, 0.28f, 0.25f, 1.04f, baseColor, 3);
            Block(gate, 0, 0.75f, 1.38f, 0.24f, edgeColor, 3);
            Block(gate, 0, 0.65f, 1.17f, 0.08f, baseColor, 4);
            Block(gate, 0, -0.26f, 1.31f, 0.10f, edgeColor, 3);
        }

        private void DrawGardenPlant(Transform root, Vector2 position, int seed)
        {
            var bed = Group("Садовая куртина", position, root);
            SolidCircle(bed, 0.40f);
            Shape(bed, disk, 0, -0.05f, 1.13f, 0.74f, Outline, -5);
            Shape(bed, disk, 0, 0.04f, 0.95f, 0.70f, GardenStone, -4);
            var foliage = Group("Ростки", new Vector2(0, 0.15f), bed);
            for (var i = -1; i <= 1; i++)
            {
                Shape(foliage, diamond, i * 0.25f, 0.09f - Mathf.Abs(i) * 0.12f, 0.23f, 0.43f, GardenEdge, -2, i * -28);
                Shape(foliage, diamond, i * 0.18f, 0.23f - Mathf.Abs(i) * 0.15f, 0.10f, 0.17f, GardenLight, -1, i * -28);
            }
            Animate(foliage, 0.045f, 5, 0, 2.0f, seed);
        }

        private Transform DrawEchoStone(Transform root, string name, Vector2 position, Color32 color, int marks,
            out GameObject glow)
        {
            var stone = Group(name, position, root);
            SolidCircle(stone, 0.39f);
            Shadow(stone, 1.12f);
            Block(stone, 0, 0.04f, 0.88f, 0.46f, Outline, 4);
            Block(stone, 0, 0.15f, 0.72f, 0.60f, GardenStone, 5);
            Shape(stone, diamond, 0, 0.45f, 0.55f, 0.48f, GardenEdge, 5);
            for (var i = 0; i < marks; i++)
                Block(stone, 0, 0.10f + 0.096f * i, 0.31f - 0.036f * i, 0.045f, color, 6);

            var flame = Group("Активированный отзвук", new Vector2(0, 0.49f), stone);
            Shape(flame, diamond, 0, 0, 0.37f, 0.47f, color, 7);
            Shape(flame, diamond, 0, 0, 0.17f, 0.23f, Pale, 8);
            Animate(flame, 0.065f, 0, 0.11f, 2.3f, marks * 0.35f);
            glow = flame.gameObject;
            glow.SetActive(false);
            return stone;
        }

        private GameObject DrawEchoTree(Transform root)
        {
            var tree = Group("Дерево отзвуков", new Vector2(0, 2.82f), root);
            SolidBox(tree, new Vector2(0, 0.12f), new Vector2(1.59f, 0.63f));
            Shadow(tree, 2.06f);
            Block(tree, 0, 0.30f, 0.34f, 1.06f, Bark, 4);
            Block(tree, -0.27f, 0.64f, 0.58f, 0.16f, Bark, 4);
            Block(tree, 0.31f, 0.62f, 0.74f, 0.13f, Bark, 4);
            Shape(tree, diamond, -0.52f, 0.79f, 1.11f, 0.68f, GardenStone, 5);
            Shape(tree, diamond, 0.58f, 0.82f, 1.09f, 0.71f, GardenStone, 5);
            Shape(tree, diamond, 0, 0.95f, 1.37f, 1.02f, GardenEdge, 6);

            var crown = Group("Свет кроны", new Vector2(0, 0.90f), tree);
            Shape(crown, disk, 0, 0, 2.42f, 1.55f, new Color32(126, 223, 172, 40), 6);
            Shape(crown, diamond, 0, 0, 0.81f, 0.78f, GardenLight, 7);
            Shape(crown, diamond, 0, 0, 0.36f, 0.38f, Pale, 8);
            for (var side = -1; side <= 1; side += 2)
                Shape(crown, diamond, side * 0.66f, -0.12f, 0.20f, 0.28f, Gold, 7);
            Animate(crown, 0.043f, 0, 0.09f, 2.1f);
            crown.gameObject.SetActive(false);
            return crown.gameObject;
        }
    }
}
