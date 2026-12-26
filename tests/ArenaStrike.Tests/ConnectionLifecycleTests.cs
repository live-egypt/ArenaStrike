using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Connection-lifecycle tests against the real ArenaStrike.Server process
    /// (real Kestrel endpoint, real wire protocol, no fakes — matching the
    /// testing philosophy documented in the test csproj).
    /// Covers issue #37: the 5-second hello window must apply only to
    /// connections that have not completed hello, never to joined clients.
    /// </summary>
    [NonParallelizable]
    public sealed class ConnectionLifecycleTests
    {
        private static readonly Uri HealthUri = new Uri("http://127.0.0.1:8080/health");
        private static readonly Uri WsUri = new Uri("ws://127.0.0.1:8080/ws");

        private static Process? _server;

        [OneTimeSetUp]
        public void StartServer()
        {
            Assert.That(_server, Is.Null, "Server already started.");

            string repoRoot = FindRepoRoot(TestContext.CurrentContext.TestDirectory);
            string serverDir = Path.Combine(repoRoot, "src", "ArenaStrike.Server");
            string serverProject = Path.Combine(serverDir, "ArenaStrike.Server.csproj");
            Assert.That(File.Exists(serverProject), Is.True, $"Server project not found at {serverProject}");

            string configuration = TestContext.CurrentContext.TestDirectory.Replace('\\', '/').Contains("/Release/") ? "Release" : "Debug";
            RunOrThrow("dotnet", $"build \"{serverProject}\" -c {configuration} --nologo -v quiet", serverDir, 300);
            string serverDll = Path.Combine(serverDir, "bin", configuration, "net10.0", "ArenaStrike.Server.dll");
            Assert.That(File.Exists(serverDll), Is.True, $"Server dll not found at {serverDll}");

            string dotnet = Path.GetFileName(Environment.ProcessPath) == "dotnet"
                ? Environment.ProcessPath!
                : "dotnet";
            var psi = new ProcessStartInfo
            {
                FileName = dotnet,
                Arguments = $"exec \"{serverDll}\"",
                WorkingDirectory = serverDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            psi.Environment["ARENASTRIKE_MIN_PLAYERS"] = "0";
            _server = Process.Start(psi);
            Assert.That(_server, Is.Not.Null, "Failed to start the server process.");
            _server!.BeginOutputReadLine();
            _server.BeginErrorReadLine();

            WaitForHealthReady(TimeSpan.FromSeconds(60));
        }

        [OneTimeTearDown]
        public void StopServer()
        {
            if (_server == null) return;
            try
            {
                if (!_server.HasExited) _server.Kill(entireProcessTree: true);
                _server.WaitForExit(5000);
            }
            catch (Exception) { }
            _server.Dispose();
            _server = null;
        }

        [Test]
        public async Task SilentSpectator_AfterHello_RemainsConnectedPastHelloWindow()
        {
            using var ws = await ConnectAsync();
            await SendTextAsync(ws, "{\"v\":1,\"type\":\"hello\",\"name\":\"SilentSpectator\"}");
            string welcome = await ReceiveTextAsync(ws, TimeSpan.FromSeconds(10));
            Assert.That(welcome, Does.Contain("\"type\":\"welcome\""), $"Expected welcome, got: {welcome}");

            var watch = Stopwatch.StartNew();
            int snapshotsSeen = 0;
            int snapshotsAfterHelloWindow = 0;
            while (watch.Elapsed < TimeSpan.FromSeconds(7))
            {
                (bool closed, string text) = await TryReceiveTextAsync(ws, TimeSpan.FromSeconds(2));
                Assert.That(closed, Is.False, "Server closed a joined, silent spectator (issue #37 regression).");
                if (text.Contains("\"type\":\"snap\""))
                {
                    snapshotsSeen++;
                    if (watch.Elapsed > TimeSpan.FromSeconds(5.5)) snapshotsAfterHelloWindow++;
                }
            }
            watch.Stop();

            Assert.That(snapshotsSeen, Is.GreaterThan(0), "Joined spectator must receive live snapshots.");
            Assert.That(snapshotsAfterHelloWindow, Is.GreaterThan(0),
                "Spectator must still receive snapshots after the 5s hello window elapsed.");
            Assert.That(ws.State, Is.EqualTo(WebSocketState.Open), "Connection must remain open past the hello window.");
        }

        [Test]
        public async Task SilentPreHello_Client_IsDisconnectedAtHelloWindow()
        {
            // Cancelling a pending ClientWebSocket.ReceiveAsync aborts the
            // socket, so the close must be awaited with one long receive: the
            // server actively terminates this connection at the hello window.
            using var ws = await ConnectAsync();
            var watch = Stopwatch.StartNew();
            bool disconnected = false;
            try
            {
                var buffer = new byte[8192];
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                WebSocketReceiveResult result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
                disconnected = result.MessageType == WebSocketMessageType.Close || ws.State != WebSocketState.Open;
            }
            catch (Exception)
            {
                disconnected = true;
            }
            watch.Stop();

            Assert.That(disconnected, Is.True, "A connection that never sends hello must be dropped.");
            Assert.That(watch.Elapsed, Is.InRange(TimeSpan.FromSeconds(3.5), TimeSpan.FromSeconds(8.5)),
                $"Silent pre-hello client was dropped after {watch.Elapsed.TotalSeconds:F1}s (expected ~5s).");
        }

        private static async Task<ClientWebSocket> ConnectAsync()
        {
            var ws = new ClientWebSocket();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await ws.ConnectAsync(WsUri, cts.Token);
            Assert.That(ws.State, Is.EqualTo(WebSocketState.Open));
            return ws;
        }

        private static Task SendTextAsync(WebSocket ws, string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            return ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }

        private static async Task<string> ReceiveTextAsync(WebSocket ws, TimeSpan timeout)
        {
            (bool closed, string text) = await TryReceiveTextAsync(ws, timeout);
            Assert.That(closed, Is.False, "Server closed the WebSocket before the expected message.");
            return text;
        }

        private static async Task<(bool Closed, string Text)> TryReceiveTextAsync(WebSocket ws, TimeSpan timeout)
        {
            var buffer = new byte[8192];
            var fragments = new List<byte>();
            using var cts = new CancellationTokenSource(timeout);
            while (true)
            {
                WebSocketReceiveResult result;
                try
                {
                    result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
                }
                catch (OperationCanceledException) when (cts.IsCancellationRequested)
                {
                    // Receive timeout elapsed while the socket is still open: no message.
                    return (false, string.Empty);
                }
                catch (Exception)
                {
                    return (true, string.Empty);
                }
                if (result.MessageType == WebSocketMessageType.Close) return (true, string.Empty);

                fragments.AddRange(new ArraySegment<byte>(buffer, 0, result.Count));
                if (result.EndOfMessage) return (false, Encoding.UTF8.GetString(fragments.ToArray()));
                if (fragments.Count > 1024 * 1024) Assert.Fail("WebSocket test message exceeded the 1 MiB safety limit.");
            }
        }

        private static void RunOrThrow(string fileName, string args, string workingDir, int timeoutSeconds)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                WorkingDirectory = workingDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using var p = Process.Start(psi);
            Assert.That(p, Is.Not.Null, $"Failed to start: {fileName} {args}");

            // Drain both pipes concurrently before waiting. Sequential ReadToEnd
            // can deadlock when the other pipe fills, and a timeout applied after
            // those reads does not actually bound the child process lifetime.
            Task<string> stdoutTask = p!.StandardOutput.ReadToEndAsync();
            Task<string> stderrTask = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(timeoutSeconds * 1000))
            {
                try { p.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { }
                p.WaitForExit();
                Task.WaitAll(stdoutTask, stderrTask);
                Assert.Fail($"Timed out after {timeoutSeconds}s: {fileName} {args}\n{stdoutTask.Result}\n{stderrTask.Result}");
            }

            Task.WaitAll(stdoutTask, stderrTask);
            Assert.That(p.ExitCode, Is.Zero,
                $"Command failed ({p.ExitCode}): {fileName} {args}\n{stdoutTask.Result}\n{stderrTask.Result}");
        }

        private static void WaitForHealthReady(TimeSpan timeout)
        {
            using var client = new HttpClient();
            var deadline = DateTimeOffset.UtcNow + timeout;
            while (DateTimeOffset.UtcNow < deadline)
            {
                try
                {
                    using var response = client.GetAsync(HealthUri).GetAwaiter().GetResult();
                    if (response.IsSuccessStatusCode) return;
                }
                catch (Exception) { }
                Thread.Sleep(250);
            }
            Assert.Fail($"Server health endpoint did not become ready within {timeout.TotalSeconds}s.");
        }

        private static string FindRepoRoot(string startDirectory)
        {
            DirectoryInfo? dir = new DirectoryInfo(startDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "ArenaStrike.sln"))) return dir.FullName;
                dir = dir.Parent;
            }
            Assert.Fail($"Could not locate ArenaStrike.sln above {startDirectory}.");
            return string.Empty;
        }
    }
}
