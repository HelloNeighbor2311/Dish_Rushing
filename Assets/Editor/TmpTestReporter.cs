using UnityEditor;
using UnityEngine;
using UnityEditor.TestTools.TestRunner.Api;

// Temporary: writes test results to a file so they survive Play Mode domain reloads.
[InitializeOnLoad]
public static class TmpTestReporter
{
    static TmpTestReporter()
    {
        ScriptableObject.CreateInstance<TestRunnerApi>().RegisterCallbacks(new Reporter());
    }

    private sealed class Reporter : ICallbacks
    {
        public void RunStarted(ITestAdaptor testsToRun) { }
        public void RunFinished(ITestResultAdaptor result)
        {
            TestRunnerApi.SaveResultToFile(result, "Temp/tmp_test_results.xml");
        }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor result) { }
    }
}
