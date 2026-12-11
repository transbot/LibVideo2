using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Xml.Linq;
using LibVideo.Helpers;

namespace LibVideo.Models
{
    public class VideoMetadata
    {
        public string Title { get; set; }
        public string Plot { get; set; }
        public string Genre { get; set; }
        public string PosterPath { get; set; }
        public double Rating { get; set; }
        public string RatingDisplay => Rating > 0 ? $"⭐ {Rating:F1}" : "";
    }

    public class TmdbCandidate
    {
        public string Title { get; set; }
        public string Year { get; set; }
        public string MediaType { get; set; }
        public string CategoryBadge { get; set; }
        public string Genre { get; set; }
        public string Plot { get; set; }
        public string PosterUrl { get; set; }
        public double Rating { get; set; }

        public string HeaderDisplay
        {
            get
            {
                string yearPart = !string.IsNullOrEmpty(Year) ? $" ({Year})" : "";
                string ratingPart = Rating > 0 ? $"  ⭐ {Rating:F1}" : "";
                return $"[{CategoryBadge}] {Title}{yearPart}{ratingPart}";
            }
        }
    }

    public static class MetadataService
    {
        private static readonly string DEFAULT_TMDB_API_KEY = "b5355467863d25d8a7c03c204446034c";
        private static string _customApiKey;
        private static bool _apiKeyLoaded;

        private static readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        private static readonly JavaScriptSerializer _jsonSerializer = new JavaScriptSerializer();

        private static readonly Dictionary<int, string> GenreDictZh = new Dictionary<int, string>
        {
            // Movie Genres
            { 28, "动作" }, { 12, "冒险" }, { 16, "动画" }, { 35, "喜剧" },
            { 80, "犯罪" }, { 99, "纪录" }, { 18, "剧情" }, { 10751, "家庭" },
            { 14, "奇幻" }, { 36, "历史" }, { 27, "恐怖" }, { 10402, "音乐" },
            { 9648, "悬疑" }, { 10749, "爱情" }, { 878, "科幻" }, { 10770, "电视电影" },
            { 53, "惊悚" }, { 10752, "战争" }, { 37, "西部" },
            // TV Exclusive Genres
            { 10759, "动作冒险" }, { 10762, "儿童" }, { 10763, "新闻" }, { 10764, "真人秀" },
            { 10765, "科幻奇幻" }, { 10766, "肥皂剧" }, { 10767, "脱口秀" }, { 10768, "战争政治" }
        };

        private static readonly Dictionary<int, string> GenreDictEn = new Dictionary<int, string>
        {
            // Movie Genres
            { 28, "Action" }, { 12, "Adventure" }, { 16, "Animation" }, { 35, "Comedy" },
            { 80, "Crime" }, { 99, "Documentary" }, { 18, "Drama" }, { 10751, "Family" },
            { 14, "Fantasy" }, { 36, "History" }, { 27, "Horror" }, { 10402, "Music" },
            { 9648, "Mystery" }, { 10749, "Romance" }, { 878, "Sci-Fi" }, { 10770, "TV Movie" },
            { 53, "Thriller" }, { 10752, "War" }, { 37, "Western" },
            // TV Exclusive Genres
            { 10759, "Action & Adventure" }, { 10762, "Kids" }, { 10763, "News" }, { 10764, "Reality" },
            { 10765, "Sci-Fi & Fantasy" }, { 10766, "Soap" }, { 10767, "Talk" }, { 10768, "War & Politics" }
        };

        public static string CustomApiKey
        {
            get
            {
                EnsureApiKeyLoaded();
                return _customApiKey;
            }
            set
            {
                _customApiKey = value?.Trim() ?? "";
                _apiKeyLoaded = true;
                try
                {
                    File.WriteAllText(AppPaths.TmdbApiKeyFile, _customApiKey);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Failed to save custom TMDB API key");
                }
            }
        }

        private static void EnsureApiKeyLoaded()
        {
            if (_apiKeyLoaded) return;
            _apiKeyLoaded = true;
            try
            {
                if (File.Exists(AppPaths.TmdbApiKeyFile))
                {
                    _customApiKey = File.ReadAllText(AppPaths.TmdbApiKeyFile).Trim();
                }
            }
            catch
            {
                _customApiKey = "";
            }
        }

        private static string GetEffectiveApiKey()
        {
            string custom = CustomApiKey;
            if (!string.IsNullOrWhiteSpace(custom)) return custom;

            string envKey = Environment.GetEnvironmentVariable("TMDB_API_KEY");
            if (!string.IsNullOrWhiteSpace(envKey)) return envKey.Trim();

            return DEFAULT_TMDB_API_KEY;
        }

        private static bool IsEnglish()
        {
            return App.CurrentLanguageCode == "en";
        }

        public static async Task<byte[]> DownloadBytesAsync(string url, CancellationToken cancellationToken = default)
        {
            using (var response = await _httpClient.GetAsync(url, cancellationToken))
            {
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsByteArrayAsync();
            }
        }

        public static async Task<string> EnsurePosterCachedAsync(string posterUrl, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(posterUrl)) return null;
            if (!posterUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !posterUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return posterUrl;
            }

            try
            {
                Uri uri = new Uri(posterUrl);
                string fileName = Path.GetFileName(uri.LocalPath);
                if (string.IsNullOrWhiteSpace(fileName)) return posterUrl;

                foreach (char c in Path.GetInvalidFileNameChars())
                {
                    fileName = fileName.Replace(c, '_');
                }

                string localPath = Path.Combine(AppPaths.PostersCacheDir, fileName);
                if (File.Exists(localPath) && new FileInfo(localPath).Length > 0)
                {
                    return localPath;
                }

                byte[] bytes = await DownloadBytesAsync(posterUrl, cancellationToken);
                if (bytes != null && bytes.Length > 0)
                {
                    string tempPath = localPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    File.WriteAllBytes(tempPath, bytes);
                    if (!File.Exists(localPath))
                    {
                        File.Move(tempPath, localPath);
                    }
                    else
                    {
                        try { File.Delete(tempPath); } catch { }
                    }
                    return localPath;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Logger.Warn($"Poster local cache fallback to URL ({posterUrl}): {ex.Message}");
            }

            return posterUrl;
        }

        public static async Task<VideoMetadata> GetMetadataAsync(string videoFilePath, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(videoFilePath) || (!File.Exists(videoFilePath) && !Directory.Exists(videoFilePath)))
                return null;

            string directory = File.Exists(videoFilePath) ? Path.GetDirectoryName(videoFilePath) : videoFilePath;
            string baseName = Path.GetFileNameWithoutExtension(videoFilePath);
            bool isEn = IsEnglish();

            bool isAudio = false;

            if (Directory.Exists(videoFilePath))
            {
                baseName = Path.GetFileName(videoFilePath);

                try
                {
                    var files = Directory.EnumerateFiles(videoFilePath, "*.*", SearchOption.AllDirectories);
                    bool hasAudio = false;
                    bool hasVideo = false;

                    foreach (var f in files)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        string ext = Path.GetExtension(f).ToLowerInvariant();
                        if (MediaExtensions.IsAudioFile(ext)) hasAudio = true;
                        if (MediaExtensions.IsVideoFile(ext)) hasVideo = true;

                        if (hasVideo) break;
                    }
                    if (hasAudio && !hasVideo) isAudio = true;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Failed to analyze directory {videoFilePath}");
                }
            }
            else
            {
                string extension = Path.GetExtension(videoFilePath).ToLowerInvariant();
                isAudio = MediaExtensions.IsAudioFile(extension);
            }

            if (isAudio)
            {
                var audioMeta = await Task.Run(() => GetLocalMetadata(directory, baseName, isEn), cancellationToken);
                if (audioMeta != null)
                {
                    audioMeta.Genre = isEn ? "Audio" : "音频";
                    audioMeta.Plot = isEn ? "You have selected a local audio/music file. No plot available." : "您选择的是本地音乐/音频文件（或专有音频文件夹），目前暂无剧情简介。";
                }
                return audioMeta;
            }

            var (searchName, searchYear) = ExtractCleanFileName(baseName);

            string tmdbLang = isEn ? "en-US" : "zh-CN";
            var meta = await FetchFromTmdbAsync(searchName, searchYear, tmdbLang, isEn, cancellationToken);

            string noPlotMessage = isEn ? "No plot overview available." : "该剧集/电影暂无对应的简介。";

            if (!isEn && (meta == null || meta.Plot == noPlotMessage))
            {
                var enMeta = await FetchFromTmdbAsync(searchName, searchYear, "en-US", isEn, cancellationToken);
                if (enMeta != null)
                {
                    if (meta == null)
                    {
                        meta = enMeta;
                    }
                    else if (enMeta.Plot != noPlotMessage && enMeta.Plot != "No plot overview available.")
                    {
                        meta.Plot = enMeta.Plot;
                    }
                }
            }

            if (meta != null && !string.IsNullOrEmpty(meta.PosterPath))
            {
                meta.PosterPath = await EnsurePosterCachedAsync(meta.PosterPath, cancellationToken);
            }

            if (meta == null)
            {
                meta = await Task.Run(() => GetLocalMetadata(directory, baseName, isEn), cancellationToken);
            }

            if (meta != null && (string.IsNullOrEmpty(meta.Genre) || meta.Genre == "电影" || meta.Genre == "Movie"))
            {
                meta.Genre = isEn ? "Video" : "视频";
            }

            return meta;
        }

        public static async Task<List<TmdbCandidate>> SearchCandidatesAsync(string query, string year, CancellationToken cancellationToken = default)
        {
            var list = new List<TmdbCandidate>();
            if (string.IsNullOrWhiteSpace(query)) return list;

            bool isEn = IsEnglish();
            string language = isEn ? "en-US" : "zh-CN";

            var movieTask = SearchCategoryCandidatesAsync("movie", query.Trim(), year?.Trim(), language, isEn, cancellationToken);
            var tvTask = SearchCategoryCandidatesAsync("tv", query.Trim(), year?.Trim(), language, isEn, cancellationToken);

            await Task.WhenAll(movieTask, tvTask);

            var movies = movieTask.Result;
            var tvs = tvTask.Result;

            int maxCount = Math.Max(movies.Count, tvs.Count);
            for (int i = 0; i < maxCount && list.Count < 12; i++)
            {
                if (i < movies.Count) list.Add(movies[i]);
                if (i < tvs.Count && list.Count < 12) list.Add(tvs[i]);
            }

            return list;
        }

        public static async Task<VideoMetadata> ConvertCandidateToMetadataAsync(TmdbCandidate candidate, CancellationToken cancellationToken = default)
        {
            if (candidate == null) return null;
            bool isEn = IsEnglish();
            string cachedPoster = await EnsurePosterCachedAsync(candidate.PosterUrl, cancellationToken);
            return new VideoMetadata
            {
                Title = candidate.Title,
                Plot = candidate.Plot,
                Genre = !string.IsNullOrWhiteSpace(candidate.Genre) ? candidate.Genre : (isEn ? "Video" : "视频"),
                PosterPath = cachedPoster,
                Rating = candidate.Rating
            };
        }

        public static (string title, string year) ExtractCleanFileName(string fileName)
        {
            try
            {
                string cleaned = fileName ?? "";
                cleaned = cleaned.Replace("[", " ").Replace("]", " ")
                                 .Replace("(", " ").Replace(")", " ")
                                 .Replace("【", " ").Replace("】", " ");

                cleaned = cleaned.Replace(".", " ").Replace("_", " ").Replace("-", " ");

                cleaned = Regex.Replace(cleaned, @"\b[sS]\d+(?:[eE]\d+)?\b", " ", RegexOptions.IgnoreCase);
                cleaned = Regex.Replace(cleaned, @"\b[eE]\d+\b", " ", RegexOptions.IgnoreCase);

                string[] tags = { "1080p", "720p", "2160p", "4k", "bluray", "webrip", "web-dl", "web dl", "hdrip", "x264", "x265", "hevc", "avc", "aac", "dts", "h264", "h265", "10bit", "hdr", "ddp", "atmos", "truehd", "remux", "itunes", "minibd", "cmct", "chdbits", "yify", "rarbg", "tvrip", "hdtv" };

                foreach (var tag in tags)
                {
                    cleaned = Regex.Replace(cleaned, $@"\b{tag}\b", " ", RegexOptions.IgnoreCase);
                }

                string year = "";
                var yearMatch = Regex.Match(cleaned, @"\b(19\d{2}|20\d{2})\b");
                if (yearMatch.Success)
                {
                    int yearIndex = yearMatch.Index;
                    string potentialTitle = cleaned.Substring(0, yearIndex).Trim();

                    if (!string.IsNullOrWhiteSpace(potentialTitle))
                    {
                        cleaned = potentialTitle;
                        year = yearMatch.Groups[1].Value;
                    }
                }

                string title = Regex.Replace(cleaned, @"\s+", " ").Trim();
                return (title, year);
            }
            catch
            {
                return (fileName, "");
            }
        }

        private static async Task<VideoMetadata> FetchFromTmdbAsync(string query, string year, string language, bool isEn, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(query)) return null;

            var movieMeta = await SearchTmdbCategoryAsync("movie", query, year, language, isEn, cancellationToken);
            if (movieMeta != null) return movieMeta;

            var tvMeta = await SearchTmdbCategoryAsync("tv", query, year, language, isEn, cancellationToken);
            return tvMeta;
        }

        private static async Task<List<TmdbCandidate>> SearchCategoryCandidatesAsync(string category, string query, string year, string language, bool isEn, CancellationToken cancellationToken)
        {
            var candidates = new List<TmdbCandidate>();
            try
            {
                string apiKey = GetEffectiveApiKey();
                string url = $"https://api.themoviedb.org/3/search/{category}?api_key={Uri.EscapeDataString(apiKey)}&query={Uri.EscapeDataString(query)}&language={language}";
                if (!string.IsNullOrEmpty(year))
                {
                    if (category == "movie") url += $"&year={Uri.EscapeDataString(year)}";
                    else if (category == "tv") url += $"&first_air_date_year={Uri.EscapeDataString(year)}";
                }

                using (var response = await _httpClient.GetAsync(url, cancellationToken))
                {
                    if (!response.IsSuccessStatusCode) return candidates;
                    string jsonString = await response.Content.ReadAsStringAsync();
                    var json = _jsonSerializer.Deserialize<Dictionary<string, object>>(jsonString);
                    var results = json != null && json.ContainsKey("results") ? json["results"] as ArrayList : null;
                    if (results == null) return candidates;

                    int count = Math.Min(results.Count, 6);
                    for (int i = 0; i < count; i++)
                    {
                        if (results[i] is Dictionary<string, object> item)
                        {
                            candidates.Add(ParseCandidate(item, category, query, isEn));
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"TMDB candidate search failed for {category}: {query}");
            }
            return candidates;
        }

        private static TmdbCandidate ParseCandidate(Dictionary<string, object> item, string category, string fallbackTitle, bool isEn)
        {
            string title = GetJsonValue(item, "title") ?? GetJsonValue(item, "name") ?? fallbackTitle;
            string dateStr = GetJsonValue(item, "release_date") ?? GetJsonValue(item, "first_air_date") ?? "";
            string releaseYear = dateStr.Length >= 4 ? dateStr.Substring(0, 4) : "";

            string overview = GetJsonValue(item, "overview");
            string plot = !string.IsNullOrWhiteSpace(overview)
                ? overview
                : (isEn ? "No plot overview available." : "该剧集/电影暂无对应的简介。");

            string posterPath = GetJsonValue(item, "poster_path");
            string posterUrl = !string.IsNullOrEmpty(posterPath) ? "https://image.tmdb.org/t/p/w500" + posterPath : null;

            double rating = 0;
            if (item.ContainsKey("vote_average") && item["vote_average"] != null)
            {
                try { rating = Convert.ToDouble(item["vote_average"]); } catch { }
            }

            string genre = "";
            var genreIdsArray = item.ContainsKey("genre_ids") ? item["genre_ids"] as ArrayList : null;
            if (genreIdsArray != null && genreIdsArray.Count > 0)
            {
                var genres = genreIdsArray
                    .Cast<object>()
                    .Select(id => GetTmdbGenre(Convert.ToInt32(id), isEn))
                    .Where(g => g != null);
                genre = string.Join(", ", genres);
            }

            string badge = category == "tv"
                ? (isEn ? "TV" : "剧集")
                : (isEn ? "Movie" : "电影");

            return new TmdbCandidate
            {
                Title = title,
                Year = releaseYear,
                MediaType = category,
                CategoryBadge = badge,
                Genre = genre,
                Plot = plot,
                PosterUrl = posterUrl,
                Rating = rating
            };
        }

        private static async Task<VideoMetadata> SearchTmdbCategoryAsync(string category, string query, string year, string language, bool isEn, CancellationToken cancellationToken)
        {
            try
            {
                string apiKey = GetEffectiveApiKey();
                string url = $"https://api.themoviedb.org/3/search/{category}?api_key={Uri.EscapeDataString(apiKey)}&query={Uri.EscapeDataString(query)}&language={language}";
                if (!string.IsNullOrEmpty(year))
                {
                    if (category == "movie") url += $"&year={Uri.EscapeDataString(year)}";
                    else if (category == "tv") url += $"&first_air_date_year={Uri.EscapeDataString(year)}";
                }

                using (var response = await _httpClient.GetAsync(url, cancellationToken))
                {
                    if (!response.IsSuccessStatusCode) return null;
                    string jsonString = await response.Content.ReadAsStringAsync();
                    var json = _jsonSerializer.Deserialize<Dictionary<string, object>>(jsonString);

                    var results = json != null && json.ContainsKey("results") ? json["results"] as ArrayList : null;
                    if (results == null || results.Count == 0) return null;

                    var first = results[0] as Dictionary<string, object>;
                    if (first == null) return null;

                    var parsed = ParseCandidate(first, category, query, isEn);
                    return new VideoMetadata
                    {
                        Title = parsed.Title,
                        Plot = parsed.Plot,
                        Genre = parsed.Genre,
                        PosterPath = parsed.PosterUrl,
                        Rating = parsed.Rating
                    };
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"TMDB search failed for {category}: {query}");
            }
            return null;
        }

        private static string GetJsonValue(Dictionary<string, object> dict, string key)
        {
            if (dict.ContainsKey(key) && dict[key] != null)
                return dict[key].ToString();
            return null;
        }

        private static string GetTmdbGenre(int id, bool isEn)
        {
            var dict = isEn ? GenreDictEn : GenreDictZh;
            return dict.TryGetValue(id, out string name) ? name : null;
        }

        private static VideoMetadata GetLocalMetadata(string directory, string baseName, bool isEn)
        {
            var meta = new VideoMetadata();
            string[] possiblePosters = {
                Path.Combine(directory, $"{baseName}-poster.jpg"),
                Path.Combine(directory, "poster.jpg"),
                Path.Combine(directory, "folder.jpg"),
                Path.Combine(directory, $"{baseName}.jpg")
            };

            meta.PosterPath = possiblePosters.FirstOrDefault(File.Exists);

            string nfoPath = null;
            if (File.Exists(Path.Combine(directory, $"{baseName}.nfo"))) nfoPath = Path.Combine(directory, $"{baseName}.nfo");
            else if (File.Exists(Path.Combine(directory, "movie.nfo"))) nfoPath = Path.Combine(directory, "movie.nfo");

            if (nfoPath != null)
            {
                try
                {
                    var xdoc = XDocument.Load(nfoPath);
                    meta.Title = xdoc.Descendants("title").FirstOrDefault()?.Value ?? baseName;
                    meta.Plot = xdoc.Descendants("plot").FirstOrDefault()?.Value ?? (isEn ? "No plot." : "无简介。");
                    var genres = xdoc.Descendants("genre").Select(x => x.Value).ToList();
                    meta.Genre = genres.Any() ? string.Join(", ", genres) : (isEn ? "Video" : "视频");
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Error reading NFO for {nfoPath}");
                    meta.Title = baseName;
                    meta.Plot = isEn ? "Error reading NFO." : "读取 NFO 出错。";
                    meta.Genre = isEn ? "Video" : "视频";
                }
            }
            else
            {
                meta.Title = baseName;
                meta.Plot = isEn ? "Due to unmatched online database record, no plot is currently available. You may try modifying the filename or right-clicking to manually rematch." : "由于该视频未能自动匹配到线上数据库资料，暂无对应简介。您可以右键点击“手动重新匹配元数据”进行精准绑定。";
                meta.Genre = isEn ? "Video" : "视频";
            }

            return meta;
        }
    }
}
