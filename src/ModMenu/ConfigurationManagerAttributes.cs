namespace ModMenu
{
    /// <summary>
    /// Display hints for this mod's own settings (BepInEx ConfigurationManager convention), with
    /// only the fields this mod uses.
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
