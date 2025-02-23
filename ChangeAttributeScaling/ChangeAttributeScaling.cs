using Database;
using HarmonyLib;
using PeterHan.PLib.Options;
using System.Collections.Generic;

namespace ChangeAttributeScaling
{
    [HarmonyPatch(typeof(AttributeConverters), "Create")]
    public class ChangeAttributeScaling
    {
        public static Config Settings { get; private set; }

        private static readonly Dictionary<string, System.Func<Config, float>> attributeMultipliers = new Dictionary<string, System.Func<Config, float>>();
        static ChangeAttributeScaling()
        {
            attributeMultipliers.Add("ToiletSpeed", config => config.ToiletSpeed);
            attributeMultipliers.Add("MovementSpeed", config => config.MovementSpeed);
            attributeMultipliers.Add("FarmedEffectDuration", config => config.FarmedEffectDuration);
            attributeMultipliers.Add("DiggingSpeed", config => config.DiggingSpeed);
            attributeMultipliers.Add("AttackDamage", config => config.AttackDamage);
            attributeMultipliers.Add("RanchingEffectDuration", config => config.RanchingEffectDuration);
            attributeMultipliers.Add("MachinerySpeed", config => config.MachinerySpeed);
            attributeMultipliers.Add("GeotuningSpeed", config => config.GeotuningSpeed);
            attributeMultipliers.Add("ArtSpeed", config => config.ArtSpeed);
            attributeMultipliers.Add("CookingSpeed", config => config.CookingSpeed);
            attributeMultipliers.Add("CompoundingSpeed", config => config.CompoundingSpeed);
            attributeMultipliers.Add("TemperatureInsulation", config => config.TemperatureInsulation);
            attributeMultipliers.Add("CarryAmountFromStrength", config => config.CarryAmountFromStrength);
            attributeMultipliers.Add("ResearchSpeed", config => config.ResearchSpeed);
            attributeMultipliers.Add("CapturableSpeed", config => config.CapturableSpeed);
            attributeMultipliers.Add("DoctorSpeed", config => config.DoctorSpeed);
            attributeMultipliers.Add("ImmuneLevelBoost", config => config.ImmuneLevelBoost);
            attributeMultipliers.Add("TrainingSpeed", config => config.TrainingSpeed);
            attributeMultipliers.Add("PowerTinkerEffectDuration", config => config.PowerTinkerEffectDuration);
            attributeMultipliers.Add("PlantTendSpeed", config => config.PlantTendSpeed);
            attributeMultipliers.Add("SeedHarvestChance", config => config.SeedHarvestChance);
            attributeMultipliers.Add("ConstructionSpeed", config => config.ConstructionSpeed);
            attributeMultipliers.Add("PilotingSpeed", config => config.PilotingSpeed);
            attributeMultipliers.Add("HarvestSpeed", config => config.HarvestSpeed);
            attributeMultipliers.Add("TidyingSpeed", config => config.TidyingSpeed);
        }

        private static void Prefix(string id, ref float multiplier)
        {
            Settings = POptions.ReadSettings<Config>();
            if (Settings != null && attributeMultipliers.TryGetValue(id, out var getMultiplier))
            {
                multiplier = getMultiplier(Settings);
            }
        }
    }
}
