using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;


namespace MCPServer.Tests.Helpers {
	public class MCPRunner {

		public MCPRunner() {
			if (instance != null)
				throw new Exception("Should not already exist");
#if MULTI_TEST_MODE
			instance = this;
#endif
		}
		[After(HookType.TestSession)]
		public static async Task Cleanup() {
			if (instance != null) {
				await instance.client.DisposeAsync();
			}
			instance = null;
			if (WebServer != null && !WebServer.HasExited) {
				WebServer.Kill();
				WebServer.Dispose();
				WebServer = null;
			}

		}
		private static MCPRunner instance;

		static Process WebServer;
		private static Lazy<Task> StartWebServer = new(__StartWebServer);
		private static async Task __StartWebServer() {

			var uri = new Uri(_targetAppConfig.WebPath);
			var isListening = false;
			try {
				using var tcp = new System.Net.Sockets.TcpClient();
				var connectTask = tcp.ConnectAsync(_targetAppConfig.WebIP, _targetAppConfig.WebPort);
				if (await Task.WhenAny(connectTask, Task.Delay(500)) == connectTask && tcp.Connected)
					isListening = true;
			} catch { }

			if (!isListening) {
				var psi = new ProcessStartInfo {
					FileName = _targetAppConfig.AppPath,
					Arguments = "--http",
					UseShellExecute = false,
					RedirectStandardOutput = true,
					RedirectStandardError = true,
					CreateNoWindow = true,
				};
				WebServer = Process.Start(psi);
				await Task.Delay(3000);
			}
		}



		public async Task Init(TunitConfiguration targetAppConfig) {
			_targetAppConfig = targetAppConfig;
			var factory = LoggerFactory.Create(builder => builder.SetMinimumLevel(LogLevel.Trace));
			IClientTransport transport;

			if (targetAppConfig.TestMode == TunitConfiguration.TEST_OPERATION_MODE.WebServer) {
				if (targetAppConfig.AutoStartWebServer) {
					await StartWebServer.Value;

				}
				transport = new HttpClientTransport(new() {
					Endpoint = new Uri(targetAppConfig.WebPath)
				});

			} else {
				var stdioOpts = new StdioClientTransportOptions {
					Name = "OurMCPServer",
					Command = targetAppConfig.AppPath,
					//Command = AllPlatformTestBase.TestAppExecPath,
					//Arguments = ["--cwd", Tests.LocalTestBase.TargetAppConfig.SolutionRoot]
					//
					StandardErrorLines = (msg) => Console.Error.WriteLine(msg)
				};
				stdioOpts.EnvironmentVariables = new Dictionary<string, string>() { { "EXIT_AFTER_SECS", (60 * 3).ToString() } };
				transport = new StdioClientTransport(stdioOpts, factory);
			}


			this.client = await McpClient.CreateAsync(transport);


		}
		private McpClient client;
		static private TunitConfiguration _targetAppConfig;

		public RET_TYPE WithClient<RET_TYPE>(Func<McpClient, RET_TYPE> Action) => Action(client);

	}
}

