using System;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View;
using TaleWorlds.MountAndBlade.View.Tableaus;

namespace MKVArsenal.Quad
{
    // The game wants to draw a horse, or the horse wants to behave like one. These step in when that horse is our quad bike.
    // A "prefix" runs before the game's own method; returning false means "skip the original, use my answer".
    // If our part fails, the game carries on and shows its horse.
    public static class Patches
    {
        public static void Apply(Harmony harmony)
        {
            Type items = typeof(ItemObjectViewExtensions), mounts = typeof(MountVisualCreator);
            Patch(harmony, AccessTools.Method(items, "GetMultiMeshCopy"), nameof(PicturePrefix), true);
            Patch(harmony, AccessTools.Method(items, "GetMultiMeshCopyWithGenderData"), nameof(PicturePrefix), true);
            Patch(harmony, AccessTools.Method(mounts, "AddMountMeshToAgentVisual"), nameof(BattlePrefix), true);
            Patch(harmony, AccessTools.Method(mounts, "AddMountMeshToEntity", new[]
            {
                typeof(GameEntity), typeof(ItemObject), typeof(ItemObject), typeof(string), typeof(MountVisualCreationOutput).MakeByRefType(), typeof(Agent),
            }), nameof(StandingPrefix), true);
            Patch(harmony, AccessTools.Method(typeof(ItemTableau), "RefreshItemTableau"), nameof(TooltipPostfix), false);
            Patch(harmony, AccessTools.Method(typeof(CommonAIComponent), "Panic"), nameof(StayPrefix), true);
            Patch(harmony, AccessTools.Method(typeof(CommonAIComponent), "Retreat"), nameof(StayPrefix), true);
        }

        private static void Patch(Harmony harmony, System.Reflection.MethodInfo method, string ours, bool before)
        {
            if (method == null)
            {
                throw new MissingMethodException("The game no longer has the method that " + ours + " needs.");
            }
            var patch = new HarmonyMethod(typeof(Patches), ours);
            harmony.Patch(method, before ? patch : null, before ? null : patch);
        }

        public static bool IsQuad(ItemObject item) => item?.StringId == Ids.Quad;

        public static bool IsQuad(Agent agent) => agent != null && agent.IsMount && IsQuad(agent.SpawnEquipment?[EquipmentIndex.ArmorItemEndSlot].Item);

        // A horse without a rider panics and gallops off when something hits it. A parked quad bike stays where it is.
        public static bool StayPrefix(Agent ___Agent) => !IsQuad(___Agent);

        // Small item pictures. __0 is the first argument of the game's method, __result the answer we hand back.
        public static bool PicturePrefix(ItemObject __0, ref MetaMesh __result)
        {
            bool armor = __0?.StringId == Ids.Armor;
            if (!armor && !IsQuad(__0))
            {
                return true;
            }
            try
            {
                __result = armor ? Models.Part(ModelFile.Plates) : Models.Whole();
                return false;
            }
            catch (Exception e)
            {
                SubModule.Report("Quad bike model", e);
                return true;
            }
        }

        // In battles and towns the horse and its armor stay invisible and mute. QuadBehavior draws the quad, with moving wheels.
        public static bool BattlePrefix(MBAgentVisuals agentVisual, ItemObject mountItem)
        {
            if (!IsQuad(mountItem) || !QuadBehavior.CanDraw)
            {
                return true;
            }
            agentVisual.SetVoiceDefinitionIndex(-1, 0f);
            return false;
        }

        // Standing next to your character in the inventory, in conversations, and on the campaign map.
        public static bool StandingPrefix(GameEntity gameEntity, ItemObject mountItem, ref MountVisualCreationOutput mountVisualCreationOutput)
        {
            if (!IsQuad(mountItem))
            {
                return true;
            }
            try
            {
                MetaMesh quad = Models.Whole();
                quad.Frame = UnderTheRider(gameEntity, mountItem);
                gameEntity.AddMultiMesh(quad);
                mountVisualCreationOutput = new MountVisualCreationOutput(null, null, null, null);
                return false;
            }
            catch (Exception e)
            {
                SubModule.Report("Quad bike model", e);
                return true;
            }
        }

        // The big turning picture in the item tooltip. For a mount, the game hangs the model on a horse skeleton, which only
        // works for models that bend. For horse armor, it adds a horse that wears it. We clear all that and add our solid model.
        public static void TooltipPostfix(GameEntity ____itemTableauEntity, ItemRosterElement ____itemRosterElement)
        {
            ItemObject item = ____itemRosterElement.EquipmentElement.Item;
            bool armor = item?.StringId == Ids.Armor;
            if (____itemTableauEntity == null || (!armor && !IsQuad(item)))
            {
                return;
            }
            try
            {
                MetaMesh model = armor ? Models.Part(ModelFile.Plates) : Models.Whole();
                if (armor)
                {
                    for (int i = ____itemTableauEntity.MultiMeshComponentCount - 1; i >= 0; i--)
                    {
                        ____itemTableauEntity.RemoveMultiMesh(____itemTableauEntity.GetMetaMesh(i));
                    }
                }
                else
                {
                    ____itemTableauEntity.RemoveSkeleton();
                }
                ____itemTableauEntity.AddMultiMesh(model);
            }
            catch (Exception e)
            {
                SubModule.Report("Quad bike picture", e);
            }
        }

        // Puts the quad's seat where the hidden horse's back is, in the horse's own (unscaled) measurements.
        private static MatrixFrame UnderTheRider(GameEntity entity, ItemObject item)
        {
            float horse = item.ScaleFactor > 0.1f ? item.ScaleFactor : 1f;
            var back = new Vec3(0f, 0.05f, 1.36f);
            sbyte bone = item.HorseComponent.Monster.RiderSitBoneIndex;
            if (bone >= 0 && entity.Skeleton != null)
            {
                Vec3 found = entity.Skeleton.GetBoneEntitialRestFrame(bone).origin;
                if (found.z > 0.9f && found.z < 1.9f && Math.Abs(found.y) < 0.7f)
                {
                    back = found;
                }
            }
            float size = Bike.SizeFor(back.z * horse + Bike.BackToSeat);
            Mat3 rotation = Mat3.Identity;
            rotation.ApplyScaleLocal(size / horse);
            return new MatrixFrame(rotation, new Vec3(0f, back.y - ModelFile.SeatY * size / horse, 0f));
        }
    }
}
