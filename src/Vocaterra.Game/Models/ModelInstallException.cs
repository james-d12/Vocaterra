using Vocaterra.Game.Core.Language.Speech.Download;

namespace Vocaterra.Game.Models;

/// <summary>A model that could not be installed (G03): <see cref="Kind"/> says why in the player's terms, the message is for the console.</summary>
public sealed class ModelInstallException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="kind">Why the install failed.</param>
    /// <param name="message">The technical detail.</param>
    /// <param name="inner">The exception behind it, or <see langword="null"/>.</param>
    public ModelInstallException(ModelDownloadError kind, string message, Exception? inner = null)
        : base(message, inner)
    {
        Kind = kind;
    }

    /// <summary>Why the install failed.</summary>
    public ModelDownloadError Kind { get; }
}
