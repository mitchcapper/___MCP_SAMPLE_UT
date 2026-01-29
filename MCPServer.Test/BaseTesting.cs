using MCPServer.Tests.Helpers;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading.Tasks;
using kvp = System.Collections.Generic.KeyValuePair<string, object>;


namespace MCPServer.Test {
	internal class BaseTesting {




		public Task<T> RunServerItem<T>(Expression<Func<Task<T>>> expression) {
			if (TargetAppConfig.TestMode == TunitConfiguration.TEST_OPERATION_MODE.Direct)
				return expression.Compile().Invoke();
			return RunServerItem<T>(expression, null);
		}
		public async Task<T> RunServerItem<T>(LambdaExpression expression, LambdaExpression expression2 = null) {
			var details = GetFunctionDetails(expression);
			var builtArgs = new kvp[details.arguments.Length - details.skip_arg_pos.Count];
			var skipOffset = 0;
			for (var x = 0; x < details.arguments.Length; x++) {
				if (details.skip_arg_pos.Contains(x)) {
					skipOffset++;
					continue;
				}
				builtArgs[x - skipOffset] = new kvp(details.argument_names[x], details.arguments[x]);
			}
			var res = await RunTool<T>(details.ServerMeta, null, builtArgs);
			var retObj = (res.json != null) ? res.json.ToObject<T>() : default;
			return retObj;
		}
		public class FunctionDetails {
			public MethodInfo method;
			public object instance;
			public string[] argument_names;
			public List<int> skip_arg_pos = new List<int>();
			public object[] arguments;
			public MCPTestMetaInfo ServerMeta;
		}
		public async Task<IEnumerable<McpClientTool>> GetTools() {
			var runner = await RunnerTask;
			var tools = await runner.WithClient(client => client.ListToolsAsync());
			return tools.ToArray();

		}
		public FunctionDetails GetFunctionDetails(LambdaExpression expression) {
			var outermostExpression = expression.Body as MethodCallExpression;
			if (outermostExpression == null)
				throw new ArgumentException("Expression is not a method call????");
			var ret = new FunctionDetails();
			ret.method = outermostExpression.Method;
			ret.instance = outermostExpression.Object;
			var opts = ret.method.GetParameters();
			var argList = new object[outermostExpression.Arguments.Count];
			ret.argument_names = new string[outermostExpression.Arguments.Count];
			ret.arguments = argList;
			for (var x = 0; x < outermostExpression.Arguments.Count; x++) {
				var arg = outermostExpression.Arguments[x];
				object itemVal = null;
				if (arg is ConstantExpression ce)
					itemVal = ce.Value;
				else if (arg is MethodCallExpression me)
					itemVal = Expression.Lambda(me).Compile().DynamicInvoke();
				else if (arg is MemberExpression member_exp)
					itemVal = Expression.Lambda(member_exp).Compile().DynamicInvoke();
				else if (arg is NewArrayExpression nae)
					itemVal = Expression.Lambda(nae).Compile().DynamicInvoke();
				else
					throw new NotImplementedException($"Can probably support stop test run and have user review");
				argList[x] = itemVal;
				ret.argument_names[x] = opts[x].Name;
				if (opts[x].GetCustomAttribute<System.ComponentModel.DescriptionAttribute>() == null)
					ret.skip_arg_pos.Add(x);
			}
			ret.ServerMeta = meta.GetMCPInfo(ret.method);
			return ret;
		}

		protected async Task<(RETURN_TYPE RetObj, JObject json)> RunTool<RETURN_TYPE>(MCPTestMetaInfo tool, AppFramework? framework, params kvp[] args) {


			var toolName = tool.ApiName;
			var dict = args.ToDictionary();
			var frameworkArg = tool.Args.FirstOrDefault(a => a.Type == typeof(AppFramework));
			if (framework != null && frameworkArg != null)
				dict[frameworkArg.Name] = framework.Value;
			var passedArgs = args.Select(a => a.Key).OrderBy(a => a.ToLower()).ToList();
			var expectedArgs = tool.Args.Where(a => a != frameworkArg).Select(a => a.Name).OrderBy(a => a.ToLower()).ToList();
			//if (!Enumerable.SequenceEqual(passedArgs, expectedArgs))
			//	Logger.Warn(LogCat.ExternalCmds, $"Warning for the tool call: {toolName} it expects args: {String.Join(", ", expectedArgs)} but we passed:  {String.Join(", ", passedArgs)}");

			var runner = await RunnerTask;
			var res = await runner.WithClient(client => client.CallToolAsync(toolName, dict));
			if (res.IsError == true) {
				var err = res.Content.Single();
				if (err is TextContentBlock errBlock && errBlock.Text.Equals($"An error occurred invoking '{toolName}'.", StringComparison.CurrentCultureIgnoreCase)) {
					var tools = await GetTools();
					var toolInfo = tools.Single(a => a.Name.Equals(toolName, StringComparison.CurrentCultureIgnoreCase));
					Assert.Fail($"Call to server to run tool failed with generic error, maybe check its usage: {toolInfo.Description} calling Schema: {toolInfo.JsonSchema.ToString()}");
				}
				Assert.Fail($"Error calling tool of: {toolName} due to: {err.ToString()}");
			}
			var obj = JsonConvert.DeserializeObject<JObject>(res.StructuredContent.ToJsonString());



			return (obj.ToObject<RETURN_TYPE>(), obj);
		}

		public MCPTestMetaInfo GetToolInfo(LambdaExpression expression, LambdaExpression expression2 = null) {
			var method = meta.GetMethodInfo(expression, expression2);
			return meta.GetMCPInfo(method);
		}
		internal MCPTestMetadataExtractor meta = new();


		protected Task<MCPRunner> RunnerTask => _runner.Value;
#if MULTI_TEST_MODE
		protected static Lazy<Task<MCPRunner>> _runner = new(InitRunner);

		protected static async Task<MCPRunner> InitRunner() {
			var ret = new MCPRunner();
			await ret.Init(TargetAppConfig);
			return ret;
		}
#else
		public BaseTesting(){
			_runner = new(InitRunner);
		}
		protected Lazy<Task<MCPRunner>> _runner;

		protected async Task<MCPRunner> InitRunner() {
			var ret = new MCPRunner();
			await ret.Init(TargetAppConfig);
			return ret;
		}
#endif

		public Task Cleanup() => MCPRunner.Cleanup();

#if MULTI_TEST_MODE
		public static TunitConfiguration TargetAppConfig = new();
#else
		public TunitConfiguration TargetAppConfig = new();
#endif
	}
}
