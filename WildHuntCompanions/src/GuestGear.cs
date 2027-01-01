// Adapted from the mod "Wild Hunt - The War Can Wait" by Kipsta (nexusmods.com/mountandblade2bannerlord/mods/16113),
// which is licensed CC BY-NC-SA 4.0. This file is under the same license: credit Kipsta, no commercial use.
// Changes: renamed; logs to our log.
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WildHuntCompanions;

internal static class GuestGear
{
	private static SkillObject[] _usable;

	private static SkillObject[] Skills => new SkillObject[3]
	{
		DefaultSkills.Bow,
		DefaultSkills.Crossbow,
		DefaultSkills.Throwing
	};

	public static SkillObject[] UsableSkills => _usable ?? (_usable = Skills.Where((SkillObject s) => Arms(s).Any()).ToArray());

	private static IEnumerable<ItemObject> Goods => Items.All.Where((ItemObject i) => !i.NotMerchandise && !i.IsCraftedByPlayer);

	public static void Reset()
	{
		_usable = null;
	}

	public static int RangedSkill(Hero hero)
	{
		int num = 0;
		SkillObject[] usableSkills = UsableSkills;
		foreach (SkillObject skill in usableSkills)
		{
			num = MathF.Max(num, hero.GetSkillValue(skill));
		}
		return num;
	}

	public static bool HasMount(Equipment own)
	{
		ItemObject item = own[EquipmentIndex.Horse].Item;
		if (item == null)
		{
			return false;
		}
		return (item.HorseComponent?.IsMount).GetValueOrDefault();
	}

	public static bool HasRangedWeapon(Equipment own)
	{
		return Weapons(own).Any((EquipmentElement w) => UsableMounted(w.Item) && (w.Item.PrimaryWeapon.IsConsumable || Weapons(own).Any((EquipmentElement a) => a.Item.PrimaryWeapon.IsAmmo && Fits(a.Item, w.Item))));
	}

	public static Equipment For(Hero hero, int least)
	{
		Equipment battleEquipment = hero.BattleEquipment;
		Equipment equipment = battleEquipment.Clone();
		float tier = Wealth(battleEquipment);
		EquipmentElement weapon = (from w in Weapons(battleEquipment)
			where UsableMounted(w.Item)
			orderby hero.GetSkillValue(w.Item.PrimaryWeapon.RelevantSkill) descending
			select w).FirstOrDefault();
		EquipmentElement equipmentElement = (weapon.IsEmpty ? EquipmentElement.Invalid : Weapons(battleEquipment).FirstOrDefault((EquipmentElement w) => w.Item.PrimaryWeapon.IsAmmo && Fits(w.Item, weapon.Item)));
		if (weapon.IsEmpty)
		{
			weapon = new EquipmentElement(PickWeapon(hero, tier, least));
		}
		if (equipmentElement.IsEmpty && !weapon.IsEmpty && !weapon.Item.PrimaryWeapon.IsConsumable)
		{
			equipmentElement = new EquipmentElement(Closest(Goods.Where(delegate(ItemObject i)
			{
				WeaponComponentData primaryWeapon = i.PrimaryWeapon;
				return primaryWeapon != null && primaryWeapon.IsAmmo && Fits(i, weapon.Item);
			}), hero, tier));
		}
		for (EquipmentIndex equipmentIndex = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex < EquipmentIndex.NumAllWeaponSlots; equipmentIndex++)
		{
			equipment[equipmentIndex] = EquipmentElement.Invalid;
		}
		equipment[EquipmentIndex.WeaponItemBeginSlot] = weapon;
		EquipmentElement value = (equipment[EquipmentIndex.Weapon2] = (equipmentElement.IsEmpty ? weapon : equipmentElement));
		equipment[EquipmentIndex.Weapon1] = value;
		if (!HasMount(battleEquipment))
		{
			ItemObject mount = Closest(Goods.Where(delegate(ItemObject i)
			{
				HorseComponent horseComponent = i.HorseComponent;
				return horseComponent != null && horseComponent.IsMount && i.IsMountable && i.Difficulty <= MathF.Max(least, hero.GetSkillValue(DefaultSkills.Riding));
			}), hero, tier);
			equipment[EquipmentIndex.Horse] = new EquipmentElement(mount);
			equipment[EquipmentIndex.HorseHarness] = ((mount == null) ? EquipmentElement.Invalid : new EquipmentElement(Closest(Goods.Where((ItemObject i) => i.ItemType == ItemObject.ItemTypeEnum.HorseHarness && i.ArmorComponent?.FamilyType == mount.HorseComponent.Monster.FamilyType), hero, tier)));
		}
		Log.Info("guest " + hero.StringId + ": " + equipment[EquipmentIndex.WeaponItemBeginSlot].Item?.StringId + ", " + equipment[EquipmentIndex.Weapon1].Item?.StringId + ", " + equipment[EquipmentIndex.Horse].Item?.StringId + "; " + $"ranged {RangedSkill(hero)}, riding {hero.GetSkillValue(DefaultSkills.Riding)}, own ranged weapon {Weapons(battleEquipment).Any((EquipmentElement w) => UsableMounted(w.Item))}");
		return equipment;
	}

	private static IEnumerable<EquipmentElement> Weapons(Equipment equipment)
	{
		for (EquipmentIndex i = EquipmentIndex.WeaponItemBeginSlot; i < EquipmentIndex.NumAllWeaponSlots; i++)
		{
			if (equipment[i].Item?.PrimaryWeapon != null)
			{
				yield return equipment[i];
			}
		}
	}

	private static bool Fits(ItemObject ammo, ItemObject weapon)
	{
		return ammo.PrimaryWeapon.WeaponClass == weapon.PrimaryWeapon.AmmoClass;
	}

	internal static bool UsableMounted(ItemObject item)
	{
		WeaponComponentData weaponComponentData = item?.PrimaryWeapon;
		if (weaponComponentData != null && weaponComponentData.IsRangedWeapon && Skills.Contains(weaponComponentData.RelevantSkill) && !weaponComponentData.WeaponFlags.HasAnyFlag(WeaponFlags.CantReloadOnHorseback) && !string.IsNullOrEmpty(weaponComponentData.ItemUsage))
		{
			return !MBItem.GetItemUsageSetFlags(weaponComponentData.ItemUsage).HasAnyFlag(ItemObject.ItemUsageSetFlags.RequiresNoMount);
		}
		return false;
	}

	private static IEnumerable<ItemObject> Arms(SkillObject skill)
	{
		return Goods.Where((ItemObject i) => i.PrimaryWeapon?.RelevantSkill == skill && UsableMounted(i) && (i.PrimaryWeapon.IsConsumable || Goods.Any(delegate(ItemObject a)
		{
			WeaponComponentData primaryWeapon = a.PrimaryWeapon;
			return primaryWeapon != null && primaryWeapon.IsAmmo && Fits(a, i);
		})));
	}

	private static ItemObject PickWeapon(Hero hero, float tier, int least)
	{
		foreach (SkillObject skill in UsableSkills.OrderByDescending(hero.GetSkillValue))
		{
			ItemObject itemObject = Closest(from i in Arms(skill)
				where i.Difficulty <= MathF.Max(least, hero.GetSkillValue(skill))
				select i, hero, tier);
			if (itemObject != null)
			{
				return itemObject;
			}
		}
		return null;
	}

	private static ItemObject Closest(IEnumerable<ItemObject> items, Hero hero, float tier)
	{
		return items.OrderBy((ItemObject i) => MathF.Abs(i.Tierf - tier) + ((i.Culture == null || i.Culture == hero.Culture) ? 0f : 1f) + MBRandom.RandomFloat * 0.3f).FirstOrDefault();
	}

	private static float Wealth(Equipment equipment)
	{
		List<float> list = new List<float>();
		for (EquipmentIndex equipmentIndex = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex < EquipmentIndex.NumEquipmentSetSlots; equipmentIndex++)
		{
			if (equipment[equipmentIndex].Item != null)
			{
				list.Add(equipment[equipmentIndex].Item.Tierf);
			}
		}
		if (list.Count != 0)
		{
			return list.Average();
		}
		return 3f;
	}
}
