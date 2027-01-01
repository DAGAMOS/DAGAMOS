using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace PlayerSettlementTownFix
{
    /// <summary>
    /// Player Settlement's AddTown method calls a game method that no longer exists in that form,
    /// so .NET cannot even prepare AddTown to run. Harmony cannot patch it either, for the same
    /// reason. Instead we find the methods that CALL AddTown and make them call ours.
    /// </summary>
    public static class CallRedirector
    {
        private const string BrokenType = "BannerlordPlayerSettlement.Extensions.CraftingCampaignBehaviorExtensions";

        private static MethodInfo _broken;

        /// <summary>Returns how many calling methods were redirected (v7.5.1 has two).</summary>
        public static int Apply(Harmony harmony)
        {
            Type type = AccessTools.TypeByName(BrokenType);
            _broken = type == null ? null : AccessTools.DeclaredMethod(type, "AddTown");
            if (_broken == null)
            {
                return 0;
            }

            var transpiler = new HarmonyMethod(typeof(CallRedirector), nameof(ReplaceCall));
            List<MethodBase> callers = FindCallers(type.Assembly, _broken.MetadataToken);
            foreach (MethodBase caller in callers)
            {
                harmony.Patch(caller, transpiler: transpiler);
            }

            return callers.Count;
        }

        // A call is stored in the DLL as the byte 0x28 followed by the 4-byte id of the called method.
        private static List<MethodBase> FindCallers(Assembly assembly, int token)
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static
                                     | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            var callers = new List<MethodBase>();
            foreach (Type type in AccessTools.GetTypesFromAssembly(assembly))
            {
                foreach (MethodInfo method in type.GetMethods(all))
                {
                    byte[] il = ReadCode(method);
                    if (il == null)
                    {
                        continue;
                    }

                    for (int i = 0; i + 4 < il.Length; i++)
                    {
                        if (il[i] == 0x28 && BitConverter.ToInt32(il, i + 1) == token)
                        {
                            callers.Add(method);
                            break;
                        }
                    }
                }
            }

            return callers;
        }

        // Code for optional mods that are not installed cannot be read. Skip it.
        private static byte[] ReadCode(MethodInfo method)
        {
            try
            {
                return method.GetMethodBody()?.GetILAsByteArray();
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static IEnumerable<CodeInstruction> ReplaceCall(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo ours = AccessTools.Method(typeof(TownOrders), nameof(TownOrders.AddTown));
            return instructions.Select(instruction =>
            {
                if (instruction.Calls(_broken))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = ours;
                }

                return instruction;
            });
        }
    }
}
