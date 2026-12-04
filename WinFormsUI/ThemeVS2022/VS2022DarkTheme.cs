namespace WeifenLuo.WinFormsUI.Docking
{
    using ThemeVS2022;

    /// <summary>
    /// Visual Studio 2022 Dark theme.
    /// </summary>
    public class VS2022DarkTheme : VS2022ThemeBase
    {
        public VS2022DarkTheme()
            : base(Decompress(Resources.vs2022dark_vstheme))
        {
        }
    }
}
