namespace ModMenu
{
    /// <summary>
    /// Display hints for this mod's own settings, following the BepInEx ConfigurationManager
    /// convention (the Mods tab reads any class with this name by reflection). Only the fields this
    /// mod uses are declared.
    /// </summary>
#pragma warning disable 0649 // assigned through object initialisers, read via reflection
    internal sealed class ConfigurationManagerAttributes
    {
        public bool? Browsable;
        public bool? IsAdvanced;
        public int? Order;
        public string DispName;
        public string Description;
    }
#pragma warning restore 0649
}
