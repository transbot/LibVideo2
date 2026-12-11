# LibVideo (我家视频)

[**🇺🇸 English**](#english-version) | [**🇨🇳 简体中文**](#简体中文-chinese-version)

---

<span id="english-version"></span>
## 🇺🇸 English Version

LibVideo is a modern, high-performance local video and music library management tool built on the WPF (MVVM) architecture. Combining a minimalist Material Design aesthetic with deep, intelligent metadata scraping, it offers a seamless, zero-latency, and immersive media selection experience.

### 🎯 Core Features
1. **Dual View Modes (List & Virtualized Poster Wall)**: Switch between a sortable multi-column **List View** (with Genre, TMDB Rating `⭐`, and Date columns) and a streaming-style **Virtualized Poster Wall** with adaptive multi-column layout, smooth 4K scrolling for thousands of titles, full-screen poster preview, and one-click cover download.
2. **Intelligent Scraping & Single-Item Manual Rematch**: Integrates with The Movie Database (TMDB) API for both movies and TV shows (including full TV-exclusive genres). If a title has an unconventional filename, simply right-click or click the magnifying glass icon to **Manually Rematch Metadata** from live TMDB candidates without clearing your entire library cache. Supports optional user-supplied TMDB API keys.
3. **True Offline Database & Local Poster Cache**: All scraped metadata is stored in LiteDB and poster images are automatically cached locally under `%AppData%\LibVideo\posters\`. Once matched, both text and high-res posters load instantaneously even completely offline.
4. **Multi-Dimensional & Pinyin Initial Search**: Search instantaneously across filenames, scraped movie/TV titles, Chinese Pinyin initials (e.g., `zl` for `战狼`), and genres—with space-separated multi-keyword filtering (e.g., `Sci-Fi 2010`) and persistent search history navigation.
5. **Smart Recursive Scanning & Pure Audio Protection**: Optionally scan subdirectories recursively while automatically grouping Blu-ray (`BDMV`), DVD (`VIDEO_TS`), and `.iso` folders as single media entries. Pure music folders (`.mp3`, `.flac`, etc.) are accurately recognized as "Audio" and never mis-scraped as movies.
6. **4K-Optimized Glassmorphism UI & Bilingual Toggle**: Features a GPU-optimized frosted-glass metadata panel, one-click Chinese/English UI toggle in the top-right toolbar (auto-detecting system language on first run), and an animated onboarding guide for new users.

### 🚀 Quick Start Guide

#### 1. Software Setup & Directory Loading
- On first launch, the **Settings (Gear) button** in the top-right toolbar gently hops in red to guide you. Click it to open Settings.
- Click **"Add Directory"** to add root folders containing your movies, TV shows, or music albums. Check **"Scan subdirectories recursively"** if your media is organized inside category subfolders.

#### 2. Browsing, Poster Wall & Metadata Matching
- **Single-click** any row in List View (or any card in **Poster Wall View**, toggled via the grid/list button next to the search bar) to view its plot, genre, and TMDB rating in the bottom glassmorphism card.
- Click the cover thumbnail to view the **full-size poster** (with a floating download button to save it locally; press `Esc` to close).
- To fix an unmatched or mismatched item individually, right-click it (or click the **Magnify** icon) and choose **"Rematch Metadata..."** to search and pick the exact TMDB entry.

#### 3. Custom Player & Keyboard Shortcuts
- **Double-click** any item, press **`Enter`** on a selected row, or click the **Play** icon to launch playback (`PotPlayer` is auto-detected via registry, or browse any custom `.exe` like VLC / MPC-HC in Settings).
- Shortcuts: **`Ctrl + F`** focuses the search box, **`Enter`** plays the selected item, and **`Esc`** closes the full-screen poster overlay.

#### 4. Full Cache Reset
- If you want to clear all cached metadata and rescan from scratch, click the **Database Refresh** button (3rd button on the top right). Your configured directories and player settings are preserved.

#### 5. Smart History Search System
- Type keywords, genres, or Pinyin initials in the top-left search box for debounced real-time filtering.
- The built-in **"Keystroke Intent Detector"** automatically records completed search terms into your persistent dropdown history, which you can traverse anytime using the **`<` / `>`** history buttons.

#### 6. Automated Directory Monitoring (Seamless Sync)
- Powered by `FileSystemWatcher`, external file additions, deletions, or renames in your configured directories are detected automatically within 1 second, keeping your library and status bar ("Added in last 24h") effortlessly in sync.

## ⚠️ FAQ (Frequently Asked Questions)

### Prompted with "Windows protected your PC" on the first run?
As this project is a free, open-source software released by an independent developer, an expensive enterprise code-signing EV certificate has not yet been purchased. Thus, Windows Defender SmartScreen may intercept it on Windows 10/11 on its first launch. **This software is 100% open-source and safe to use.**

**How to bypass in one click:**
1. In the blue popup interception window, click the text **"More info"** on the left.
2. Then click the **"Run anyway"** button that appears in the bottom right corner of the window.

---

<span id="简体中文-chinese-version"></span>
## 🇨🇳 简体中文 (Chinese Version)

LibVideo 是一款基于 WPF (MVVM) 架构打造的现代化、高性能本地影视及音乐库管理工具。它结合了极简的 Material Design 设计语言与深度的智能元数据刮削，为您提供零延迟的沉浸式家庭影院选片体验。

### 🎯 核心特性
1. **双视图模式（多维排序列表 & 虚拟化海报墙）**：支持一键切换传统**详情列表**（支持按类型、TMDB 评分 `⭐`、入库日期点击列头排序）与流媒体级**虚拟化海报墙**（随窗口宽度自适应列数，几千部藏片在 4K 屏下依然丝滑滚动，支持点击查看高清大图与一键保存封面）。
2. **智能刮削与单片“手动重匹配”**：深度集成 TMDB 电影与剧集双库（完整支持动作冒险、科幻奇幻等剧集专属流派）。遇到冷门或特殊命名的文件无需清空全库，只需右键或点击放大镜即可打开**“手动重新匹配元数据”**窗口，直接检索并点选正确的 TMDB 词条；设置中亦支持选填个人 TMDB API Key。
3. **真·离线缓存（LiteDB + 本地海报库）**：所有文字元数据存入轻量级无服务器数据库 LiteDB，同时海报图片自动异步落盘缓存至 `%AppData%\LibVideo\posters\`。只要匹配过一次，即便彻底断网也能 0 毫秒秒开海报与简介。
4. **多维度检索与拼音首字母秒搜**：支持同时检索**文件名、刮削出的中英文片名、中文拼音首字母（如输入 `dmkj` 秒出《盗梦空间》）以及影片类型**，支持空格多关键词组合过滤（如 `科幻 2010`）与持久化搜索历史快照。
5. **智能多级目录递归与纯音频防误杀**：设置中支持开启“递归扫描子目录”，自动穿透分类文件夹并将含 `BDMV`、`VIDEO_TS` 或 `.iso` 的蓝光原盘目录智能合并为单片条目；同时纯音乐专辑文件夹（`.mp3`, `.flac` 等）会被精准识别为“音频”，绝不误匹配为同名电影。
6. **4K 毛玻璃性能优化与一键中英切换**：底部详情卡采用低开销缩略模糊管线，4K 高分屏下 GPU 负载降低 90% 以上；右上角内置**中/英文一键切换**按钮（首次启动自动跟随系统语言）及新用户**弹跳设置引导动效**。

### 🚀 快速上手说明

#### 1. 软件设置与目录载入
- 新用户首次启动时，主界面右上角的**设置（齿轮）按钮**会以醒目的红色弹跳提示。点击进入设置窗口。
- 点击 **“添加视频目录”** 选择存放电影、剧集或音乐的文件夹；若您的影片按二级/多级分类目录存放，可勾选 **“递归扫描子目录”**。

#### 2. 沉浸选片、海报墙与单片手动纠偏
- 点击搜索栏右侧的 **网格/列表切换按钮** 可随时在“列表模式”与“海报墙模式”间切换。
- **单击**任意条目，底部即刻浮现毛玻璃详情卡片；点击左侧小海报可展开**全屏高清大图**（右下角支持一键导出保存图片，按 `Esc` 退出预览）。
- 若个别视频自动匹配不准，直接在该行**右键 → 手动重新匹配元数据...**（或点击行内/底部卡片的**放大镜图标**），输入片名与可选年份即可从 TMDB 候选列表中精准绑定。

#### 3. 定制播放器与键盘快捷键
- **双击**条目、选中后按 **`Enter` 回车键**，或点击**播放三角图标**即可直接拉起播放器（默认通过注册表自动调用 `PotPlayer`，也可在设置中指定 VLC、MPC-HC 等任意播放器 `.exe`）。
- 常用快捷键：**`Ctrl + F`** 快速聚焦搜索框、**`Enter`** 播放当前选中影片、**`Esc`** 关闭海报大图预览。

#### 4. 全库缓存重置
- 如需清空所有已缓存的海报与简介记忆重新全盘识别，可点击右上角第 3 个 **数据库刷新按钮**（已配置的影音目录与播放器设置不会丢失）。

#### 5. 极智历史搜索系统
- 在左上角搜索框输入片名、拼音首字母或类型（如“科幻”），内置防抖引擎会即时过滤结果。
- 独创**“按键意图探测器”**会自动将完整输入的有效热词置顶收录进持久化下拉历史中，配合搜索框旁的 **`<` / `>`** 按钮可随时前后穿梭搜索快照。

#### 6. 自动化目录监控（无缝同步）
- 底层内置 `FileSystemWatcher` 实时监听目录变动。外部下载、新增、删除或重命名影音文件后 1 秒内即可自动静默同步，并在底部状态栏实时统计展示**“近 24 小时新增”**影片数量。

## ⚠️ 常见问题 (FAQ)

### 首次运行提示“Windows 已保护你的电脑”？
由于本项目为独立开发者发行的免费开源软件，尚未购买昂贵的企业级代码签名证书（EV 证书），因此首次在 Windows 10/11 系统上运行时，可能会被 Windows Defender SmartScreen 拦截。**本软件 100% 开源无毒，请放心使用。**

**一键放行方法：**
1. 在弹出的蓝色拦截窗口中，点击左侧的字样 **「更多信息」 (More info)**。
2. 随后点击窗口右下方出现的 **「仍要运行」 (Run anyway)** 按钮即可。

---

## 📸 软件截图 / Screenshots

![Screenshot 1](https://bookzhou.com/wp-content/uploads/2026/03/LibVideo-Screenshot1.png)

![Screenshot 2](https://bookzhou.com/wp-content/uploads/2026/03/LibVideo-Screenshot2.png)

![Screenshot 3](https://bookzhou.com/wp-content/uploads/2026/03/LibVideo-Screenshot3.png)

![Screenshot 4](https://bookzhou.com/wp-content/uploads/2026/03/LibVideo-Screenshot4.png)

![Screenshot 5](https://bookzhou.com/wp-content/uploads/2026/03/LibVideo-Screenshot5.png)

---

## 📚 推荐C#开发图书 / Recommended C# Books

1. **《Visual C# 从入门到精通，第10版》**
   [![Visual C#从入门到精通，第10版](https://bookzhou.com/wp-content/uploads/2022/12/Visual-C%E4%BB%8E%E5%85%A5%E9%97%A8%E5%88%B0%E7%B2%BE%E9%80%9A%EF%BC%8C%E7%AC%AC10%E7%89%88%EF%BC%8C%E4%B8%AD%E6%96%87%E7%89%88%E5%B0%81%E9%9D%A2%E5%92%8C%E5%B0%81%E5%BA%95-scaled.jpg)](https://bookzhou.com/2022/12/14/548/)

2. **《深入CLR，第4版 中文限量版》（原CLR via C#）**
   [![深入CLR，第4版 中文限量版](https://bookzhou.com/wp-content/uploads/2024/10/%E6%B7%B1%E5%85%A5CLR%E7%AC%AC4%E7%89%88-%E4%B8%AD%E6%96%87%E9%99%90%E9%87%8F%E7%89%88-%E5%B9%B3%E5%B1%95%E5%B0%81-scaled.jpg)](https://bookzhou.com/2024/10/07/1667/)

[更多C#开发图书推荐](https://bookzhou.com/category/c-2/)
