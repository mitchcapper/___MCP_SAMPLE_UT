using ModelContextProtocol.Server;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading.Tasks;

namespace MCPServer.Tests.Helpers {
	public class MCPTestMetaInfo {
		public class Arg {
			public string Name;
			public Type Type;
			public object DefaultValue;
			public string Description;
		}
		public Type ReturnType;
		public List<Arg> Args = new();
		public McpServerToolAttribute Raw;
		public string ApiName => Raw.Name;
		public string Description { get; set; }
	}
	public class MCPTestMetadataExtractor {

		public MCPTestMetaInfo GetMCPInfo(MethodInfo method) {
			var ret = new MCPTestMetaInfo();
			ret.Raw = method.GetCustomAttribute<McpServerToolAttribute>();
			var DescInfo = method.GetCustomAttribute<DescriptionAttribute>();
			if (DescInfo != null)
				ret.Description = DescInfo.Description;
			
			foreach (var param in method.GetParameters()) {
				var add = new MCPTestMetaInfo.Arg();
				var descattr = param.GetCustomAttribute<DescriptionAttribute>();
				if (descattr != null)
					add.Description = descattr.Description;
				if (String.IsNullOrWhiteSpace( add.Description))//assume not coming from us
					continue;
				add.Name = param.Name;
				add.DefaultValue = param.DefaultValue;
				add.Type = param.ParameterType;
				ret.Args.Add(add);
			}
			ret.ReturnType =  method.ReturnType;
			if (ret.ReturnType.IsGenericType && ret.ReturnType.GetGenericTypeDefinition() == typeof(Task<>))
				ret.ReturnType = ret.ReturnType.GetGenericArguments()[0];
			return ret;
		}
		public MethodInfo GetMethodInfo(Expression<Action> expression) => GetMethodInfo((LambdaExpression)expression);

		public MethodInfo GetMethodInfo<T>(Expression<Action<T>> expression) => GetMethodInfo((LambdaExpression)expression);

		public MethodInfo GetMethodInfo<T, TResult>(Expression<Func<T, TResult>> expression) => GetMethodInfo((LambdaExpression)expression);


		public MethodInfo GetMethodInfo(LambdaExpression expression, LambdaExpression expression2 = null) {
			var outermostExpression = expression.Body as MethodCallExpression;

			if (outermostExpression is null) {
				if (expression.Body is UnaryExpression ue && ue.Operand is MethodCallExpression me && me.Object is System.Linq.Expressions.ConstantExpression ce && ce.Value is MethodInfo mi)
					return mi;
				throw new ArgumentException("Invalid Expression. Expression should consist of a Method call only.");
			}

			var method = outermostExpression.Method;
			if (method is null)
				throw new Exception($"Cannot find method for expression {expression}");

			return method;
		}
	}
}

