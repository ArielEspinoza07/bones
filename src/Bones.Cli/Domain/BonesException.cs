namespace Bones.Cli.Domain;

/// <summary>
/// An expected failure caused by user input or repository state.
/// The CLI reports its message without a stack trace; any other exception is treated as a bug.
/// </summary>
public sealed class BonesException(string message) : Exception(message);
