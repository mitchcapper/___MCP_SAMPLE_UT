using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Server;
using System;
using System.ComponentModel;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
public class TunitConfiguration {
	public string AppPath = typeof(FailureReporterTool).Assembly.Location.Replace(".dll", ".exe");
	public string WebIP = "127.0.0.1";
	public int WebPort = 12345;
	public string WebRoot = "api";
	public string WebPath => $"http://{WebIP}:{WebPort}/{WebRoot}";
	public enum TEST_OPERATION_MODE { Direct, Stdio, WebServer }
	public TEST_OPERATION_MODE TestMode = TEST_OPERATION_MODE.WebServer;
	public bool AutoStartWebServer = true;//launch the web server rather than expecting it to be running in webserver mode.
}

internal class Program {

	private static async Task Main(string[] args) {
		var useHttp = args.Contains("--http");
		var webBuilder = useHttp ? WebApplication.CreateBuilder(args) : null;
		IHostApplicationBuilder builder = webBuilder == null ? Host.CreateApplicationBuilder(args) : webBuilder;
		IHost app = null;
		var config = new TunitConfiguration();


		builder.Services.AddSingleton(config);
		var server = builder.Services.AddMcpServer().WithToolsFromAssembly();
		if (useHttp) {
			server.WithHttpTransport();

			webBuilder.WebHost.ConfigureKestrel(options => {
				options.Listen(IPAddress.Parse(config.WebIP), config.WebPort);
			});
			var webApp = webBuilder.Build();
			webApp.MapMcp(config.WebRoot);
			app = webApp;
		} else
			server.WithStdioServerTransport();
		

		app ??= (builder as HostApplicationBuilder).Build();

		await app.RunAsync();


	}
}

public enum AppFramework { Console, WPF, WinUI }
public class ItemResult {
	public string ReportPath { get; set; }
	public string[] TestsUpdated { get; set; }

}


[McpServerToolType]
public static class FailureReporterTool {

	[McpServerTool(UseStructuredContent = true, Name = "update_failure_reports", Title = "Update Failure Reports")]
	[Description("Updates the failure reports based on the latest test run.")]
	public static async Task<ItemResult> UpdateFailureReports(
		TunitConfiguration config,
		[Description("The framework to report on.")] AppFramework framework,
		[Description("Specific tests to update.")] string[] test_name = null,
		[Description("Update all failing tests.")] bool all_failing = false,
		[Description("Specific TRX file to process.")] string? trx_path = null) {

		trx_path ??= "path/to/default.trx";
		return new ItemResult() { ReportPath = trx_path, TestsUpdated = test_name ?? ["TestOther"] };
	}

}