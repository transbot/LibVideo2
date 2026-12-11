using System;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using LiteDB;
using LibVideo.Helpers;

namespace LibVideo.Models
{
    public class VideoItem : ObservableObject
    {
        public int Id { get; set; }

        private int _displayIndex;
        [BsonIgnore]
        public int DisplayIndex
        {
            get => _displayIndex;
            set => SetProperty(ref _displayIndex, value);
        }

        private bool _isSelected;
        [BsonIgnore]
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        private string _fileName;
        public string FileName
        {
            get => _fileName;
            set
            {
                if (SetProperty(ref _fileName, value))
                {
                    _searchIndexDirty = true;
                    OnPropertyChanged(nameof(DisplayTitle));
                }
            }
        }

        public string FolderName { get; set; }
        public string FullName { get; set; }
        public DateTime CreationTime { get; set; }

        private string _metaTitle;
        public string MetaTitle
        {
            get => _metaTitle;
            set
            {
                if (SetProperty(ref _metaTitle, value))
                {
                    _searchIndexDirty = true;
                    OnPropertyChanged(nameof(DisplayTitle));
                }
            }
        }

        private string _metaPlot;
        public string MetaPlot
        {
            get => _metaPlot;
            set => SetProperty(ref _metaPlot, value);
        }

        private string _metaGenre;
        public string MetaGenre
        {
            get => _metaGenre;
            set
            {
                if (SetProperty(ref _metaGenre, value))
                {
                    _searchIndexDirty = true;
                }
            }
        }

        private string _metaPosterPath;
        public string MetaPosterPath
        {
            get => _metaPosterPath;
            set
            {
                if (SetProperty(ref _metaPosterPath, value))
                {
                    OnPropertyChanged(nameof(HasPoster));
                }
            }
        }

        private double _metaRating;
        public double MetaRating
        {
            get => _metaRating;
            set
            {
                if (SetProperty(ref _metaRating, value))
                {
                    OnPropertyChanged(nameof(RatingDisplay));
                }
            }
        }

        private bool _hasScraped;
        public bool HasScraped
        {
            get => _hasScraped;
            set => SetProperty(ref _hasScraped, value);
        }

        [BsonIgnore]
        public string DisplayTitle => !string.IsNullOrWhiteSpace(MetaTitle) ? MetaTitle : FileName;

        [BsonIgnore]
        public bool HasPoster => !string.IsNullOrWhiteSpace(MetaPosterPath);

        [BsonIgnore]
        public string RatingDisplay => MetaRating > 0 ? $"⭐ {MetaRating:F1}" : "";

        [BsonIgnore]
        public string CreationTimeDisplay => CreationTime > DateTime.MinValue ? CreationTime.ToString("yyyy-MM-dd") : "";

        private bool _searchIndexDirty = true;
        private string _cachedSearchIndex = "";

        [BsonIgnore]
        public string SearchIndexText
        {
            get
            {
                if (_searchIndexDirty)
                {
                    RebuildSearchIndex();
                }
                return _cachedSearchIndex;
            }
        }

        public void RebuildSearchIndex()
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(FileName))
            {
                sb.Append(FileName.ToLowerInvariant()).Append(' ');
                sb.Append(PinyinHelper.GetInitials(FileName).ToLowerInvariant()).Append(' ');
            }
            if (!string.IsNullOrEmpty(MetaTitle))
            {
                sb.Append(MetaTitle.ToLowerInvariant()).Append(' ');
                sb.Append(PinyinHelper.GetInitials(MetaTitle).ToLowerInvariant()).Append(' ');
            }
            if (!string.IsNullOrEmpty(MetaGenre))
            {
                sb.Append(MetaGenre.ToLowerInvariant());
            }
            _cachedSearchIndex = sb.ToString();
            _searchIndexDirty = false;
        }

        public VideoItem()
        {
            CreationTime = DateTime.Now;
        }
    }
}
