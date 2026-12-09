using System;
using System.Drawing;

namespace CourseStudentRegistration.UI
{
    public static class Theme
    {
        // The three brand colours
        public static readonly Color Dark = ColorTranslator.FromHtml("#0D3E7C");
        public static readonly Color Primary = ColorTranslator.FromHtml("#1579E6");
        public static readonly Color Light = ColorTranslator.FromHtml("#5BAFF9");

        // Neutrals
        public static readonly Color Background = ColorTranslator.FromHtml("#F3F5F8");
        public static readonly Color Surface = Color.White;
        public static readonly Color Border = ColorTranslator.FromHtml("#DCE2EA");
        public static readonly Color Text = ColorTranslator.FromHtml("#1E2A3A");
        public static readonly Color Muted = ColorTranslator.FromHtml("#667085");
        public static readonly Color RowAlt = ColorTranslator.FromHtml("#F8FAFC");
        public static readonly Color HeaderBack = ColorTranslator.FromHtml("#E8F1FC");
        public static readonly Color Selection = ColorTranslator.FromHtml("#D3E7FC");
        public static readonly Color Danger = ColorTranslator.FromHtml("#B42318");

        // sidebar shades derived from the dark brand colour
        public static readonly Color SideHover = ColorTranslator.FromHtml("#164A8F");

        public const int Radius = 6;
        public const int Gap = 16;
    }
}
