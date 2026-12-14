using System;

namespace Palebell
{
    [Flags]
    internal enum ShrineItem { None = 0, Herb = 1, Ward = 2, Blade = 4, Coat = 8 }

    internal static class ShrineItems
    {
        public const ShrineItem Consumables = ShrineItem.Herb | ShrineItem.Ward;
        public const ShrineItem Gear = ShrineItem.Blade | ShrineItem.Coat;
        public const int HerbHealing = 8;
        public const int BladeStrength = 2;
        public const int CoatAgility = 1;
        public const int CoatConstitution = 2;

        public static readonly ShrineItem[] All = { ShrineItem.Herb, ShrineItem.Ward, ShrineItem.Blade, ShrineItem.Coat };

        public static string Name(ShrineItem item)
        {
            return item switch
            {
                ShrineItem.Herb => "Лунолист",
                ShrineItem.Ward => "Оберег",
                ShrineItem.Blade => "Клинок звонаря",
                ShrineItem.Coat => "Стёганый плащ",
                _ => throw new ArgumentOutOfRangeException(nameof(item))
            };
        }

        public static string Description(ShrineItem item)
        {
            return item switch
            {
                ShrineItem.Herb => $"Восстанавливает до {HerbHealing} ОЗ. Можно использовать в бою и в святилище.",
                ShrineItem.Ward => "Поглощает первое попадание в следующей волне. Расходник для боя.",
                ShrineItem.Blade => $"Экипировка. Сила +{BladeStrength}. Удар наносит больше урона.",
                ShrineItem.Coat => $"Экипировка. Ловкость +{CoatAgility}, телосложение +{CoatConstitution}.",
                _ => throw new ArgumentOutOfRangeException(nameof(item))
            };
        }

        public static bool IsGear(ShrineItem item)
        {
            return item == ShrineItem.Blade || item == ShrineItem.Coat;
        }
    }
}
