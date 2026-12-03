using System;

namespace UExtensions
{
    [AttributeUsage(
        AttributeTargets.Method |
        AttributeTargets.Property |
        AttributeTargets.Field, AllowMultiple = true)]
    public class HasRenamedAttribute : Attribute
    {
        public string From;
        public string To;

        public HasRenamedAttribute(string oldName, string newName)
        {
            From = oldName;
            To = newName;
        }
    }
}
