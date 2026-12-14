using UnityEngine;

namespace Palebell
{
    public sealed partial class ShrineGame
    {
        private static readonly string[] TitleLabels = { "Продолжить", "Новая игра", "Выйти" };
        private static readonly string[] BattleLabels = { "Удар", "Действия", "Инвентарь", "Пощада" };
        private static readonly string[] ActionLabels =
        {
            "Опустить оружие",
            "Выслушать стража",
            "«Я только зажгу колокол»",
            "Произнести клятву"
        };

        private void OnGUI()
        {
            if (ui == null)
                return;

            var title = phase == Phase.Title || phase == Phase.ConfirmNew;
            ui.Begin(title);
            switch (phase)
            {
                case Phase.Title:
                case Phase.ConfirmNew:
                    DrawTitle();
                    break;
                case Phase.Explore:
                    DrawObjective();
                    DrawExplore();
                    break;
                case Phase.Dialogue:
                    DrawObjective();
                    DrawDialogue();
                    break;
                case Phase.Inventory:
                    DrawInventory(inBattle: false);
                    break;
                case Phase.BattleInventory:
                    DrawInventory(inBattle: true);
                    break;
                case Phase.Choose:
                case Phase.Actions:
                case Phase.Dodge:
                    DrawBattle();
                    break;
                case Phase.Pause:
                    DrawObjective();
                    DrawPause();
                    break;
                case Phase.Lost:
                    DrawLost();
                    break;
                case Phase.Victory:
                    DrawVictory();
                    break;
            }
            ui.Finish();
        }

        private void DrawTitle()
        {
            ui.TitleBackdrop();
            ui.Text(140, 143, 680, 66, "Бледный звон", ShrineUi.Type.TitleCenter);
            ui.Text(177, 209, 606, 35, "Зажги колокол и верни дорогу сквозь туман.", ShrineUi.Type.CopyCenter);
            if (phase == Phase.ConfirmNew)
            {
                ui.Panel(new Rect(256, 270, 448, 131));
                ui.Text(275, 284, 410, 43, "Предыдущее сохранение будет заменено.", ShrineUi.Type.CopyCenter);
                if (ui.Button(275, 339, 195, 40, "Отмена", !confirmReplace))
                    phase = Phase.Title;
                if (ui.Button(490, 339, 195, 40, "Начать заново", confirmReplace))
                    StartNew();
                return;
            }

            for (var index = 0; index < TitleLabels.Length; index++)
            {
                var choice = (TitleCommand)index;
                if (ui.Button(330, 259 + index * 49, 300, 41, TitleLabels[index],
                    selectedTitle == index, choice != TitleCommand.Continue || saved != null))
                    SelectTitle(choice);
            }
        }

        private void DrawObjective()
        {
            ui.Panel(new Rect(664, 18, 274, 66));
            var inGarden = run.area == Area.EchoGarden;
            ui.Text(680, 25, 242, 22, inGarden ? "САД ОТЗВУКОВ" : "СВЯТИЛИЩЕ", ShrineUi.Type.Label);
            var objective = inGarden
                ? (run.GardenComplete ? "Дерево пробудилось" : $"Камни эха  {run.gardenProgress}/{ShrineRun.EchoStoneCount}")
                : run.litBell ? "Найди проход в сад" : run.outcome == Outcome.Unresolved ? "Доберись до стража" : "Зажги колокол";
            ui.Text(680, 49, 242, 22, objective, ShrineUi.Type.Copy);
        }

        private void DrawExplore()
        {
            var target = world.Nearest();
            var item = ItemAt(target);
            var hint = target switch
            {
                Target.Keeper => "Поговорить с хранительницей",
                Target.Altar => "Восстановить здоровье и сохраниться",
                Target.Guardian => "Подойти к стражу",
                Target.Bell => run.litBell ? "Осмотреть колокол" : "Зажечь колокол",
                Target.GardenEntrance => run.litBell ? "Войти в Сад отзвуков" : "Осмотреть запечатанный проход",
                Target.GardenExit => "Вернуться в святилище",
                Target.Inscription => "Прочитать табличку",
                Target.EarthStone => "Коснуться камня земли",
                Target.WaterStone => "Коснуться камня воды",
                Target.SkyStone => "Коснуться камня неба",
                _ => item == ShrineItem.None ? null : $"Подобрать · {ShrineItems.Name(item)}"
            };

            ui.Panel(new Rect(170, 459, 620, 43));
            var guidance = run.area == Area.EchoGarden && !run.GardenComplete
                ? "Камни ждут нужного порядка. Прочитай табличку."
                : "Подойди к объекту, чтобы взаимодействовать";
            ui.Text(188, 465, 584, 30, hint ?? guidance, ShrineUi.Type.Center);
            DrawNotice(414);
        }

        private void DrawDialogue()
        {
            ui.Panel(new Rect(126, 374, 708, 144));
            var lines = DialogueLines;
            var speaker = dialogueTarget == Target.Inscription ? "КАМЕННАЯ ТАБЛИЧКА" : "ХРАНИТЕЛЬНИЦА МИРА";
            ui.Text(148, 382, 660, 26, speaker, ShrineUi.Type.Label);
            ui.Text(148, 414, 660, 48, lines[line], ShrineUi.Type.Copy);
            if (ui.Button(633, 467, 179, 36, line == lines.Length - 1 ? "Закрыть" : "Далее", true))
                AdvanceDialogue();
        }

        private void DrawInventory(bool inBattle)
        {
            ui.Shade();
            var panel = inBattle ? new Rect(166, 112, 628, 316) : new Rect(166, 70, 628, 400);
            ui.Panel(panel);
            ui.Text(190, panel.y + 13, 580, 42, inBattle ? "Предметы для боя" : "Инвентарь", ShrineUi.Type.Heading);
            if (inBattle)
            {
                DrawItems(179, inBattle: true);
            }
            else
            {
                if (ui.Button(190, 133, 282, 43, "Предметы", inventoryTab == InventoryTab.Items))
                    inventoryTab = InventoryTab.Items;
                if (ui.Button(484, 133, 286, 43, "Характеристики", inventoryTab == InventoryTab.Character))
                    inventoryTab = InventoryTab.Character;

                if (inventoryTab == InventoryTab.Items)
                    DrawItems(193, inBattle: false);
                else
                    DrawCharacter();
            }

            var footer = panel.yMax - 53;
            ui.DrawDivider(190, footer - 13, 580);
            if (ui.Button(583, footer, 187, 37, inBattle ? "К бою" : "Закрыть"))
                CloseInventory();

            DrawNotice(473);
        }

        private void DrawItems(float y, bool inBattle)
        {
            var items = VisibleItems;
            if (items.Count == 0)
            {
                ui.Text(190, y + 13, 580, 44, inBattle ? "Нет подходящих расходников." : "Инвентарь пуст.", ShrineUi.Type.Copy);
                return;
            }

            selectedItem = Mathf.Clamp(selectedItem, 0, items.Count - 1);
            for (var index = 0; index < items.Count; index++)
            {
                var name = ShrineItems.Name(items[index]);
                if (run.IsEquipped(items[index]))
                    name += "  ✓";
                else if (!ShrineItems.IsGear(items[index]))
                    name += "  ×1";
                if (ui.Button(190, y + index * 42, 226, 36, name, selectedItem == index))
                    selectedItem = index;
            }

            var item = items[selectedItem];
            var gear = ShrineItems.IsGear(item);
            var equipped = run.IsEquipped(item);
            var active = gear || run.CanUse(item, inBattle);
            var label = gear ? (equipped ? "Снять" : "Экипировать") : "Использовать";
            var hint = inBattle ? "Использование расходует ход." : item switch
            {
                ShrineItem.Herb when !active => "Здоровье уже полное.",
                ShrineItem.Ward => "Применяется во время боя.",
                _ when equipped => "Экипировано",
                _ => ""
            };
            ui.Panel(new Rect(431, y, 339, 166));
            ui.Text(445, y + 7, 311, 35, ShrineItems.Name(item), ShrineUi.Type.Heading);
            ui.Text(445, y + 42, 311, 55, ShrineItems.Description(item), ShrineUi.Type.Copy);
            ui.Text(445, y + 96, 311, 20, hint, ShrineUi.Type.Small);
            if (ui.Button(445, y + 121, 311, 34, label, active, active))
                UseInventoryItem(item);
        }

        private void DrawCharacter()
        {
            ui.Text(190, 198, 580, 35, healthText, ShrineUi.Type.Heading);
            ui.Text(615, 198, 155, 35, $"ЗОЛОТО  {run.gold}", ShrineUi.Type.Label);
            ui.Bar(190, 240, 580, 8, run.health / (float)run.MaxHealth, ShrineUi.Teal);
            ui.Text(190, 270, 580, 35, $"Сила  {run.Strength}     ·     Урон удара {run.AttackDamage}", ShrineUi.Type.Copy);
            ui.Text(190, 312, 580, 35, $"Ловкость  {run.Agility}     ·     Неуязвимость после урона {run.Invulnerability:0.0} с", ShrineUi.Type.Copy);
            ui.Text(190, 354, 580, 35, $"Телосложение  {run.Constitution}     ·     Максимум здоровья {run.MaxHealth}", ShrineUi.Type.Copy);
        }

        private void DrawBattle()
        {
            ui.Shade();
            ui.Panel(new Rect(146, 27, 668, 486));
            ui.Text(170, 45, 620, 35, "Каменный страж", ShrineUi.Type.Heading);
            ui.Text(170, 83, 295, 23, $"Каменная броня   {battle.Health}/{GuardianBattle.MaxHealth}", ShrineUi.Type.Small);
            ui.Text(493, 83, 297, 23, $"Доверие   {battle.Trust}/{GuardianBattle.MaxTrust}", ShrineUi.Type.Small);
            ui.Bar(170, 112, 295, 5, battle.Health / (float)GuardianBattle.MaxHealth, ShrineUi.Rose);
            ui.Bar(493, 112, 297, 5, battle.Trust / (float)GuardianBattle.MaxTrust, ShrineUi.Teal);
            ui.Text(170, 123, 620, 45, battle.Message, ShrineUi.Type.Copy);

            if (phase == Phase.Actions)
            {
                DrawActions();
                return;
            }

            var center = new Vector2(480, 277);
            var frame = new Rect(center.x - GuardianBattle.Width / 2f, center.y - GuardianBattle.Height / 2f,
                GuardianBattle.Width, GuardianBattle.Height);
            ui.Arena(frame);
            if (phase == Phase.Dodge)
            {
                GUI.BeginGroup(frame);
                var arenaCenter = frame.size / 2f;
                foreach (var spark in battle.Sparks)
                    ui.Diamond(arenaCenter + spark.position, GuardianBattle.SparkRadius, ShrineUi.Rose);
                GUI.EndGroup();
                ui.Diamond(center + battle.Cursor, GuardianBattle.Radius, battle.Flash ? ShrineUi.Bone : ShrineUi.Teal);
                ui.Text(170, 387, 620, 40, $"Уклоняйся от рун  ·  {battle.TimeLeft:0.0} с", ShrineUi.Type.Center);
                if (battle.Warded)
                    ui.Text(170, 449, 620, 28, "Оберег активен", ShrineUi.Type.SmallCenter);
                return;
            }

            ui.Text(318, 246, 324, 58, battle.CanSpare ? "Можно пощадить" : "Твой ход", ShrineUi.Type.Center);
            for (var index = 0; index < BattleLabels.Length; index++)
                if (ui.Button(170 + index * 158, 389, 146, 42, BattleLabels[index], selectedMove == index))
                    SelectMove((Move)index);

            DrawNotice(478);
        }

        private void DrawActions()
        {
            ui.Text(170, 169, 620, 33, "Действия и реплики", ShrineUi.Type.Heading);
            for (var index = 0; index < ActionLabels.Length; index++)
            {
                var action = (GuardianAction)index;
                var available = battle.CanAct(action, run.knowsOath);
                var y = 211 + index * 50;
                if (ui.Button(170, y, 390, 39, ActionLabels[index], selectedAction == index, available))
                    ChooseAction(action);

                if (battle.HasUsed(action))
                    ui.Text(575, y, 215, 39, "Уже использовано", ShrineUi.Type.Small);
                else if (action == GuardianAction.ReciteOath && !run.knowsOath)
                    ui.Text(575, y, 215, 39, "Клятва неизвестна", ShrineUi.Type.Small);
            }

            if (ui.Button(606, 440, 184, 37, "Назад"))
                phase = Phase.Choose;
        }

        private void DrawPause()
        {
            ui.Shade();
            ui.Panel(new Rect(144, 136, 672, 268));
            ui.Text(171, 162, 282, 42, "Пауза", ShrineUi.Type.Heading);
            if (ui.Button(171, 228, 268, 42, "Продолжить", selectedPause == (int)PauseCommand.Resume))
                SelectPause(PauseCommand.Resume);
            if (ui.Button(171, 282, 268, 42, "Сохранить и выйти в меню", selectedPause == (int)PauseCommand.SaveAndMenu))
                SelectPause(PauseCommand.SaveAndMenu);

            ui.Text(477, 165, 312, 34, "Управление", ShrineUi.Type.Heading);
            ui.DrawDivider(477, 207, 312);
            ui.Text(477, 220, 312, 20, "WASD / стрелки — движение и выбор", ShrineUi.Type.Small);
            ui.Text(477, 249, 312, 20, "E / Enter — действие и подтверждение", ShrineUi.Type.Small);
            ui.Text(477, 278, 312, 20, "I — инвентарь, Tab — смена вкладки", ShrineUi.Type.Small);
            ui.Text(477, 307, 312, 20, "1–4 — быстрый выбор в бою", ShrineUi.Type.Small);
            ui.Text(477, 336, 312, 20, "Esc — пауза или назад", ShrineUi.Type.Small);
        }

        private void DrawVictory()
        {
            ui.Shade();
            ui.Panel(new Rect(217, 115, 526, 310));
            ui.Text(244, 137, 472, 58, "Победа", ShrineUi.Type.TitleCenter);
            ui.Text(245, 204, 470, 43, run.outcome == Outcome.Reconciled
                ? "Страж принял пощаду. Путь к колоколу открыт."
                : "Страж повержен. Путь к колоколу открыт.", ShrineUi.Type.CopyCenter);
            ui.Diamond(new Vector2(345, 281), 11, ShrineUi.Gold);
            ui.Text(366, 262, 350, 37, $"Награда  +{ShrineRun.GuardianReward} золота", ShrineUi.Type.Heading);
            ui.Text(244, 307, 472, 23, $"В кошельке  {run.gold}", ShrineUi.Type.SmallCenter);
            if (ui.Button(295, 350, 370, 45, "Продолжить", true))
                phase = Phase.Explore;
        }

        private void DrawLost()
        {
            ui.Shade();
            ui.Panel(new Rect(220, 126, 520, 285));
            ui.Text(246, 145, 468, 33, "ПОПЫТКА ОКОНЧЕНА", ShrineUi.Type.Label);
            ui.Text(246, 190, 468, 55, "Туман сомкнулся", ShrineUi.Type.Title);
            ui.Text(246, 259, 468, 49, "Перед встречей со стражем игра сохранила твой прогресс.", ShrineUi.Type.Copy);
            if (ui.Button(246, 335, 468, 44, "Повторить с сохранения", true))
                Continue();
        }

        private void DrawNotice(int y)
        {
            if (notice != null && Time.unscaledTime < noticeUntil)
            {
                ui.Panel(new Rect(215, y, 530, 29));
                ui.Text(222, y + 2, 516, 25, notice, ShrineUi.Type.SmallCenter);
            }
        }
    }
}
