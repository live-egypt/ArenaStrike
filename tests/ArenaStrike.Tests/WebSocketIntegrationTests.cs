using System.Diagnostics;
using System.Net.Http;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Live wire-protocol integration test: starts the real ArenaStrike.Server
    /// process, connects one real WebSocket client to /ws, performs the
    /// hello -> welcome -> input -> snapshot flow, and asserts core snapshot
    /// fields (tick, player identity, health, alive, movement).
    /// The server runs as a child process so the test exercises the real
    /// socket layer, matching the philosophy documented in the test csproj.
    /// </summary>
    [TestFixture]
    public class WebSocketIntegrationTests
    {
        private const int Port = 8080;
        private static readonly Uri HealthUri = new Uri($"http://127.0.0.1:{Port}/health");
        private static readonly Uri WsUri = new Uri($"ws://127.0.0.1:{Port}/ws");

        private Process? _serverProcess;
        private readonly StringBuilder _serverOutput = new StringBuilder();
        private string? _serverDir;

        [OneTimeSetUp]
        public async Task StartServer()
        {
            _serverDir = FindRepoRoot(TestContext.CurrentContext.TestDirectory);
            _serverDir = Path.Combine(_serverDir, "src", "ArenaStrike.Server");
            string serverProject = Path.Combine(_serverDir, "ArenaStrike.Server.csproj");
            Assert.That(File.Exists(serverProject), Is.True, $"Server project not found at {serverProject}");

            string configuration = GetTestConfiguration();
            RunOrThrow("dotnet", $"build \"{serverProject}\" -c {configuration} --nologo -v quiet", 180);
            string serverDll = Path.Combine(_serverDir, "bin", configuration, "net10.0", "ArenaStrike.Server.dll");
            Assert.That(File.Exists(serverDll), Is.True, $"Server dll not found at {serverDll}");

            string host = Environment.ProcessPath ?? "dotnet";
            var psi = new ProcessStartInfo
            {
                FileName = host,
                Arguments = $"exec \"{serverDll}\"",
                WorkingDirectory = _serverDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            psi.Environment["ARENASTRIKE_MIN_PLAYERS"] = "0";
            _serverProcess = Process.Start(psi);
            Assert.That(_serverProcess, Is.Not.Null, "Failed to start the server process.");
            _serverProcess!.OutputDataReceived += (_, e) => AppendServerOutput(e.Data);
            _serverProcess.ErrorDataReceived += (_, e) => AppendServerOutput(e.Data);
            _serverProcess.BeginOutputReadLine();
            _serverProcess.BeginErrorReadLine();

            await WaitForHealthReady(TimeSpan.FromSeconds(30));
        }

        private void AppendServerOutput(string? line)
        {
            if (line == null) return;
            lock (_serverOutput)
            {
                _serverOutput.AppendLine(line);
            }
        }

        [OneTimeTearDown]
        public void StopServer()
        {
            if (_serverProcess == null) return;
            try
            {
                if (!_serverProcess.HasExited) _serverProcess.Kill(entireProcessTree: true);
                _serverProcess.WaitForExit(5000);
            }
            catch (Exception) { }
            _serverProcess.Dispose();
            _serverProcess = null;
        }

        [Test]
        public async Task Hello_Input_Snapshot_Flow()
        {
            using var ws = new ClientWebSocket();
            using var connectCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await ws.ConnectAsync(WsUri, connectCts.Token);
            Assert.That(ws.State, Is.EqualTo(WebSocketState.Open));

            await SendTextAsync(ws, Wire.EncodeHello("IntegrationBot"));
            string welcomeJson = await ReceiveUntilTypeAsync(ws, "welcome", TimeSpan.FromSeconds(10));
            Assert.That(Wire.TryDecodeWelcome(welcomeJson, out int playerId, out uint welcomeTick), Is.True,
                $"Welcome did not decode: {welcomeJson}");
            Assert.That(playerId, Is.GreaterThan(0));

            uint lastTick = welcomeTick;
            uint inputTick = 0;
            int initialX = 0, initialY = 0;
            int finalX = 0, finalY = 0;
            bool haveInitial = false;
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            uint moveTargetTick = uint.MaxValue;

            while (DateTime.UtcNow < deadline)
            {
                string json = await ReceiveTextAsync(ws, deadline - DateTime.UtcNow);
                if (!Wire.TryGetMessageType(json, out string type) || type != "snap") continue;
                var state = new GameState();
                Assert.That(Wire.TryDecodeSnapshot(json, state), Is.True, $"Snapshot did not decode: {json}");

                Assert.That(state.Tick, Is.GreaterThan(lastTick), "Snapshot tick must strictly increase.");
                lastTick = state.Tick;

                int idx = state.FindPlayer(playerId);
                Assert.That(idx, Is.GreaterThanOrEqualTo(0), $"Own player {playerId} missing from snapshot.");

                PlayerState me = state.Players[idx];
                if (!haveInitial)
                {
                    Assert.That(me.Health, Is.EqualTo(GameConfig.PlayerMaxHealth), "New player must spawn at full health.");
                    Assert.That(me.Alive, Is.True, "New player must spawn alive.");
                    initialX = me.X;
                    initialY = me.Y;
                    haveInitial = true;
                    inputTick = state.Tick + 1;
                    moveTargetTick = state.Tick + GameConfig.TickRate;
                }
                finalX = me.X;
                finalY = me.Y;

                if (state.Tick < moveTargetTick)
                {
                    int moveX = initialX <= GameConfig.ArenaWidthCm / 2 ? 1 : -1;
                    int moveY = initialY <= GameConfig.ArenaHeightCm / 2 ? 1 : -1;
                    var input = new InputCommand(inputTick, moveX, moveY, false, 0, 0, false, false, 0);
                    inputTick++;
                    await SendTextAsync(ws, Wire.EncodeInput(input));
                }
                else
                {
                    break;
                }
            }

            Assert.That(haveInitial, Is.True, "No snapshot received after welcome.");
            Assert.That(lastTick, Is.GreaterThanOrEqualTo(moveTargetTick), "Did not receive snapshots for a full second of movement.");

            double displacement = Math.Sqrt(
                Math.Pow(finalX - initialX, 2) + Math.Pow(finalY - initialY, 2));
            Assert.That(displacement, Is.GreaterThanOrEqualTo(100.0),
                $"Player did not move in response to input: ({initialX},{initialY}) -> ({finalX},{finalY}).");

            await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
        }

        private async Task WaitForHealthReady(TimeSpan timeout)
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                if (_serverProcess!.HasExited) break;
                try
                {
                    using var response = await client.GetAsync(HealthUri);
                    if (response.StatusCode == System.Net.HttpStatusCode.OK) return;
                }
                catch (Exception) { }
                await Task.Delay(250);
            }
            string output;
            lock (_serverOutput) { output = _serverOutput.ToString(); }
            Assert.Fail($"Server did not become healthy within {timeout.TotalSeconds}s.\nServer output:\n{output}");
        }

        private static async Task SendTextAsync(WebSocket ws, string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }

        private static async Task<string> ReceiveTextAsync(WebSocket ws, TimeSpan remaining)
        {
            Assert.That(remaining, Is.GreaterThan(TimeSpan.Zero), "Timed out waiting for a WebSocket message.");
            using var cts = new CancellationTokenSource(remaining);
            var buffer = new byte[8192];
            var sb = new StringBuilder();
            while (true)
            {
                WebSocketReceiveResult result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    Assert.Fail("Server closed the WebSocket connection before the test completed.");
                }
                sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                if (result.EndOfMessage) return sb.ToString();
            }
        }

        private static async Task<string> ReceiveUntilTypeAsync(WebSocket ws, string expectedType, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                string json = await ReceiveTextAsync(ws, deadline - DateTime.UtcNow);
                if (Wire.TryGetMessageType(json, out string type) && type == expectedType) return json;
            }
            Assert.Fail($"Did not receive a '{expectedType}' message within {timeout.TotalSeconds}s.");
            return "";
        }

        private void RunOrThrow(string fileName, string arguments, int timeoutSeconds)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = _serverDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using var process = Process.Start(psi);
            Assert.That(process, Is.Not.Null, $"Failed to start: {fileName} {arguments}");
            string stdout = process!.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            Assert.That(process.WaitForExit(timeoutSeconds * 1000), Is.True, $"Timed out: {fileName} {arguments}");
            Assert.That(process.ExitCode, Is.EqualTo(0), $"{fileName} {arguments} failed:\n{stdout}\n{stderr}");
        }

        private static string GetTestConfiguration()
        {
            var attr = Assembly.GetExecutingAssembly()
                .GetCustomAttribute<AssemblyConfigurationAttribute>();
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
