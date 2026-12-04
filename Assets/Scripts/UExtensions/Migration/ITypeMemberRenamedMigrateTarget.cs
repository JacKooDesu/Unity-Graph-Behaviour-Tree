using System;
using System.Reflection;

namespace UExtensions.Migration
{
    internal interface ITypeMemberRenamedMigrateTarget<T>
    {
        Type Type { get; }
        string MemberName { get; set; }
        bool MemberInfoValid(MemberInfo memberInfo);
    }
}