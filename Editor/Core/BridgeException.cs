using System;

namespace Sharkadius.BehaviorBridge
{
    /// <summary>A user-facing error: bad input or a refused write. The graph is left unchanged.</summary>
    public sealed class BridgeException : Exception
    {
        public BridgeException(string message) : base(message) { }
    }
}
