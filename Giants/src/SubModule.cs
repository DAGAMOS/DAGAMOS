using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.ComponentInterfaces;
using TaleWorlds.CampaignSystem.ComponentInterfaces;

namespace GiantsOfCalradia
{
    // The entry point. SubModule.xml points the game to this class.
    //
    // The giant race itself needs no code: ModuleData/giant_skins.xml adds a "giant" race,
    // and because the game now has more than one race, its face/body editor shows a
    // "Race" choice in character creation (and at the barber). Pick "giant" there.
    // The code below adds what the XML can't: keeping giants through save/load, giant babies,
    // and the combat/health bonuses.
    public class SubModule : MBSubModuleBase
    {
        protected override void OnGameStart(Game game, IGameStarter gameStarter)
        {
            base.OnGameStart(game, gameStarter);
            if (!(game.GameType is Campaign) || !(gameStarter is CampaignGameStarter starter))
                return;

            starter.AddBehavior(new GiantsCampaignBehavior());
            // AddModel<T> hands our model the previous one (from the game or another mod),
            // which becomes our BaseModel.
            starter.AddModel<AgentApplyDamageModel>(new GiantDamageModel());
            starter.AddModel<CharacterStatsModel>(new GiantStatsModel());
        }
    }
}
