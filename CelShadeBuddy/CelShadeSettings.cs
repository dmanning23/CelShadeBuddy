
namespace CelShadeBuddy
{
    /// <summary>
    /// Class holds all the settings used to tweak the cel shade effect.
    /// </summary>
    public class CelShadeSettings
    {
        #region Properties

        /// <summary>
        /// Name of a preset cel shade setting, for display to the user.
        /// </summary>
        public string Name { get; set; }

        //TODO: is this correct?
        public float CelShadeIntensity { get; set; }

        //TODO: how wide the outline should be
        public float CelShadeOutlineWidth { get; set; }

        //TODO: color of outline?

        #endregion

        #region Methods

        /// <summary>
        /// Constructs a new cel shade settings descriptor.
        /// </summary>
        public CelShadeSettings(string name,
            float celShadeIntensity,
            float celShadeOutlineWidth)
        {
            Name = name;
            CelShadeIntensity = celShadeIntensity;
            CelShadeOutlineWidth = celShadeOutlineWidth;
        }

        /// <summary>
        /// Table of preset cel shade settings, used by the sample program.
        /// </summary>
        public static CelShadeSettings[] PresetSettings =
        {
            //TODO
        };

        #endregion Methods
    }
}
