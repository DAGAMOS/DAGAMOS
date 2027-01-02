using System;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View;
using TaleWorlds.MountAndBlade.View.Tableaus;

namespace QuadBike
{
    // The game wants to draw a horse; these step in when that horse is our quad bike.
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

        // Small item pictures. __0 is the first argument of the game's method, __result the answer we hand back.
        public static bool PicturePrefix(ItemObject __0, ref MetaMesh __result)
        {
            if (!IsQuad(__0))
            {
                return true;
            }
            try
            {
                __result = Models.Whole();
                return false;
            }
            catch (Exception e)
            {
                SubModule.Report("Quad bike model", e);
                return true;
            }
        }

        // In battles and towns the horse stays invisible and mute. QuadBehavior draws the quad, with moving wheels.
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

        // The big turning picture in the item tooltip. The game hangs the model on a horse skeleton there, which only
        // works for models that bend, so we take the skeleton away and add the quad as a solid object.
        public static void TooltipPostfix(GameEntity ____itemTableauEntity, ItemRosterElement ____itemRosterElement)
        {
            if (____itemTableauEntity == null || !IsQuad(____itemRosterElement.EquipmentElement.Item))
            {
                return;
            }
            try
            {
                MetaMesh quad = Models.Whole();
                ____itemTableauEntity.RemoveSkeleton();
                ____itemTableauEntity.AddMultiMesh(quad);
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
