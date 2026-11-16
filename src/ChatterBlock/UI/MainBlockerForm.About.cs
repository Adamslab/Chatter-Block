using System.IO;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public partial class MainBlockerForm
    {
        private static TabPage CreateAboutPage()
        {
            var page = Page("About");
            string about, license, assets;
            var assembly = typeof(MainBlockerForm).Assembly;
            using (var reader = new StreamReader(assembly.GetManifestResourceStream("ChatterBlock.About")))
                about = reader.ReadToEnd();
            using (var reader = new StreamReader(assembly.GetManifestResourceStream("ChatterBlock.License")))
                license = reader.ReadToEnd();
            using (var reader = new StreamReader(assembly.GetManifestResourceStream("ChatterBlock.AssetNotices"))) assets = reader.ReadToEnd();
            about = about.Replace("# Chatter Block", "Chatter Block " + Application.ProductVersion).Replace("<version>", Application.ProductVersion.Substring(0, Application.ProductVersion.LastIndexOf('.')));
            page.Controls.Add(new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, AccessibleName = "About Chatter Block and license", Text = (about + "\n\nAsset notices\n\n" + assets + "\n\nFull license\n\n" + license).Replace("\r\n", "\n").Replace("\n", "\r\n") });
            return page;
        }
    }
}
