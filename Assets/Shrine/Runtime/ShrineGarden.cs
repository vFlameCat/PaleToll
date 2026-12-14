using UnityEngine;

namespace Palebell
{
    public sealed class ShrineGarden : MonoBehaviour
    {
        [SerializeField] private Transform returnGate;
        [SerializeField] private Transform inscription;
        [SerializeField] private Transform earthStone;
        [SerializeField] private Transform waterStone;
        [SerializeField] private Transform skyStone;
        [SerializeField] private GameObject[] litStones;
        [SerializeField] private GameObject litTree;

        public void Bind(Transform gate, Transform guide, Transform earth, Transform water,
            Transform sky, GameObject[] lights, GameObject treeLight)
        {
            returnGate = gate;
            inscription = guide;
            earthStone = earth;
            waterStone = water;
            skyStone = sky;
            litStones = lights;
            litTree = treeLight;
        }

        internal void Refresh(ShrineRun run)
        {
            for (var index = 0; index < litStones.Length; index++)
                litStones[index].SetActive(index < run.gardenProgress);

            litTree.SetActive(run.GardenComplete);
        }

        internal Target Nearest(Vector2 player)
        {
            var nearest = Target.None;
            var best = ShrineWorld.InteractionRadiusSquared;
            ShrineWorld.Consider(player, Target.GardenExit, returnGate, ref nearest, ref best);
            ShrineWorld.Consider(player, Target.Inscription, inscription, ref nearest, ref best);
            ShrineWorld.Consider(player, Target.EarthStone, earthStone, ref nearest, ref best);
            ShrineWorld.Consider(player, Target.WaterStone, waterStone, ref nearest, ref best);
            ShrineWorld.Consider(player, Target.SkyStone, skyStone, ref nearest, ref best);
            return nearest;
        }
    }
}
