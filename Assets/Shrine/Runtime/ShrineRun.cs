using System;
using UnityEngine;

namespace Palebell
{
    internal enum Outcome { Unresolved, Defeated, Reconciled }
    internal enum Area { Shrine, EchoGarden }

    [Serializable]
    internal sealed class ShrineRun
    {
        public const int SaveVersion = 3;
        public const int GuardianReward = 12;
        public const int EchoStoneCount = 3;
        public const float SpawnY = -3.65f;
        private const int BaseStrength = 3;
        private const int BaseAgility = 2;
        private const int BaseConstitution = 2;
        private const int HealthWithoutConstitution = 16;
        private const int HealthPerConstitution = 2;

        public int version = SaveVersion;
        public int health = HealthWithoutConstitution + BaseConstitution * HealthPerConstitution;
        public bool knowsOath;
        public ShrineItem collected;
        public ShrineItem used;
        public ShrineItem equipped;
        public Outcome outcome;
        public bool litBell;
        public int gold;
        public Area area;
        public int gardenProgress;
        public float x;
        public float y = SpawnY;

        public int Strength => BaseStrength + (IsEquipped(ShrineItem.Blade) ? ShrineItems.BladeStrength : 0);
        public int Agility => BaseAgility + (IsEquipped(ShrineItem.Coat) ? ShrineItems.CoatAgility : 0);
        public int Constitution => BaseConstitution + (IsEquipped(ShrineItem.Coat) ? ShrineItems.CoatConstitution : 0);
        public int MaxHealth => HealthWithoutConstitution + Constitution * HealthPerConstitution;
        public int AttackDamage => 7 + Strength;
        public float Invulnerability => 0.4f + Agility * 0.2f;
        public bool GardenComplete => gardenProgress == EchoStoneCount;

        public event Action Changed;

        public void LearnOath()
        {
            knowsOath = true;
            Changed?.Invoke();
        }

        public bool HasCollected(ShrineItem item)
        {
            return (collected & item) != 0;
        }

        public bool HasItem(ShrineItem item)
        {
            return HasCollected(item) && (used & item) == 0;
        }

        public bool IsEquipped(ShrineItem item)
        {
            return (equipped & item) != 0;
        }

        public void Collect(ShrineItem item)
        {
            collected |= item;
            Changed?.Invoke();
        }

        public bool CanUse(ShrineItem item, bool inBattle)
        {
            return HasItem(item) && (item == ShrineItem.Herb && health < MaxHealth || item == ShrineItem.Ward && inBattle);
        }

        public bool Use(ShrineItem item, bool inBattle)
        {
            if (!CanUse(item, inBattle))
                return false;

            if (item == ShrineItem.Herb)
                health = Mathf.Min(MaxHealth, health + ShrineItems.HerbHealing);
            used |= item;
            Changed?.Invoke();
            return true;
        }

        public bool ToggleEquipment(ShrineItem item)
        {
            if (!HasItem(item) || !ShrineItems.IsGear(item))
                return false;

            equipped ^= item;
            health = Mathf.Min(MaxHealth, health);
            Changed?.Invoke();
            return true;
        }

        public void TakeDamage(int amount)
        {
            health = Mathf.Max(0, health - amount);
            Changed?.Invoke();
        }

        public void RestoreHealth()
        {
            var maximum = MaxHealth;
            if (health == maximum)
                return;

            health = maximum;
            Changed?.Invoke();
        }

        public bool ResolveGuardian(Outcome result)
        {
            if (outcome != Outcome.Unresolved || result == Outcome.Unresolved)
                return false;

            outcome = result;
            gold += GuardianReward;
            Changed?.Invoke();
            return true;
        }

        public bool ActivateEcho(int index)
        {
            if (GardenComplete || index < 0 || index >= EchoStoneCount)
                return false;

            var matches = index == gardenProgress;
            gardenProgress = matches ? gardenProgress + 1 : 0;
            return matches;
        }
    }

    internal static class Checkpoint
    {
        private const string Key = "PalebellShrine.checkpoint";

        [Serializable]
        private sealed class LegacyItems
        {
            public bool pickedHerb = false;
            public bool spentHerb = false;
        }

        public static ShrineRun Read()
        {
            if (!PlayerPrefs.HasKey(Key))
                return null;

            try
            {
                var json = PlayerPrefs.GetString(Key);
                var run = JsonUtility.FromJson<ShrineRun>(json);
                if (run?.version == 1)
                {
                    var legacy = JsonUtility.FromJson<LegacyItems>(json);
                    run.collected = legacy.pickedHerb ? ShrineItem.Herb : ShrineItem.None;
                    run.used = legacy.spentHerb ? ShrineItem.Herb : ShrineItem.None;
                    run.equipped = ShrineItem.None;
                }

                if (run != null && (run.version == 1 || run.version == 2))
                {
                    run.gold = run.outcome == Outcome.Unresolved ? 0 : ShrineRun.GuardianReward;
                    run.area = Area.Shrine;
                    run.gardenProgress = 0;
                    run.version = ShrineRun.SaveVersion;
                }

                if (run == null || run.version != ShrineRun.SaveVersion || run.health <= 0 ||
                    run.health > run.MaxHealth || !Enum.IsDefined(typeof(Outcome), run.outcome) ||
                    (run.collected & ~(ShrineItems.Consumables | ShrineItems.Gear)) != 0 ||
                    (run.used & ~(run.collected & ShrineItems.Consumables)) != 0 ||
                    (run.equipped & ~(run.collected & ShrineItems.Gear)) != 0 ||
                    (run.litBell && run.outcome == Outcome.Unresolved) || run.gold < 0 ||
                    !Enum.IsDefined(typeof(Area), run.area) ||
                    run.gardenProgress < 0 || run.gardenProgress > ShrineRun.EchoStoneCount ||
                    (!run.litBell && (run.area != Area.Shrine || run.gardenProgress != 0)) ||
                    !ShrineWorld.InBounds(run.area, run.x, run.y))
                    return null;
                return run;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static void Write(ShrineRun run, Vector2 position)
        {
            run.x = position.x;
            run.y = position.y;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(run));
            PlayerPrefs.Save();
        }
    }
}
