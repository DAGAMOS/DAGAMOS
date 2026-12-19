using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace CharacterReloadACEPatch
{
    /// <summary>
    /// Entry point. The game creates this class because SubModule.xml names it.
    ///
    /// What the patch does, in plain words:
    ///  Character Reload (CR) and Advanced Character Editor (ACE) both change the face/body editor.
    ///  CR loads first, puts its hooks ("Harmony patches") into the game, and we load after it.
    ///  We then take back out ONLY the hooks CR put on the appearance editor and on how body
    ///  properties (the face numbers) are stored. Everything else CR does stays: hero editor,
    ///  clan/kingdom/settlement editors, banner editor, relationship manager, bonuses, etc.
    ///  ACE's own hooks are untouched, because we only remove hooks that carry CR's Harmony id.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        // The name CR uses for its hooks. Every Harmony patch remembers who added it.
        private const string CharacterReloadHarmonyId = "mod.CharacterReload.cnedwin";
        private const string OurHarmonyId = "dagamos.CharacterReloadACEPatch";
        private const string LogTag = "[CR-ACE Patch] ";

        // Game methods whose CR hooks we remove: "TypeName" -> method names.
        // ".ctor" means the constructor (the code that runs when the screen is created).
        // "get_X"/"set_X" are the read/write halves of a property called X.
        private static readonly Dictionary<string, string[]> AppearanceTargets = new Dictionary<string, string[]>
        {
            // The appearance editor screen itself (CR's "saved faces" panel is added here).
            { "BodyGeneratorView", new[] { ".ctor", "OnFinalize" } },
            // The barber / appearance screen. ACE does the same swap here, so CR's copy must go.
            { "GauntletBarberScreen", new[] { ".ctor", "OnFrameTick" } },
            // Slider labels "Name(+0.00)" and the voice clamp.
            { "FaceGenPropertyVM", new[] { "get_Name", "set_Value" } },
            { "FaceGenVM", new[] { "GetVoiceUIIndex" } },
            // CR's extended-key marker written when you edit/save a face.
            { "BodyGenerator", new[] { "RefreshFace", "SaveCurrentCharacter" } },
            // CR's rewriting of every character's stored face numbers (clashes with ACE's own marker).
            { "BasicCharacterObject", new[] { "GetBodyProperties" } },
            { "CharacterObject", new[] { "GetBodyProperties", "UpdatePlayerCharacterBodyProperties" } },
            { "Hero", new[] { "get_StaticBodyProperties" } },
            // CR's skins.xml "Smart Merge" (its extra slider keys). ACE adds its own keys instead.
            { "Module", new[] { "CreateProcessedSkinsXMLForNative" } },
        };

        private static bool _patched;
        private static int _removedCount;
        private static readonly List<string> Problems = new List<string>();

        // Runs while the game loads mods. Because we load after CR, CR's hooks already exist here.
        // It must happen this early so CR's skins.xml merge is gone before the game builds skins.
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            ApplyOnce();
        }

        // Runs when the main menu is about to show. Tell the player what happened.
        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            ApplyOnce();
            // Run again in case CR added any hook late; removing twice is harmless.
            RemoveCharacterReloadAppearanceHooks();

            string text = _removedCount > 0
                ? "Character Reload appearance editor disabled; Advanced Character Editor is in charge of faces."
                : "Character Reload hooks not found. Is Character Reload enabled and loaded before this patch?";
            InformationManager.DisplayMessage(new InformationMessage(LogTag + text,
                _removedCount > 0 ? Colors.Green : Colors.Yellow));
            foreach (string p in Problems)
                InformationManager.DisplayMessage(new InformationMessage(LogTag + p, Colors.Yellow));
            Problems.Clear();
        }

        // Runs when a campaign starts or loads. CR adds a behaviour here that rewrites every
        // hero's face numbers; we take it out (our OnGameStart runs after CR's).
        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            base.OnGameStart(game, gameStarterObject);
            if (gameStarterObject is CampaignGameStarter starter)
                RemoveNormalizeBehavior(starter);
        }

        private static void ApplyOnce()
        {
            if (_patched) return;
            _patched = true;
            try
            {
                RemoveCharacterReloadAppearanceHooks();
                BlockNormalization();
                UninstallNativeMorphGuard();
            }
            catch (Exception e)
            {
                Log("Unexpected error: " + e);
                Problems.Add("Error while patching, see rgl_log: " + e.Message);
            }
        }

        /// <summary>
        /// Goes through every game method that has hooks, and for the ones in AppearanceTargets
        /// removes the hooks owned by CR. Other mods' hooks on the same method stay.
        /// Harmony then rebuilds the method from the game's original code plus the remaining hooks,
        /// so ACE's own changes to the barber screen start working again.
        /// </summary>
        private static void RemoveCharacterReloadAppearanceHooks()
        {
            var harmony = new Harmony(OurHarmonyId);
            foreach (MethodBase method in Harmony.GetAllPatchedMethods().ToList())
            {
                if (!IsAppearanceTarget(method)) continue;

                Patches info = Harmony.GetPatchInfo(method);
                if (info == null || !info.Owners.Contains(CharacterReloadHarmonyId)) continue;

                try
                {
                    harmony.Unpatch(method, HarmonyPatchType.All, CharacterReloadHarmonyId);
                    _removedCount++;
                    Log("Removed CR hooks from " + method.DeclaringType?.FullName + "." + method.Name);
                }
                catch (Exception e)
                {
                    Log("Could not remove CR hooks from " + method.DeclaringType?.FullName + "." + method.Name + ": " + e);
                    Problems.Add("Could not unhook " + method.DeclaringType?.Name + "." + method.Name);
                }
            }
        }

        private static bool IsAppearanceTarget(MethodBase method)
        {
            Type type = method.DeclaringType;
            if (type == null || type.Namespace == null || !type.Namespace.StartsWith("TaleWorlds")) return false;
            return AppearanceTargets.TryGetValue(type.Name, out string[] names) && names.Contains(method.Name);
        }

        /// <summary>
        /// CR calls HeroUtils.NormalizeAllCharactersAndHeroes / NormalizeHero directly when a game
        /// loads. Those rewrite every hero's face numbers in CR's format, which fights ACE.
        /// We add our own small hook in front of them that says "skip".
        /// </summary>
        private static void BlockNormalization()
        {
            Type heroUtils = AccessTools.TypeByName("CharacterReload.Utils.HeroUtils");
            if (heroUtils == null)
            {
                Log("CharacterReload.Utils.HeroUtils not found; skipping normalization block.");
                return;
            }

            var harmony = new Harmony(OurHarmonyId);
            var skip = new HarmonyMethod(typeof(SubModule).GetMethod(nameof(SkipOriginal), BindingFlags.NonPublic | BindingFlags.Static));
            foreach (MethodInfo m in AccessTools.GetDeclaredMethods(heroUtils))
            {
                if (m.Name != "NormalizeAllCharactersAndHeroes" && m.Name != "NormalizeHero") continue;
                if (m.ReturnType != typeof(void))
                {
                    // A skipped method that returns something would hand back an empty value. Not safe, so leave it.
                    Log("Not blocking " + m.Name + " (it returns " + m.ReturnType.Name + ").");
                    continue;
                }
                harmony.Patch(m, prefix: skip);
                Log("Blocked CharacterReload HeroUtils." + m.Name);
            }
        }

        // A Harmony "prefix" that returns false means: do not run the original method.
        private static bool SkipOriginal() => false;

        /// <summary>
        /// CR's "Native Morph Guard" changes the game engine in memory so its extra sliders work.
        /// ACE has its own way, so we ask CR to take its engine change back out.
        /// Setting "experemental_morph": 0 in CR's config.json does the same thing without this.
        /// </summary>
        private static void UninstallNativeMorphGuard()
        {
            Type patcher = AccessTools.TypeByName("CharacterReload.Utils.NativeMemoryPatcher");
            MethodInfo uninstall = patcher == null ? null : AccessTools.Method(patcher, "Uninstall", Type.EmptyTypes);
            if (uninstall == null)
            {
                Log("NativeMemoryPatcher.Uninstall not found; nothing to undo.");
                return;
            }
            if (!uninstall.IsStatic)
            {
                Log("NativeMemoryPatcher.Uninstall is not static; leaving it. Set experemental_morph to 0 in CR's config.json.");
                Problems.Add("Set \"experemental_morph\": 0 in CharacterReload\\config.json");
                return;
            }
            uninstall.Invoke(null, null);
            Log("Called CharacterReload NativeMemoryPatcher.Uninstall().");
        }

        /// <summary>Removes CR's NormalizeBodyPropertiesBehavior from the campaign.</summary>
        private static void RemoveNormalizeBehavior(CampaignGameStarter starter)
        {
            try
            {
                FieldInfo field = AccessTools.Field(typeof(CampaignGameStarter), "_campaignBehaviors");
                if (!(field?.GetValue(starter) is IList list)) return;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (list[i]?.GetType().Name == "NormalizeBodyPropertiesBehavior"
                        && list[i].GetType().Namespace?.StartsWith("CharacterReload") == true)
                    {
                        list.RemoveAt(i);
                        Log("Removed CharacterReload NormalizeBodyPropertiesBehavior.");
                    }
                }
            }
            catch (Exception e)
            {
                Log("Could not remove NormalizeBodyPropertiesBehavior: " + e);
            }
        }

        // Writes a line to the game's log file (rgl_log_*.txt), useful if something goes wrong.
        private static void Log(string text) => Debug.Print(LogTag + text);
    }
}
