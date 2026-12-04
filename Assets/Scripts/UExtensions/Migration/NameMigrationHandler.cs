#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace UExtensions.Migration
{
    public class NameMigrationHandler
    {
        const string DEPENDENCY_KEY_PREFIX = "U_SERIALIZATION_EXTEND_KEY_";

        static readonly Dictionary<Type, TypeRenameMapping> _TypeRenameMappingDict = new();

        public static TypeRenameMapping GetRenameMapping(Type type)
        {
            if (_TypeRenameMappingDict.TryGetValue(type, out var mapping))
                return mapping;

            return null;
        }

        public class TypeRenameMapping
        {
            readonly Dictionary<string, HasRenamedAttribute> _mapping;

            public TypeRenameMapping(IEnumerable<MemberInfo> memberInfos)
            {
                _mapping = new();

                foreach (var member in memberInfos)
                {
                    foreach (var attr in member.GetCustomAttributes<HasRenamedAttribute>())
                    {
                        _mapping.Add(
                            attr.From,
                            attr.To == member.Name ?
                                new FinalRenamedAttribute(member, attr) :
                                attr);
                    }
                }
            }

            public bool TryGetMappedMember(string name, out MemberInfo hasRenamedAs)
            {
                hasRenamedAs = null;

                while (_mapping.TryGetValue(name, out var attr))
                {
                    if (attr is FinalRenamedAttribute fattr)
                    {
                        hasRenamedAs = fattr.MemberInfo;
                        return true;
                    }
                    else
                    {
                        name = attr.To;
                    }
                }
                return false;
            }

            private class FinalRenamedAttribute : HasRenamedAttribute
            {
                public MemberInfo MemberInfo;
                public FinalRenamedAttribute(
                    MemberInfo info,
                    HasRenamedAttribute attr) : base(attr.From, attr.To)
                {
                    MemberInfo = info;
                }
            }
        }

        // FIXME: 是否需要每次重新編譯自動觸發?
        // [DidReloadScripts]
        [UnityEditor.MenuItem("UExtension/Check Type Dependencies")]
        static void Check()
        {
            EditorApplication.delayCall += CreateMappingAndUpdateDependencies;
        }

        static void CreateMappingAndUpdateDependencies()
        {
            // Create Mapping
            // FIXME: Full domain assembly reflection may take times
            var memberCollections = AppDomain.CurrentDomain
                .GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .Where(t => !t.IsAbstract && !t.IsInterface && !t.IsGenericType)
                .Select(t => t.GetMembers()
                    .Where(m => Attribute.IsDefined(m, typeof(HasRenamedAttribute))));

            _TypeRenameMappingDict.Clear();
            foreach (var memberCollection in memberCollections)
            {
                var type = memberCollection.FirstOrDefault()?.DeclaringType;

                if (type is null)
                    continue;

                if (!_TypeRenameMappingDict.TryGetValue(type, out var mapping))
                    mapping = _TypeRenameMappingDict[type] = new(memberCollection);
            }

            foreach (var type in _TypeRenameMappingDict.Keys)
            {
                var hash = ComputeTypeHash(type);
                var key = GetDependencyKey(type);

                AssetDatabase.RegisterCustomDependency(key, hash);
            }

            AssetDatabase.Refresh();
        }

        static Hash128 ComputeTypeHash(Type type)
        {
            Hash128 hash = new();

            // FIXME: 檢查 Type 是否更名，尚未定義如何實作
            // type.GetCustomAttribute<HasRenamedAttribute>();

            List<string> entries = new();

            var members = type.GetMembers((BindingFlags)int.MaxValue);
            foreach (var member in members)
            {
                var attrs = member.GetCustomAttributes<HasRenamedAttribute>();
                foreach (var attr in attrs)
                    entries.Add(GetEntryString(member, attr));
            }

            entries.Sort(StringComparer.Ordinal);

            foreach (var entry in entries)
                hash.Append(entry);

            return hash;
        }

        static string GetEntryString(MemberInfo info, HasRenamedAttribute attr)
        {
            var prefix = info.MemberType switch
            {
                MemberTypes.Field => "F",
                MemberTypes.Property => "P",
                MemberTypes.Method => "M",
                _ => throw new ArgumentException($"Unsupported member type `{info.MemberType}` on member: `{info}`")
            };

            return $"{prefix}|{info.DeclaringType.FullName}|{attr.From}>{attr.To}";
        }

        public static string GetDependencyKey(Type type)
        {
            return $"{DEPENDENCY_KEY_PREFIX}{type.FullName}";
        }
    }
}
#endif