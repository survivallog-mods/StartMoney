using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using SurvivalLog.ModShared;

namespace SurvivalLog.StartMoney;

[BepInPlugin(Guid, Name, Version)]
public sealed class StartMoneyPlugin : BasePlugin
{
    public const string Guid = "com.local.survivallog.startmoney";
    public const string Name = "StartMoney";
    public const string Version = "0.1.0";
    internal static new ManualLogSource Log;
    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<int> Amount;

    public override void Load()
    {
        Log = base.Log;
        Enabled = Config.Bind("General", "Enabled", true, "开局资金总开关（关闭=回到官方开局资金）。");
        Amount = Config.Bind("StartMoney", "Amount", 1000000, "开局基础资金。只对新存档和大重生后的新一轮生效；难度资金倍率和天赋加钱照常在它上面算。");
        Log.LogInfo("[StartMoney] loaded（Enabled=" + Enabled.Value + "，Amount=" + Amount.Value + "）");
        InitMoneyPatch.Install();
        WelcomeTip.Install(Log);
    }
}
