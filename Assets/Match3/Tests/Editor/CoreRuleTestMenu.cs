using UnityEditor;
using UnityEngine;

namespace Match3Workshop.Tests
{
    public static class CoreRuleTestMenu
    {
        [MenuItem("Tools/Match3 Workshop/Run Core Rule Checks")]
        public static void Run()
        {
            string[] results = CoreRuleTests.RunAll();
            foreach (string result in results) Debug.Log(result);
            Debug.Log("Match3 core checks passed: " + results.Length);
        }
    }
}
