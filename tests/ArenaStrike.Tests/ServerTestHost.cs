using System.Diagnostics;
using System.Reflection;
using System.Text;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Starts the real ArenaStrike.Server as a child process for live-protocol
    /// integration tests. Matches the repo testing philosophy documented in the
    /// test csproj: real server process, real Kestrel endpoint, no fakes.
    /// </summary>
    public static class ServerTestHost
    {
        public const int Port = 8080;
        public static readonly Uri HealthUri = new Uri($"http://127.0.0.1:{Port}/health");
        public static readonly Uri WsUri = new Uri($"ws://127.0.0.1:{Port}/ws");

        private static readonly StringBuilder Output = new StringBuilder();
        private static readonly object OutputLock = new object();
        private static Process? _process;

        public static void Start()
        {
            Assert.That(_process, Is.Null, "Server test host already started.");
            lock (OutputLock) Output.Clear();

            string serverDir = FindRepoRoot(TestContext.CurrentContext.TestDirectory);
            serverDir = Path.Combine(serverDir, "src", "ArenaStrike.Server");
            string serverProject = Path.Combine(serverDir, "ArenaStrike.Server.csproj");
            Assert.That(File.Exists(serverProject), Is.True, $"Server project not found at {serverProject}");

            string configuration = GetTestConfiguration();
            RunOrThrow("dotnet", $"build \"{serverProject}\" -c {configuration} --nologo -v quiet", serverDir, 180);
            string serverDll = Path.Combine(serverDir, "bin", configuration, "net10.0", "ArenaStrike.Server.dll");
            Assert.That(File.Exists(serverDll), Is.True, $"Server dll not found at {serverDll}");

            string processPath = Environment.ProcessPath ?? string.Empty;
            string host = string.Equals(
                Path.GetFileNameWithoutExtension(processPath),
                "dotnet",
                StringComparison.OrdinalIgnoreCase)
                ? processPath
                : "dotnet";
            var psi = new ProcessStartInfo
            {
                FileName = host,
                WorkingDirectory = serverDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            psi.ArgumentList.Add("exec");
            psi.ArgumentList.Add(serverDll);
            psi.Environment["ARENASTRIKE_MIN_PLAYERS"] = "0";
            _process = Process.Start(psi);
            Assert.That(_process, Is.Not.Null, "Failed to start the server process.");
            _process!.OutputDataReceived += (_, e) => AppendOutput(e.Data);
            _process.ErrorDataReceived += (_, e) => AppendOutput(e.Data);
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();

            WaitForHealthReady(TimeSpan.FromSeconds(30));
        }

        public static void Stop()
        {
            if (_process == null) return;
            try
            {
                if (!_process.HasExited) _process.Kill(entireProcessTree: true);
                _process.WaitForExit(5000);
            }
            catch (Exception) { }
            _process.Dispose();
            _process = null;
        }

        public static string SnapshotOutput()
        {
            lock (OutputLock)
            {
                return Output.ToString();
            }
        }

        public static async Task WaitForHumansZeroAsync(TimeSpan timeout)
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    string json = await client.GetStringAsync($"http://127.0.0.1:{Port}/api/info");
                    if (TryGetIntField(json, "\"humans\":", out int humans) && humans == 0) return;
                }
                catch (Exception) { }
                Thread.Sleep(250);
            }
            Assert.Fail($"Ghost players persisted: /api/info humans != 0 within {timeout.TotalSeconds}s.\nServer output:\n{SnapshotOutput()}");
        }

        /// <summary>Manual integer scan of /api/info (single-serializer rule:
        /// no second JSON serializer in tests). Returns (tick, players, humans).</summary>
        public static async Task<(int tick, int players, int humans)> GetInfoAsync()
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            string json = await client.GetStringAsync($"http://127.0.0.1:{Port}/api/info");
            bool tickOk = TryGetIntField(json, "\"tick\":", out int tick);
            bool playersOk = TryGetIntField(json, "\"players\":", out int players);
            bool humansOk = TryGetIntField(json, "\"humans\":", out int humans);
            Assert.That(tickOk && playersOk && humansOk, Is.True, $"/api/info did not parse: {json}");
            return (tick, players, humans);
        }

        public static bool TryGetIntField(string json, string needle, out int value)
        {
            value = 0;
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return false;
            int pos = idx + needle.Length;
            int acc = 0, digits = 0;
            while (pos < json.Length && json[pos] >= '0' && json[pos] <= '9')
            {
                acc = (acc * 10) + (json[pos] - '0');
                digits++;
                pos++;
            }
            if (digits == 0) return false;
            value = acc;
            return true;
        }

        private static void AppendOutput(string? line)
        {
            if (line == null) return;
            lock (OutputLock)
            {
                Output.AppendLine(line);
                const int maxCharacters = 32768;
                if (Output.Length > maxCharacters)
                    Output.Remove(0, Output.Length - maxCharacters);
            }
        }

        private static void WaitForHealthReady(TimeSpan timeout)
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                if (_process!.HasExited) break;
                try
                {
                    using var response = client.GetAsync(HealthUri).GetAwaiter().GetResult();
                    if (response.StatusCode == System.Net.HttpStatusCode.OK) return;
                }
                catch (Exception) { }
                Thread.Sleep(250);
            }
            Assert.Fail($"Server did not become healthy within {timeout.TotalSeconds}s.\nServer output:\n{SnapshotOutput()}");
        }

        private static void RunOrThrow(string fileName, string arguments, string workingDirectory, int timeoutSeconds)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using var process = Process.Start(psi);
            Assert.That(process, Is.Not.Null, $"Failed to start: {fileName} {arguments}");

            // Drain both redirected streams concurrently. Sequential ReadToEnd
            // can deadlock when the other pipe fills, and a timeout applied
            // after ReadToEnd does not actually bound the process lifetime.
            Task<string> stdoutTask = process!.StandardOutput.ReadToEndAsync();
            Task<string> stderrTask = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(timeoutSeconds * 1000))
            {
                try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                process.WaitForExit();
                Task.WaitAll(stdoutTask, stderrTask);
                Assert.Fail($"Timed out after {timeoutSeconds}s: {fileName} {arguments}\n{stdoutTask.Result}\n{stderrTask.Result}");
            }

            Task.WaitAll(stdoutTask, stderrTask);
            Assert.That(process.ExitCode, Is.EqualTo(0),
                $"{fileName} {arguments} failed:\n{stdoutTask.Result}\n{stderrTask.Result}");
        }

        private static string GetTestConfiguration()
        {
            var attr = typeof(ServerTestHost).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>();
            return attr?.Configuration ?? "Debug";
        }

        private static string FindRepoRoot(string startDir)
        {
            DirectoryInfo? dir = new DirectoryInfo(startDir);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "ArenaStrike.sln"))) return dir.FullName;
                dir = dir.Parent;
            }
            Assert.Fail($"Could not locate ArenaStrike.sln above {startDir}.");
            return "";
        }
    }
}
