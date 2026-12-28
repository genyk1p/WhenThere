using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using KSP.Localization;
using UnityEngine;

namespace WhenThere
{
    /// <summary>When the label is shown.</summary>
    public enum Showing
    {
        Always,
        WithKey,
        Never,
    }

    /// <summary>The game's difficulty settings, a page of its own. The save keeps it by the name of the class alone, without the mod's: the name must not be met in another mod.</summary>
    public class WhenThereOptions : GameParameters.CustomParameterNode
    {
        public override string Title => Localizer.Format("#WhenThere_Set_Title");
        public override GameParameters.GameMode GameMode => GameParameters.GameMode.ANY;
        public override string Section => "WhenThere";
        public override string DisplaySection => "#WhenThere_Set_Title";
        public override int SectionOrder => 1;
        public override bool HasPresets => false;

        /// <summary>What the save keeps: the words on the page depend on the language and on the player's key.</summary>
        public Showing showing = Showing.Always;

        /// <summary>The line of the page: the game shows a list of texts as a slider, and an enum with its English names.</summary>
        [GameParameters.CustomParameterUI("#WhenThere_Set_Show", toolTip = "#WhenThere_Set_Show_Tip", autoPersistance = false)]
        public string Show
        {
            get => Words()[(int)showing];
            set
            {
                int i = Array.IndexOf(Words(), value);
                if (i >= 0) showing = (Showing)i;
            }
        }

        public override IList ValidValues(MemberInfo member) => member.Name == nameof(Show) ? Words() : null;

        static string[] Words() => new[]
        {
            Localizer.Format("#WhenThere_Set_Always"),
            Localizer.Format("#WhenThere_Set_WithKey", KeyName()),
            Localizer.Format("#WhenThere_Set_Never"),
        };

        /// <summary>The key of «Modifier key» of the game's settings; Alt unless the player has changed it.</summary>
        static string KeyName()
        {
            KeyCode key = GameSettings.MODIFIER_KEY.primary.code;
            if (key == KeyCode.None) key = GameSettings.MODIFIER_KEY.secondary.code;
            switch (key)
            {
                case KeyCode.LeftAlt:
                case KeyCode.RightAlt:
                case KeyCode.AltGr: return "Alt";
                case KeyCode.LeftControl:
                case KeyCode.RightControl: return "Ctrl";
                case KeyCode.LeftShift:
                case KeyCode.RightShift: return "Shift";
                default: return key.ToString();
            }
        }

        static bool failed;

        public static bool Wanted
        {
            get
            {
                Showing now = Showing.Always;
                try
                {
                    now = HighLogic.CurrentGame?.Parameters?.CustomParams<WhenThereOptions>()?.showing ?? Showing.Always;
                }
                catch (Exception e)
                {
                    if (!failed) Log.Error($"the setting is not read, the label is always shown (logged once): {e}");
                    failed = true;
                }
                return now == Showing.Always || now == Showing.WithKey && GameSettings.MODIFIER_KEY.GetKey(true);
            }
        }
    }
}
