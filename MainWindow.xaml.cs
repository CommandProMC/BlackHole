using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using SystemIcons = System.Drawing.SystemIcons;

namespace BlackHole
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        [LibraryImport("dwmapi.dll")]
        private static partial int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

        private const int DWMWA_CAPTION_BUTTON_BOUNDS = 5;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        public MainWindow()
        {
            InitializeComponent();

            this.SourceInitialized += MainWindow_SourceInitialized;
            this.LayoutUpdated += MainWindow_LayoutUpdated;
            this.StateChanged += MainWindow_StateChanged;
            this.Activated += MainWindow_Activated;
            this.Deactivated += MainWindow_Deactivated;

            Uri resourceUri = new Uri("pack://application:,,,/Assets/BlackHole.gif");

            try
            {
                var streamInfo = Application.GetResourceStream(resourceUri);
                if (streamInfo != null)
                {
                    var path = Path.Combine(Path.GetTempPath(), "BlackHole.gif");

                    using (var fileStream = File.Create(path))
                    {
                        streamInfo.Stream.CopyTo(fileStream);
                    }

                    BackdropImage.Source = new Uri(path);
                    BackdropImage.Play();
                }
            }
            catch (Exception ex)
            {
                RootGrid.Background = new ImageBrush
                {
                    ImageSource = new BitmapImage(new Uri("pack:///application:,,,/Assets/BlackHole.png")),
                    Stretch = Stretch.Uniform
                };
                LoadingIndicator.Visibility = Visibility.Hidden;
            }

            (this.Resources["FallInAnimation"] as Storyboard).Completed += (s, e) =>
            {
                FileIconContainer.Children.Remove(FileIcon);
                FileIconContainer.Children.Clear();
                FileIconContainer.Children.Add(FileIcon);
                FileIcon.Source = null;
            };

            if (Environment.OSVersion.Version.Build < 22000)
            {
                InfoButton.Style = this.Resources["CaptionButtonStyleWin10"] as Style;
            }

            if (Environment.OSVersion.Version.Major >= 10)
            {
                InfoButton.Content = new TextBlock()
                {
                    Text = "\uE946",
                    FontFamily = Environment.OSVersion.Version.Build >= 22000 ? new FontFamily("Segoe Fluent Icons") : new FontFamily("Segoe MDL2 Assets"),
                    FontSize = 14
                };
            }
            else
            {
                var dpiScale = VisualTreeHelper.GetDpi(this).DpiScaleX;
                InfoButton.Content = new Image()
                {
                    Source = Imaging.CreateBitmapSourceFromHIcon(SystemIcons.Information.Handle, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight((int)(16 * dpiScale), (int)(16 * dpiScale))),
                    Width = 16,
                    Height = 16,
                    Stretch = Stretch.Uniform
                };
            }
        }

        private void MainWindow_SourceInitialized(object? sender, EventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).EnsureHandle();

            if (Environment.OSVersion.Version.Build >= 22000)
            {
                int backdrop = 1;
                DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));

                int color = 0x000000;
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref color, sizeof(int));
            }

            int darkmode = 1;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkmode, sizeof(int));

            DwmGetWindowAttribute(hwnd, DWMWA_CAPTION_BUTTON_BOUNDS, out RECT rect, Marshal.SizeOf<RECT>());
            var dpiScale = VisualTreeHelper.GetDpi(this).DpiScaleX;
            var rightInset = (rect.Right - rect.Left) / dpiScale;
            var height = (rect.Bottom - rect.Top) / dpiScale;
            TitleBarRow.Height = new(height);
            InfoButton.Margin = new(0, 0, rightInset, 0);
            InfoButton.Width = rightInset / 3;
        }

        private void MainWindow_LayoutUpdated(object? sender, EventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).EnsureHandle();

            DwmGetWindowAttribute(hwnd, DWMWA_CAPTION_BUTTON_BOUNDS, out RECT rect, Marshal.SizeOf<RECT>());
            var dpiScale = VisualTreeHelper.GetDpi(this).DpiScaleX;
            var rightInset = (rect.Right - rect.Left) / dpiScale;
            var height = (rect.Bottom - rect.Top) / dpiScale;
            TitleBarRow.Height = new(height);
            InfoButton.Margin = new(0, 0, rightInset, 0);
            InfoButton.Width = rightInset / 3;
        }

        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                RootGrid.Margin = new(8);
            }
            else
            {
                RootGrid.Margin = new(0);
            }
        }

        private void MainWindow_Activated(object? sender, EventArgs e)
        {
            TitleTextBock.Foreground = InfoButton.Foreground = Brushes.White;
        }

        private void MainWindow_Deactivated(object? sender, EventArgs e)
        {
            TitleTextBock.Foreground = InfoButton.Foreground = Brushes.Gray;
        }

        private async void Grid_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Handled = true;

                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);

                if (files != null && files.Length == 1)
                {
                    var cd = new ConfirmationWindow(Path.GetFileName(files[0]));
                    cd.Owner = this;
                    cd.ShowDialog();
                    if (cd.DialogResult != true) return;

                    FileIcon.Source = FileIconHelper.GetFileIcon(files[0]);
                    try
                    {
                        File.Delete(files[0]);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        try
                        {
                            Directory.Delete(files[0], true);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("Your file seems to have beaten the black hole.\n\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
                else if (files != null && files.Length > 1)
                {
                    var cd = new ConfirmationWindow($"these {files.Length} files");
                    cd.Owner = this;
                    cd.ShowDialog();
                    if (cd.DialogResult != true) return;

                    var parentGrid = new Grid();
                    foreach (var file in files)
                    {
                        var icon = new Image
                        {
                            Source = FileIconHelper.GetFileIcon(file),
                            Stretch = Stretch.Uniform,
                            RenderTransformOrigin = new Point(0.5, 0.5),
                            RenderTransform = new RotateTransform(Random.Shared.Next(0, 359))
                        };
                        parentGrid.Children.Add(icon);
                        File.Delete(file);
                    }
                    FileIconContainer.Children.Add(parentGrid);
                }

                (this.Resources["FallInAnimation"] as Storyboard).Begin();
            }
            else
            {
                e.Handled = false;
            }
        }

        private void BackdropImage_MediaEnded(object sender, RoutedEventArgs e)
        {
            (sender as MediaElement).Position = TimeSpan.FromMilliseconds(1);
            (sender as MediaElement).Play();
        }

        private void BackdropImage_MediaOpened(object sender, RoutedEventArgs e)
        {
            LoadingIndicator.Visibility = Visibility.Hidden;
        }

        private void InfoButton_Click(object sender, RoutedEventArgs e)
        {
            new AboutWindow() { Owner = this }.ShowDialog();
        }
    }
}