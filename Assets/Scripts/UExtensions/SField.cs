using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace UExtensions
{
    using Migration;

    [Serializable]
    public class SField : ISerializationCallbackReceiver, ITypeMemberRenamedMigrateTarget<SField>
    {
        public const string STYPE_FIELD = nameof(_type);
        public const string MEMBER_NAME_FIELD = nameof(_fieldName);
        public static SField DefaultField => SType.None.DefaultField;

        [SerializeField] SType _type;
        [SerializeField] string _fieldName;
        public FieldInfo Field { get; private set; }
        public Type Type => _type.Type;

        #region ITypeMemberRenamedMigrateTarget

        string ITypeMemberRenamedMigrateTarget<SField>.MemberName
        {
            get => _fieldName;
            set => _fieldName = value;
        }
        public bool MemberInfoValid(MemberInfo memberInfo) =>
            memberInfo.MemberType == MemberTypes.Field &&
            memberInfo.Name != _fieldName;

        #endregion

        // 私有建構式 (Unity 預設值使用)
        SField()
        {
            this._type = DefaultField._type;
            this._fieldName = DefaultField._fieldName;
            this.Field = DefaultField.Field;
        }

        public SField(Type type, string fieldName)
        {
            _type = new SType(type);
            TryGetField(type, _fieldName = fieldName, out var field);
            Field = field;
        }

        public bool TryUpdateType(Type type)
        {
            if (!_type.TryUpdate(type)) return false;

            // Auto update field
            Field = type
                .GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Static)
                .FirstOrDefault();
            _fieldName = Field?.Name ?? _fieldName;

            return Field != null;
        }

        public void OnAfterDeserialize()
        {
            _type.OnAfterDeserialize();
            if (string.IsNullOrEmpty(_fieldName))
            {
                Debug.LogError($"SMemberVariable: {_fieldName} is null or empty");
                return;
            }

#if UNITY_EDITOR
            this.TryUpdateMigration();
#endif

            if (!TryGetField(Type, _fieldName, out var field))
            {
                throw new SerializeTargetMissingException($"SMemberVariable: {_fieldName} is not a valid field on {Type.Name}");
            }

            Field = field;
        }

        public void OnBeforeSerialize()
        {
            _type.OnBeforeSerialize();
            _fieldName = Field?.Name ?? _fieldName;
        }

        static bool TryGetField(Type type, string fieldName, out FieldInfo field)
        {
            field = type.GetField(fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            return field != null;
        }

        public bool IsDefault() =>
            Type == typeof(SType.None);
    }

    [Serializable]
    public class SFieldLocked : SField
    {
        public SFieldLocked(Type type, string fieldName) : base(type, fieldName) { }

        public static SFieldLocked FromType(Type type)
        {
            var field = type
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .FirstOrDefault();

            if (field is null)
            {
                var d = SField.DefaultField;
                type = d.Type;
                field = d.Field;
            }

            return new(type, field.Name);
        }
    }
}