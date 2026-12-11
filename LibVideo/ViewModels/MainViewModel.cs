using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibVideo.Data;
using LibVideo.Helpers;
using LibVideo.Models;
using LibVideo.Services;

namespace LibVideo.ViewModels
{
    public class MainViewModel : ObservableObject, IDisposable
    {
        private readonly DatabaseManager _dbManager;
        private readonly PlayerService _playerService;
        private readonly SearchHistoryService _searchHistoryService;
        private readonly FileScanService _fileScanService;
        private readonly Debouncer _searchDebouncer;
        private readonly Debouncer _fileChangeDebouncer;

        private CancellationTokenSource _metadataCts;
        private CancellationTokenSource _lazyScrapeCts = new CancellationTokenSource();
        private readonly SemaphoreSlim _lazyScrapeSemaphore = new SemaphoreSlim(2, 2);
        private readonly ConcurrentDictionary<string, byte> _lazyScrapingPaths = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);

        private int _posterColumns = 5;

        public MainViewModel()
        {
            _dbManager = new DatabaseManager();
            _playerService = new PlayerService(File.Exists(AppPaths.PlayerFile) ? File.ReadAllText(AppPaths.PlayerFile) : null);
            _searchHistoryService = new SearchHistoryService();
            _fileScanService = new FileScanService();

            _searchDebouncer = new Debouncer(TimeSpan.FromMilliseconds(250));
            _fileChangeDebouncer = new Debouncer(TimeSpan.FromSeconds(1));

            Directories = new ObservableCollection<string>();
            VideoItems = new ObservableCollection<VideoItem>();
            PosterRows = new ObservableCollection<List<VideoItem>>();
            SearchHistory = _searchHistoryService.History;

            AddDirectoryCommand = new AsyncRelayCommand<string>(AddDirectory);
            DeleteSelectedDirectoryCommand = new AsyncRelayCommand(DeleteSelectedDirectory);
            CommitSearchCommand = new RelayCommand(CommitSearch);
            PrevSearchCommand = new RelayCommand(PrevSearch);
            NextSearchCommand = new RelayCommand(NextSearch);
            OpenMediaCommand = new RelayCommand<VideoItem>(OpenMedia);
            OpenContainingFolderCommand = new RelayCommand<VideoItem>(OpenContainingFolder);
            SelectPlayerCommand = new RelayCommand(SelectPlayer);
            RefreshCacheCommand = new AsyncRelayCommand(RefreshCacheAsync);
            OpenCoverImageCommand = new RelayCommand(() => IsImagePopupVisible = true);
            CloseCoverImageCommand = new RelayCommand(() => IsImagePopupVisible = false);
            SaveCoverImageCommand = new AsyncRelayCommand(SaveCoverImageAsync);
            ToggleViewModeCommand = new RelayCommand(() => IsPosterView = !IsPosterView);

            _fileScanService.FilesChanged += (s, e) =>
            {
                Application.Current?.Dispatcher?.Invoke(() =>
                {
                    _fileChangeDebouncer.Debounce(async () => await RefreshFromDiskAsync());
                });
            };

            Directories.CollectionChanged += (s, e) => OnPropertyChanged(nameof(IsHintVisible));
            App.LanguageChanged += OnLanguageChanged;

            LoadScanOptions();
            LoadDirectories();
            _fileScanService.SetupWatchers(Directories, _isRecursiveScan);
            InitializeDataAsync().SafeFireAndForget();
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            UpdateStatusBar();
        }

        private bool isLoading;
        public bool IsLoading
        {
            get => isLoading;
            set => SetProperty(ref isLoading, value);
        }

        private bool _isRecursiveScan;
        public bool IsRecursiveScan
        {
            get => _isRecursiveScan;
            set
            {
                if (SetProperty(ref _isRecursiveScan, value))
                {
                    SaveScanOptions();
                    _fileScanService.SetupWatchers(Directories, value);
                    RefreshFromDiskAsync().SafeFireAndForget();
                }
            }
        }

        private bool _isPosterView;
        public bool IsPosterView
        {
            get => _isPosterView;
            set
            {
                if (SetProperty(ref _isPosterView, value))
                {
                    OnPropertyChanged(nameof(IsListView));
                    SaveScanOptions();
                    if (value)
                    {
                        RebuildPosterRows();
                    }
                }
            }
        }

        public bool IsListView => !IsPosterView;

        public string TmdbApiKey
        {
            get => MetadataService.CustomApiKey;
            set
            {
                if (MetadataService.CustomApiKey != value)
                {
                    MetadataService.CustomApiKey = value;
                    OnPropertyChanged(nameof(TmdbApiKey));
                }
            }
        }

        private string maxTypedKeyword = "";
        private string searchKeyword = "";
        public string SearchKeyword
        {
            get => searchKeyword;
            set
            {
                if (SetProperty(ref searchKeyword, value))
                {
                    bool isDeleting = Keyboard.IsKeyDown(Key.Back) || Keyboard.IsKeyDown(Key.Delete);

                    if (isDeleting)
                    {
                        maxTypedKeyword = "";
                    }
                    else if (!string.IsNullOrEmpty(value))
                    {
                        if (value.Length >= maxTypedKeyword.Length || !value.StartsWith(maxTypedKeyword, StringComparison.OrdinalIgnoreCase))
                        {
                            maxTypedKeyword = value;
                        }
                    }
                    else if (string.IsNullOrEmpty(value) && !string.IsNullOrWhiteSpace(maxTypedKeyword))
                    {
                        CommitSearchText(maxTypedKeyword);
                        maxTypedKeyword = "";
                    }

                    _searchDebouncer.Debounce(() => FilterItems());
                }
            }
        }

        private string totalItemsText;
        public string TotalItemsText
        {
            get => totalItemsText;
            set => SetProperty(ref totalItemsText, value);
        }

        private string itemsAddedLast24HoursText;
        public string ItemsAddedLast24HoursText
        {
            get => itemsAddedLast24HoursText;
            set => SetProperty(ref itemsAddedLast24HoursText, value);
        }

        private string selectedDirectory;
        public string SelectedDirectory
        {
            get => selectedDirectory;
            set => SetProperty(ref selectedDirectory, value);
        }

        public string CustomPlayerPath
        {
            get => _playerService.CustomPlayerPath;
            set
            {
                _playerService.CustomPlayerPath = value;
                OnPropertyChanged(nameof(CustomPlayerPath));
            }
        }

        private VideoMetadata currentMetadata;
        public VideoMetadata CurrentMetadata
        {
            get => currentMetadata;
            set
            {
                SetProperty(ref currentMetadata, value);
                OnPropertyChanged(nameof(IsMetadataVisible));
            }
        }
        public bool IsMetadataVisible => CurrentMetadata != null;

        private bool _isImagePopupVisible;
        public bool IsImagePopupVisible
        {
            get => _isImagePopupVisible;
            set => SetProperty(ref _isImagePopupVisible, value);
        }

        public bool IsHintVisible => Directories.Count == 0;

        private VideoItem selectedVideo;
        public VideoItem SelectedVideo
        {
            get => selectedVideo;
            set
            {
                var previous = selectedVideo;
                if (SetProperty(ref selectedVideo, value))
                {
                    if (previous != null) previous.IsSelected = false;
                    if (value != null) value.IsSelected = true;

                    IsImagePopupVisible = false;

                    _metadataCts?.Cancel();
                    _metadataCts?.Dispose();
                    _metadataCts = null;

                    if (value != null)
                    {
                        _metadataCts = new CancellationTokenSource();
                        LoadMetadataAsync(value, _metadataCts.Token).SafeFireAndForget();
                    }
                    else
                    {
                        CurrentMetadata = null;
                    }
                }
            }
        }

        private async Task LoadMetadataAsync(VideoItem targetItem, CancellationToken token)
        {
            if (targetItem == null || string.IsNullOrEmpty(targetItem.FullName)) return;
            string path = targetItem.FullName;

            try
            {
                var item = _allDatabaseItems.FirstOrDefault(v => string.Equals(v.FullName, path, StringComparison.OrdinalIgnoreCase)) ?? targetItem;
                if (item.HasScraped)
                {
                    // Opportunistically cache remote poster to local disk if not yet cached
                    if (!string.IsNullOrEmpty(item.MetaPosterPath) &&
                        item.MetaPosterPath.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    {
                        string localPoster = await MetadataService.EnsurePosterCachedAsync(item.MetaPosterPath, token);
                        if (!string.IsNullOrEmpty(localPoster) && localPoster != item.MetaPosterPath)
                        {
                            item.MetaPosterPath = localPoster;
                            Task.Run(() => _dbManager.UpdateItemMetadata(item)).SafeFireAndForget();
                        }
                    }

                    if (token.IsCancellationRequested || !IsCurrentSelection(path)) return;

                    if (!string.IsNullOrEmpty(item.MetaTitle) || !string.IsNullOrEmpty(item.MetaPlot))
                    {
                        CurrentMetadata = new VideoMetadata
                        {
                            Title = item.MetaTitle,
                            Plot = item.MetaPlot,
                            Genre = item.MetaGenre,
                            PosterPath = item.MetaPosterPath,
                            Rating = item.MetaRating
                        };
                    }
                    else
                    {
                        CurrentMetadata = null;
                    }
                    return;
                }

                var fetchedMeta = await MetadataService.GetMetadataAsync(path, token);

                if (fetchedMeta != null)
                {
                    item.MetaTitle = fetchedMeta.Title;
                    item.MetaPlot = fetchedMeta.Plot;
                    item.MetaGenre = fetchedMeta.Genre;
                    item.MetaPosterPath = fetchedMeta.PosterPath;
                    item.MetaRating = fetchedMeta.Rating;
                }
                item.HasScraped = true;
                item.RebuildSearchIndex();

                Task.Run(() => _dbManager.UpdateItemMetadata(item)).SafeFireAndForget();

                if (!token.IsCancellationRequested && IsCurrentSelection(path))
                {
                    CurrentMetadata = fetchedMeta;
                }
            }
            catch (OperationCanceledException)
            {
                // Normal during rapid keyboard navigation
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Failed to load metadata for {path}");
            }
        }

        public void QueueLazyScrape(VideoItem item)
        {
            if (item == null || item.HasScraped || string.IsNullOrEmpty(item.FullName)) return;
            if (!_lazyScrapingPaths.TryAdd(item.FullName, 1)) return;

            var token = _lazyScrapeCts.Token;
            Task.Run(async () =>
            {
                bool acquired = false;
                try
                {
                    await _lazyScrapeSemaphore.WaitAsync(token);
                    acquired = true;

                    if (token.IsCancellationRequested || item.HasScraped) return;

                    var fetchedMeta = await MetadataService.GetMetadataAsync(item.FullName, token);
                    if (token.IsCancellationRequested) return;

                    await Application.Current.Dispatcher.InvokeAsync(() =>
                    {
                        if (fetchedMeta != null)
                        {
                            item.MetaTitle = fetchedMeta.Title;
                            item.MetaPlot = fetchedMeta.Plot;
                            item.MetaGenre = fetchedMeta.Genre;
                            item.MetaPosterPath = fetchedMeta.PosterPath;
                            item.MetaRating = fetchedMeta.Rating;
                        }
                        item.HasScraped = true;
                        item.RebuildSearchIndex();

                        if (IsCurrentSelection(item.FullName) && CurrentMetadata == null && fetchedMeta != null)
                        {
                            CurrentMetadata = fetchedMeta;
                        }
                    });

                    _dbManager.UpdateItemMetadata(item);
                    await Task.Delay(120, token);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Background poster scrape failed for {item.FullName}");
                }
                finally
                {
                    if (acquired) _lazyScrapeSemaphore.Release();
                    _lazyScrapingPaths.TryRemove(item.FullName, out _);
                }
            }).SafeFireAndForget();
        }

        public void ApplyManualMetadata(VideoItem targetItem, VideoMetadata newMeta)
        {
            if (targetItem == null || newMeta == null) return;

            var item = _allDatabaseItems.FirstOrDefault(v => string.Equals(v.FullName, targetItem.FullName, StringComparison.OrdinalIgnoreCase)) ?? targetItem;
            item.MetaTitle = newMeta.Title;
            item.MetaPlot = newMeta.Plot;
            item.MetaGenre = newMeta.Genre;
            item.MetaPosterPath = newMeta.PosterPath;
            item.MetaRating = newMeta.Rating;
            item.HasScraped = true;
            item.RebuildSearchIndex();

            if (!ReferenceEquals(item, targetItem))
            {
                targetItem.MetaTitle = newMeta.Title;
                targetItem.MetaPlot = newMeta.Plot;
                targetItem.MetaGenre = newMeta.Genre;
                targetItem.MetaPosterPath = newMeta.PosterPath;
                targetItem.MetaRating = newMeta.Rating;
                targetItem.HasScraped = true;
                targetItem.RebuildSearchIndex();
            }

            if (IsCurrentSelection(item.FullName))
            {
                CurrentMetadata = newMeta;
            }

            Task.Run(() => _dbManager.UpdateItemMetadata(item)).SafeFireAndForget();
        }

        private bool IsCurrentSelection(string fullPath)
        {
            return SelectedVideo != null && string.Equals(SelectedVideo.FullName, fullPath, StringComparison.OrdinalIgnoreCase);
        }

        public ObservableCollection<string> Directories { get; }
        public ObservableCollection<VideoItem> VideoItems { get; }
        public ObservableCollection<List<VideoItem>> PosterRows { get; }
        public ObservableCollection<string> SearchHistory { get; }

        public IAsyncRelayCommand<string> AddDirectoryCommand { get; }
        public IAsyncRelayCommand DeleteSelectedDirectoryCommand { get; }
        public IRelayCommand CommitSearchCommand { get; }
        public IRelayCommand PrevSearchCommand { get; }
        public IRelayCommand NextSearchCommand { get; }
        public IRelayCommand<VideoItem> OpenMediaCommand { get; }
        public IRelayCommand<VideoItem> OpenContainingFolderCommand { get; }
        public IRelayCommand SelectPlayerCommand { get; }
        public IAsyncRelayCommand RefreshCacheCommand { get; }
        public IRelayCommand OpenCoverImageCommand { get; }
        public IRelayCommand CloseCoverImageCommand { get; }
        public IAsyncRelayCommand SaveCoverImageCommand { get; }
        public IRelayCommand ToggleViewModeCommand { get; }

        private List<VideoItem> _allDatabaseItems = new List<VideoItem>();

        private void LoadScanOptions()
        {
            if (!File.Exists(AppPaths.ScanOptionsFile)) return;
            try
            {
                foreach (var line in File.ReadAllLines(AppPaths.ScanOptionsFile))
                {
                    if (line.StartsWith("RecursiveScan=", StringComparison.OrdinalIgnoreCase))
                    {
                        bool.TryParse(line.Substring("RecursiveScan=".Length).Trim(), out _isRecursiveScan);
                    }
                    else if (line.StartsWith("PosterView=", StringComparison.OrdinalIgnoreCase))
                    {
                        bool.TryParse(line.Substring("PosterView=".Length).Trim(), out _isPosterView);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Failed to load scan options.");
            }
        }

        private void SaveScanOptions()
        {
            try
            {
                File.WriteAllLines(AppPaths.ScanOptionsFile, new[]
                {
                    $"RecursiveScan={_isRecursiveScan}",
                    $"PosterView={_isPosterView}"
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Failed to save scan options.");
            }
        }

        private void LoadDirectories()
        {
            if (File.Exists(AppPaths.DirectoriesFile))
            {
                try
                {
                    var dirs = File.ReadAllLines(AppPaths.DirectoriesFile);
                    foreach (var d in dirs.Where(x => !string.IsNullOrWhiteSpace(x)))
                        Directories.Add(d.Trim());
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Failed to load directories.");
                }
            }
        }

        private void SaveDirectories()
        {
            try { File.WriteAllLines(AppPaths.DirectoriesFile, Directories); }
            catch (Exception ex) { Logger.Error(ex, "Failed to save directories."); }
        }

        private async Task AddDirectory(string path)
        {
            if (!string.IsNullOrEmpty(path) && !Directories.Any(d => string.Equals(d, path, StringComparison.OrdinalIgnoreCase)))
            {
                Directories.Add(path);
                SaveDirectories();
                _fileScanService.SetupWatchers(Directories, IsRecursiveScan);
                await RefreshFromDiskAsync();
            }
        }

        private async Task DeleteSelectedDirectory()
        {
            if (!string.IsNullOrEmpty(SelectedDirectory))
            {
                string dirToRemove = SelectedDirectory;
                await Task.Run(() => _dbManager.RemoveDirectoryItems(dirToRemove));
                Directories.Remove(dirToRemove);
                SaveDirectories();
                _fileScanService.SetupWatchers(Directories, IsRecursiveScan);
                await LoadFromDatabaseAsync();
            }
        }

        private async Task RefreshCacheAsync()
        {
            string msg = Application.Current.TryFindResource("DialogRefreshCacheMsg") as string ?? "Clear all cache?";
            string title = Application.Current.TryFindResource("DialogRefreshCacheTitle") as string ?? "Clear Cache";

            if (MessageBox.Show(msg, title, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                ResetLazyScrapeTokens();
                IsLoading = true;
                await Task.Run(() => _dbManager.ClearItems());
                CurrentMetadata = null;
                await RefreshFromDiskAsync();
                IsLoading = false;
            }
        }

        private void ResetLazyScrapeTokens()
        {
            try
            {
                _lazyScrapeCts?.Cancel();
                _lazyScrapeCts?.Dispose();
            }
            catch { }
            _lazyScrapingPaths.Clear();
            _lazyScrapeCts = new CancellationTokenSource();
        }

        private async Task InitializeDataAsync()
        {
            await LoadFromDatabaseAsync();
            RefreshFromDiskAsync().SafeFireAndForget();
        }

        private async Task LoadFromDatabaseAsync()
        {
            IsLoading = true;
            await Task.Run(() =>
            {
                var items = _dbManager.GetAllItems();
                foreach (var item in items)
                {
                    item.RebuildSearchIndex();
                }
                _allDatabaseItems = items;
            });

            FilterItems();
            UpdateStatusBar();
            IsLoading = false;
        }

        private async Task RefreshFromDiskAsync()
        {
            IsLoading = true;
            var dirsSnapshot = Directories.ToList();
            bool recursive = IsRecursiveScan;

            await Task.Run(() =>
            {
                var (currentFilesList, scannedRoots) = _fileScanService.ScanDirectories(dirsSnapshot, recursive);
                try
                {
                    _dbManager.SyncDiskItems(currentFilesList, scannedRoots);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Failed to sync disk items to DB");
                }
            });

            await LoadFromDatabaseAsync();
        }

        private void FilterItems()
        {
            var rawFilter = SearchKeyword?.Trim().ToLowerInvariant() ?? "";
            List<VideoItem> filtered;

            if (string.IsNullOrEmpty(rawFilter))
            {
                filtered = _allDatabaseItems;
            }
            else
            {
                var tokens = rawFilter.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                filtered = _allDatabaseItems
                    .Where(i => tokens.All(t => i.SearchIndexText.Contains(t)))
                    .ToList();
            }

            Application.Current.Dispatcher.Invoke(() =>
            {
                string previousSelectionPath = SelectedVideo?.FullName;

                VideoItems.Clear();
                int displayIdx = 1;
                VideoItem restoredSelection = null;

                foreach (var item in filtered)
                {
                    item.DisplayIndex = displayIdx++;
                    item.IsSelected = false;
                    VideoItems.Add(item);

                    if (previousSelectionPath != null &&
                        string.Equals(item.FullName, previousSelectionPath, StringComparison.OrdinalIgnoreCase))
                    {
                        restoredSelection = item;
                    }
                }

                if (IsPosterView)
                {
                    RebuildPosterRows();
                }

                if (restoredSelection != null)
                {
                    SelectedVideo = restoredSelection;
                }
            });
        }

        public void UpdatePosterColumns(double availableWidth)
        {
            int cols = Math.Max(3, (int)((availableWidth - 44) / 164));
            if (cols != _posterColumns)
            {
                _posterColumns = cols;
                if (IsPosterView)
                {
                    RebuildPosterRows();
                }
            }
        }

        private void RebuildPosterRows()
        {
            PosterRows.Clear();
            if (VideoItems.Count == 0) return;

            int cols = Math.Max(1, _posterColumns);
            var currentRow = new List<VideoItem>(cols);

            foreach (var item in VideoItems)
            {
                currentRow.Add(item);
                if (currentRow.Count == cols)
                {
                    PosterRows.Add(currentRow);
                    currentRow = new List<VideoItem>(cols);
                }
            }

            if (currentRow.Count > 0)
            {
                PosterRows.Add(currentRow);
            }
        }

        private void CommitSearchText(string text)
        {
            _searchHistoryService.CommitSearchText(text);
        }

        private void CommitSearch()
        {
            CommitSearchText(SearchKeyword);
            maxTypedKeyword = SearchKeyword ?? "";
            FilterItems();
        }

        private void PrevSearch()
        {
            var prev = _searchHistoryService.GetPrevious();
            if (prev != null)
            {
                SearchKeyword = prev;
            }
        }

        private void NextSearch()
        {
            var next = _searchHistoryService.GetNext();
            if (next != null)
            {
                SearchKeyword = next;
            }
        }

        private void UpdateStatusBar()
        {
            string fmtTotal = Application.Current.TryFindResource("StatusTotalItems") as string ?? "Total items: {0}";
            TotalItemsText = string.Format(fmtTotal, _allDatabaseItems.Count);

            DateTime now = DateTime.Now;
            int added24h = _allDatabaseItems.Count(x =>
            {
                double hours = (now - x.CreationTime).TotalHours;
                return hours >= -1 && hours <= 24;
            });

            if (added24h > 0)
            {
                string fmt24h = Application.Current.TryFindResource("StatusAddedLast24h") as string ?? "Added in last 24h: {0}";
                ItemsAddedLast24HoursText = "   |   " + string.Format(fmt24h, added24h);
            }
            else
            {
                ItemsAddedLast24HoursText = "";
            }
        }

        private void SelectPlayer()
        {
            _playerService.SelectPlayer(path => OnPropertyChanged(nameof(CustomPlayerPath)));
        }

        private void OpenMedia(VideoItem item)
        {
            if (item == null) return;
            try
            {
                _playerService.OpenMedia(item.FullName);
            }
            catch (Exception ex)
            {
                HandlePlayerError(ex);
            }
        }

        private void OpenContainingFolder(VideoItem item)
        {
            if (item == null) return;
            try
            {
                _playerService.OpenContainingFolder(item.FullName);
            }
            catch (Exception ex)
            {
                HandlePlayerError(ex);
            }
        }

        private void HandlePlayerError(Exception ex)
        {
            Logger.Error(ex, "Player or folder open error");
            string msg = Application.Current.TryFindResource("DialogPathInvalid") as string ?? "Path invalid or operation failed.";
            if (ex.Message.Contains("ISO"))
            {
                msg = Application.Current.TryFindResource("DialogNoIsoFound") as string ?? "No ISO file found in directory.";
            }

            string title = Application.Current.TryFindResource("DialogErrorTitle") as string ?? "Error";
            MessageBox.Show(msg, title, MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private async Task SaveCoverImageAsync()
        {
            if (CurrentMetadata == null || string.IsNullOrEmpty(CurrentMetadata.PosterPath))
                return;

            string posterPath = CurrentMetadata.PosterPath;
            string dlgTitle = Application.Current.TryFindResource("SavePosterDialogTitle") as string ?? "Save Cover Image";

            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                FileName = Path.GetFileName(posterPath) ?? "poster.jpg",
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp",
                Title = dlgTitle
            };

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    if (posterPath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        posterPath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        var imageBytes = await MetadataService.DownloadBytesAsync(posterPath);
                        File.WriteAllBytes(dlg.FileName, imageBytes);
                    }
                    else if (File.Exists(posterPath))
                    {
                        File.Copy(posterPath, dlg.FileName, true);
                    }

                    string okMsg = Application.Current.TryFindResource("SavePosterSuccessMsg") as string ?? "Image saved successfully!";
                    string okTitle = Application.Current.TryFindResource("SavePosterSuccessTitle") as string ?? "Success";
                    MessageBox.Show(okMsg, okTitle, MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Failed to save cover image");
                    string errFmt = Application.Current.TryFindResource("SavePosterFailedMsg") as string ?? "Failed to save image: {0}";
                    string errTitle = Application.Current.TryFindResource("DialogErrorTitle") as string ?? "Error";
                    MessageBox.Show(string.Format(errFmt, ex.Message), errTitle, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        public void Dispose()
        {
            App.LanguageChanged -= OnLanguageChanged;
            _metadataCts?.Cancel();
            _metadataCts?.Dispose();
            _lazyScrapeCts?.Cancel();
            _lazyScrapeCts?.Dispose();
            _lazyScrapeSemaphore?.Dispose();
            _searchDebouncer?.Cancel();
            _fileChangeDebouncer?.Cancel();
            _fileScanService?.Dispose();
            _dbManager?.Dispose();
        }
    }
}
