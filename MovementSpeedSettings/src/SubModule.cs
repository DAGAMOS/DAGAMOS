using TaleWorlds.MountAndBlade;

namespace MovementSpeedSettings
{
    // The entry point. The game creates this class when it loads our mod
    // (SubModule.xml points to it by name).
    public class SubModule : MBSubModuleBase
    {
        // The game calls this every time a "mission" starts. A mission is any 3D scene:
        // walking around a town, a battle, a tavern, a hideout, and so on.
        // We add our speed changer (SpeedBehavior) to each one.
        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            mission.AddMissionBehavior(new SpeedBehavior());
        }
    }
}
