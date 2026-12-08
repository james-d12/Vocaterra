using Vocaterra.Nlp.Core.Prompts;
using Vocaterra.Nlp.Fuzzing.Tests.Oracles;

namespace Vocaterra.Nlp.Fuzzing.Tests;

/// <summary>
/// M118: the two O7 failures M116's clause count (<c>SlotGrammarMatch.Beats</c>, the resolver's widened pruning) caused, pinned: CsCheck seeds <c>3tUKeoyI3DI7</c> and
/// <c>a4PbH_ugJk_1</c>.
/// </summary>
public sealed class GreetingClauseOracleTests
{
    private static PromptSpec Prompt(string id, params string[] allowed) => FuzzLanguage.Spanish.Bundle.Prompts[id] with { AllowedIntentIds = allowed };

    [Fact]
    public void TheCaseOfSeed3tUKeoyI3DI7_HolaRondaSerpientesPorFavor()
    {
        LanguageOracles.ResolverCase(FuzzLanguage.Spanish, "hola ronda serpientes por favor", Prompt("personas.we_have"));
    }

    [Fact]
    public void TheCaseOfSeedA4PbH_ugJk_1_BuenDiaDesaparecidoPorFavor()
    {
        LanguageOracles.ResolverCase(FuzzLanguage.Spanish, "buen día desaparecido por favor", Prompt("como-es.apple_want", "dont_know", "request_item", "ask_repeat", "ask_slower", "ask_help"));
    }
}
