using System.Collections.Generic;
using System.Linq;
using SandBox;
using SandBox.Missions.MissionLogics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;

namespace BedroomVisits
{
    // Runs inside the bedroom: the player comes alone, and the host is there waiting.
    internal sealed class RoomLogic : MissionLogic
    {
        private readonly Visit _visit;
        private List<AccompanyingCharacter> _leftOutside;
        private Location _borrowedPlace;
        private LocationCharacter _borrowedCharacter;

        public RoomLogic(Visit visit) { _visit = visit; }

        // Before anyone appears: companions who normally walk with the player wait outside.
        public override void EarlyStart()
        {
            base.EarlyStart();
            var followers = PlayerEncounter.LocationEncounter?.CharactersAccompanyingPlayer;
            if (followers == null) return;
            _leftOutside = followers.ToList();
            followers.Clear();
        }

        // The game has put the player in the room by now.
        public override void AfterStart()
        {
            base.AfterStart();
            TakeCompanionsBack();
            if (!Log.Guard("bringing in the host", SpawnHost))
                Log.Show(_visit.Host.Name + " isn't here. Press Tab to leave.");
        }

        private void SpawnHost()
        {
            GameEntity place = Mission.Scene.FindEntityWithTag("bedroom_host");
            var complex = Settlement.CurrentSettlement.LocationComplex;
            var usual = complex.GetLocationCharacterOfHero(_visit.Host);
            var host = CreateHost(usual?.AgentOrigin);
            if (usual == null)
            {
                // The game looks talk partners up in the settlement, so they must be somewhere in it.
                _borrowedPlace = complex.GetLocationWithId("lordshall") ?? complex.GetLocationWithId("village_center");
                _borrowedCharacter = host;
                _borrowedPlace?.AddCharacter(host);
            }
            _visit.Location.AddCharacter(host);

            var frame = place.GetGlobalFrame();
            frame.rotation.OrthonormalizeAccordingToForwardAndKeepUpAsZAxis();
            Mission.GetMissionBehavior<MissionAgentHandler>()
                .SpawnWanderingAgentWithInitialFrame(host, frame, WeakGameEntity.Invalid, true);
        }

        private LocationCharacter CreateHost(IAgentOriginBase origin)
        {
            var hero = _visit.Host;
            var character = hero.CharacterObject;
            if (origin == null)
                origin = hero.PartyBelongedTo != null
                    ? (IAgentOriginBase)new PartyAgentOrigin(hero.PartyBelongedTo.Party, character)
                    : new SimpleAgentOrigin(character);
            Monster monster = TaleWorlds.Core.FaceGen.GetMonsterWithSuffix(character.Race, "_settlement");
            var data = new AgentData(origin).Monster(monster).NoHorses(true);
            return new LocationCharacter(data, SandBoxManager.Instance.AgentBehaviorManager.AddFixedCharacterBehaviors,
                null, true, LocationCharacter.CharacterRelations.Neutral,
                ActionSetCode.GenerateActionSetNameWithSuffix(monster, character.IsFemale, "_lord"), true);
        }

        private void TakeCompanionsBack()
        {
            if (_leftOutside == null) return;
            PlayerEncounter.LocationEncounter?.CharactersAccompanyingPlayer.AddRange(_leftOutside);
            _leftOutside = null;
        }

        // The player has left.
        public override void OnRemoveBehavior()
        {
            TakeCompanionsBack();
            if (_borrowedPlace != null && _borrowedPlace.ContainsCharacter(_borrowedCharacter))
                _borrowedPlace.RemoveLocationCharacter(_borrowedCharacter);
            if (Visit.Current == _visit)
            {
                Visit.Current = null;
                AiLink.Remember(_visit);
            }
            base.OnRemoveBehavior();
        }
    }
}
