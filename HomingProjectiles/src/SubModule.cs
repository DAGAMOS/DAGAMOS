using TaleWorlds.MountAndBlade;

namespace HomingProjectiles
{
    // The entry point. The game creates this class when it loads our mod
    // (SubModule.xml points to it by name).
    public class SubModule : MBSubModuleBase
    {
        // The game calls this every time a "mission" starts. A mission is any 3D scene:
        // a battle, a siege, an arena fight, a hideout, a walk around town.
        // We add our arrow-steering code (HomingBehavior) to each one.
        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            mission.AddMissionBehavior(new HomingBehavior());
        }
    }
}
