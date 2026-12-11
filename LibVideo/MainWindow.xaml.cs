using System;
using System.Windows;
using System.Windows.Input;
using LibVideo.Models;
using LibVideo.ViewModels;

namespace LibVideo
{
    public partial class MainWindow : Window
    {
        private MainViewModel ViewModel => DataContext as MainViewModel;

        public MainWindow()
        {
            InitializeComponent();
            this.Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var myBrush = new System.Windows.Media.ImageBrush
                {
                    ImageSource = new System.Windows.Media.Imaging.BitmapImage(
                        new Uri("pack://application:,,,/background.jpg", UriKind.Absolute))
                };
                this.Background = myBrush;
            }
            catch { }

            ViewModel?.UpdatePosterColumns(this.ActualWidth);
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (e.WidthChanged)
            {
                ViewModel?.UpdatePosterColumns(e.NewSize.Width);
            }
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            var vm = ViewModel;
            if (vm == null) return;

            if (e.Key == Key.Escape && vm.IsImagePopupVisible)
            {
                vm.IsImagePopupVisible = false;
                e.Handled = true;
                return;
            }

            if (e.Key == Key.F && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                keywords.Focus();
                e.Handled = true;
            }
        }

        private void DataGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && outputGrid.SelectedItem is VideoItem item)
            {
                e.Handled = true;
                ViewModel?.OpenMediaCommand.Execute(item);
            }
        }

        private void Row_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (outputGrid.SelectedItem is VideoItem avItem)
            {
                ViewModel?.OpenMediaCommand.Execute(avItem);
            }
        }

        private void PlayOrOpenItem(object sender, RoutedEventArgs e)
        {
            if (outputGrid.SelectedItem is VideoItem avItem)
            {
                ViewModel?.OpenMediaCommand.Execute(avItem);
            }
        }

        private void OpenContainingFolder(object sender, RoutedEventArgs e)
        {
            if (outputGrid.SelectedItem is VideoItem avItem)
            {
                ViewModel?.OpenContainingFolderCommand.Execute(avItem);
            }
        }

        private void RematchMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (outputGrid.SelectedItem is VideoItem avItem)
            {
                OpenRematchDialog(avItem);
            }
        }

        private void RematchRowButton_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is VideoItem avItem)
            {
                OpenRematchDialog(avItem);
            }
        }

        private void RematchSelectedButton_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel?.SelectedVideo != null)
            {
                OpenRematchDialog(ViewModel.SelectedVideo);
            }
        }

        private void PosterCard_Loaded(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is VideoItem item && !item.HasScraped)
            {
                ViewModel?.QueueLazyScrape(item);
            }
        }

        private void PosterCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is VideoItem item)
            {
                if (ViewModel != null)
                {
                    ViewModel.SelectedVideo = item;
                }
                if (e.ClickCount >= 2)
                {
                    e.Handled = true;
                    ViewModel?.OpenMediaCommand.Execute(item);
                }
            }
        }

        private void PosterCard_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is VideoItem item && ViewModel != null)
            {
                ViewModel.SelectedVideo = item;
            }
        }

        private void PosterCardPlay_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is VideoItem item)
            {
                ViewModel?.OpenMediaCommand.Execute(item);
            }
        }

        private void PosterCardOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is VideoItem item)
            {
                ViewModel?.OpenContainingFolderCommand.Execute(item);
            }
        }

        private void PosterCardRematch_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is VideoItem item)
            {
                OpenRematchDialog(item);
            }
        }

        private void OpenRematchDialog(VideoItem item)
        {
            if (item == null) return;
            var dlg = new RematchWindow(item)
            {
                Owner = this
            };
            if (dlg.ShowDialog() == true && dlg.SelectedMetadata != null)
            {
                ViewModel?.ApplyManualMetadata(item, dlg.SelectedMetadata);
            }
        }

        private void btnSettings_Click(object sender, RoutedEventArgs e)
        {
            var settingsWin = new SettingsWindow
            {
                Owner = this,
                DataContext = this.DataContext
            };
            settingsWin.ShowDialog();
        }

        private void btnAbout_Click(object sender, RoutedEventArgs e)
        {
            var aboutWin = new AboutWindow
            {
                Owner = this
            };
            aboutWin.ShowDialog();
        }

        private void btnToggleLang_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string currentLang = App.CurrentLanguageCode ?? "zh";
                string newLang = (currentLang == "en") ? "zh" : "en";
                App.ChangeLanguage(newLang);
                System.IO.File.WriteAllText(Helpers.AppPaths.LanguageFile, newLang);
            }
            catch (Exception ex)
            {
                Helpers.Logger.Error(ex, "Failed to toggle language");
            }
        }
    }
}
