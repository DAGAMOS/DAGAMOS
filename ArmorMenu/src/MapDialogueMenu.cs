using System.Collections.Generic;
using System.Reflection;
using SandBox.View.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade.View;
using TaleWorlds.ScreenSystem;

namespace ArmorMenu
{
    // The menu in dialogue on the world map. There is no real scene there: the game draws the person you
    // talk to (and up to two guards) into a picture, called a "tableau". You are not in that picture.
    public class MapDialogueMenu : IMenuPlace<AgentVisuals>
    {
        // The game keeps these private, so we look them up by name. If a game update renames them,
        // this menu simply stays off on the map.
        private static readonly FieldInfo PeopleField = Private("_agentVisuals");
        private static readonly FieldInfo LeaderOutfitField = Private("_opponentLeaderEquipmentCache");

        private readonly MenuController<AgentVisuals> _menu;
        private MapConversationTableau _tableau;

        public MapDialogueMenu() => _menu = new MenuController<AgentVisuals>(this);

        // Called every frame, also outside dialogue.
        public void Tick()
        {
            MapConversationTableau tableau = Campaign.Current == null || PeopleField == null || LeaderOutfitField == null
                ? null
                : MapScreen.Instance?.GetMapView<MapConversationView>()?.ConversationMission?.ConversationTableau;
            if (tableau != _tableau)
            {
                _menu.Shutdown();   // A dialogue began or ended.
                _tableau = tableau;
            }
            if (_tableau == null) return;
            _menu.Tick();
            _menu.ApplyClicks();
        }

        private List<AgentVisuals> InPicture => PeopleField.GetValue(_tableau) as List<AgentVisuals> ?? new List<AgentVisuals>();
        private bool IsLeader(AgentVisuals person) => InPicture.IndexOf(person) == 0;
        private static CharacterObject Partner => Campaign.Current?.ConversationManager?.OneToOneConversationCharacter;

        // ---------- What the menu asks about this place ----------

        ScreenBase IMenuPlace<AgentVisuals>.Screen => MapScreen.Instance;

        bool IMenuPlace<AgentVisuals>.CanUse =>
            _tableau != null && MapScreen.Instance != null && ScreenManager.TopScreen == MapScreen.Instance
            && !MapScreen.Instance.IsEscapeMenuOpened;

        bool IMenuPlace<AgentVisuals>.KeyPressed(InputKey key, bool menuIsOpen) => Keys.PressedInDialogue(key);
        string IMenuPlace<AgentVisuals>.CloseHint => " to close";

        List<AgentVisuals> IMenuPlace<AgentVisuals>.People() => InPicture.FindAll(((IMenuPlace<AgentVisuals>)this).IsSuitable);
        AgentVisuals IMenuPlace<AgentVisuals>.StartWith(List<AgentVisuals> people) => people[0];

        // Adults only, always, as in scenes.
        bool IMenuPlace<AgentVisuals>.IsSuitable(AgentVisuals person)
        {
            if (person == null || !InPicture.Contains(person) || person.GetEquipment() == null) return false;
            if (person.GetBodyProperties().Age < People.AdultAge) return false;
            return !IsLeader(person) || (Partner != null && Partner.Age >= People.AdultAge);
        }

        string IMenuPlace<AgentVisuals>.NameOf(AgentVisuals person) =>
            IsLeader(person) ? Partner.Name.ToString() : "Guard " + InPicture.IndexOf(person);

        Equipment IMenuPlace<AgentVisuals>.OutfitOf(AgentVisuals person) => person.GetEquipment();

        void IMenuPlace<AgentVisuals>.Dress(AgentVisuals person, Equipment outfit)
        {
            // The game compares the leader's outfit with this note every frame and redraws everyone when it
            // differs, which would dress them again. So the note has to change together with the outfit.
            if (IsLeader(person)) LeaderOutfitField.SetValue(_tableau, outfit.CalculateEquipmentCode());
            person.Refresh(needBatchedVersionForWeaponMeshes: false, person.GetCopyAgentVisualsData().Equipment(outfit));
            person.SetAgentLodZeroOrMaxExternal(makeZero: true);   // Full detail, as the game does here.
        }

        void IMenuPlace<AgentVisuals>.Outline(AgentVisuals person, bool on) { }   // Few people, no need.

        private static FieldInfo Private(string name)
        {
            FieldInfo field = typeof(MapConversationTableau).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) Debug.Print("[ArmorMenu] " + name + " not found: the menu is off in world map dialogue.");
            return field;
        }
    }
}
