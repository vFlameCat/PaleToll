using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Palebell.Editor
{
    internal sealed partial class ShrineScene
    {
        private const string Root = "Assets/Shrine";
        private const string ScenePath = Root + "/Scenes/Palebell.unity";

        private static readonly Color32 Outline = new Color32(15, 20, 33, 255);
        private static readonly Color32 Stone = new Color32(65, 77, 102, 255);
        private static readonly Color32 Pale = new Color32(214, 218, 198, 255);
        private static readonly Color32 Gold = new Color32(236, 183, 104, 255);
        private static readonly Color32 Teal = new Color32(113, 220, 183, 255);
        private static readonly Color32 Rose = new Color32(224, 120, 124, 255);

        private Sprite square;
        private Sprite disk;
        private Sprite diamond;

        [MenuItem("Tools/Palebell/Open Shrine")]
        private static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                new ShrineScene().Create();
            else if (EditorSceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath);

            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.in2DMode = true;
                SceneView.lastActiveSceneView.LookAt(Vector3.zero, Quaternion.identity, 8.5f);
            }
        }

        private void Create()
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Geometry");
            AssetDatabase.Refresh();

            square = MakeSprite("Square", (_, _) => true);
            disk = MakeSprite("Disk", (x, y) => x * x + y * y <= 1f);
            diamond = MakeSprite("Diamond", (x, y) => Mathf.Abs(x) + Mathf.Abs(y) <= 1f);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Camera 2D", typeof(Camera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0, 0.1f, -10);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(12, 16, 25, 255);

            DrawRoom(Group("Святилище", Vector2.zero));
            var interactables = Group("Интерактивные объекты", Vector2.zero);
            var player = DrawPlayer(interactables);
            var keeper = DrawKeeper(interactables);
            var herb = DrawHerb(interactables);
            var ward = DrawWard(interactables);
            var blade = DrawBlade(interactables);
            var coat = DrawCoat(interactables);
            var altar = DrawAltar(interactables);
            var guardian = DrawGuardian(interactables);
            var gate = DrawGate(interactables);
            var bell = DrawBell(interactables, out var glow);
            var gardenDoor = DrawGardenDoor(interactables, out var seal, out var doorLight);
            var garden = DrawGarden();

            var game = new GameObject("Игровой поток", typeof(ShrineWorld), typeof(ShrineGame));
            var world = game.GetComponent<ShrineWorld>();
            world.Bind(player, guardian, keeper, herb, ward, blade, coat, altar, bell, gate.gameObject, glow.gameObject);
            world.ConnectGarden(garden, gardenDoor, seal, doorLight);
            game.GetComponent<ShrineGame>().Bind(camera);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Unable to save the Palebell scene.");

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Palebell";
            PlayerSettings.productName = "Palebell Shrine";
            AssetDatabase.SaveAssets();
        }

        private void DrawRoom(Transform room)
        {
            Block(room, 0, 0.05f, 16.65f, 9.48f, Outline, -12);
            var floor = new[] { new Color32(37, 46, 61, 255), new Color32(41, 50, 67, 255), new Color32(45, 54, 72, 255) };
            for (var row = 0; row < 9; row++)
            for (var column = 0; column < 16; column++)
                Block(room, column - 7.5f, row - 4, 0.97f, 0.97f, floor[(row * 7 + column * 11) % floor.Length], -11);

            Block(room, 0, 4.65f, 16.55f, 0.48f, Stone, -9);
            Block(room, 0, 4.86f, 16.55f, 0.08f, Pale, -8);
            SolidBox(room, new Vector2(0, 4.75f), new Vector2(16.55f, 0.37f));
            for (var side = -1; side <= 1; side += 2)
            {
                Block(room, side * 8.16f, 0.03f, 0.38f, 9.5f, Stone, -9);
                Block(room, side * 4.64f, -4.55f, 7.4f, 0.22f, Stone, -9);
                SolidBox(room, new Vector2(side * 8.16f, 0.03f), new Vector2(0.38f, 9.5f));
                SolidBox(room, new Vector2(side * 4.64f, -4.55f), new Vector2(7.4f, 0.22f));
                Block(room, side * 1.1f, -0.75f, 0.045f, 7.46f, new Color32(84, 83, 106, 255), -7);
                for (var row = 0; row < 4; row++)
                {
                    var y = 3.65f - row * 2.45f;
                    var lantern = Group("Настенный фонарь", new Vector2(side * 7.65f, y), room);
                    SolidBox(lantern, new Vector2(0, -0.06f), new Vector2(0.64f, 0.64f));
                    Block(lantern, 0, -0.09f, 0.64f, 0.72f, Outline, -8);
                    Block(lantern, 0, 0, 0.46f, 0.57f, Stone, -7);
                    Block(lantern, 0, -0.13f, 0.30f, 0.07f, Pale, -6);
                    var flame = Group("Огонёк", new Vector2(0, 0.05f), lantern);
                    Shape(flame, disk, 0, 0, 0.42f, 0.39f, new Color32(237, 177, 108, 38), -6);
                    Shape(flame, diamond, 0, 0, 0.15f, 0.2f, Gold, -5);
                    Animate(flame, 0.025f, 5, 0.15f, 3.2f, row + side);
                }

                var pedestal = Group("Каменный постамент", new Vector2(side * 6.18f, 0.44f), room);
                SolidBox(pedestal, Vector2.zero, new Vector2(0.85f, 0.68f));
                Shadow(pedestal, 1.07f);
                Block(pedestal, 0, 0, 0.84f, 0.62f, Outline, -7);
                Block(pedestal, 0, 0.05f, 0.74f, 0.56f, Stone, -6);
                Block(pedestal, 0, 0.23f, 0.68f, 0.08f, Pale, -5);
                Shape(pedestal, diamond, 0, 0.035f, 0.18f, 0.20f, Gold, -5);
            }

            Block(room, 0, -0.7f, 2.1f, 7.5f, new Color32(55, 53, 78, 255), -9);
            for (var step = 0; step < 3; step++)
                Block(room, 0, 2.81f + step * 0.22f, 3.65f - step * 0.43f, 0.16f, Stone, -7);

            for (var index = -4; index <= 4; index++)
            {
                Shape(room, diamond, index * 1.63f, 3.3f, 0.2f, 0.2f, Stone, -8);
                Shape(room, diamond, index * 1.63f, -2.95f, 0.14f, 0.14f, Stone, -8);
            }

            var entrance = Group("Вход", new Vector2(0, -4.25f), room);
            Shape(entrance, diamond, 0, 0.12f, 0.47f, 0.36f, Stone, -6);
            Block(entrance, 0, -0.2f, 1.9f, 0.15f, Gold, -6);
        }

        private ShrineWalker DrawPlayer(Transform parent)
        {
            var actor = Group("Герой", new Vector2(0, -3.65f), parent);
            actor.gameObject.layer = 2;
            var hitbox = SolidCircle(actor, ShrineWorld.HeroRadius);
            hitbox.isTrigger = true;
            Shadow(actor, 0.77f);
            var torso = Group("Путник", Vector2.zero, actor);
            var left = Group("Левая нога", new Vector2(-0.15f, -0.075f), torso);
            var right = Group("Правая нога", new Vector2(0.15f, -0.075f), torso);
            Block(left, 0, 0, 0.18f, 0.22f, Outline, 10);
            Block(left, 0, -0.08f, 0.20f, 0.08f, Stone, 11);
            Block(right, 0, 0, 0.18f, 0.22f, Outline, 10);
            Block(right, 0, -0.08f, 0.20f, 0.08f, Stone, 11);
            Block(torso, 0, 0.17f, 0.59f, 0.55f, Outline, 10);
            Block(torso, -0.02f, 0.18f, 0.48f, 0.48f, new Color32(62, 151, 148, 255), 11);
            Block(torso, -0.10f, 0.20f, 0.26f, 0.42f, Teal, 12);
            Block(torso, 0, 0.095f, 0.52f, 0.075f, Outline, 13);
            Block(torso, 0.055f, 0.095f, 0.12f, 0.08f, Gold, 14);
            var leftArm = Group("Левая рука", new Vector2(-0.28f, 0.20f), torso);
            var rightArm = Group("Правая рука", new Vector2(0.26f, 0.17f), torso);
            Block(leftArm, 0, 0, 0.16f, 0.26f, Stone, 12);
            Block(leftArm, 0, -0.08f, 0.11f, 0.09f, Pale, 13);
            Block(rightArm, 0, 0, 0.15f, 0.25f, Stone, 12);
            Block(rightArm, 0, -0.08f, 0.11f, 0.09f, Pale, 13);

            var front = Group("Лицом вниз", new Vector2(0, 0.49f), torso);
            Block(front, 0, 0, 0.46f, 0.39f, Outline, 15);
            Block(front, 0, -0.015f, 0.36f, 0.28f, Pale, 16);
            Block(front, 0, 0.13f, 0.39f, 0.11f, Stone, 17);
            Block(front, -0.09f, -0.017f, 0.065f, 0.064f, Outline, 17);
            Block(front, 0.09f, -0.017f, 0.065f, 0.064f, Outline, 17);

            var back = Group("Спиной вверх", new Vector2(0, 0.49f), torso);
            Block(back, 0, 0, 0.46f, 0.39f, Outline, 15);
            Block(back, 0, 0.028f, 0.38f, 0.32f, Stone, 16);
            Block(back, 0, 0.02f, 0.056f, 0.26f, Pale, 17);
            Block(back, 0, -0.125f, 0.34f, 0.07f, Teal, 17);
            Block(back, 0, -0.27f, 0.34f, 0.18f, Outline, 14);
            Block(back, 0, -0.255f, 0.27f, 0.12f, Stone, 15);
            Block(back, 0, -0.26f, 0.072f, 0.072f, Gold, 16);

            var side = Group("Лицом вбок", new Vector2(0, 0.49f), torso);
            Block(side, 0.02f, 0, 0.42f, 0.35f, Outline, 15);
            Block(side, 0.02f, 0.01f, 0.36f, 0.28f, Pale, 16);
            Block(side, -0.035f, 0.125f, 0.27f, 0.09f, Stone, 17);
            Block(side, 0.08f, 0.01f, 0.12f, 0.07f, Outline, 18);

            var sword = Group("Клинок в руке", new Vector2(0.10f, 0.07f), rightArm);
            sword.localRotation = Quaternion.Euler(0, 0, -13);
            DrawSwordShape(sword, 16);
            var coat = Group("Плащ на плечах", Vector2.zero, torso);
            Block(coat, -0.14f, 0.25f, 0.39f, 0.30f, new Color32(126, 91, 126, 255), 12);
            Block(coat, -0.27f, 0.04f, 0.16f, 0.30f, new Color32(180, 119, 142, 255), 13);
            Block(coat, -0.075f, 0.35f, 0.11f, 0.08f, Gold, 14);
            sword.gameObject.SetActive(false);
            coat.gameObject.SetActive(false);
            back.gameObject.SetActive(false);
            side.gameObject.SetActive(false);
            var walker = actor.gameObject.AddComponent<ShrineWalker>();
            walker.Bind(torso, left, right, leftArm, rightArm, front.gameObject, back.gameObject, side.gameObject,
                sword.gameObject, coat.gameObject);
            return walker;
        }

        private Transform DrawKeeper(Transform parent)
        {
            var actor = Group("Хранительница Мира", new Vector2(-3.8f, -1.32f), parent);
            SolidCircle(actor, 0.27f);
            Shadow(actor, 0.9f);
            var figure = Group("Фигура Миры", Vector2.zero, actor);
            Block(figure, 0, 0.16f, 0.62f, 0.57f, Outline, 9);
            Block(figure, 0, 0.19f, 0.55f, 0.59f, Stone, 10);
            Block(figure, 0, 0.16f, 0.10f, 0.48f, Gold, 11);
            Block(figure, 0.21f, 0.23f, 0.12f, 0.32f, Pale, 11);
            Block(figure, -0.37f, 0.28f, 0.07f, 0.67f, new Color32(141, 107, 89, 255), 11);
            Shape(figure, diamond, -0.37f, 0.65f, 0.17f, 0.17f, Teal, 12);
            Shape(figure, disk, 0, 0.53f, 0.53f, 0.48f, Gold, 12);
            Block(figure, 0.02f, 0.49f, 0.33f, 0.15f, Pale, 13);
            Block(figure, 0.08f, 0.51f, 0.12f, 0.06f, Outline, 14);
            Animate(figure, 0.03f, 1.5f, 0, 2.2f);
            return actor;
        }

        private Transform DrawHerb(Transform parent)
        {
            var plant = Group("Лунолист", new Vector2(3.8f, -1.32f), parent);
            SolidCircle(plant, 0.22f);
            Shadow(plant, 0.73f);
            Block(plant, 0, 0.13f, 0.07f, 0.36f, Teal, 6);
            var leaves = Group("Листья", new Vector2(0, 0.25f), plant);
            Shape(leaves, diamond, -0.14f, -0.03f, 0.37f, 0.25f, Teal, 7, 24);
            Shape(leaves, diamond, 0.15f, 0.03f, 0.36f, 0.23f, Teal, 7, -24);
            Shape(leaves, diamond, 0, 0.26f, 0.18f, 0.27f, Pale, 8);
            Animate(leaves, 0.018f, 8, 0.04f, 2.4f);
            return plant;
        }

        private Transform DrawWard(Transform parent)
        {
            var item = Group("Оберег", new Vector2(2.62f, -2.57f), parent);
            SolidCircle(item, 0.19f);
            Shadow(item, 0.67f);
            var symbol = Group("Печать", new Vector2(0, 0.23f), item);
            Shape(symbol, diamond, 0, 0, 0.47f, 0.56f, Outline, 5);
            Shape(symbol, diamond, 0, 0, 0.37f, 0.46f, Gold, 6);
            Shape(symbol, diamond, 0, 0, 0.21f, 0.26f, Stone, 7);
            Shape(symbol, diamond, 0, 0, 0.12f, 0.16f, Pale, 8);
            Animate(symbol, 0.065f, 8, 0.05f, 2.6f);
            return item;
        }

        private Transform DrawBlade(Transform parent)
        {
            var item = Group("Клинок звонаря", new Vector2(-4.75f, 0.53f), parent);
            SolidCircle(item, 0.20f);
            Shadow(item, 0.75f);
            var blade = Group("Клинок", new Vector2(0, 0.08f), item);
            blade.localRotation = Quaternion.Euler(0, 0, -24);
            DrawSwordShape(blade, 6);
            Animate(blade, 0.052f, 5, 0, 2.7f, 0.7f);
            return item;
        }

        private void DrawSwordShape(Transform group, int order)
        {
            Block(group, 0, 0.23f, 0.17f, 0.46f, Outline, order);
            Block(group, 0, 0.25f, 0.116f, 0.35f, Pale, order + 1);
            Block(group, -0.035f, 0.25f, 0.02f, 0.31f, Stone, order + 2);
            Shape(group, diamond, 0, 0.44f, 0.12f, 0.18f, Pale, order + 2);
            Block(group, 0, 0.058f, 0.28f, 0.08f, Gold, order + 2);
            Block(group, 0, -0.026f, 0.08f, 0.13f, Gold, order + 1);
        }

        private Transform DrawCoat(Transform parent)
        {
            var item = Group("Стёганый плащ", new Vector2(4.75f, 0.50f), parent);
            SolidCircle(item, 0.22f);
            Shadow(item, 0.76f);
            var drape = Group("Ткань", new Vector2(0, 0.19f), item);
            Block(drape, 0, 0, 0.55f, 0.39f, Outline, 5);
            Block(drape, 0, 0, 0.47f, 0.32f, new Color32(156, 100, 134, 255), 6);
            Block(drape, -0.12f, 0, 0.06f, 0.29f, Rose, 7);
            Block(drape, 0.12f, 0, 0.06f, 0.29f, Rose, 7);
            Shape(drape, diamond, 0, 0.15f, 0.16f, 0.16f, Gold, 8);
            Animate(drape, 0.055f, 6, 0, 2.4f, 1.8f);
            return item;
        }

        private Transform DrawAltar(Transform parent)
        {
            var altar = Group("Алтарь сохранения", new Vector2(0, -0.12f), parent);
            SolidBox(altar, new Vector2(0, 0.1f), new Vector2(0.85f, 0.51f));
            Shadow(altar, 1.01f);
            Block(altar, 0, 0.10f, 0.84f, 0.49f, Stone, 3);
            Block(altar, 0, 0.28f, 0.9f, 0.10f, Pale, 4);
            Block(altar, 0, -0.02f, 0.71f, 0.07f, Outline, 4);
            var light = Group("Руна алтаря", new Vector2(0, 0.52f), altar);
            Shape(light, diamond, 0, 0, 0.35f, 0.43f, Gold, 5);
            Shape(light, diamond, 0, 0, 0.14f, 0.20f, Pale, 6);
            Animate(light, 0.06f, 0, 0.08f, 2.4f);
            return altar;
        }

        private Transform DrawGuardian(Transform parent)
        {
            var actor = Group("Каменный страж", new Vector2(0, 1.73f), parent);
            SolidBox(actor, new Vector2(0, 0.18f), new Vector2(1.48f, 0.83f));
            Shadow(actor, 1.7f);
            var body = Group("Каменная броня", Vector2.zero, actor);
            Block(body, 0, 0.29f, 1.13f, 0.86f, Outline, 9);
            Block(body, 0, 0.29f, 1.02f, 0.84f, Stone, 10);
            Block(body, -0.64f, 0.31f, 0.34f, 0.64f, Pale, 9);
            Block(body, 0.64f, 0.31f, 0.34f, 0.64f, Stone, 9);
            Block(body, 0.64f, 0.51f, 0.31f, 0.16f, Pale, 10);
            Block(body, -0.1f, 0.51f, 0.82f, 0.11f, Pale, 11);
            Block(body, -0.09f, 0.09f, 0.78f, 0.12f, Outline, 11);
            Block(body, 0, 0.81f, 0.72f, 0.53f, Stone, 11);
            Block(body, 0, 0.99f, 0.63f, 0.11f, Pale, 12);
            Block(body, 0, 0.78f, 0.56f, 0.16f, Outline, 12);
            Block(body, -0.13f, 0.78f, 0.12f, 0.085f, Rose, 13);
            Block(body, 0.13f, 0.78f, 0.12f, 0.085f, Rose, 13);
            Shape(body, diamond, 0, 0.32f, 0.36f, 0.4f, Outline, 11);
            Shape(body, diamond, 0, 0.32f, 0.25f, 0.31f, Rose, 12);
            Animate(body, 0.036f, 1.0f, 0, 1.8f);
            return actor;
        }

        private Transform DrawGate(Transform parent)
        {
            var gate = Group("Руническая преграда", new Vector2(0, 2.7f), parent);
            SolidBox(gate, Vector2.zero, new Vector2(16.0f, 0.12f));
            Block(gate, 0, 0, 15.65f, 0.08f, Rose, 1);
            for (var index = -7; index <= 7; index++)
            {
                var glyph = Group("Руна преграды", new Vector2(index, 0), gate);
                Shape(glyph, diamond, 0, 0, 0.26f, 0.25f, Rose, 2);
                Animate(glyph, 0.03f, 0, 0.26f, 3.1f, index * 0.5f);
            }
            return gate;
        }

        private Transform DrawBell(Transform parent, out Transform glow)
        {
            var bell = Group("Колокол", new Vector2(0, 3.86f), parent);
            SolidBox(bell, new Vector2(0, 0.12f), new Vector2(1.93f, 0.65f));
            Shadow(bell, 2.05f);
            Block(bell, 0, -0.08f, 2.0f, 0.36f, Stone, 3);
            Block(bell, -0.83f, 0.31f, 0.24f, 1.12f, Pale, 5);
            Block(bell, 0.83f, 0.31f, 0.24f, 1.12f, Pale, 5);
            Block(bell, 0, 0.86f, 1.89f, 0.21f, Pale, 5);
            var metal = Group("Чаша колокола", new Vector2(0, 0.70f), bell);
            Block(metal, 0, -0.21f, 0.68f, 0.50f, Gold, 6);
            Block(metal, -0.19f, -0.21f, 0.12f, 0.42f, Pale, 7);
            Block(metal, 0.22f, -0.21f, 0.12f, 0.42f, new Color32(178, 116, 77, 255), 7);
            Block(metal, 0, -0.50f, 0.92f, 0.16f, Gold, 8);
            Block(metal, 0, -0.51f, 0.72f, 0.055f, Pale, 9);
            Shape(metal, disk, 0, -0.63f, 0.13f, 0.13f, Gold, 7);
            Animate(metal, 0, 3.5f, 0, 1.9f);
            glow = Group("Свет колокола", Vector2.zero, bell);
            Shape(glow, disk, 0, 0.16f, 2.7f, 1.9f, new Color32(247, 185, 81, 77), 2);
            Shape(glow, diamond, 0, 0.42f, 0.38f, 0.41f, Pale, 10);
            Animate(glow, 0.035f, 0, 0.14f, 2.7f);
            glow.gameObject.SetActive(false);
            return bell;
        }

        private Sprite MakeSprite(string name, Func<float, float, bool> inside)
        {
            var path = Root + "/Geometry/" + name + ".png";
            if (!File.Exists(path))
            {
                const int size = 16;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                    pixels[x + y * size] = inside((x + 0.5f) * 2f / size - 1f, (y + 0.5f) * 2f / size - 1f)
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(0, 0, 0, 0);
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = size;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Transform Group(string name, Vector2 position, Transform parent = null)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }

        private void Shadow(Transform group, float width)
        {
            Shape(group, disk, 0, -0.09f, width, width * 0.28f, Outline, 0);
        }

        private void Block(Transform group, float x, float y, float w, float h, Color32 color, int order)
        {
            Shape(group, square, x, y, w, h, color, order);
        }

        private static void SolidBox(Transform target, Vector2 center, Vector2 size)
        {
            var collider = target.gameObject.AddComponent<BoxCollider2D>();
            collider.offset = center;
            collider.size = size;
        }

        private static CircleCollider2D SolidCircle(Transform target, float radius)
        {
            var collider = target.gameObject.AddComponent<CircleCollider2D>();
            collider.radius = radius;
            return collider;
        }

        private static void Animate(Transform target, float lift, float sway, float pulse, float speed, float phase = 0)
        {
            target.gameObject.AddComponent<ShrineMotion>().Bind(lift, sway, pulse, speed, phase);
        }

        private static void Shape(Transform group, Sprite sprite, float x, float y, float w, float h, Color32 color, int order, float rotation = 0)
        {
            var element = Group(sprite.name, new Vector2(x, y), group);
            element.localScale = new Vector3(w, h, 1);
            element.localRotation = Quaternion.Euler(0, 0, rotation);
            var renderer = element.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
        }
    }
}
