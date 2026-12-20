using System;
using System.Reflection;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using HarmonyLib;
using UnityEngine;

namespace SurvivalLog.StartMoney;

internal static class InitMoneyPatch
{
    private static bool _npcScope;
    private static bool _passthrough;
    private static bool _warned;

    internal static void Install()
    {
        try
        {
            var harmony = new Harmony(StartMoneyPlugin.Guid);
            var scale = AccessTools.Method(typeof(DifficultyTools), nameof(DifficultyTools.ScaleInitMoney));
            var agentInit = AccessTools.Method(typeof(BaseAgent), nameof(BaseAgent.Initialize),
                new[] { typeof(Config_Player), typeof(int), typeof(string), typeof(bool), typeof(Vector3), typeof(string) });
            if (scale == null || agentInit == null)
            {
                Fail("找不到 DifficultyTools.ScaleInitMoney 或 BaseAgent.Initialize(Config_Player…)");
                return;
            }

            harmony.Patch(scale, postfix: new HarmonyMethod(typeof(InitMoneyPatch), nameof(ScalePostfix)));
            harmony.Patch(agentInit,
                prefix: new HarmonyMethod(typeof(InitMoneyPatch), nameof(AgentInitPrefix)),
                postfix: new HarmonyMethod(typeof(InitMoneyPatch), nameof(AgentInitPostfix)));

            if (!HasPatch(scale, true) || !HasPatch(agentInit, false) || !HasPatch(agentInit, true))
            {
                Fail("钩子没挂上");
                return;
            }
            StartMoneyPlugin.Log.LogInfo("[StartMoney] 钩子已挂上：DifficultyTools.ScaleInitMoney postfix");
        }
        catch (Exception e)
        {
            Fail(e.Message);
        }
    }

    private static bool HasPatch(MethodBase method, bool postfix)
    {
        var info = Harmony.GetPatchInfo(method);
        return info != null && (postfix ? info.Postfixes.Count : info.Prefixes.Count) > 0;
    }

    private static void Fail(string why)
    {
        try
        {
            StartMoneyPlugin.Log.LogError("[StartMoney] 钩子未生效——本会话按官方开局资金：" + why);
        }
        catch { }
    }

    private static void ScalePostfix(ref int __result)
    {
        if (_passthrough || !StartMoneyPlugin.Enabled.Value || _npcScope) return;
        _passthrough = true;
        try
        {
            __result = DifficultyTools.ScaleInitMoney(Math.Max(0, StartMoneyPlugin.Amount.Value));
        }
        finally
        {
            _passthrough = false;
        }
    }

    private static void AgentInitPrefix(BaseAgent __instance)
    {
        var isPlayer = false;
        try
        {
            isPlayer = __instance != null && __instance.TryCast<LeadingRole>() != null;
        }
        catch (Exception e)
        {
            Warn(e.Message);
        }
        _npcScope = !isPlayer;
    }

    private static void AgentInitPostfix()
    {
        _npcScope = false;
    }

    private static void Warn(string why)
    {
        if (_warned) return;
        _warned = true;
        try
        {
            StartMoneyPlugin.Log.LogWarning("[StartMoney] 主角判定异常（本会话按官方开局资金）：" + why);
        }
        catch { }
    }
}
