using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace WorkCountdown
{
    internal sealed class UpdateInfo
    {
        public string Version = "";
        public string Tag = "";
        public string Url = "";
        public string Sha256 = "";
    }

    internal static class UpdateService
    {
        private const string RepoOwner = "Eyelicy";
        private const string RepoName = "WorkCountdown";
        private const string VersionInfoUrl =
            "https://github.com/Eyelicy/WorkCountdown/releases/latest/download/version.json";
        private const string ApiLatestUrl =
            "https://api.github.com/repos/Eyelicy/WorkCountdown/releases/latest";
        private const string FallbackExeUrl =
            "https://github.com/Eyelicy/WorkCountdown/releases/latest/download/WorkCountdown.exe";

        static UpdateService()
        {
            try
            {
                // .NET Framework 4.x 默认可能未启用 TLS 1.2
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            }
            catch
            {
            }
        }

        public static UpdateInfo FetchLatest()
        {
            UpdateInfo direct = null;
            UpdateInfo viaApi = null;
            Exception directError = null;
            try
            {
                // 同时用 GitHub API 定位最新标签，避免 releases/latest 的 CDN 缓存延迟
                direct = ParseInfo(HttpGetString(WithNonce(VersionInfoUrl), 12000, "application/json"));
            }
            catch (Exception ex)
            {
                directError = ex;
            }
            try
            {
                viaApi = FetchViaApi();
            }
            catch
            {
            }
            if (direct != null && viaApi != null)
            {
                return CompareVersions(viaApi.Version, direct.Version) > 0 ? viaApi : direct;
            }
            if (viaApi != null) return viaApi;
            if (direct != null) return direct;
            throw new InvalidOperationException(directError != null ? directError.Message : "获取版本信息失败");
        }

        private static UpdateInfo FetchViaApi()
        {
            string apiJson = HttpGetString(WithNonce(ApiLatestUrl), 12000, "application/vnd.github+json");
            string tag = JsonString(apiJson, "tag_name");
            if (string.IsNullOrEmpty(tag) || !Regex.IsMatch(tag, "^[0-9A-Za-z._-]+$"))
            {
                throw new InvalidDataException("无法获取最新版本标签");
            }
            string infoUrl = "https://github.com/" + RepoOwner + "/" + RepoName +
                             "/releases/download/" + Uri.EscapeDataString(tag) + "/version.json";
            return ParseInfo(HttpGetString(WithNonce(infoUrl), 12000, "application/json"));
        }

        private static UpdateInfo ParseInfo(string json)
        {
            UpdateInfo info = new UpdateInfo();
            info.Version = JsonString(json, "version");
            info.Tag = JsonString(json, "tag");
            info.Url = JsonString(json, "url");
            info.Sha256 = JsonString(json, "sha256");
            if (string.IsNullOrEmpty(info.Version))
            {
                throw new InvalidDataException("版本信息缺少 version 字段");
            }
            if (string.IsNullOrEmpty(info.Url)) info.Url = FallbackExeUrl;
            ValidateDownloadUrl(info.Url);
            if (!IsSha256(info.Sha256))
            {
                throw new InvalidDataException("版本信息缺少有效的 sha256 校验值");
            }
            return info;
        }

        public static bool IsNewer(string latest, string current)
        {
            return CompareVersions(latest, current) > 0;
        }

        public static int CompareVersions(string left, string right)
        {
            string aCore;
            string aPre;
            string bCore;
            string bPre;
            SplitVersion(NormalizeVersion(left), out aCore, out aPre);
            SplitVersion(NormalizeVersion(right), out bCore, out bPre);

            string[] aParts = aCore.Split('.');
            string[] bParts = bCore.Split('.');
            int count = Math.Max(aParts.Length, bParts.Length);
            for (int i = 0; i < count; i++)
            {
                int av = i < aParts.Length ? ParsePart(aParts[i]) : 0;
                int bv = i < bParts.Length ? ParsePart(bParts[i]) : 0;
                if (av != bv) return av > bv ? 1 : -1;
            }
            if (aPre.Length == 0 && bPre.Length > 0) return 1;
            if (aPre.Length > 0 && bPre.Length == 0) return -1;
            return string.Compare(aPre, bPre, StringComparison.OrdinalIgnoreCase);
        }

        public static string Download(UpdateInfo info)
        {
            if (info == null) throw new ArgumentNullException("info");
            ValidateDownloadUrl(info.Url);

            string folder = Path.Combine(
                Path.Combine(Path.GetTempPath(), "WorkCountdown-Update"), SafeName(info.Version));
            Directory.CreateDirectory(folder);
            string target = Path.Combine(folder, "WorkCountdown.exe");

            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(info.Url);
                request.UserAgent = "WorkCountdown/" + AppVersion.Current;
                request.Timeout = 30000;
                request.ReadWriteTimeout = 30000;
                request.AllowAutoRedirect = true;
                request.CachePolicy = new HttpRequestCachePolicy(HttpRequestCacheLevel.NoCacheNoStore);
                request.Headers[HttpRequestHeader.CacheControl] = "no-cache";
                request.Headers[HttpRequestHeader.Pragma] = "no-cache";
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (Stream input = response.GetResponseStream())
                using (FileStream output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);
                    }
                }
            }
            catch
            {
                try
                {
                    if (File.Exists(target)) File.Delete(target);
                }
                catch
                {
                }
                throw;
            }

            string actual = Sha256File(target);
            if (!string.Equals(actual, info.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    File.Delete(target);
                }
                catch
                {
                }
                throw new InvalidDataException("更新文件 SHA-256 校验失败");
            }
            return target;
        }

        public static void ApplyAndRestart(string downloadedFile)
        {
            if (!File.Exists(downloadedFile))
            {
                throw new FileNotFoundException("更新文件不存在", downloadedFile);
            }
            string exePath = Application.ExecutablePath;
            string dir = Path.GetDirectoryName(exePath);
            string staged = Path.Combine(dir, "WorkCountdown.update.exe");
            string old = exePath + ".old";

            File.Copy(downloadedFile, staged, true);
            try
            {
                try
                {
                    if (File.Exists(old)) File.Delete(old);
                }
                catch
                {
                }
                // Windows 允许重命名正在运行的 exe，借此完成自替换
                File.Move(exePath, old);
                try
                {
                    File.Move(staged, exePath);
                }
                catch
                {
                    try
                    {
                        if (!File.Exists(exePath) && File.Exists(old)) File.Move(old, exePath);
                    }
                    catch
                    {
                    }
                    throw;
                }
            }
            catch
            {
                try
                {
                    if (File.Exists(staged)) File.Delete(staged);
                }
                catch
                {
                }
                throw;
            }

            Program.ReleaseInstanceMutex();
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = exePath;
            startInfo.WorkingDirectory = dir;
            Process.Start(startInfo);
        }

        public static void CleanupOldFiles()
        {
            try
            {
                string exePath = Application.ExecutablePath;
                string old = exePath + ".old";
                if (File.Exists(old)) File.Delete(old);
                string staged = Path.Combine(Path.GetDirectoryName(exePath), "WorkCountdown.update.exe");
                if (File.Exists(staged)) File.Delete(staged);
            }
            catch
            {
            }
        }

        private static string WithNonce(string url)
        {
            return url + (url.IndexOf('?') >= 0 ? "&" : "?") + "ts=" +
                   DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture);
        }

        private static string HttpGetString(string url, int timeoutMs, string accept)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "WorkCountdown/" + AppVersion.Current;
            request.Accept = accept;
            request.Timeout = timeoutMs;
            request.ReadWriteTimeout = timeoutMs;
            request.AllowAutoRedirect = true;
            request.CachePolicy = new HttpRequestCachePolicy(HttpRequestCacheLevel.NoCacheNoStore);
            request.Headers[HttpRequestHeader.CacheControl] = "no-cache";
            request.Headers[HttpRequestHeader.Pragma] = "no-cache";
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream stream = response.GetResponseStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                return reader.ReadToEnd();
            }
        }

        private static void ValidateDownloadUrl(string url)
        {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                !uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("更新下载地址不受信任");
            }
            string prefix = "/" + RepoOwner + "/" + RepoName + "/releases/download/";
            if (uri.AbsolutePath.IndexOf(prefix, StringComparison.OrdinalIgnoreCase) != 0)
            {
                throw new InvalidDataException("更新下载地址不属于本仓库");
            }
        }

        private static string JsonString(string json, string key)
        {
            Match match = Regex.Match(json,
                "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
            if (!match.Success) return "";
            return UnescapeJson(match.Groups[1].Value);
        }

        private static string UnescapeJson(string value)
        {
            StringBuilder sb = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c != '\\' || i + 1 >= value.Length)
                {
                    sb.Append(c);
                    continue;
                }
                char e = value[++i];
                if (e == 'n') sb.Append('\n');
                else if (e == 'r') sb.Append('\r');
                else if (e == 't') sb.Append('\t');
                else if (e == 'b') sb.Append('\b');
                else if (e == 'f') sb.Append('\f');
                else if (e == 'u' && i + 4 < value.Length)
                {
                    int code;
                    if (int.TryParse(value.Substring(i + 1, 4), NumberStyles.HexNumber,
                        CultureInfo.InvariantCulture, out code))
                    {
                        sb.Append((char)code);
                        i += 4;
                    }
                }
                else sb.Append(e);
            }
            return sb.ToString();
        }

        private static string NormalizeVersion(string version)
        {
            if (version == null) return "0";
            string value = version.Trim();
            if (value.StartsWith("refs/tags/", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring("refs/tags/".Length);
            }
            if (value.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring(1);
            }
            int plus = value.IndexOf('+');
            if (plus >= 0) value = value.Substring(0, plus);
            return value.Trim();
        }

        private static void SplitVersion(string version, out string core, out string pre)
        {
            int dash = version.IndexOf('-');
            if (dash >= 0)
            {
                core = version.Substring(0, dash);
                pre = version.Substring(dash + 1);
            }
            else
            {
                core = version;
                pre = "";
            }
        }

        private static int ParsePart(string text)
        {
            int value;
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) ? value : 0;
        }

        private static bool IsSha256(string value)
        {
            return !string.IsNullOrEmpty(value) && Regex.IsMatch(value, "^[0-9a-fA-F]{64}$");
        }

        private static string SafeName(string value)
        {
            return Regex.Replace(value ?? "0", "[^0-9A-Za-z._-]", "_");
        }

        private static string Sha256File(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(stream);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
