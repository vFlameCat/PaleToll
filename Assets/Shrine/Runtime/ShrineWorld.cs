using UnityEngine;

namespace Palebell
{
    internal enum Target { None, Keeper, Herb, Ward, Blade, Coat, Altar, Guardian, Bell, GardenEntrance, GardenExit, Inscription, EarthStone, WaterStone, SkyStone }

    public sealed class ShrineWorld : MonoBehaviour
    {
        private const float EdgeX = 7.6f;
        private const float South = -4.15f;
        private const float North = 4.55f;
        private const float GardenEdge = 5.73f;
        private const float GardenSouth = -3.73f;
        private const float GardenNorth = 3.65f;
        public const float HeroRadius = 0.25f;
        internal const float InteractionRadiusSquared = 1.30f * 1.30f;
        private const float Skin = 0.015f;

        [SerializeField] private Transform hero;
        [SerializeField] private ShrineWalker walker;
        [SerializeField] private Transform guardian;
        [SerializeField] private Transform keeper;
        [SerializeField] private Transform herb;
        [SerializeField] private Transform ward;
        [SerializeField] private Transform blade;
        [SerializeField] private Transform coat;
        [SerializeField] private Transform altar;
        [SerializeField] private Transform bell;
        [SerializeField] private GameObject barrier;
        [SerializeField] private GameObject litBell;
        [SerializeField] private ShrineGarden garden;
        [SerializeField] private Transform gardenDoor;
        [SerializeField] private GameObject gardenDoorSeal;
        [SerializeField] private GameObject gardenDoorLight;

        private Area area;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private readonly Collider2D[] overlaps = new Collider2D[1];
        private readonly ContactFilter2D solids = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = Physics2D.DefaultRaycastLayers,
            useTriggers = false
        };

        public Vector3 Position => hero.position;
        internal Vector2 LocalPosition => new Vector2(hero.position.x - CenterX, hero.position.y);
        internal float CenterX => area == Area.EchoGarden ? garden.transform.position.x : 0f;

        public void Bind(ShrineWalker player, Transform sentry, Transform witness, Transform leaf, Transform talisman,
            Transform sword, Transform cloak, Transform checkpoint, Transform exitBell, GameObject gate, GameObject glow)
        {
            walker = player;
            hero = player.transform;
            guardian = sentry;
            keeper = witness;
            herb = leaf;
            ward = talisman;
            blade = sword;
            coat = cloak;
            altar = checkpoint;
            bell = exitBell;
            barrier = gate;
            litBell = glow;
        }

        public void ConnectGarden(ShrineGarden secondRoom, Transform entrance, GameObject seal, GameObject openLight)
        {
            garden = secondRoom;
            gardenDoor = entrance;
            gardenDoorSeal = seal;
            gardenDoorLight = openLight;
        }

        internal static bool InBounds(Area location, float x, float y)
        {
            var gardenBounds = location == Area.EchoGarden;
            var edge = gardenBounds ? GardenEdge : EdgeX;
            return x >= -edge && x <= edge && y >= (gardenBounds ? GardenSouth : South) &&
                y <= (gardenBounds ? GardenNorth : North);
        }

        internal void Restore(ShrineRun run)
        {
            area = run.area;
            Refresh(run);
            var position = Clamp(new Vector2(CenterX + run.x, run.y));
            if (area == Area.Shrine && run.outcome == Outcome.Unresolved && position.y >= barrier.transform.position.y)
                position.y = barrier.transform.position.y - HeroRadius - 0.14f;

            hero.position = FindWalkable(position);
            walker.ResetMotion();
        }

        internal void Travel(ShrineRun run, Area destination)
        {
            run.area = destination;
            run.x = destination == Area.EchoGarden ? 0f : gardenDoor.position.x;
            run.y = destination == Area.EchoGarden ? -2.94f : gardenDoor.position.y - 0.96f;
            Restore(run);
        }

        internal void Refresh(ShrineRun run)
        {
            herb.gameObject.SetActive(!run.HasCollected(ShrineItem.Herb));
            ward.gameObject.SetActive(!run.HasCollected(ShrineItem.Ward));
            blade.gameObject.SetActive(!run.HasCollected(ShrineItem.Blade));
            coat.gameObject.SetActive(!run.HasCollected(ShrineItem.Coat));
            guardian.gameObject.SetActive(run.outcome == Outcome.Unresolved);
            barrier.SetActive(run.outcome == Outcome.Unresolved);
            litBell.SetActive(run.litBell);
            gardenDoorSeal.SetActive(!run.litBell);
            gardenDoorLight.SetActive(run.litBell);
            garden.Refresh(run);
            RefreshEquipment(run);
            Physics2D.SyncTransforms();
        }

        internal void RefreshEquipment(ShrineRun run)
        {
            walker.ShowEquipment(run.IsEquipped(ShrineItem.Blade), run.IsEquipped(ShrineItem.Coat));
        }

        internal void Move(Vector2 input, float delta)
        {
            if (input.sqrMagnitude == 0)
                return;

            var motion = input * (4.4f * Mathf.Min(delta, 0.05f));
            Vector2 position = hero.position;
            position = Slide(position, Vector2.right * motion.x);
            position = Slide(position, Vector2.up * motion.y);
            hero.position = Clamp(position);
        }

        private Vector2 Slide(Vector2 origin, Vector2 motion)
        {
            var distance = motion.magnitude;
            if (distance <= Mathf.Epsilon)
                return origin;

            var direction = motion / distance;
            var count = Physics2D.CircleCast(origin, HeroRadius, direction, solids, hits, distance + Skin);
            for (var index = 0; index < count; index++)
                if (Vector2.Dot(hits[index].normal, direction) < -0.01f)
                    distance = Mathf.Min(distance, Mathf.Max(0, hits[index].distance - Skin));

            return origin + direction * distance;
        }

        private Vector2 FindWalkable(Vector2 position)
        {
            if (Physics2D.OverlapCircle(position, HeroRadius, solids, overlaps) == 0)
                return position;

            for (var ring = 1; ring <= 8; ring++)
            for (var direction = 0; direction < 12; direction++)
            {
                var angle = direction * (Mathf.PI / 6f);
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ring * 0.15f;
                var candidate = Clamp(position + offset);
                if (Physics2D.OverlapCircle(candidate, HeroRadius, solids, overlaps) == 0)
                    return candidate;
            }

            return new Vector2(CenterX, area == Area.EchoGarden ? -2.94f : ShrineRun.SpawnY);
        }

        private Vector2 Clamp(Vector2 position)
        {
            var gardenBounds = area == Area.EchoGarden;
            var edge = gardenBounds ? GardenEdge : EdgeX;
            var center = CenterX;
            return new Vector2(Mathf.Clamp(position.x, center - edge, center + edge),
                Mathf.Clamp(position.y, gardenBounds ? GardenSouth : South, gardenBounds ? GardenNorth : North));
        }

        internal Target Nearest()
        {
            if (area == Area.EchoGarden)
                return garden.Nearest(hero.position);

            var nearest = Target.None;
            var best = InteractionRadiusSquared;
            Vector2 player = hero.position;
            Consider(player, Target.Keeper, keeper, ref nearest, ref best);
            Consider(player, Target.Altar, altar, ref nearest, ref best);
            Consider(player, Target.Herb, herb, ref nearest, ref best);
            Consider(player, Target.Ward, ward, ref nearest, ref best);
            Consider(player, Target.Blade, blade, ref nearest, ref best);
            Consider(player, Target.Coat, coat, ref nearest, ref best);
            Consider(player, Target.Guardian, guardian, ref nearest, ref best);
            if (!barrier.activeSelf)
            {
                Consider(player, Target.Bell, bell, ref nearest, ref best);
                Consider(player, Target.GardenEntrance, gardenDoor, ref nearest, ref best);
            }
            return nearest;
        }

        internal static void Consider(Vector2 player, Target target, Transform point, ref Target nearest, ref float best)
        {
            if (!point.gameObject.activeSelf)
                return;
            var distance = (player - (Vector2)point.position).sqrMagnitude;
            if (distance > best)
                return;

            best = distance;
            nearest = target;
        }
    }
}
