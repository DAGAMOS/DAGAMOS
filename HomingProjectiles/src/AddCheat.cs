using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using SandBox.GauntletUI;
using SandBox.GauntletUI.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.CampaignSystem.ViewModelCollection.Party;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace HomingProjectiles
{
    // Ctrl + K in the inventory or party screen: adds more of the selected item or troop.
    //
    // The game keeps some of what we need private (not meant for mods), so we reach it by name
    // with Harmony's AccessTools. "Required" makes a missing name fail with a clear message.
    public static class AddCheat
    {
        // Stays true from the key press until the key is let go. Without this, letting go of K
        // would also make the game jump to another screen, since K is one of its menu keys.
        private static bool _holdingShortcut;
        private static InputKey _heldKey;

        // Called every frame from SubModule.
        public static void Tick()
        {
            Settings settings = Settings.Instance;
            if (settings == null)
            {
                return;
            }
            if (_holdingShortcut && !Input.IsKeyDown(_heldKey) && !Input.IsKeyReleased(_heldKey))
            {
                _holdingShortcut = false;
            }
            if (!Keys.IsControlDown() || !Keys.IsPressed(settings.AddKey?.SelectedValue, out InputKey key))
            {
                return;
            }

            if (ScreenManager.TopScreen is GauntletInventoryScreen inventory && settings.AddItems)
            {
                Hold(key);
                AddItem(inventory, settings.AddAmount);
            }
            else if (ScreenManager.TopScreen is GauntletPartyScreen party && settings.AddTroops)
            {
                Hold(key);
                AddTroop(party, settings.AddAmount);
            }
        }

        private static void Hold(InputKey key)
        {
            _holdingShortcut = true;
            _heldKey = key;
        }

        // Stops the game's menu keys (K, L, P...) from switching screens while our shortcut is held.
        public static void Apply(Harmony harmony)
        {
            MethodInfo method = Required(AccessTools.Method(typeof(GauntletMapBarGlobalLayer), "HandlePanelSwitching"), "HandlePanelSwitching");
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(AddCheat), nameof(AllowPanelSwitching)));
        }

        // Harmony runs this before the game's method. Returning false skips the game's method.
        private static bool AllowPanelSwitching() => !_holdingShortcut;

        private static void AddItem(GauntletInventoryScreen screen, int amount)
        {
            var menu = Field(typeof(GauntletInventoryScreen), "_dataSource").GetValue(screen) as SPInventoryVM;
            InventoryLogic logic = screen.InventoryState?.InventoryLogic;
            if (menu == null || logic == null || menu.ItemPreview?.IsSelected == true)
            {
                return;
            }

            // The item you clicked, or else the one under the mouse.
            SPItemVM picked = menu.RightItemListVM.Concat(menu.LeftItemListVM).Concat(Equipped(menu))
                                  .FirstOrDefault(i => i != null && i.IsSelected)
                              ?? menu.CurrentFocusedItem;
            EquipmentElement item = picked?.ItemRosterElement.EquipmentElement ?? EquipmentElement.Invalid;
            if (item.Item == null)
            {
                Say("Click an item first, then press the shortcut.");
                return;
            }
            if (item.IsQuestItem)
            {
                Say("Quest items can't be copied.");
                return;
            }

            // The game keeps your items plus a backup that Reset and Cancel go back to.
            // We add to both, so canceling a trade doesn't take the new items away.
            const int mySide = (int)InventoryLogic.InventorySide.PlayerInventory;
            var items = (ItemRoster[])Field(typeof(InventoryLogic), "_rosters").GetValue(logic);
            var backup = (ItemRoster[])Field(typeof(InventoryLogic), "_rostersBackup").GetValue(logic);
            MethodInfo redraw = Required(AccessTools.Method(typeof(InventoryLogic), "OnAfterTransfer"), "OnAfterTransfer");
            items[mySide].AddToCounts(item, amount);
            backup[mySide].AddToCounts(item, amount);

            // Tell the screen what changed, in the same form the game uses for its own item moves.
            ItemRosterElement now = items[mySide].GetElementCopyAtIndex(items[mySide].FindIndexOfElement(item));
            redraw.Invoke(logic, new object[]
            {
                new List<TransferCommandResult>
                {
                    new TransferCommandResult(InventoryLogic.InventorySide.PlayerInventory, now, amount, now.Amount, EquipmentIndex.None, null)
                }
            });
            Say($"Added {amount} x {item.GetModifiedItemName()}");
        }

        private static IEnumerable<SPItemVM> Equipped(SPInventoryVM menu) => new[]
        {
            menu.CharacterHelmSlot, menu.CharacterCloakSlot, menu.CharacterTorsoSlot, menu.CharacterGloveSlot,
            menu.CharacterBootSlot, menu.CharacterMountSlot, menu.CharacterMountArmorSlot, menu.CharacterWeapon1Slot,
            menu.CharacterWeapon2Slot, menu.CharacterWeapon3Slot, menu.CharacterWeapon4Slot, menu.CharacterBannerSlot,
        };

        private static void AddTroop(GauntletPartyScreen screen, int amount)
        {
            var menu = Field(typeof(GauntletPartyScreen), "_dataSource").GetValue(screen) as PartyVM;
            PartyScreenLogic logic = menu?.PartyScreenLogic;
            if (logic == null || menu.IsAnyPopUpOpen)
            {
                return;
            }
            if (logic.RightOwnerParty != PartyBase.MainParty)
            {
                Say("Troops can only be added to your own party.");
                return;
            }

            // The troop you clicked, or else the one under the mouse.
            PartyCharacterVM picked = menu.MainPartyTroops.Concat(menu.OtherPartyTroops)
                                          .Concat(menu.MainPartyPrisoners).Concat(menu.OtherPartyPrisoners)
                                          .FirstOrDefault(t => t.IsSelected)
                                      ?? menu.CurrentFocusedCharacter;
            CharacterObject troop = picked?.Character;
            if (troop == null)
            {
                Say("Click a troop first, then press the shortcut.");
                return;
            }
            if (troop.IsHero)
            {
                Say("Lords and companions can't be copied, only regular troops.");
                return;
            }

            bool prisoner = picked.IsPrisoner;
            const PartyScreenLogic.PartyRosterSide mySide = PartyScreenLogic.PartyRosterSide.Right;
            var type = prisoner ? PartyScreenLogic.TroopType.Prisoner : PartyScreenLogic.TroopType.Member;
            TroopRoster roster = logic.GetRoster(mySide, type);

            // As with items, also add to the copy that Reset and Cancel go back to.
            var initial = (PartyScreenData)Field(typeof(PartyScreenLogic), "_initialData").GetValue(logic);
            roster.AddToCounts(troop, amount);
            (prisoner ? initial.RightPrisonerRoster : initial.RightMemberRoster).AddToCounts(troop, amount);

            // Update the row on screen, or make a new one if you didn't have this troop.
            int index = roster.FindIndexOfTroop(troop);
            MBBindingList<PartyCharacterVM> rows = prisoner ? menu.MainPartyPrisoners : menu.MainPartyTroops;
            PartyCharacterVM row = rows.FirstOrDefault(t => t.Character == troop);
            if (row == null)
            {
                row = new PartyCharacterVM(logic, menu, roster, index, type, mySide, logic.IsTroopTransferable(type, troop, (int)mySide));
                rows.Add(row);
            }
            else
            {
                row.Troop = roster.GetElementCopyAtIndex(index);
            }
            row.ThrowOnPropertyChanged();

            // Then let the game refresh its own totals, limits and upgrade buttons.
            menu.MainPartyComposition.RefreshCounts(menu.MainPartyTroops);
            foreach (string refresh in new[]
                     { "RefreshTroopsUpgradeable", "RefreshPrisonersRecruitable", "RefreshTopInformation", "RefreshPartyInformation", "UpdateTroopManagerPopUpCounts" })
            {
                Required(AccessTools.Method(typeof(PartyVM), refresh), refresh).Invoke(menu, null);
            }
            menu.IsDoneDisabled = !logic.IsDoneActive();
            Say($"Added {amount} x {troop.Name}" + (prisoner ? " (prisoners)" : ""));
        }

        private static FieldInfo Field(Type type, string name) => Required(AccessTools.Field(type, name), name);

        private static T Required<T>(T found, string name) where T : class =>
            found ?? throw new MissingMemberException("This game version has no " + name);

        private static void Say(string text) =>
            InformationManager.DisplayMessage(new InformationMessage(text, Colors.Green));
    }
}
