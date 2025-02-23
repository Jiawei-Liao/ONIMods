using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace ChangeAttributeScaling
{
    [JsonObject(MemberSerialization.OptIn)]
    [RestartRequired]
    public class Config
    {
        [Option("Skill Levelling Speed", "Determines how quickly a duplicant gains skill points", null)]
        [Limit(0.0, 1.0)]
        [JsonProperty]
        public float TrainingSpeed { get; set; }

        [Option("Research Speed", "Determines how quickly a duplicant conducts research", null)]
        [Limit(0.0, 4.0)]
        [JsonProperty]
        public float ResearchSpeed { get; set; }

        [Option("Movement Speed", "Determines a duplicant's movement speed", null)]
        [Limit(0.0, 1.0)]
        [JsonProperty]
        public float MovementSpeed { get; set; }

        [Option("Construction Speed", "Determines a duplicant's building speed", null)]
        [Limit(0.0, 2.5)]
        [JsonProperty]
        public float ConstructionSpeed { get; set; }

        [Option("Digging Speed", "Determines a duplicant's digging speed", null)]
        [Limit(0.0, 2.5)]
        [JsonProperty]
        public float DiggingSpeed { get; set; }

        [Option("Carry Amount", "Determines a duplicant's carrying capacity per strength skill level", null)]
        [Limit(0.0, 400.0)]
        [JsonProperty]
        public float CarryAmountFromStrength { get; set; }

        [Option("Machinery Speed", "Determines how quickly a duplicant uses machines", null)]
        [Limit(0.0, 1.0)]
        [JsonProperty]
        public float MachinerySpeed { get; set; }

        [Option("Cooking Speed", "Determines how quickly a duplicant prepares food", null)]
        [Limit(0.0, 0.5)]
        [JsonProperty]
        public float CookingSpeed { get; set; }

        [Option("Art Speed", "Determines how quickly a duplicant produces artwork", null)]
        [Limit(0.0, 1.0)]
        [JsonProperty]
        public float ArtSpeed { get; set; }

        [Option("Piloting Speed", "Determines how long it takes a duplicant to complete a space mission", null)]
        [Limit(0.0, 0.25)]
        [JsonProperty]
        public float PilotingSpeed { get; set; }

        [Option("Harvest Speed", "Determines how quickly a duplicant harvests crops", null)]
        [Limit(0.0, 0.5)]
        [JsonProperty]
        public float HarvestSpeed { get; set; }

        [Option("Plant Tend Speed", "Determines how quickly a duplicant tends crops", null)]
        [Limit(0.0, 0.25)]
        [JsonProperty]
        public float PlantTendSpeed { get; set; }

        [Option("Seed Harvest Chance", "Determines the chance of a seed dropping from a harvest", null)]
        [Limit(0.0, 1.0)]
        [JsonProperty]
        public float SeedHarvestChance { get; set; }

        [Option("Doctor Speed", "Determines a duplicant's ability to care for sick peers", null)]
        [Limit(0.0, 2.0)]
        [JsonProperty]
        public float DoctorSpeed { get; set; }

        [Option("Compounding Speed", "Determines how quickly a duplicant fabricates medicine", null)]
        [Limit(0.0, 1.0)]
        [JsonProperty]
        public float CompoundingSpeed { get; set; }

        [Option("Tidying Speed", "Determines how quickly a duplicant cleans", null)]
        [Limit(0.0, 2.5)]
        [JsonProperty]
        public float TidyingSpeed { get; set; }

        [Option("Capturable Speed", "Determines how efficiently a duplicant catches critters", null)]
        [Limit(0.0, 0.5)]
        [JsonProperty]
        public float CapturableSpeed { get; set; }

        [Option("Geotuning Speed", "Determines how quickly a duplicant uses the geotuner", null)]
        [Limit(0.0, 0.5)]
        [JsonProperty]
        public float GeotuningSpeed { get; set; }

        [Option("Attack Damage", "Determines a duplicants attack damage", null)]
        [Limit(0.0, 0.5)]
        [JsonProperty]
        public float AttackDamage { get; set; }

        [Option("Ranching Effect Duration", "Determines the duration of the \"groomed\" buff", null)]
        [Limit(0.0, 1.0)]
        [JsonProperty]
        public float RanchingEffectDuration { get; set; }

        [Option("Farmer's Touch Duration", "Determines the duration of the \"farmer's touch\" buff", null)]
        [Limit(0.0, 1.0)]
        [JsonProperty]
        public float FarmedEffectDuration { get; set; }

        [Option("Engie's Tune-Up Effect Duration", "Determines the duration of the \"Engie's Tune-Up Effect\" buff", null)]
        [Limit(0.0, 0.25)]
        [JsonProperty]
        public float PowerTinkerEffectDuration { get; set; }

        [Option("Toilet Speed", "Determines how quickly a duplicant uses the toilet", null)]
        [Limit(0.0, 10.0)]
        [JsonProperty]
        public float ToiletSpeed { get; set; }

        [Option("Immune Level Boost", "Something to do with immunity I guess", null)]
        [Limit(0.0, 0.01)]
        [JsonProperty]
        public float ImmuneLevelBoost { get; set; }

        [Option("Temperature Insulation", "Something to do with insulation I guess", null)]
        [Limit(0.0, 1.0)]
        [JsonProperty]
        public float TemperatureInsulation { get; set; }

        public Config()
        {
            this.MovementSpeed = 0.1f;
            this.ConstructionSpeed = 0.25f;
            this.DiggingSpeed = 0.25f;
            this.MachinerySpeed = 0.1f;
            this.HarvestSpeed = 0.05f;
            this.PlantTendSpeed = 0.025f;
            this.CompoundingSpeed = 0.1f;
            this.ResearchSpeed = 0.4f;
            this.TrainingSpeed = 0.1f;
            this.CookingSpeed = 0.05f;
            this.ArtSpeed = 0.1f;
            this.DoctorSpeed = 0.2f;
            this.TidyingSpeed = 0.25f;
            this.AttackDamage = 0.05f;
            this.PilotingSpeed = 0.025f;
            this.ImmuneLevelBoost = 1f / 600f;
            this.ToiletSpeed = 1f;
            this.CarryAmountFromStrength = 40f;
            this.TemperatureInsulation = 0.1f;
            this.SeedHarvestChance = 0.033f;
            this.CapturableSpeed = 0.05f;
            this.GeotuningSpeed = 0.05f;
            this.RanchingEffectDuration = 0.1f;
            this.FarmedEffectDuration = 0.1f;
            this.PowerTinkerEffectDuration = 0.025f;
        }
    }
}
