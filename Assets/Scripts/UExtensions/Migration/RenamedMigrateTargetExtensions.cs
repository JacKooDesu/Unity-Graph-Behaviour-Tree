using UnityEngine;

namespace UExtensions.Migration
{
    internal static class RenamedMigrateTargetExtensions
    {
#if UNITY_EDITOR
        public static bool TryUpdateMigration<T>(this ITypeMemberRenamedMigrateTarget<T> target)
        {
            var mapping = UExtensions.Migration.NameMigrationHandler.GetRenameMapping(target.Type);

            if (mapping is null)
                return false;

            if (mapping.TryGetMappedMember(target.MemberName, out var memberInfo) &&
                target.MemberInfoValid(memberInfo))
            {
                Debug.Log($"Has migrated {target.Type} member from {target.MemberName} to {memberInfo.Name}");
                target.MemberName = memberInfo.Name;
                return true;
            }

            return false;
        }
#endif
    }
}