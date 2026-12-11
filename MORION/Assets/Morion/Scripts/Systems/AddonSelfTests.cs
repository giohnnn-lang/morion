using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Morion.Systems
{
    // Marks a self-test that lives next to the feature it checks. Signature:
    //   [AddonSelfTest] static IEnumerator Name(List<string> results)
    // PrototypeAutoTest runs every marked test (sorted by name) after its own list, so feature commits can
    // add tests in their own files without touching PrototypeAutoTest.cs (cherry-pick friendly).
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class AddonSelfTestAttribute : UnityEngine.Scripting.PreserveAttribute { }

    public static class AddonSelfTests
    {
        public static IEnumerator RunAll(List<string> results)
        {
            var tests = new List<MethodInfo>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
                foreach (var t in types)
                    foreach (var m in t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                        if (m.GetCustomAttribute<AddonSelfTestAttribute>() != null) tests.Add(m);
            }
            tests.Sort((a, b) => string.CompareOrdinal(a.DeclaringType.Name + "." + a.Name, b.DeclaringType.Name + "." + b.Name));
            Debug.Log($"[MORION-SELFTEST] addon tests found={tests.Count}");
            foreach (var m in tests)
            {
                IEnumerator run = null;
                try { run = m.Invoke(null, new object[] { results }) as IEnumerator; }
                catch (Exception e) { results.Add($"{m.Name} threw {e.GetBaseException().Message} FAIL"); }
                if (run == null) continue;
                while (true)
                {
                    object current;
                    try
                    {
                        if (!run.MoveNext()) break;
                        current = run.Current;
                    }
                    catch (Exception e) { results.Add($"{m.Name} threw {e.GetBaseException().Message} FAIL"); break; }
                    yield return current;
                }
            }
        }
    }
}
