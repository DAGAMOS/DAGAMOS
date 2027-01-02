using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View;
using TaleWorlds.MountAndBlade.View.Tableaus;
using TaleWorlds.MountAndBlade.View.Tableaus.Thumbnails;

namespace MKVArsenal.Weapons
{
    // Puts your clan's logo on the MK-IV standard. The game can paint any banner onto a picture (a texture), as it does for
    // shields and flags. We ask for your clan's and use it on the badge in the middle of the cloth.
    public static class ClanLogo
    {
        // One material (how a surface looks) per banner design, so changing your banner in the game changes the cloth too.
        private static readonly Dictionary<string, Material> Painted = new Dictionary<string, Material>();

        public static void Apply(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(ItemTableau), "RefreshItemTableau") ?? throw new MissingMethodException("RefreshItemTableau"),
                postfix: new HarmonyMethod(typeof(ClanLogo), nameof(ItemViewPostfix)));
        }

        public static void Forget() => Painted.Clear();

        private static Banner Yours() => Campaign.Current != null ? Clan.PlayerClan?.Banner : Mission.Current?.PlayerTeam?.Banner;

        // Always true: if the logo fails, the banner still shows without it.
        public static bool AddTo(MetaMesh standard)
        {
            try
            {
                if (standard == null || standard.MeshCount <= BannerModels.LogoPart)
                {
                    return true;
                }
                Mesh badge = standard.GetMeshAtIndex(BannerModels.LogoPart);
                Banner banner = Yours();
                if (banner == null || banner.IsBannerDataListEmpty() || ThumbnailCacheManager.Current == null)
                {
                    badge.Color = BannerModels.Shade; // no clan yet: plain cloth
                    return true;
                }
                if (!Painted.TryGetValue(banner.BannerCode, out Material material) || !material.IsValid)
                {
                    material = Painted[banner.BannerCode] = badge.GetMaterial().CreateCopy();
                }
                // The game calls this now if the picture exists, and again when it has finished painting a new one.
                BannerDebugInfo info = BannerDebugInfo.CreateManual("MKVArsenal");
                banner.GetTableauTextureLarge(in info, picture => material.SetTexture(Material.MBTextureType.DiffuseMap, picture));
                badge.SetMaterial(material);
            }
            catch (Exception e)
            {
                SubModule.Report("Clan logo", e);
            }
            return true;
        }

        // When you look at a banner item up close, the game dyes all of it in your clan's color. Undo that for ours.
        public static void ItemViewPostfix(ItemRosterElement ____itemRosterElement, GameEntity ____itemTableauEntity)
        {
            if (____itemRosterElement.EquipmentElement.Item?.StringId != Ids.Banner || ____itemTableauEntity == null)
            {
                return;
            }
            try
            {
                MetaMesh shown = ____itemTableauEntity.GetMetaMesh(0);
                uint[] colors = MeshPatches.StandardColors();
                for (int i = 0; shown != null && i < shown.MeshCount && i < colors.Length; i++)
                {
                    shown.GetMeshAtIndex(i).Color = colors[i];
                }
            }
            catch (Exception e)
            {
                SubModule.Report("Clan logo", e);
            }
        }
    }
}
