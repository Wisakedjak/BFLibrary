using System;

namespace BFL
{
    public class InvalidTypeException : Exception
    {
        /// <summary>Creates an exception describing an unexpected type.</summary>
        public InvalidTypeException() {}
        
        /// <summary>Creates an exception describing an unexpected type.</summary>
        public InvalidTypeException(string received):base($"Invalid type, received: {received}") {}
    }
}
