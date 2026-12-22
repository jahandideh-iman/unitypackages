using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// TODO: Move this to another package.
namespace Arman.DevelopmentConsole
{
    public static class ReflectionUtilities
    {
        // Scanning every type of every loaded assembly takes about 100 ms in the Editor, and the
        // answer only changes when an assembly is loaded.
        private static readonly Dictionary<(Type, bool), List<Type>> _foundTypes =
            new Dictionary<(Type, bool), List<Type>>();
        private static int _scannedAssemblyCount;

        public static List<Type> FindTypesOf(Type type, bool considerAbstracts)
        {
            int assemblyCount = AppDomain.CurrentDomain.GetAssemblies().Length;
            if (assemblyCount != _scannedAssemblyCount)
            {
                _foundTypes.Clear();
                _scannedAssemblyCount = assemblyCount;
            }

            if (_foundTypes.TryGetValue((type, considerAbstracts), out var foundTypes))
                return new List<Type>(foundTypes);

            //var allTypes = new List<Type>();
            //foreach(var assembly in CompilationPipeline.GetAssemblies())
            //{
            //    allTypes.AddRange(assembly..GetTypes())
            //}

            //var assembly = Assembly.GetExecutingAssembly();
            var allTypes = GetAllTypes(type);
            List<Type> targetTypes = new List<Type>();

            foreach (var t in allTypes)
            {
                if (type.IsAssignableFrom(t))
                {
                    if (considerAbstracts)
                        targetTypes.Add(t);
                    else if (!t.IsInterface && !t.IsAbstract)
                        targetTypes.Add(t);
                }
            }

            _foundTypes[(type, considerAbstracts)] = new List<Type>(targetTypes);
            return targetTypes;
        }

        public static System.Type[] GetAllTypes(System.Type aType)
        {
            var result = new List<System.Type>();
            var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
            foreach (var assembly in assemblies)
                result.AddRange(assembly.GetTypes());

            return result.ToArray();
        }

        // NOTE: Why not Type.GetType(typeName)?!!
        public static Type GetType(string typeName)
        {
            var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
            foreach (var assembly in assemblies)
                if (assembly.GetType(typeName) != null)
                    return assembly.GetType(typeName);

            return null;
        }
    }
}
