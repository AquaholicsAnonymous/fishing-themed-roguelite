using Godot;
using System;

namespace FishingThemedRoguelite.Exceptions;

public partial class ExpectedNodeException : Exception
{
    public ExpectedNodeException()
    {
    }

    public ExpectedNodeException(string message) : base(message)
    {
    }

    public ExpectedNodeException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
