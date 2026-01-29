using System;
using System.Linq;
using System.Threading.Tasks;
using MODE = TunitConfiguration.TEST_OPERATION_MODE;
namespace MCPServer.Test.Tests {

	public class MatrixArrayAttribute(object[] arr1, object[] arr2 = null, object[] arr3 = null, object[] arr4 = null, object[] arr5 = null, object[] arr6 = null, object[] arr7 = null, object[] arr8 = null) : MatrixAttribute {

		protected MatrixArrayAttribute() : this(null) { }
		private object[][] AllArrays => [arr1, arr2, arr3, arr4, arr5, arr6, arr7, arr8];

		public override object?[] GetObjects(DataGeneratorMetadata dataGeneratorMetadata) {
			var lastNotNullItem = AllArrays.LastIndexOfAnyExcept((object[])null);
			return lastNotNullItem == -1 ? new object[1] : AllArrays.Take(lastNotNullItem + 1).ToArray();
		}
	}


	internal class FailureReporterTesting : BaseTesting {
		[MatrixDataSource]
		[Test]
		public async Task FailureReportsReturnsTestsUpdated(
			[Matrix(MODE.Direct, MODE.WebServer, MODE.Stdio)] MODE mode, [Matrix("/src/tunit/try.trx")] String path, [MatrixArray(null,["Test1", "Test5"])] string[] tests) {
			TargetAppConfig.TestMode = mode;
			var result = await RunServerItem(() => FailureReporterTool.UpdateFailureReports(TargetAppConfig, AppFramework.WPF, tests, false, path));
			if (tests != null)
				await Assert.That(result.TestsUpdated).IsEquivalentTo(tests);

			await Assert.That(result.TestsUpdated?.Length).IsEqualTo(tests?.Length ?? 1);
		}
	}
}
