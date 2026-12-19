using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.ComponentInterfaces;

namespace GiantsOfCalradia
{
    // The game asks a "damage model" how much damage every hit does and what it does to the
    // victim (knocked down? pushed back?). Instead of replacing the game's model (which would
    // throw away changes from other mods, like Realistic Battle Mod), we WRAP it:
    // BaseModel is whatever model was there before us, and every question is passed straight
    // to it. We only change the answer in four places, and only when a giant is involved.
    // No Harmony patches, so game updates are much less likely to break this.
    public class GiantDamageModel : AgentApplyDamageModel
    {
        // 1) Giants hit harder in melee (weapons, fists, kicks; not arrows or javelins).
        public override float ApplyDamageAmplifications(in AttackInformation attackInformation, in AttackCollisionData collisionData, float baseDamage)
        {
            float damage = BaseModel.ApplyDamageAmplifications(in attackInformation, in collisionData, baseDamage);
            if (!collisionData.IsMissile && !attackInformation.IsAttackerAgentMount
                && GiantRace.IsGiant(attackInformation.AttackerAgentCharacter))
            {
                damage *= 1f + Settings.Current.MeleeDamageBonusPercent / 100f;
            }
            return damage;
        }

        // 2) It takes a bigger hit to make a giant flinch (stagger).
        public override float CalculateStaggerThresholdDamage(Agent defenderAgent, in Blow blow)
        {
            float threshold = BaseModel.CalculateStaggerThresholdDamage(defenderAgent, in blow);
            if (IsGiantAgent(defenderAgent))
                threshold *= 1.5f;
            return threshold;
        }

        // 3) Giants can't be pushed back (if the setting is on).
        public override bool DecideAgentKnockedBackByBlow(Agent attackerAgent, Agent victimAgent, in AttackCollisionData collisionData, WeaponComponentData attackerWeapon, in Blow blow)
        {
            if (Settings.Current.ResistKnockback && IsGiantAgent(victimAgent))
                return false;
            return BaseModel.DecideAgentKnockedBackByBlow(attackerAgent, victimAgent, in collisionData, attackerWeapon, in blow);
        }

        // 4) Giants can't be knocked to the ground (if the setting is on).
        public override bool DecideAgentKnockedDownByBlow(Agent attackerAgent, Agent victimAgent, in AttackCollisionData collisionData, WeaponComponentData attackerWeapon, in Blow blow)
        {
            if (Settings.Current.ResistKnockdown && IsGiantAgent(victimAgent))
                return false;
            return BaseModel.DecideAgentKnockedDownByBlow(attackerAgent, victimAgent, in collisionData, attackerWeapon, in blow);
        }

        private static bool IsGiantAgent(Agent agent)
            => agent != null && agent.IsHuman && GiantRace.IsGiant(agent.Character);

        // ---- Everything below just passes the question on, unchanged. ----

        public override bool IsDamageIgnored(in AttackInformation attackInformation, in AttackCollisionData collisionData) => BaseModel.IsDamageIgnored(in attackInformation, in collisionData);
        public override float ApplyDamageScaling(in AttackInformation attackInformation, in AttackCollisionData collisionData, float baseDamage) => BaseModel.ApplyDamageScaling(in attackInformation, in collisionData, baseDamage);
        public override float ApplyDamageReductions(in AttackInformation attackInformation, in AttackCollisionData collisionData, float baseDamage) => BaseModel.ApplyDamageReductions(in attackInformation, in collisionData, baseDamage);
        public override float ApplyGeneralDamageModifiers(in AttackInformation attackInformation, in AttackCollisionData collisionData, float baseDamage) => BaseModel.ApplyGeneralDamageModifiers(in attackInformation, in collisionData, baseDamage);
        public override void DecideMissileWeaponFlags(Agent attackerAgent, in MissionWeapon missileWeapon, ref WeaponFlags missileWeaponFlags) => BaseModel.DecideMissileWeaponFlags(attackerAgent, in missileWeapon, ref missileWeaponFlags);
        public override void CalculateDefendedBlowStunMultipliers(Agent attackerAgent, Agent defenderAgent, CombatCollisionResult collisionResult, WeaponComponentData attackerWeapon, WeaponComponentData defenderWeapon, ref float attackerStunPeriod, ref float defenderStunPeriod) => BaseModel.CalculateDefendedBlowStunMultipliers(attackerAgent, defenderAgent, collisionResult, attackerWeapon, defenderWeapon, ref attackerStunPeriod, ref defenderStunPeriod);
        public override float CalculateAlternativeAttackDamage(in AttackInformation attackInformation, in AttackCollisionData collisionData, WeaponComponentData weapon) => BaseModel.CalculateAlternativeAttackDamage(in attackInformation, in collisionData, weapon);
        public override float CalculatePassiveAttackDamage(in AttackInformation attackInformation, in AttackCollisionData collisionData, float baseDamage) => BaseModel.CalculatePassiveAttackDamage(in attackInformation, in collisionData, baseDamage);
        public override MeleeCollisionReaction DecidePassiveAttackCollisionReaction(Agent attacker, Agent defender, bool isFatalHit) => BaseModel.DecidePassiveAttackCollisionReaction(attacker, defender, isFatalHit);
        public override void DecideWeaponCollisionReaction(in Blow registeredBlow, in AttackCollisionData collisionData, Agent attacker, Agent defender, in MissionWeapon attackerWeapon, bool isFatalHit, bool isShruggedOff, float momentumRemaining, out MeleeCollisionReaction colReaction) => BaseModel.DecideWeaponCollisionReaction(in registeredBlow, in collisionData, attacker, defender, in attackerWeapon, isFatalHit, isShruggedOff, momentumRemaining, out colReaction);
        public override float CalculateShieldDamage(in AttackInformation attackInformation, float baseDamage) => BaseModel.CalculateShieldDamage(in attackInformation, baseDamage);
        public override float CalculateSailFireDamage(Agent attackerAgent, IShipOrigin shipOrigin, float baseDamage, bool damageFromShipMachine) => BaseModel.CalculateSailFireDamage(attackerAgent, shipOrigin, baseDamage, damageFromShipMachine);
        public override float CalculateHullFireDamage(float baseFireDamage, IShipOrigin shipOrigin) => BaseModel.CalculateHullFireDamage(baseFireDamage, shipOrigin);
        public override float GetDamageMultiplierForBodyPart(BoneBodyPartType bodyPart, DamageTypes type, bool isHuman, bool isMissile) => BaseModel.GetDamageMultiplierForBodyPart(bodyPart, type, isHuman, isMissile);
        public override bool CanWeaponIgnoreFriendlyFireChecks(WeaponComponentData weapon) => BaseModel.CanWeaponIgnoreFriendlyFireChecks(weapon);
        public override bool CanWeaponDealSneakAttack(in AttackInformation attackInformation, WeaponComponentData weapon) => BaseModel.CanWeaponDealSneakAttack(in attackInformation, weapon);
        public override bool CanWeaponDismount(Agent attackerAgent, WeaponComponentData attackerWeapon, in Blow blow, in AttackCollisionData collisionData) => BaseModel.CanWeaponDismount(attackerAgent, attackerWeapon, in blow, in collisionData);
        public override bool CanWeaponKnockback(Agent attackerAgent, WeaponComponentData attackerWeapon, in Blow blow, in AttackCollisionData collisionData) => BaseModel.CanWeaponKnockback(attackerAgent, attackerWeapon, in blow, in collisionData);
        public override bool CanWeaponKnockDown(Agent attackerAgent, Agent victimAgent, WeaponComponentData attackerWeapon, in Blow blow, in AttackCollisionData collisionData) => BaseModel.CanWeaponKnockDown(attackerAgent, victimAgent, attackerWeapon, in blow, in collisionData);
        public override bool DecideCrushedThrough(Agent attackerAgent, Agent defenderAgent, float totalAttackEnergy, Agent.UsageDirection attackDirection, StrikeType strikeType, WeaponComponentData defendItem, bool isPassiveUsageHit) => BaseModel.DecideCrushedThrough(attackerAgent, defenderAgent, totalAttackEnergy, attackDirection, strikeType, defendItem, isPassiveUsageHit);
        public override float CalculateRemainingMomentum(float originalMomentum, in Blow b, in AttackCollisionData collisionData, Agent attacker, Agent victim, in MissionWeapon attackerWeapon, bool isCrushThrough) => BaseModel.CalculateRemainingMomentum(originalMomentum, in b, in collisionData, attacker, victim, in attackerWeapon, isCrushThrough);
        public override bool DecideAgentShrugOffBlow(Agent victimAgent, in AttackCollisionData collisionData, in Blow blow) => BaseModel.DecideAgentShrugOffBlow(victimAgent, in collisionData, in blow);
        public override bool DecideAgentDismountedByBlow(Agent attackerAgent, Agent victimAgent, in AttackCollisionData collisionData, WeaponComponentData attackerWeapon, in Blow blow) => BaseModel.DecideAgentDismountedByBlow(attackerAgent, victimAgent, in collisionData, attackerWeapon, in blow);
        public override bool DecideMountRearedByBlow(Agent attackerAgent, Agent victimAgent, in AttackCollisionData collisionData, WeaponComponentData attackerWeapon, in Blow blow) => BaseModel.DecideMountRearedByBlow(attackerAgent, victimAgent, in collisionData, attackerWeapon, in blow);
        public override bool ShouldMissilePassThroughAfterShieldBreak(Agent attackerAgent, WeaponComponentData attackerWeapon) => BaseModel.ShouldMissilePassThroughAfterShieldBreak(attackerAgent, attackerWeapon);
        public override float GetDismountPenetration(Agent attackerAgent, WeaponComponentData attackerWeapon, in Blow blow, in AttackCollisionData collisionData) => BaseModel.GetDismountPenetration(attackerAgent, attackerWeapon, in blow, in collisionData);
        public override float GetKnockBackPenetration(Agent attackerAgent, WeaponComponentData attackerWeapon, in Blow blow, in AttackCollisionData collisionData) => BaseModel.GetKnockBackPenetration(attackerAgent, attackerWeapon, in blow, in collisionData);
        public override float GetKnockDownPenetration(Agent attackerAgent, WeaponComponentData attackerWeapon, in Blow blow, in AttackCollisionData collisionData) => BaseModel.GetKnockDownPenetration(attackerAgent, attackerWeapon, in blow, in collisionData);
        public override float GetHorseChargePenetration() => BaseModel.GetHorseChargePenetration();
    }
}
