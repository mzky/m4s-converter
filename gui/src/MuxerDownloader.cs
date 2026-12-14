using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;

namespace M4SConverter
{
    internal static class MuxerDownloader
    {
        private const string ExpectedSha256 =
            "348944EDD1315DEF890977A844F47FABF61B4A22ABD18BA0AE383B7D4A28D765";

        private static readonly string[] DownloadUrls =
        {
            "https://raw.githubusercontent.com/mzky/m4s-converter/master/internal/windows/MP4Box.exe",
            "https://github.com/mzky/m4s-converter/raw/master/internal/windows/MP4Box.exe",
            "https://cdn.jsdelivr.net/gh/mzky/m4s-converter@master/internal/windows/MP4Box.exe",
            "https://fastly.jsdelivr.net/gh/mzky/m4s-converter@master/internal/windows/MP4Box.exe"
        };

        public static string Ensure(Action<LogLevel, string> log)
        {
            string toolsDir = MuxerLocator.ToolsDirectory;
            string target = Path.Combine(toolsDir, "MP4Box.exe");

            if (IsUsable(target))
            {
                return target;
            }

            try
            {
                Directory.CreateDirectory(toolsDir);
            }
            catch (Exception ex)
            {
                log(LogLevel.Error, "无法创建工具目录：" + ex.Message);
                return null;
            }

            string overrideUrl = Environment.GetEnvironmentVariable("M4S_MP4BOX_URL");
            string expectedHash = Environment.GetEnvironmentVariable("M4S_MP4BOX_SHA256");
            if (!string.IsNullOrEmpty(overrideUrl))
            {
                if (TryDownload(overrideUrl, target, string.IsNullOrEmpty(expectedHash)
                        ? null
                        : expectedHash, log))
                {
                    return IsUsable(target) ? target : null;
                }
                return null;
            }

            log(LogLevel.Warn,
                "内置 MP4Box.exe 不可用，正在从官方仓库下载备用副本（约 4.9 MB）…");
            foreach (string url in DownloadUrls)
            {
                if (TryDownload(url, target, ExpectedSha256, log))
                {
                    if (IsUsable(target))
                    {
                        log(LogLevel.Success, "MP4Box 下载完成并通过校验。");
                        return target;
                    }
                    log(LogLevel.Warn, "下载的 MP4Box 无法正常运行，继续尝试备用地址。");
                    TryDelete(target);
                }
            }

            log(LogLevel.Error,
                "MP4Box 自动下载失败。请检查网络，或手动下载：" +
                DownloadUrls[0] + " 并放到程序同目录。");
            return null;
        }

        private static bool TryDownload(string url, string target, string expectedSha256,
            Action<LogLevel, string> log)
        {
            string temp = target + "." + Guid.NewGuid().ToString("N") + ".download";
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                WebRequest request = WebRequest.Create(url);
                HttpWebRequest httpRequest = request as HttpWebRequest;
                if (httpRequest != null)
                {
                    httpRequest.UserAgent = "M4SConverterGUI/1.0";
                    httpRequest.Timeout = 20000;
                    httpRequest.ReadWriteTimeout = 30000;
                    httpRequest.AllowAutoRedirect = true;
                    httpRequest.AutomaticDecompression = DecompressionMethods.GZip |
                                                         DecompressionMethods.Deflate;
                }

                using (WebResponse response = request.GetResponse())
                using (Stream input = response.GetResponseStream())
                using (FileStream output = new FileStream(temp, FileMode.Create,
                           FileAccess.Write, FileShare.None, 81920))
                {
                    if (input == null)
                    {
                        log(LogLevel.Warn, "下载失败：服务器没有返回内容。");
                        return false;
                    }
                    long total = response.ContentLength;
                    byte[] buffer = new byte[81920];
                    long received = 0;
                    int lastPercent = -1;
                    int read;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);
                        received += read;
                        if (total > 0)
                        {
                            int percent = (int)(received * 100 / total);
                            if (percent >= lastPercent + 20 || percent == 100)
                            {
                                lastPercent = percent;
                                log(LogLevel.Detail, "下载 MP4Box：" + percent + "%");
                            }
                        }
                    }
                }

                if (expectedSha256 != null)
                {
                    string actual = ComputeSha256(temp);
                    if (!string.Equals(actual, expectedSha256,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        log(LogLevel.Error, "MP4Box 校验失败，已丢弃下载文件。");
                        TryDelete(temp);
                        return false;
                    }
                }

                if (File.Exists(target))
                {
                    File.Delete(target);
                }
                File.Move(temp, target);
                return true;
            }
            catch (Exception ex)
            {
                log(LogLevel.Warn, "下载地址不可用：" + ex.Message);
                TryDelete(temp);
                return false;
            }
        }

        private static bool IsUsable(string path)
        {
            if (!File.Exists(path) || new FileInfo(path).Length < 1024 * 1024)
            {
                return false;
            }
            try
            {
                ProcessStartInfo info = new ProcessStartInfo
                {
                    FileName = path,
                    Arguments = "-version",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (Process process = Process.Start(info))
                {
                    if (process == null)
                    {
                        return false;
                    }
                    if (!process.WaitForExit(10000))
                    {
                        try
                        {
                            process.Kill();
                        }
                        catch
                        {
                        }
                        return false;
                    }
                    return process.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private static string ComputeSha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            }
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
    }
}
