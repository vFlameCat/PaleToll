using System.Collections.Generic;
using UnityEngine;

namespace Palebell
{
    [RequireComponent(typeof(ShrineWorld))]
    public sealed partial class ShrineGame : MonoBehaviour
    {
        private enum Phase { Title, ConfirmNew, Explore, Dialogue, Inventory, Choose, Actions, BattleInventory, Dodge, Pause, Lost, Victory }
        private enum TitleCommand { Continue, New, Quit }
        private enum PauseCommand { Resume, SaveAndMenu }
        private enum Move { Strike, Act, Inventory, Spare }
        private enum InventoryTab { Items, Character }

        private const int BattleCommandCount = 4;
        private const int ActionCount = 4;

        private static readonly string[] KeeperLines =
        {
            "Колокол спит, и тропа над нами пропадает в тумане. Поднимись к нему по ступеням.",
            "Страж помнит клятву звонарей: «Я здесь, чтобы звонить, а не властвовать». Скажи её, если хочешь пройти миром.",
            "Справа растёт лунолист. Осмотри святилище: здесь остались оберег и снаряжение звонарей."
        };

        private static readonly string[] InscriptionLines =
        {
            "Чтобы пробудить дерево, позови три отзвука. Начни с самого низкого звона.",
            "Коснись камней по порядку — Земля, Вода, Небо."
        };

        [SerializeField] private Camera shrineCamera;

        private ShrineWorld world;
        private ShrineRun run;
        private ShrineRun saved;
        private GuardianBattle battle;
        private ShrineUi ui;
        private Phase phase;
        private Target dialogueTarget;
        private int line;
        private int selectedTitle;
        private bool confirmReplace;
        private int selectedMove;
        private int selectedAction;
        private int selectedItem;
        private int selectedPause;
        private InventoryTab inventoryTab;
        private string notice;
        private float noticeUntil;
        private string healthText;
        private readonly List<ShrineItem> inventoryItems = new List<ShrineItem>(4);
        private readonly List<ShrineItem> battleItems = new List<ShrineItem>(2);

        private List<ShrineItem> VisibleItems => phase == Phase.BattleInventory ? battleItems : inventoryItems;
        private string[] DialogueLines => dialogueTarget == Target.Inscription ? InscriptionLines : KeeperLines;

        public void Bind(Camera view)
        {
            shrineCamera = view;
        }

        private void Awake()
        {
            world = GetComponent<ShrineWorld>();
            ui = new ShrineUi();
            ShowTitle();
        }

        private void OnDestroy()
        {
            if (run != null)
                run.Changed -= RefreshInventory;
            ui?.Dispose();
        }

        private void SetRun(ShrineRun next)
        {
            if (run != null)
                run.Changed -= RefreshInventory;

            run = next;
            run.Changed += RefreshInventory;
            RefreshInventory();
            world.Restore(run);
            battle = null;
            notice = null;
        }

        private void RefreshInventory()
        {
            healthText = $"Здоровье  {run.health}/{run.MaxHealth}";
            inventoryItems.Clear();
            battleItems.Clear();
            foreach (var item in ShrineItems.All)
            {
                if (run.HasItem(item))
                    inventoryItems.Add(item);
                if (run.CanUse(item, inBattle: true))
                    battleItems.Add(item);
            }
        }

        private void ShowTitle()
        {
            saved = Checkpoint.Read();
            SetRun(new ShrineRun());
            selectedTitle = (int)(saved == null ? TitleCommand.New : TitleCommand.Continue);
            phase = Phase.Title;
        }

        private void StartNew()
        {
            SetRun(new ShrineRun());
            Save();
            phase = Phase.Explore;
        }

        private void Continue()
        {
            var checkpoint = Checkpoint.Read();
            if (checkpoint == null)
            {
                ShowTitle();
                return;
            }

            SetRun(checkpoint);
            phase = Phase.Explore;
        }

        private void Save()
        {
            Checkpoint.Write(run, world.LocalPosition);
        }

        private void Update()
        {
            var confirm = Press(KeyCode.E, KeyCode.Z, KeyCode.Space, KeyCode.Return);
            var cancel = Input.GetKeyDown(KeyCode.Escape);
            var inventory = Input.GetKeyDown(KeyCode.I);
            switch (phase)
            {
                case Phase.Title:
                    UpdateTitle(confirm);
                    break;
                case Phase.ConfirmNew:
                    if (cancel || (confirm && !confirmReplace))
                        phase = Phase.Title;
                    else if (confirm)
                        StartNew();
                    else if (Press(KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.A, KeyCode.D))
                        confirmReplace = !confirmReplace;
                    break;
                case Phase.Explore:
                    if (cancel)
                        OpenPause();
                    else if (inventory)
                        OpenInventory();
                    else if (confirm)
                        Interact(world.Nearest());
                    else
                        world.Move(ReadMotion(), Time.deltaTime);
                    break;
                case Phase.Dialogue:
                    if (cancel)
                        phase = Phase.Explore;
                    else if (confirm)
                        AdvanceDialogue();
                    break;
                case Phase.Inventory:
                case Phase.BattleInventory:
                    UpdateInventory(inventory || cancel, confirm);
                    break;
                case Phase.Choose:
                    if (inventory)
                        OpenInventory();
                    else
                        UpdateChoice(confirm);
                    break;
                case Phase.Actions:
                    if (cancel)
                        phase = Phase.Choose;
                    else
                        UpdateActions(confirm);
                    break;
                case Phase.Dodge:
                    var moving = ReadMotion();
                    moving.y = -moving.y;
                    if (battle.Step(Mathf.Min(Time.deltaTime, 0.04f), moving, run))
                        phase = Phase.Choose;
                    if (run.health == 0)
                        phase = Phase.Lost;
                    break;
                case Phase.Pause:
                    UpdatePause(cancel, confirm);
                    break;
                case Phase.Lost:
                    if (confirm)
                        Continue();
                    break;
                case Phase.Victory:
                    if (confirm || cancel)
                        phase = Phase.Explore;
                    break;
            }
        }

        private void LateUpdate()
        {
            if (world == null)
                return;

            var cameraPosition = shrineCamera.transform.position;
            cameraPosition.x = world.CenterX;
            shrineCamera.transform.position = cameraPosition;
            shrineCamera.rect = ShrineUi.Viewport;
        }

        private static bool Press(KeyCode first, KeyCode second, KeyCode third, KeyCode fourth)
        {
            return Input.GetKeyDown(first) || Input.GetKeyDown(second) ||
                Input.GetKeyDown(third) || Input.GetKeyDown(fourth);
        }

        private static Vector2 ReadMotion()
        {
            var right = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            var left = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
            var up = Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
            var down = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);
            return Vector2.ClampMagnitude(new Vector2((right ? 1 : 0) - (left ? 1 : 0),
                (up ? 1 : 0) - (down ? 1 : 0)), 1);
        }

        private void UpdateTitle(bool confirm)
        {
            var firstChoice = saved == null ? (int)TitleCommand.New : (int)TitleCommand.Continue;
            var count = (int)TitleCommand.Quit - firstChoice + 1;
            selectedTitle = firstChoice + Navigate(selectedTitle - firstChoice, count, KeyCode.UpArrow, KeyCode.W, KeyCode.DownArrow, KeyCode.S);
            if (confirm)
                SelectTitle((TitleCommand)selectedTitle);
        }

        private void SelectTitle(TitleCommand choice)
        {
            selectedTitle = (int)choice;
            switch (choice)
            {
                case TitleCommand.Continue:
                    Continue();
                    break;
                case TitleCommand.New:
                    if (saved == null)
                        StartNew();
                    else
                    {
                        confirmReplace = false;
                        phase = Phase.ConfirmNew;
                    }
                    break;
                case TitleCommand.Quit:
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                    break;
            }
        }

        private void OpenPause()
        {
            selectedPause = (int)PauseCommand.Resume;
            phase = Phase.Pause;
        }

        private void UpdatePause(bool cancel, bool confirm)
        {
            if (cancel)
            {
                SelectPause(PauseCommand.Resume);
                return;
            }

            selectedPause = Navigate(selectedPause, 2, KeyCode.UpArrow, KeyCode.W, KeyCode.DownArrow, KeyCode.S);
            if (confirm)
                SelectPause((PauseCommand)selectedPause);
        }

        private void SelectPause(PauseCommand choice)
        {
            if (choice == PauseCommand.SaveAndMenu)
            {
                Save();
                ShowTitle();
            }
            else
                phase = Phase.Explore;
        }

        private void Interact(Target target)
        {
            var item = ItemAt(target);
            if (item != ShrineItem.None)
            {
                run.Collect(item);
                world.Refresh(run);
                Notify($"Подобран предмет «{ShrineItems.Name(item)}».");
                return;
            }

            switch (target)
            {
                case Target.Keeper:
                case Target.Inscription:
                    OpenDialogue(target);
                    break;
                case Target.Altar:
                    run.RestoreHealth();
                    Save();
                    Notify("Здоровье полностью восстановлено. Игра сохранена.");
                    break;
                case Target.Guardian:
                    Save();
                    battle = new GuardianBattle();
                    selectedMove = 0;
                    phase = Phase.Choose;
                    break;
                case Target.Bell:
                    if (run.litBell)
                    {
                        Notify("Колокол уже зажжён. Дорога сквозь туман открыта.");
                        break;
                    }
                    run.litBell = true;
                    world.Refresh(run);
                    Save();
                    Notify("Колокол зажжён. Открылся проход в Сад отзвуков.");
                    break;
                case Target.GardenEntrance:
                    if (run.litBell)
                        Travel(Area.EchoGarden);
                    else
                        Notify("Проход запечатан. Сначала зажги колокол.");
                    break;
                case Target.GardenExit:
                    Travel(Area.Shrine);
                    break;
                case Target.EarthStone:
                    ActivateEcho(0);
                    break;
                case Target.WaterStone:
                    ActivateEcho(1);
                    break;
                case Target.SkyStone:
                    ActivateEcho(2);
                    break;
            }
        }

        private void Travel(Area destination)
        {
            world.Travel(run, destination);
            Save();
            Notify(destination == Area.EchoGarden ? "Сад отзвуков. Порядок камней указан на табличке." : "Ты вернулся в святилище.");
        }

        private void ActivateEcho(int index)
        {
            if (run.GardenComplete)
            {
                Notify("Все камни отозвались. Дерево уже светится.");
                return;
            }

            if (index < run.gardenProgress)
            {
                Notify("Этот камень уже отозвался.");
                return;
            }

            var activated = run.ActivateEcho(index);
            world.Refresh(run);
            Save();
            if (!activated)
                Notify("Отзвук оборвался. Начни последовательность сначала.");
            else if (run.GardenComplete)
                Notify("Три отзвука разбудили сад. Дерево засияло.");
            else
                Notify($"Камень отозвался. {run.gardenProgress}/{ShrineRun.EchoStoneCount}");
        }

        private static ShrineItem ItemAt(Target target)
        {
            return target switch
            {
                Target.Herb => ShrineItem.Herb,
                Target.Ward => ShrineItem.Ward,
                Target.Blade => ShrineItem.Blade,
                Target.Coat => ShrineItem.Coat,
                _ => ShrineItem.None
            };
        }

        private void OpenDialogue(Target target)
        {
            dialogueTarget = target;
            line = 0;
            notice = null;
            phase = Phase.Dialogue;
        }

        private void AdvanceDialogue()
        {
            line++;
            if (line == 1 && dialogueTarget == Target.Keeper)
                run.LearnOath();
            if (line == DialogueLines.Length)
                phase = Phase.Explore;
        }

        private void OpenInventory()
        {
            inventoryTab = InventoryTab.Items;
            selectedItem = 0;
            notice = null;
            phase = phase == Phase.Choose ? Phase.BattleInventory : Phase.Inventory;
        }

        private void CloseInventory()
        {
            notice = null;
            phase = phase == Phase.BattleInventory ? Phase.Choose : Phase.Explore;
        }

        private void UpdateInventory(bool close, bool confirm)
        {
            if (close)
            {
                CloseInventory();
                return;
            }

            if (phase == Phase.Inventory && (Input.GetKeyDown(KeyCode.Tab) ||
                Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow)))
            {
                inventoryTab = inventoryTab == InventoryTab.Items ? InventoryTab.Character : InventoryTab.Items;
                return;
            }

            var items = VisibleItems;
            if (items.Count == 0 || phase == Phase.Inventory && inventoryTab != InventoryTab.Items)
                return;

            selectedItem = Navigate(Mathf.Clamp(selectedItem, 0, items.Count - 1), items.Count,
                KeyCode.UpArrow, KeyCode.W, KeyCode.DownArrow, KeyCode.S);
            if (confirm)
                UseInventoryItem(items[selectedItem]);
        }

        private void UseInventoryItem(ShrineItem item)
        {
            var inBattle = phase == Phase.BattleInventory;
            if (!inBattle && (phase != Phase.Inventory || inventoryTab != InventoryTab.Items))
                return;

            if (!inBattle && ShrineItems.IsGear(item))
            {
                if (run.ToggleEquipment(item))
                    world.RefreshEquipment(run);
                return;
            }

            if (!run.Use(item, inBattle))
                return;

            if (item == ShrineItem.Ward)
            {
                StartDodge("Оберег поглотит первое попадание в этой волне.", ward: true);
                return;
            }

            var healingMessage = $"Лунолист восстанавливает до {ShrineItems.HerbHealing} здоровья.";
            if (inBattle)
                StartDodge(healingMessage);
            else
                Notify(healingMessage);
        }

        private static int Navigate(int current, int count, KeyCode previous, KeyCode previousAlternate,
            KeyCode next, KeyCode nextAlternate)
        {
            if (Input.GetKeyDown(previous) || Input.GetKeyDown(previousAlternate))
                return (current + count - 1) % count;
            if (Input.GetKeyDown(next) || Input.GetKeyDown(nextAlternate))
                return (current + 1) % count;
            return current;
        }

        private static int NumberShortcut(int count)
        {
            for (var index = 0; index < count; index++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + index)))
                    return index;
            return -1;
        }

        private void UpdateChoice(bool confirm)
        {
            selectedMove = Navigate(selectedMove, BattleCommandCount, KeyCode.LeftArrow, KeyCode.A, KeyCode.RightArrow, KeyCode.D);
            var shortcut = NumberShortcut(BattleCommandCount);
            if (shortcut >= 0)
                SelectMove((Move)shortcut);
            else if (confirm)
                SelectMove((Move)selectedMove);
        }

        private void SelectMove(Move move)
        {
            if (phase != Phase.Choose)
                return;

            notice = null;
            selectedMove = (int)move;
            switch (move)
            {
                case Move.Strike:
                    battle.Strike(run.AttackDamage);
                    if (battle.Health == 0)
                        FinishBattle(Outcome.Defeated);
                    else
                        StartDodge();
                    break;
                case Move.Act:
                    if (battle.CanSpare)
                        Notify("Страж уже готов отпустить тебя. Выбери «Пощада».");
                    else
                    {
                        selectedAction = 0;
                        phase = Phase.Actions;
                    }
                    break;
                case Move.Inventory:
                    OpenInventory();
                    break;
                case Move.Spare:
                    if (battle.CanSpare)
                        FinishBattle(Outcome.Reconciled);
                    else
                        Notify("Страж пока не готов к пощаде. Завоюй его доверие во вкладке действий.");
                    break;
            }
        }

        private void UpdateActions(bool confirm)
        {
            selectedAction = Navigate(selectedAction, ActionCount, KeyCode.UpArrow, KeyCode.W, KeyCode.DownArrow, KeyCode.S);
            var shortcut = NumberShortcut(ActionCount);
            if (shortcut >= 0)
                ChooseAction((GuardianAction)shortcut);
            else if (confirm)
                ChooseAction((GuardianAction)selectedAction);
        }

        private void ChooseAction(GuardianAction action)
        {
            if (phase != Phase.Actions || !battle.TryAct(action, run.knowsOath))
                return;

            if (battle.CanSpare)
            {
                selectedMove = (int)Move.Spare;
                phase = Phase.Choose;
            }
            else
                StartDodge(softened: action == GuardianAction.LowerWeapon);
        }

        private void StartDodge(string message = null, bool softened = false, bool ward = false)
        {
            notice = null;
            battle.BeginWave(message, softened, ward);
            phase = Phase.Dodge;
        }

        private void FinishBattle(Outcome outcome)
        {
            if (!run.ResolveGuardian(outcome))
                return;

            world.Refresh(run);
            Save();
            notice = null;
            phase = Phase.Victory;
        }

        private void Notify(string message)
        {
            notice = message;
            noticeUntil = Time.unscaledTime + 4f;
        }

    }
}
