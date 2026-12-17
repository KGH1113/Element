#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEngine;

// Load the player's assemblies only in the disposable editor process, never as project plugins.
public static class BackslashTestRunner
{
  public static void Run()
  {
    string managed = Environment.GetEnvironmentVariable("ADOFAI_MANAGED");
    string tests = Environment.GetEnvironmentVariable("BACKSLASH_TESTS");
    Assembly Resolve(object sender, ResolveEventArgs args)
    {
      string name = new AssemblyName(args.Name).Name;
      string path = name switch
      {
        "0Harmony" => Environment.GetEnvironmentVariable("HARMONY_DLL"),
        "UnityModManager" => Environment.GetEnvironmentVariable("UNITY_MOD_MANAGER_DLL"),
        "MacBackslashFix" => Path.Combine(tests, name + ".dll"),
        _ => Path.Combine(managed, name + ".dll"),
      };
      return File.Exists(path) ? Assembly.LoadFrom(path) : null;
    }

    string failure = null;
    void OnLog(string message, string stackTrace, LogType type)
    {
      if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        failure ??= message;
    }

    AppDomain.CurrentDomain.AssemblyResolve += Resolve;
    Application.logMessageReceived += OnLog;
    try
    {
      var assembly = Assembly.LoadFrom(Path.Combine(tests, "MacBackslashFix.Tests.dll"));
      assembly.EntryPoint.Invoke(null, null);
      if (failure != null)
        throw new InvalidOperationException(failure);
      Debug.Log("BACKSLASH_TESTS_OK");
    }
    finally
    {
      Application.logMessageReceived -= OnLog;
      AppDomain.CurrentDomain.AssemblyResolve -= Resolve;
    }
  }
}
#endif
