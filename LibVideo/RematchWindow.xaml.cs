using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LibVideo.Helpers;
using LibVideo.Models;

namespace LibVideo
{
    public partial class RematchWindow : Window
    {
        private CancellationTokenSource _searchCts;
        public VideoMetadata SelectedMetadata { get; private set; }

        public RematchWindow(VideoItem targetItem)
        {
            InitializeComponent();

            if (targetItem != null)
            {
                txtTargetFile.Text = targetItem.FullName;
                string rawName = Directory.Exists(targetItem.FullName)
                    ? Path.GetFileName(targetItem.FullName)
                    : Path.GetFileNameWithoutExtension(targetItem.FileName);

                var (cleanTitle, cleanYear) = MetadataService.ExtractCleanFileName(rawName);
                txtKeyword.Text = !string.IsNullOrWhiteSpace(cleanTitle) ? cleanTitle : rawName;
                txtYear.Text = cleanYear ?? "";
            }

            Loaded += async (s, e) =>
            {
                txtKeyword.Focus();
                txtKeyword.SelectAll();
                if (!string.IsNullOrWhiteSpace(txtKeyword.Text))
                {
                    await ExecuteSearchAsync();
                }
            };

            Closed += (s, e) =>
            {
                _searchCts?.Cancel();
                _searchCts?.Dispose();
            };
        }

        private async void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            await ExecuteSearchAsync();
        }

        private async void SearchInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                await ExecuteSearchAsync();
            }
        }

        private async Task ExecuteSearchAsync()
        {
            string query = txtKeyword.Text?.Trim();
            if (string.IsNullOrWhiteSpace(query)) return;

            _searchCts?.Cancel();
            _searchCts?.Dispose();
            _searchCts = new CancellationTokenSource();
            var token = _searchCts.Token;

            btnSearch.IsEnabled = false;
            btnApply.IsEnabled = false;
            lstCandidates.ItemsSource = null;
            txtStatus.Text = Application.Current.TryFindResource("RematchSearching") as string ?? "Searching TMDB...";
            txtStatus.Visibility = Visibility.Visible;

            try
            {
                var results = await MetadataService.SearchCandidatesAsync(query, txtYear.Text?.Trim(), token);
                if (token.IsCancellationRequested) return;

                if (results != null && results.Count > 0)
                {
                    txtStatus.Visibility = Visibility.Collapsed;
                    lstCandidates.ItemsSource = results;
                    lstCandidates.SelectedIndex = 0;
                }
                else
                {
                    txtStatus.Text = Application.Current.TryFindResource("RematchNoResults") as string ?? "No matches found.";
                    txtStatus.Visibility = Visibility.Visible;
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Manual rematch search failed");
                txtStatus.Text = ex.Message;
                txtStatus.Visibility = Visibility.Visible;
            }
            finally
            {
                if (!token.IsCancellationRequested)
                {
                    btnSearch.IsEnabled = true;
                }
            }
        }

        private void Candidates_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            btnApply.IsEnabled = lstCandidates.SelectedItem is TmdbCandidate;
        }

        private async void Candidates_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lstCandidates.SelectedItem is TmdbCandidate)
            {
                await ApplySelectedCandidateAsync();
            }
        }

        private async void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            await ApplySelectedCandidateAsync();
        }

        private async Task ApplySelectedCandidateAsync()
        {
            if (!(lstCandidates.SelectedItem is TmdbCandidate candidate)) return;

            btnApply.IsEnabled = false;
            btnSearch.IsEnabled = false;
            try
            {
                SelectedMetadata = await MetadataService.ConvertCandidateToMetadataAsync(candidate);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Failed to apply candidate metadata");
                btnApply.IsEnabled = true;
                btnSearch.IsEnabled = true;
            }
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                DialogResult = false;
                Close();
            }
        }
    }
}
