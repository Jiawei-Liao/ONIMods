using HarmonyLib;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;

namespace KeepMyOutfit
{
    public sealed class Mod : UserMod2
    {
        internal static Options Settings { get; private set; } = new Options();

        public override void OnLoad(Harmony harmony)
        {
            PUtil.InitLibrary();
            base.OnLoad(harmony);
            new POptions().RegisterOptions(this, typeof(Options));
            Settings = POptions.ReadSettings<Options>() ?? new Options();
        }
    }

    [RestartRequired]
    public sealed class Options
    {
        [Option("Hide Equipped Clothing", "Snazzy Suit, Primo Garb, Swimwear and Warm Coat.", "Clothing")]
        public bool HideClothing { get; set; } = true;

        [Option("Hide Pajamas", category: "Clothing")]
        public bool HidePajamas { get; set; }

        [Option("Hide Atmo Suit Body", "Includes customised Atmo Suits.", "Suits")]
        public bool HideAtmo { get; set; } = true;

        [Option("Hide Lead Suit Body", category: "Suits")]
        public bool HideLead { get; set; } = true;

        [Option("Hide Jet Suit Body", "Includes customised Jet Suits.", "Suits")]
        public bool HideJet { get; set; } = true;

        [Option("Hide Suit Helmets", "Applies to Atmo, Lead and Jet Suits, even when the suit body is visible.", "Suits")]
        public bool HideHelmets { get; set; }

        [Option("Hide Oxygen Masks", category: "Other Equipment")]
        public bool HideMasks { get; set; }

        [Option("Hide Rubber Boots", category: "Other Equipment")]
        public bool HideFootwear { get; set; }

        internal bool HideSuit(string id) => id switch
        {
            AtmoSuitConfig.ID => HideAtmo,
            LeadSuitConfig.ID => HideLead,
            JetSuitConfig.ID => HideJet,
            _ => false
        };

        internal bool HideAttachment(string point) =>
            (HideMasks && point == "mask_oxygen") ||
            (HideFootwear && point == "snapTo_foot");
    }
}
