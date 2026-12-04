using System;

namespace UExtensions
{
    public class SerializeTargetMissingException : Exception
    {
        internal SerializeTargetMissingException(string message) : base(message) { }
    }
}