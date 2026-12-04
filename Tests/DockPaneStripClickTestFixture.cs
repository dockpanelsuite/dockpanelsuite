using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using NUnit.Framework;
using WeifenLuo.WinFormsUI.Docking;

namespace Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class DockPaneStripClickTestFixture
    {
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int MK_LBUTTON = 0x0001;
        private const int CS_DBLCLKS = 0x0008;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private static IntPtr MakeLParam(int x, int y)
        {
            return (IntPtr)((y << 16) | (x & 0xFFFF));
        }

        private static void LeftClick(Control control, Point clientPoint)
        {
            IntPtr lParam = MakeLParam(clientPoint.X, clientPoint.Y);
            SendMessage(control.Handle, WM_LBUTTONDOWN, (IntPtr)MK_LBUTTON, lParam);
            SendMessage(control.Handle, WM_LBUTTONUP, IntPtr.Zero, lParam);
            Application.DoEvents();
        }

        private static Rectangle GetCloseButtonRect(DockPaneStripBase strip, int index)
        {
            var method = strip.GetType().GetMethod(
                "GetCloseButtonRect",
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(int) },
                null);
            Assert.That(method, Is.Not.Null, "GetCloseButtonRect(int) should exist on strip.");
            return (Rectangle)method.Invoke(strip, new object[] { index });
        }

        private static Rectangle GetTabRectangle(DockPaneStripBase strip, int index)
        {
            var method = strip.GetType().GetMethod(
                "GetTabRectangle",
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(int) },
                null);
            Assert.That(method, Is.Not.Null, "GetTabRectangle(int) should exist on strip.");
            return (Rectangle)method.Invoke(strip, new object[] { index });
        }

        private static Point CenterOf(Rectangle rect)
        {
            return new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
        }

        private static (Form form, DockPanel panel) CreateHost(ThemeBase theme)
        {
            var form = new Form
            {
                Size = new Size(800, 600),
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-32000, -32000),
            };
            var panel = new DockPanel
            {
                Dock = DockStyle.Fill,
                Theme = theme,
            };
            form.Controls.Add(panel);
            form.Show();
            Application.DoEvents();
            return (form, panel);
        }

        [TestCase(typeof(VS2013LightTheme))]
        [TestCase(typeof(VS2012LightTheme))]
        public void TabStrip_DisablesStandardDoubleClickClassStyle(Type themeType)
        {
            var theme = (ThemeBase)Activator.CreateInstance(themeType);
            var (form, panel) = CreateHost(theme);
            using (form)
            {
                var doc1 = new DockContent { Text = "Doc1" };
                doc1.Show(panel, DockState.Document);
                Application.DoEvents();

                var strip = doc1.Pane.TabStripControl;
                var createParamsProp = typeof(Control).GetProperty("CreateParams", BindingFlags.Instance | BindingFlags.NonPublic);
                var cp = (CreateParams)createParamsProp.GetValue(strip);
                Assert.That(cp.ClassStyle & CS_DBLCLKS, Is.EqualTo(0));
            }
        }

        [TestCase(typeof(VS2013LightTheme))]
        [TestCase(typeof(VS2012LightTheme))]
        public void RapidClicksOnCloseButton_EqualWidthTabs_ClosesBothWithoutFloating(Type themeType)
        {
            var theme = (ThemeBase)Activator.CreateInstance(themeType);
            var (form, panel) = CreateHost(theme);
            using (form)
            {
                var doc1 = new DockContent { Text = "Doc1" };
                var doc2 = new DockContent { Text = "Doc2" };
                doc1.Show(panel, DockState.Document);
                doc2.Show(panel, DockState.Document);
                Application.DoEvents();

                var strip = doc1.Pane.TabStripControl;
                strip.Refresh();
                var closePoint = CenterOf(GetCloseButtonRect(strip, 0));

                LeftClick(strip, closePoint);
                Assert.That(doc1.IsDisposed, Is.True, "First click should close Doc1.");
                Assert.That(doc2.IsDisposed, Is.False, "Doc2 should still be open after first click.");
                Assert.That(doc2.IsFloat, Is.False, "Doc2 should not float.");

                LeftClick(strip, closePoint);
                Assert.That(doc2.IsDisposed, Is.True, "Second rapid click on Doc2's close button should close Doc2.");
                Assert.That(doc2.IsFloat, Is.False, "Doc2 should not float on rapid second click.");
            }
        }

        [TestCase(typeof(VS2013LightTheme))]
        [TestCase(typeof(VS2012LightTheme))]
        public void RapidClicksOnCloseButton_WiderSecondTab_SecondClickActivatesThirdClickFloats(Type themeType)
        {
            var theme = (ThemeBase)Activator.CreateInstance(themeType);
            var (form, panel) = CreateHost(theme);
            using (form)
            {
                var doc1 = new DockContent { Text = "Doc1" };
                var doc2 = new DockContent { Text = "Much Longer Document Title" };
                var doc3 = new DockContent { Text = "Doc3" };
                doc1.Show(panel, DockState.Document);
                doc2.Show(panel, DockState.Document);
                doc3.Show(panel, DockState.Document);
                Application.DoEvents();

                var pane = doc1.Pane;
                var strip = pane.TabStripControl;
                strip.Refresh();
                var doc1ClosePoint = CenterOf(GetCloseButtonRect(strip, 0));

                // Click 1: closes Doc1; Doc2 shifts left so doc1ClosePoint is now over Doc2's title.
                LeftClick(strip, doc1ClosePoint);
                Assert.That(doc1.IsDisposed, Is.True);
                Assert.That(doc2.IsDisposed, Is.False);
                Assert.That(doc2.IsFloat, Is.False);

                // Click 2: treated as a single click on Doc2's title (activates Doc2, does not float or close).
                LeftClick(strip, doc1ClosePoint);
                Assert.That(doc2.IsDisposed, Is.False, "Doc2 should not close when clicking its title.");
                Assert.That(doc2.IsFloat, Is.False, "Doc2 should not float on the first click on its title.");
                Assert.That(pane.ActiveContent, Is.SameAs(doc2), "Doc2 should be activated.");

                // Click 3: second rapid click on Doc2's title should float Doc2.
                LeftClick(strip, doc1ClosePoint);
                Assert.That(doc2.IsFloat, Is.True, "Second rapid click on Doc2's title should float Doc2.");
            }
        }

        [TestCase(typeof(VS2013LightTheme))]
        [TestCase(typeof(VS2012LightTheme))]
        public void RapidClicksOnCloseButton_NarrowerSecondTab_SecondClickOnEmptySpaceDoesNothing(Type themeType)
        {
            var theme = (ThemeBase)Activator.CreateInstance(themeType);
            var (form, panel) = CreateHost(theme);
            using (form)
            {
                var doc1 = new DockContent { Text = "Much Longer Document Title" };
                var doc2 = new DockContent { Text = "A" };
                doc1.Show(panel, DockState.Document);
                doc2.Show(panel, DockState.Document);
                Application.DoEvents();

                var strip = doc1.Pane.TabStripControl;
                strip.Refresh();
                var doc1ClosePoint = CenterOf(GetCloseButtonRect(strip, 0));

                LeftClick(strip, doc1ClosePoint);
                Assert.That(doc1.IsDisposed, Is.True);
                Assert.That(doc2.IsDisposed, Is.False);

                // Click 2 lands on empty strip space to the right of Doc2.
                LeftClick(strip, doc1ClosePoint);
                Assert.That(doc2.IsDisposed, Is.False);
                Assert.That(doc2.IsFloat, Is.False);
            }
        }

        [TestCase(typeof(VS2013LightTheme))]
        [TestCase(typeof(VS2012LightTheme))]
        public void RapidClicksOnCloseButton_WhenCloseCancelled_DoesNotFloat(Type themeType)
        {
            var theme = (ThemeBase)Activator.CreateInstance(themeType);
            var (form, panel) = CreateHost(theme);
            using (form)
            {
                int closingCount = 0;
                var doc1 = new DockContent { Text = "Doc1" };
                doc1.FormClosing += (s, e) =>
                {
                    closingCount++;
                    e.Cancel = true;
                };
                var doc2 = new DockContent { Text = "Doc2" };
                doc1.Show(panel, DockState.Document);
                doc2.Show(panel, DockState.Document);
                Application.DoEvents();

                var strip = doc1.Pane.TabStripControl;
                strip.Refresh();
                var doc1ClosePoint = CenterOf(GetCloseButtonRect(strip, 0));

                LeftClick(strip, doc1ClosePoint);
                LeftClick(strip, doc1ClosePoint);

                Assert.That(closingCount, Is.EqualTo(2));
                Assert.That(doc1.IsFloat, Is.False, "Cancelled close-button clicks must not float the tab.");
                Assert.That(doc2.IsFloat, Is.False);
            }
        }

        [TestCase(typeof(VS2013LightTheme))]
        [TestCase(typeof(VS2012LightTheme))]
        public void DoubleClickOnTabBody_FloatsTab(Type themeType)
        {
            var theme = (ThemeBase)Activator.CreateInstance(themeType);
            var (form, panel) = CreateHost(theme);
            using (form)
            {
                var doc1 = new DockContent { Text = "Document1" };
                var doc2 = new DockContent { Text = "Document2" };
                doc1.Show(panel, DockState.Document);
                doc2.Show(panel, DockState.Document);
                Application.DoEvents();

                var strip = doc1.Pane.TabStripControl;
                strip.Refresh();
                var tabRect = GetTabRectangle(strip, 0);
                var bodyPoint = new Point(tabRect.X + 10, tabRect.Y + tabRect.Height / 2);

                LeftClick(strip, bodyPoint);
                Assert.That(doc1.IsFloat, Is.False);

                LeftClick(strip, bodyPoint);
                Assert.That(doc1.IsFloat, Is.True, "Double-clicking a tab's body should float the tab.");
            }
        }
    }
}
