using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BlackHole
{
    /// <summary>
    /// Interaction logic for AboutWindow.xaml
    /// </summary>
    public partial class AboutWindow : Window
    {
        public AboutWindow()
        {
            InitializeComponent();

            VersionText.Text = $"Version {System.Reflection.Assembly.GetExecutingAssembly().GetName().Version} · Running on .NET {Environment.Version.ToString()}";
        }

        private void OKButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Hyperlink_Click(object sender, RoutedEventArgs e)
        {
            var uri = new Uri("pack://application:,,,/THIRD-PARTY-NOTICES.txt", UriKind.Absolute);
            var streamInfo = Application.GetResourceStream(uri);
            using (var fileStream = File.OpenWrite(Path.Combine(Path.GetTempPath(), "THIRD-PARTY-NOTICES.txt")))
            {
                streamInfo.Stream.CopyTo(fileStream);
            }
            var psi = new System.Diagnostics.ProcessStartInfo()
            {
                FileName = Path.Combine(Path.GetTempPath(), "THIRD-PARTY-NOTICES.txt"),
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(psi);
        }
    }
}
