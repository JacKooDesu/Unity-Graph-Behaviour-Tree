using System;

namespace UExtensions
{
    [AttributeUsage(AttributeTargets.All ^ AttributeTargets.Assembly)]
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
