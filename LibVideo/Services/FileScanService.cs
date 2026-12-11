using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LibVideo.Helpers;
using LibVideo.Models;

namespace LibVideo.Services
{
    public class FileScanService : IDisposable
    {
        private readonly List<FileSystemWatcher> _watchers = new List<FileSystemWatcher>();
        public event EventHandler FilesChanged;

        public void SetupWatchers(IEnumerable<string> directories, bool includeSubdirectories = false)
        {
            DisposeWatchers();

            foreach (var dir in directories)
            {
                if (Directory.Exists(dir))
                {
                    try
                    {
                        var watcher = new FileSystemWatcher(dir)
                        {
                            IncludeSubdirectories = includeSubdirectories
                        };
                        watcher.Created += Watcher_Changed;
                        watcher.Deleted += Watcher_Changed;
                        watcher.Renamed += Watcher_Changed;
                        watcher.EnableRaisingEvents = true;
                        _watchers.Add(watcher);
                    }
                    catch (Exception ex)
                    {
                        Logger.Error(ex, $"Failed to setup FileSystemWatcher for {dir}");
                    }
                }
            }
        }

        public (List<VideoItem> items, HashSet<string> scannedRoots) ScanDirectories(IEnumerable<string> directories, bool recursive)
        {
            var currentFilesList = new List<VideoItem>();
            var scannedRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var dir in directories)
            {
                if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                    continue;

                string safeDir = dir.TrimEnd('\\', '/') + "\\";
                scannedRoots.Add(safeDir);

                var rootInfo = new DirectoryInfo(dir);
                if (recursive)
                {
                    ScanDirectoryRecursive(rootInfo, isRoot: true, currentFilesList, seenPaths);
                }
                else
                {
                    ScanDirectoryTopLevel(rootInfo, currentFilesList, seenPaths);
                }
            }

            return (currentFilesList, scannedRoots);
        }

        private static void ScanDirectoryTopLevel(DirectoryInfo di, List<VideoItem> results, HashSet<string> seenPaths)
        {
            try
            {
                foreach (var fi in di.EnumerateFiles("*.*"))
                {
                    if (IsHiddenOrSystem(fi.Attributes)) continue;
                    if (MediaExtensions.IsMediaFile(fi.Extension) && seenPaths.Add(fi.FullName))
                    {
                        results.Add(new VideoItem
                        {
                            FileName = fi.Name,
                            FolderName = fi.DirectoryName,
                            FullName = fi.FullName,
                            CreationTime = GetEffectiveTime(fi.CreationTime, fi.LastWriteTime)
                        });
                    }
                }

                foreach (var sdi in di.EnumerateDirectories())
                {
                    if (IsHiddenOrSystem(sdi.Attributes) || IsIgnoredSystemFolderName(sdi.Name)) continue;
                    if (seenPaths.Add(sdi.FullName))
                    {
                        results.Add(new VideoItem
                        {
                            FileName = sdi.Name,
                            FolderName = sdi.Parent?.FullName ?? di.FullName,
                            FullName = sdi.FullName,
                            CreationTime = GetEffectiveTime(sdi.CreationTime, sdi.LastWriteTime)
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Top-level directory enumeration failed for {di.FullName}");
            }
        }

        private static void ScanDirectoryRecursive(DirectoryInfo di, bool isRoot, List<VideoItem> results, HashSet<string> seenPaths)
        {
            try
            {
                if (!isRoot && IsDiscOrBundleDirectory(di))
                {
                    if (seenPaths.Add(di.FullName))
                    {
                        results.Add(new VideoItem
                        {
                            FileName = di.Name,
                            FolderName = di.Parent?.FullName ?? di.FullName,
                            FullName = di.FullName,
                            CreationTime = GetEffectiveTime(di.CreationTime, di.LastWriteTime)
                        });
                    }
                    return;
                }

                foreach (var fi in di.EnumerateFiles("*.*"))
                {
                    if (IsHiddenOrSystem(fi.Attributes)) continue;
                    if (MediaExtensions.IsMediaFile(fi.Extension) && seenPaths.Add(fi.FullName))
                    {
                        results.Add(new VideoItem
                        {
                            FileName = fi.Name,
                            FolderName = fi.DirectoryName,
                            FullName = fi.FullName,
                            CreationTime = GetEffectiveTime(fi.CreationTime, fi.LastWriteTime)
                        });
                    }
                }

                foreach (var sdi in di.EnumerateDirectories())
                {
                    if (IsHiddenOrSystem(sdi.Attributes) || IsIgnoredSystemFolderName(sdi.Name)) continue;
                    ScanDirectoryRecursive(sdi, isRoot: false, results, seenPaths);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Recursive directory enumeration failed for {di.FullName}");
            }
        }

        private static bool IsDiscOrBundleDirectory(DirectoryInfo di)
        {
            try
            {
                // Blu-ray BDMV, DVD VIDEO_TS, or folder directly containing an ISO image
                if (Directory.Exists(Path.Combine(di.FullName, "BDMV")) ||
                    Directory.Exists(Path.Combine(di.FullName, "VIDEO_TS")))
                {
                    return true;
                }

                if (di.EnumerateFiles("*.iso", SearchOption.TopDirectoryOnly).Any())
                {
                    return true;
                }
            }
            catch
            {
            }
            return false;
        }

        private static bool IsHiddenOrSystem(FileAttributes attrs)
        {
            return (attrs & FileAttributes.Hidden) != 0 || (attrs & FileAttributes.System) != 0;
        }

        private static bool IsIgnoredSystemFolderName(string name)
        {
            if (string.IsNullOrEmpty(name)) return true;
            return name.Equals("$RECYCLE.BIN", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase) ||
                   name.StartsWith(".", StringComparison.Ordinal);
        }

        private static DateTime GetEffectiveTime(DateTime creationTime, DateTime lastWriteTime)
        {
            return creationTime >= lastWriteTime ? creationTime : lastWriteTime;
        }

        private void Watcher_Changed(object sender, FileSystemEventArgs e)
        {
            FilesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void DisposeWatchers()
        {
            foreach (var w in _watchers)
            {
                try
                {
                    w.EnableRaisingEvents = false;
                    w.Dispose();
                }
                catch { }
            }
            _watchers.Clear();
        }

        public void Dispose()
        {
            DisposeWatchers();
        }
    }
}
