using HarmonyLib;
using PeterHan.PLib.Options;

namespace ChangeAttributeScaling
{
    [HarmonyPatch(typeof(Game), "Load")]
    public class InitializePatch
    {
        public static Config Settings { get; set; }

        public static void Prefix() => InitializePatch.ReadSettings();

        public static void ReadSettings()
        {
            InitializePatch.Settings = POptions.ReadSettings<Config>();
            if (InitializePatch.Settings == null)
                return;
            InitializePatch.Settings = new Config();
        }
    }
}
