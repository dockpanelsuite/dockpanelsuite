namespace WeifenLuo.WinFormsUI.Docking
{
    using ThemeVS2022;

    /// <summary>
    /// Visual Studio 2022 Light theme.
    /// </summary>
    public class VS2022LightTheme : VS2022ThemeBase
    {
        public VS2022LightTheme()
            : base(Decompress(Resources.vs2022light_vstheme))
        {
        }
    }
}
