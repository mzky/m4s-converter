using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace M4SConverter
{
    internal enum LogLevel
    {
        Info,
        Success,
        Warn,
        Error,
        Detail
    }

    internal enum MediaKind
    {
        Unknown,
        Video,
        Audio
    }

    internal enum MuxerKind
    {
        Mp4Box,
        Ffmpeg
    }

    internal sealed class ConversionOptions
    {
        public string CachePath { get; set; }
        public int TimeoutSeconds { get; set; }

        public ConversionOptions()
        {
            TimeoutSeconds = 1800;
        }
    }

    internal sealed class ConversionSummary
    {
        public int M4sFound;
        public int M4sConverted;
        public int M4sSkipped;
        public int M4sFailed;
        public int Merged;
        public int Skipped;
        public int Failed;
        public int Incomplete;
        public string OutputDir;
        public TimeSpan Elapsed;
        public readonly List<string> Outputs = new List<string>();
        public bool Cancelled;
        public string Error;
        public bool MissingMuxer;
    }

    internal sealed class MuxerInfo
    {
        public string Path;
        public MuxerKind Kind;
    }

    internal static class MuxerLocator
    {
        private const string Mp4BoxResourceName = "MP4Box.exe";

        public static string ToolsDirectory
        {
            get
            {
                string overridden = Environment.GetEnvironmentVariable("M4S_TOOLS_DIR");
                if (!string.IsNullOrWhiteSpace(overridden))
                {
                    return overridden;
                }
                return System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "M4SConverter", "tools");
            }
        }

        public static MuxerInfo Resolve()
        {
            string fromEnv = Environment.GetEnvironmentVariable("M4S_MP4BOX");
            if (!string.IsNullOrWhiteSpace(fromEnv) && File.Exists(fromEnv))
            {
                return new MuxerInfo { Path = fromEnv, Kind = MuxerKind.Mp4Box };
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] mp4boxCandidates =
            {
                System.IO.Path.Combine(baseDir, "MP4Box.exe"),
                System.IO.Path.Combine(baseDir, "tools", "MP4Box.exe")
            };
            foreach (string candidate in mp4boxCandidates)
            {
                if (File.Exists(candidate))
                {
                    return new MuxerInfo { Path = candidate, Kind = MuxerKind.Mp4Box };
                }
            }

            string downloaded = System.IO.Path.Combine(ToolsDirectory, "MP4Box.exe");
            if (File.Exists(downloaded) && new FileInfo(downloaded).Length > 1024 * 1024)
            {
                return new MuxerInfo { Path = downloaded, Kind = MuxerKind.Mp4Box };
            }

            string extracted = ExtractEmbeddedMp4Box();
            if (extracted != null)
            {
                return new MuxerInfo { Path = extracted, Kind = MuxerKind.Mp4Box };
            }

            string pathMp4Box = FindOnPath("MP4Box.exe");
            if (pathMp4Box != null)
            {
                return new MuxerInfo { Path = pathMp4Box, Kind = MuxerKind.Mp4Box };
            }

            string[] ffmpegCandidates =
            {
                System.IO.Path.Combine(baseDir, "ffmpeg.exe"),
                System.IO.Path.Combine(baseDir, "tools", "ffmpeg.exe"),
                System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Microsoft", "WinGet", "Links", "ffmpeg.exe"),
                System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "scoop", "shims", "ffmpeg.exe"),
                @"C:\ffmpeg\bin\ffmpeg.exe"
            };
            foreach (string candidate in ffmpegCandidates)
            {
                if (File.Exists(candidate))
                {
                    return new MuxerInfo { Path = candidate, Kind = MuxerKind.Ffmpeg };
                }
            }

            string pathFfmpeg = FindOnPath("ffmpeg.exe");
            if (pathFfmpeg != null)
            {
                return new MuxerInfo { Path = pathFfmpeg, Kind = MuxerKind.Ffmpeg };
            }

            return null;
        }

        private static string FindOnPath(string fileName)
        {
            try
            {
                string path = Environment.GetEnvironmentVariable("PATH");
                if (string.IsNullOrEmpty(path))
                {
                    return null;
                }
                foreach (string raw in path.Split(';'))
                {
                    string part = raw.Trim().Trim('"');
                    if (part.Length == 0)
                    {
                        continue;
                    }
                    string candidate = System.IO.Path.Combine(part, fileName);
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        private static string ExtractEmbeddedMp4Box()
        {
            try
            {
                Assembly assembly = Assembly.GetExecutingAssembly();
                using (Stream resource = assembly.GetManifestResourceStream(Mp4BoxResourceName))
                {
                    if (resource == null)
                    {
                        return null;
                    }

                    byte[] data = ReadAll(resource);
                    string expectedHash = ComputeSha256(data);
                    string toolsDir = ToolsDirectory;
                    string target = System.IO.Path.Combine(toolsDir, "MP4Box.exe");

                    if (File.Exists(target) && new FileInfo(target).Length == data.Length &&
                        string.Equals(ComputeSha256(File.ReadAllBytes(target)), expectedHash,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        return target;
                    }

                    Directory.CreateDirectory(toolsDir);
                    string temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    File.WriteAllBytes(temp, data);
                    if (File.Exists(target))
                    {
                        File.Delete(target);
                    }
                    File.Move(temp, target);
                    return target;
                }
            }
            catch
            {
                return null;
            }
        }

        private static byte[] ReadAll(Stream stream)
        {
            using (MemoryStream memory = new MemoryStream())
            {
                byte[] buffer = new byte[81920];
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    memory.Write(buffer, 0, read);
                }
                return memory.ToArray();
            }
        }

        private static string ComputeSha256(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
            }
        }
    }

    internal static class Converter
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer
        {
            MaxJsonLength = int.MaxValue,
            RecursionLimit = 512
        };

        private static volatile bool s_cancel;
        private static Process s_currentProcess;
        private static readonly object s_processLock = new object();

        public static void Cancel()
        {
            s_cancel = true;
            lock (s_processLock)
            {
                try
                {
                    if (s_currentProcess != null && !s_currentProcess.HasExited)
                    {
                        s_currentProcess.Kill();
                    }
                }
                catch
                {
                }
            }
        }

        public static ConversionSummary Run(
            ConversionOptions options,
            Action<LogLevel, string> log,
            Action<int, int, string> progress)
        {
            Stopwatch watch = Stopwatch.StartNew();
            ConversionSummary summary = new ConversionSummary
            {
                OutputDir = System.IO.Path.Combine(options.CachePath, "output")
            };
            s_cancel = false;

            try
            {
                log(LogLevel.Detail, "缓存目录：" + options.CachePath);

                List<string> m4sFiles = new List<string>();
                WalkFiles(options.CachePath, m4sFiles, 0);
                summary.M4sFound = m4sFiles.Count;

                if (m4sFiles.Count == 0)
                {
                    summary.Error =
                        "当前目录下没有找到 .m4s 文件，请选择 Bilibili 缓存目录（包含子目录也可以）。";
                    log(LogLevel.Error, summary.Error);
                    return summary;
                }

                log(LogLevel.Info, string.Format(
                    "找到 {0} 个 m4s 文件，正在分离音视频…", m4sFiles.Count));

                MuxerInfo muxer = MuxerLocator.Resolve();
                if (muxer == null)
                {
                    string downloaded = MuxerDownloader.Ensure(log);
                    if (downloaded != null)
                    {
                        muxer = new MuxerInfo { Path = downloaded, Kind = MuxerKind.Mp4Box };
                    }
                }
                if (muxer == null)
                {
                    summary.Error = "内置合并工具 MP4Box.exe 释放失败，备用下载也未成功。";
                    summary.MissingMuxer = true;
                    return summary;
                }
                log(LogLevel.Detail, "合并工具：" + muxer.Path);

                int index = 0;
                foreach (string file in m4sFiles)
                {
                    if (s_cancel)
                    {
                        summary.Cancelled = true;
                        break;
                    }
                    index++;
                    progress(index, m4sFiles.Count, "正在分离 m4s 音视频");

                    try
                    {
                        ConvertOne(file, summary, log);
                    }
                    catch (Exception ex)
                    {
                        summary.M4sFailed++;
                        log(LogLevel.Warn,
                            "处理失败：" + System.IO.Path.GetFileName(file) + "（" + ex.Message + "）");
                    }
                }

                if (!summary.Cancelled)
                {
                    log(LogLevel.Info, string.Format(
                        "音视频分离完成：生成 {0} 个，跳过 {1} 个，失败 {2} 个。",
                        summary.M4sConverted, summary.M4sSkipped, summary.M4sFailed));
                }

                if (summary.Cancelled)
                {
                    return summary;
                }

                List<string> directories = CollectCandidateDirectories(options.CachePath);
                log(LogLevel.Detail, string.Format(
                    "扫描到 {0} 个候选缓存目录，开始查找完整的音视频。", directories.Count));

                int processed = 0;
                int started = 0;
                foreach (string directory in directories)
                {
                    if (s_cancel)
                    {
                        summary.Cancelled = true;
                        break;
                    }
                    processed++;
                    progress(processed, directories.Count, "正在合并音视频");

                    string video;
                    string audio;
                    if (!FindMediaPair(directory, out video, out audio, 0))
                    {
                        continue;
                    }

                    string infoPath;
                    Dictionary<string, object> info = LoadVideoInfo(directory, out infoPath);
                    if (info == null)
                    {
                        continue;
                    }

                    string output;
                    string groupId;
                    string uid;
                    string itemId;
                    string skipReason;
                    string relOutput;
                    if (!BuildOutputPath(info, video, summary.OutputDir, out output, out relOutput,
                            out groupId, out uid, out itemId, out skipReason))
                    {
                        if (!string.IsNullOrEmpty(skipReason))
                        {
                            summary.Incomplete++;
                            log(LogLevel.Warn, "跳过未缓存完成的视频：" +
                                SafeDisplayName(directory) + "（" + skipReason + "）");
                        }
                        continue;
                    }

                    if (File.Exists(output))
                    {
                        summary.Skipped++;
                        log(LogLevel.Detail, "已存在，跳过：" + relOutput);
                        continue;
                    }

                    started++;
                    log(LogLevel.Info, "开始合并：" + relOutput);
                    bool ok = Merge(muxer, video, audio, output, groupId, uid, itemId,
                        options.TimeoutSeconds, log);
                    if (ok)
                    {
                        summary.Merged++;
                        summary.Outputs.Add(relOutput);
                        log(LogLevel.Success, "已合成视频文件：" + relOutput);
                    }
                    else
                    {
                        summary.Failed++;
                        log(LogLevel.Error, "合成失败：" + relOutput);
                        TryDelete(output);
                    }
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                log(LogLevel.Error, "没有权限访问缓存目录：" + ex.Message);
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, "转换过程中发生异常：" + ex.Message);
            }
            finally
            {
                watch.Stop();
                summary.Elapsed = watch.Elapsed;
                lock (s_processLock)
                {
                    s_currentProcess = null;
                }
            }

            return summary;
        }

        private static void WalkFiles(string directory, List<string> files, int depth)
        {
            if (depth > 24 || s_cancel)
            {
                return;
            }
            try
            {
                foreach (string file in Directory.EnumerateFiles(directory, "*.m4s"))
                {
                    files.Add(file);
                }
            }
            catch
            {
            }

            try
            {
                foreach (string child in Directory.EnumerateDirectories(directory))
                {
                    if (IsOutputDirectory(child))
                    {
                        continue;
                    }
                    WalkFiles(child, files, depth + 1);
                }
            }
            catch
            {
            }
        }

        private static List<string> CollectCandidateDirectories(string root)
        {
            List<string> result = new List<string>();
            CollectDirectories(root, result, 0);
            if (result.Count == 0 ||
                File.Exists(System.IO.Path.Combine(root, "entry.json")) ||
                File.Exists(System.IO.Path.Combine(root, "videoInfo.json")))
            {
                if (!result.Any(p => string.Equals(p, root, StringComparison.OrdinalIgnoreCase)))
                {
                    result.Insert(0, root);
                }
            }
            return result;
        }

        private static void CollectDirectories(string directory, List<string> result, int depth)
        {
            if (depth > 24)
            {
                return;
            }
            try
            {
                foreach (string child in Directory.EnumerateDirectories(directory)
                             .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
                {
                    if (IsOutputDirectory(child))
                    {
                        continue;
                    }
                    result.Add(child);
                    CollectDirectories(child, result, depth + 1);
                }
            }
            catch
            {
            }
        }

        private static bool IsOutputDirectory(string path)
        {
            string trimmed = path.TrimEnd(System.IO.Path.DirectorySeparatorChar,
                System.IO.Path.AltDirectorySeparatorChar);
            string name = System.IO.Path.GetFileName(trimmed);
            return string.Equals(name, "output", StringComparison.OrdinalIgnoreCase);
        }

        private static void ConvertOne(string source, ConversionSummary summary,
            Action<LogLevel, string> log)
        {
            string directory = System.IO.Path.GetDirectoryName(source);
            string fileName = System.IO.Path.GetFileName(source);

            string videoId;
            string audioId;
            GetMediaIds(source, out videoId, out audioId);

            MediaKind kind = DetermineKind(source, videoId, audioId);
            if (kind == MediaKind.Unknown)
            {
                log(LogLevel.Warn, "无法识别音视频类型，已跳过：" + fileName);
                return;
            }

            string suffix = kind == MediaKind.Audio ? "-audio.mp3" : "-video.mp4";
            string destination = System.IO.Path.Combine(directory,
                System.IO.Path.GetFileNameWithoutExtension(fileName) + suffix);

            long sourceLength = new FileInfo(source).Length;
            if (File.Exists(destination))
            {
                long existingLength = new FileInfo(destination).Length;
                if (existingLength > 0 && Math.Abs(existingLength - sourceLength) <= 9)
                {
                    summary.M4sSkipped++;
                    return;
                }
            }

            CopyM4s(source, destination);
            summary.M4sConverted++;
            log(LogLevel.Detail, "已生成：" + System.IO.Path.GetFileName(destination));
        }

        private static void CopyM4s(string source, string destination)
        {
            byte[] header = new byte[9];
            int headerLength = 0;

            using (FileStream input = new FileStream(source, FileMode.Open, FileAccess.Read,
                       FileShare.Read, 1 << 20))
            using (FileStream output = new FileStream(destination, FileMode.Create, FileAccess.Write,
                       FileShare.None, 1 << 20))
            {
                while (headerLength < header.Length)
                {
                    int read = input.Read(header, headerLength, header.Length - headerLength);
                    if (read <= 0)
                    {
                        break;
                    }
                    headerLength += read;
                }

                bool hasPadding = headerLength == header.Length &&
                                  header.All(b => b == (byte)'0');
                if (!hasPadding && headerLength > 0)
                {
                    output.Write(header, 0, headerLength);
                }

                byte[] buffer = new byte[1 << 20];
                int count;
                while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (s_cancel)
                    {
                        throw new OperationCanceledException();
                    }
                    output.Write(buffer, 0, count);
                }
            }
        }

        private static void GetMediaIds(string m4sPath, out string videoId, out string audioId)
        {
            videoId = null;
            audioId = null;
            string directory = System.IO.Path.GetDirectoryName(m4sPath);

            string playUrl = System.IO.Path.Combine(directory, ".playurl");
            if (File.Exists(playUrl))
            {
                try
                {
                    Dictionary<string, object> root = ReadJsonObject(playUrl);
                    Dictionary<string, object> node = AsObject(root, "data") ?? AsObject(root, "result");
                    Dictionary<string, object> dash = AsObject(node, "dash");
                    List<object> videos = AsList(dash, "video");
                    List<object> audios = AsList(dash, "audio");

                    if (videos != null && videos.Count > 0)
                    {
                        videoId = IdOf(videos[videos.Count - 1]);
                    }
                    if (audios != null && audios.Count > 0)
                    {
                        audioId = IdOf(audios[audios.Count - 1]);
                    }
                    if (!string.IsNullOrEmpty(videoId) && !string.IsNullOrEmpty(audioId))
                    {
                        return;
                    }
                }
                catch
                {
                }
            }

            string[] entryCandidates =
            {
                System.IO.Path.Combine(directory, "entry.json"),
                System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(directory) ?? directory, "entry.json")
            };
            foreach (string entry in entryCandidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!File.Exists(entry))
                {
                    continue;
                }
                try
                {
                    Dictionary<string, object> root = ReadJsonObject(entry);
                    if (root != null)
                    {
                        videoId = "video.m4s";
                        audioId = "audio.m4s";
                        return;
                    }
                }
                catch
                {
                }
            }
        }

        private static MediaKind DetermineKind(string path, string videoId, string audioId)
        {
            string name = System.IO.Path.GetFileName(path);

            if (!string.IsNullOrEmpty(audioId) &&
                name.IndexOf(audioId, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return MediaKind.Audio;
            }
            if (!string.IsNullOrEmpty(videoId) &&
                name.IndexOf(videoId, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return MediaKind.Video;
            }
            if (string.Equals(name, "audio.m4s", StringComparison.OrdinalIgnoreCase))
            {
                return MediaKind.Audio;
            }
            if (string.Equals(name, "video.m4s", StringComparison.OrdinalIgnoreCase))
            {
                return MediaKind.Video;
            }
            if (name.IndexOf("audio", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("30280", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("30216", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("30232", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return MediaKind.Audio;
            }

            MediaKind handlerKind = DetectKindFromHandler(path);
            if (handlerKind != MediaKind.Unknown)
            {
                return handlerKind;
            }
            if (name.IndexOf("video", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return MediaKind.Video;
            }
            return MediaKind.Unknown;
        }

        private static MediaKind DetectKindFromHandler(string path)
        {
            try
            {
                byte[] buffer = new byte[2 * 1024 * 1024];
                int total = 0;
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                           FileShare.ReadWrite))
                {
                    while (total < buffer.Length)
                    {
                        int read = stream.Read(buffer, total, buffer.Length - total);
                        if (read <= 0)
                        {
                            break;
                        }
                        total += read;
                    }
                }

                for (int i = 0; i + 16 <= total; i++)
                {
                    if (buffer[i] != (byte)'h' || buffer[i + 1] != (byte)'d' ||
                        buffer[i + 2] != (byte)'l' || buffer[i + 3] != (byte)'r')
                    {
                        continue;
                    }
                    int handler = i + 12;
                    if (handler + 4 > total)
                    {
                        continue;
                    }
                    string type = Encoding.ASCII.GetString(buffer, handler, 4);
                    if (type == "vide")
                    {
                        return MediaKind.Video;
                    }
                    if (type == "soun")
                    {
                        return MediaKind.Audio;
                    }
                }
            }
            catch
            {
            }
            return MediaKind.Unknown;
        }

        private static bool FindMediaPair(string directory, out string video, out string audio,
            int depth)
        {
            video = null;
            audio = null;
            if (depth > 12)
            {
                return false;
            }

            try
            {
                foreach (string file in Directory.EnumerateFiles(directory)
                             .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
                {
                    if (file.EndsWith("-video.mp4", StringComparison.OrdinalIgnoreCase))
                    {
                        video = file;
                    }
                    else if (file.EndsWith("-audio.mp3", StringComparison.OrdinalIgnoreCase))
                    {
                        audio = file;
                    }
                }
            }
            catch
            {
                return false;
            }

            if (video != null && audio != null)
            {
                return true;
            }

            try
            {
                foreach (string child in Directory.EnumerateDirectories(directory)
                             .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
                {
                    if (IsOutputDirectory(child))
                    {
                        continue;
                    }
                    if (FindMediaPair(child, out video, out audio, depth + 1))
                    {
                        return true;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        private static Dictionary<string, object> LoadVideoInfo(string directory, out string infoPath)
        {
            string[] candidates =
            {
                System.IO.Path.Combine(directory, "videoInfo.json"),
                System.IO.Path.Combine(directory, "entry.json")
            };
            foreach (string candidate in candidates)
            {
                infoPath = candidate;
                if (!File.Exists(candidate))
                {
                    continue;
                }
                try
                {
                    Dictionary<string, object> result = ReadJsonObject(candidate);
                    if (result != null)
                    {
                        return result;
                    }
                }
                catch
                {
                }
            }
            infoPath = null;
            return null;
        }

        private static Dictionary<string, object> ReadJsonObject(string path)
        {
            string text = File.ReadAllText(path);
            int nul = text.IndexOf('\0');
            if (nul >= 0)
            {
                text = text.Substring(0, nul);
            }
            text = text.Trim();
            try
            {
                return Json.DeserializeObject(text) as Dictionary<string, object>;
            }
            catch
            {
                int end = text.LastIndexOf('}');
                if (end > 0)
                {
                    try
                    {
                        return Json.DeserializeObject(text.Substring(0, end + 1))
                            as Dictionary<string, object>;
                    }
                    catch
                    {
                    }
                }
                return null;
            }
        }

        private static bool BuildOutputPath(Dictionary<string, object> info, string videoPath,
            string outputRoot, out string outputPath, out string relativeOutput, out string groupId,
            out string uid, out string itemId, out string skipReason)
        {
            outputPath = null;
            relativeOutput = null;
            skipReason = null;

            string status = Str(info, "status");
            if (string.IsNullOrEmpty(status))
            {
                status = Str(info, "page_data", "download_title");
            }
            if (!string.IsNullOrEmpty(status) &&
                status != "completed" &&
                status != "视频已缓存完成")
            {
                skipReason = status;
                groupId = uid = itemId = "0";
                return false;
            }

            string groupTitle = Filter(Str(info, "groupTitle"));
            if (string.IsNullOrEmpty(groupTitle))
            {
                groupTitle = Filter(Str(info, "owner_name"));
            }
            string title = Filter(Str(info, "page_data", "download_subtitle"));
            if (string.IsNullOrEmpty(title))
            {
                title = Filter(Str(info, "title"));
            }
            string part = Filter(Str(info, "page_data", "part"));
            string uname = Filter(Str(info, "uname"));
            if (string.IsNullOrEmpty(uname))
            {
                uname = title;
            }

            groupId = Str(info, "groupId");
            uid = Str(info, "uid");
            itemId = Str(info, "itemId");
            if (string.IsNullOrEmpty(itemId) || itemId == "0")
            {
                string ownerId = Str(info, "owner_id");
                if (!string.IsNullOrEmpty(ownerId))
                {
                    itemId = ownerId;
                }
            }
            if (string.IsNullOrEmpty(groupId))
            {
                groupId = "0";
            }
            if (string.IsNullOrEmpty(uid))
            {
                uid = "0";
            }
            if (string.IsNullOrEmpty(itemId))
            {
                itemId = "0";
            }

            string groupName = JoinName(groupTitle, uname, "未命名视频");
            if (string.IsNullOrEmpty(part))
            {
                part = title;
            }
            if (string.IsNullOrEmpty(part))
            {
                part = System.IO.Path.GetFileNameWithoutExtension(videoPath);
            }
            part = SafeName(part, "视频");
            groupName = SafeName(groupName, "未命名视频");

            string groupDir = System.IO.Path.Combine(outputRoot, groupName);
            string fileName = part + ".mp4";
            outputPath = System.IO.Path.Combine(groupDir, fileName);
            relativeOutput = System.IO.Path.Combine(groupName, fileName);
            return true;
        }

        private static bool Merge(MuxerInfo muxer, string video, string audio, string output,
            string groupId, string uid, string itemId, int timeoutSeconds,
            Action<LogLevel, string> log)
        {
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, "无法创建输出目录：" + ex.Message);
                return false;
            }

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = muxer.Path,
                Arguments = muxer.Kind == MuxerKind.Mp4Box
                    ? BuildMp4BoxArguments(video, audio, output, groupId, uid, itemId)
                    : BuildFfmpegArguments(video, audio, output),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            StringBuilder outputText = new StringBuilder();
            using (Process process = new Process { StartInfo = startInfo })
            {
                DataReceivedEventHandler handler = delegate(object sender, DataReceivedEventArgs args)
                {
                    if (args.Data == null)
                    {
                        return;
                    }
                    lock (outputText)
                    {
                        if (outputText.Length < 20000)
                        {
                            outputText.AppendLine(args.Data);
                        }
                    }
                };
                process.OutputDataReceived += handler;
                process.ErrorDataReceived += handler;

                try
                {
                    process.Start();
                }
                catch (Exception ex)
                {
                    log(LogLevel.Error, "无法启动合并工具：" + ex.Message);
                    return false;
                }

                lock (s_processLock)
                {
                    s_currentProcess = process;
                }
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                bool exited = process.WaitForExit(Math.Max(30, timeoutSeconds) * 1000);
                if (!exited)
                {
                    try
                    {
                        process.Kill();
                    }
                    catch
                    {
                    }
                    if (!s_cancel)
                    {
                        log(LogLevel.Error, "合并超时（" + timeoutSeconds + " 秒），已终止。");
                    }
                    return false;
                }
                process.WaitForExit();

                lock (s_processLock)
                {
                    s_currentProcess = null;
                }

                if (s_cancel)
                {
                    return false;
                }

                if (process.ExitCode != 0)
                {
                    string detail = LastLines(outputText.ToString(), 8);
                    log(LogLevel.Error, "合并工具返回错误" +
                        (detail.Length > 0 ? "：" + detail : "。"));
                    return false;
                }

                if (!File.Exists(output) || new FileInfo(output).Length == 0)
                {
                    log(LogLevel.Error, "合并工具没有生成有效的 MP4 文件。");
                    return false;
                }
                return true;
            }
        }

        private static string BuildMp4BoxArguments(string video, string audio, string output,
            string groupId, string uid, string itemId)
        {
            string tags = "title=" + groupId + ":artist=" + uid + ":album=" + itemId;
            return "-charset utf8 -tags " + Quote(tags) +
                   " -cprt " + Quote(itemId) +
                   " -add " + Quote(video + "#video") +
                   " -add " + Quote(audio + "#audio") +
                   " -new " + Quote(output);
        }

        private static string BuildFfmpegArguments(string video, string audio, string output)
        {
            return "-y -hide_banner -loglevel error -i " + Quote(video) +
                   " -i " + Quote(audio) +
                   " -map 0:v:0 -map 1:a:0 -c copy -movflags +faststart " +
                   Quote(output);
        }

        private static string Quote(string value)
        {
            if (value == null)
            {
                return "\"\"";
            }
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        private static string LastLines(string text, int count)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }
            string[] lines = text.Split(new[] { '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries);
            IEnumerable<string> selected = lines
                .Where(l => l.IndexOf("Saving", StringComparison.OrdinalIgnoreCase) < 0)
                .Skip(Math.Max(0, lines.Length - count));
            return string.Join(" | ", selected.ToArray()).Trim();
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        private static string SafeDisplayName(string directory)
        {
            string trimmed = directory.TrimEnd(System.IO.Path.DirectorySeparatorChar,
                System.IO.Path.AltDirectorySeparatorChar);
            return System.IO.Path.GetFileName(trimmed);
        }

        private static string JoinName(string first, string second, string fallback)
        {
            if (string.IsNullOrEmpty(first) && string.IsNullOrEmpty(second))
            {
                return fallback;
            }
            if (string.IsNullOrEmpty(first))
            {
                return second;
            }
            if (string.IsNullOrEmpty(second))
            {
                return first;
            }
            return first + "-" + second;
        }

        private static string SafeName(string name, string fallback)
        {
            if (string.IsNullOrEmpty(name))
            {
                return fallback;
            }
            StringBuilder builder = new StringBuilder(name.Length);
            foreach (char c in name)
            {
                if (Array.IndexOf(System.IO.Path.GetInvalidFileNameChars(), c) >= 0 || c < 32)
                {
                    builder.Append('_');
                }
                else
                {
                    builder.Append(c);
                }
            }
            string cleaned = builder.ToString().Trim().TrimEnd('.');
            if (cleaned.Length > 100)
            {
                cleaned = cleaned.Substring(0, 100).Trim().TrimEnd('.');
            }
            return string.IsNullOrEmpty(cleaned) ? fallback : cleaned;
        }

        private static string Filter(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "";
            }
            return name
                .Replace("（", "(")
                .Replace("）", ")")
                .Replace("<", "《")
                .Replace(">", "》")
                .Replace("\\", "#")
                .Replace("\"", "'")
                .Replace("/", "#")
                .Replace("|", "_")
                .Replace("?", "？")
                .Replace("*", "-")
                .Replace("【", "[")
                .Replace("】", "]")
                .Replace(":", "：")
                .Replace(" ", "_")
                .Trim();
        }

        private static Dictionary<string, object> AsObject(Dictionary<string, object> source,
            string key)
        {
            if (source == null || !source.ContainsKey(key))
            {
                return null;
            }
            return source[key] as Dictionary<string, object>;
        }

        private static List<object> AsList(Dictionary<string, object> source, string key)
        {
            if (source == null || !source.ContainsKey(key))
            {
                return null;
            }
            object[] array = source[key] as object[];
            if (array != null)
            {
                return array.ToList();
            }
            ArrayList list = source[key] as ArrayList;
            if (list != null)
            {
                return list.Cast<object>().ToList();
            }
            return null;
        }

        private static string IdOf(object item)
        {
            Dictionary<string, object> obj = item as Dictionary<string, object>;
            if (obj == null || !obj.ContainsKey("id"))
            {
                return null;
            }
            return Convert.ToString(obj["id"], CultureInfo.InvariantCulture);
        }

        private static string Str(Dictionary<string, object> source, params string[] path)
        {
            object current = source;
            foreach (string part in path)
            {
                Dictionary<string, object> obj = current as Dictionary<string, object>;
                if (obj == null || !obj.ContainsKey(part))
                {
                    return "";
                }
                current = obj[part];
            }
            if (current == null)
            {
                return "";
            }
            if (current is decimal)
            {
                return ((decimal)current).ToString("0", CultureInfo.InvariantCulture);
            }
            if (current is double)
            {
                return ((double)current).ToString("0", CultureInfo.InvariantCulture);
            }
            return Convert.ToString(current, CultureInfo.InvariantCulture) ?? "";
        }
    }
}
