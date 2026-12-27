using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Avaris.Core;
using NUnit.Framework;

namespace Avaris.Tests
{
    /// <summary>
    /// On a phone (IL2CPP) the initial values of a class are set before anything of that class is first used, even
    /// before one of its objects is made. The editor and desktop .NET wait until a value is read. So when the initial values
    /// of two classes need each other, one of them finds the other still empty, and only on a phone. Once that kept every
    /// level from opening. This follows the compiled code to find such circles.
    /// </summary>
    public class StartupOrderTests
    {
        const BindingFlags Everything = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        static readonly Dictionary<short, OpCode> Codes = typeof(OpCodes).GetFields().Select(f => (OpCode)f.GetValue(null)).ToDictionary(c => c.Value);

        [Test]
        public void InitialValuesNeverNeedEachOther()
        {
            // Outside Unity the tests are compiled together with the rules.
            var circles = Circles(typeof(LevelRules).Assembly).Where(c => !c.Contains(nameof(Egg)) && !c.Contains(nameof(Hen))).ToList();
            Assert.That(circles, Is.Empty, string.Join("\n", circles));
        }

        /// <summary>For the check itself: these two do need each other.</summary>
        static class Egg { public static readonly string[] Laid = { Hen.Hatched }; public static string New() => "egg"; }
        static class Hen { public static readonly string Hatched = Egg.New(); }

        [Test]
        public void ACircleIsFound() => Assert.That(Circles(typeof(StartupOrderTests).Assembly).Any(c => c.Contains("Egg") && c.Contains("Hen")));

        public static List<string> Circles(Assembly assembly)
        {
            var types = assembly.GetTypes().Where(t => t.TypeInitializer != null).ToList();
            var needs = types.ToDictionary(t => t, t => Needs(t, assembly));
            var found = new List<string>();
            foreach (var type in types)
            {
                // Everything reachable from here, and whether the way leads back.
                var seen = new HashSet<Type>();
                var open = new Stack<Type>(needs[type]);
                while (open.Count > 0)
                {
                    var next = open.Pop();
                    if (!seen.Add(next)) continue;
                    foreach (var further in needs[next]) open.Push(further);
                }
                if (seen.Contains(type)) found.Add($"{type.Name} <-> {string.Join(", ", needs[type].Select(t => t.Name))}");
            }
            return found;
        }

        /// <summary>The classes whose initial values are set while those of the given one are.</summary>
        static HashSet<Type> Needs(Type type, Assembly assembly)
        {
            var needs = new HashSet<Type>();
            var seen = new HashSet<MethodBase>();
            var open = new Stack<MethodBase>();
            open.Push(type.TypeInitializer);
            while (open.Count > 0)
            {
                var method = open.Pop();
                if (!seen.Add(method)) continue;
                foreach (var member in Uses(method))
                {
                    var owner = member.DeclaringType;
                    if (owner == null || owner.Assembly != assembly) continue;
                    if (owner.IsGenericType) owner = owner.GetGenericTypeDefinition();
                    if (owner != type && owner.TypeInitializer != null && (!(member is FieldInfo field) || field.IsStatic)) needs.Add(owner);
                    if (member is MethodBase called) open.Push(called);
                }
            }
            return needs;
        }

        /// <summary>The methods called and the fields used. A method only handed on, as the levels do with CreatePuzzles, does not run yet.</summary>
        static IEnumerable<MemberInfo> Uses(MethodBase method)
        {
            var code = method.GetMethodBody()?.GetILAsByteArray();
            if (code == null) yield break;
            var ofType = method.DeclaringType.IsGenericType ? method.DeclaringType.GetGenericArguments() : null;
            var ofMethod = method.IsGenericMethod ? method.GetGenericArguments() : null;
            for (var at = 0; at < code.Length;)
            {
                short value = code[at++];
                if (value == 0xFE) value = (short)(0xFE00 | code[at++]);
                var operation = Codes[value];
                switch (operation.OperandType)
                {
                    case OperandType.InlineNone: break;
                    case OperandType.ShortInlineBrTarget:
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar: at += 1; break;
                    case OperandType.InlineVar: at += 2; break;
                    case OperandType.InlineI8:
                    case OperandType.InlineR: at += 8; break;
                    case OperandType.InlineSwitch: at += 4 + 4 * BitConverter.ToInt32(code, at); break;
                    case OperandType.InlineField:
                    case OperandType.InlineMethod:
                        var token = BitConverter.ToInt32(code, at);
                        at += 4;
                        if (operation != OpCodes.Ldftn && operation != OpCodes.Ldvirtftn) yield return method.Module.ResolveMember(token, ofType, ofMethod);
                        break;
                    default: at += 4; break;
                }
            }
        }
    }
}
