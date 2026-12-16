using Vocaterra.Game.Core.Language.Speech;
using Vocaterra.Game.Core.Npc;
using Vocaterra.Game.Core.Session;
using Vocaterra.Game.Core.Tests.TestSupport;

namespace Vocaterra.Game.Core.Tests.Language.Speech;

/// <summary>
/// The pre-rendered NPC voices (S9): which lines are speakable, who speaks them, the text-to-line index and the committed speech folder (every
/// file there, two per line, readable as mono WAV, none missing).
/// </summary>
public sealed class SpeechLinesTests
{
    private static readonly Lazy<IReadOnlyList<SpeechLine>> LoadedLines = new(() =>
        SpeechLines.Enumerate(TestGame.Bundle, TestGame.Nouns, RouteScene.DataOf(TestGame.Bundle).Phrases, TestGame.Data.Npcs));

    private static IReadOnlyList<SpeechLine> Lines => LoadedLines.Value;

    private static string SpeechDirectory => Path.Combine(GameBundle.ResolveDirectory(), SpeechLines.FolderName);

    private static SpeechLine Line(string id) => Lines.Single(l => string.Equals(l.LineId, id, StringComparison.Ordinal));

    [Fact]
    public void EveryLineIdIsAPlainFileNameAndNoIdIsUsedTwice()
    {
        Assert.True(Lines.Count > 0);
        Assert.All(Lines, static l => Assert.True(SpeechFiles.IsPlainId(l.LineId), l.LineId));
        Assert.Equal(Lines.Count, Lines.Select(static l => l.LineId).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void EveryDialogueKeyParsesBackToExactlyOnePoolLineSlotValueAndNpc()
    {
        // CL09: pool ids are <owner>.<name> and a key adds more dots, so the rule is written down and tested. A dialogue key is
        //   <poolId> "." <n> [ "." <slotValue> ] [ "." <npc> ]
        // the pool being any pool of the dialogue (its id may hold dots), n the variant's number (digits only, the first all-digit segment after the pool), the slot value
        // one segment of lower-case letters, digits and hyphens (SpeechFiles.ValueId), and the npc, last, one of the NPC ids (the copy of a shared pool's line in that NPC's voice).
        var pools = TestGame.Bundle.Dialogue.Pools.Values.ToDictionary(static p => p.PoolId, static p => p.Variants.Count, StringComparer.Ordinal);
        var npcs = TestGame.Data.Npcs.Ids.ToHashSet(StringComparer.Ordinal);
        var dialogueKeys = Lines.Where(static l => l.Kind is SpeechKind.Dialogue or SpeechKind.NpcCopy && !l.LineId.StartsWith("card.", StringComparison.Ordinal)).Select(static l => l.LineId).ToList();

        var problems = new List<string>();
        foreach (var key in dialogueKeys)
        {
            var parses = Parse(key, pools, npcs);
            if (parses.Count != 1)
            {
                problems.Add($"{key}: {parses.Count} readings ({string.Join("; ", parses)})");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems.Take(20)));
        Assert.Equal(dialogueKeys.Count, dialogueKeys.Distinct(StringComparer.Ordinal).Count()); // no two keys collide
    }

    private static List<string> Parse(string key, Dictionary<string, int> pools, HashSet<string> npcs)
    {
        var readings = new List<string>();
        var segments = key.Split('.');
        for (var cut = 1; cut < segments.Length; cut++)
        {
            var pool = string.Join('.', segments.Take(cut));
            if (!pools.TryGetValue(pool, out var variants) || !segments[cut].All(char.IsAsciiDigit) || !int.TryParse(segments[cut], out var number) || number < 1 || number > variants)
            {
                continue;
            }

            var rest = segments.Skip(cut + 1).ToList();
            string? npc = rest.Count > 0 && npcs.Contains(rest[^1]) ? rest[^1] : null;
            if (npc is not null)
            {
                rest.RemoveAt(rest.Count - 1);
            }

            if (rest.Count <= 1 && rest.All(static v => v.Length > 0 && v.All(static c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-')))
            {
                readings.Add($"pool {pool}, line {number}, value {(rest.Count == 1 ? rest[0] : "none")}, npc {npc ?? "none"}");
            }
        }

        return readings;
    }

    [Fact]
    public void OnlyTemplatesWithoutSlotsAreSpeakable()
    {
        // The guide's world lines ({place}, {count}, {direction}...) have no voice: none of their rendered forms is in the list.
        Assert.All(Lines, static l => Assert.DoesNotContain('{', l.Text));
        Assert.DoesNotContain(Lines, static l => l.LineId.StartsWith("guide.point.found", StringComparison.Ordinal));
        Assert.DoesNotContain(Lines, static l => l.LineId.StartsWith("guide.craft.recipe", StringComparison.Ordinal));
        Assert.DoesNotContain(Lines, static l => l.LineId.StartsWith("feedback.recast", StringComparison.Ordinal));
    }

    [Fact]
    public void TheSpeakerIsTheAgentOfTheLine()
    {
        Assert.Equal(NpcService.ShopkeeperAgent, Line("shopkeeper.need.1").Speaker);
        Assert.Equal(NpcService.MayorAgent, Line("mayor.hello.1").Speaker);
        Assert.Equal(SpeechSpeakers.Guide, Line("guide.greet.1").Speaker);
        Assert.Equal(NpcService.ShopkeeperAgent, Line("prompt.shopkeeper.need").Speaker);
        Assert.Equal(NpcService.MayorAgent, Line("prompt.mayor.open").Speaker);
        Assert.Equal("¿Qué necesitas?", Line("prompt.shopkeeper.need").Text);
        Assert.Equal("Quiero agua, por favor.", Line("phrase.pedir-agua").Text);
    }

    [Fact]
    public void EveryPoolOfTheShippedBundleHasTheSpeakerItsNameOrItsLessonsTableSays()
    {
        // CL09 (D-game-41): a pool is named <owner>.<name>. The owner is an NPC (its pools are its own), a lesson (the speaker is in the lesson's speakers table) or a shared module
        // (small_talk.*, which the guide's voice speaks for the base line); no pool changes voice by the rename.
        // The pools are 415 since the 89 identical small-talk pools of the old 491 (482 and Z12's nine for lesson 10) became 13 shared ones.
        var pools = TestGame.Bundle.Dialogue.Pools.Keys.Order(StringComparer.Ordinal).ToList();
        var npcIds = TestGame.Data.Npcs.Ids.ToList();

        Assert.Equal(413, pools.Count); // DY03: the diary's nine pools (diary.reply.*); Z14 and Z15 (main): ayer-y-manana deleted (ten pools went), lesson 10 gained ayer_more, the old lesson 13's pools went and its new ones came (17 went, 8 came: 413 before); Z13: lesson 11 and 12 (main: 489; the villager pools ate and morning, the smith must and the fisher sold and luz_will went; again, bye, domingo and make came)
        foreach (var pool in pools)
        {
            var speaker = SpeechSpeakers.OfPool(pool, TestGame.Data.Npcs);
            var byName = npcIds.Where(id => pool.StartsWith(id + ".", StringComparison.Ordinal)).ToList();
            var byLesson = TestGame.Data.Npcs.LessonSpeakers.TryGetValue(pool, out var lessonNpc) ? lessonNpc : null;
            var expected = byLesson ?? (byName.Count == 1 ? byName[0] : SpeechSpeakers.Guide);
            Assert.Equal((pool, expected), (pool, speaker));
        }

        Assert.Equal([("baker", 65), ("farmer", 43), ("fisher", 35), ("guide", 114), ("innkeeper", 21), ("mayor", 61), ("shopkeeper", 44), ("smith", 30)], pools.GroupBy(pool => SpeechSpeakers.OfPool(pool, TestGame.Data.Npcs)).Select(static g => (g.Key, g.Count())).OrderBy(static g => g.Key, StringComparer.Ordinal));
    }

    [Fact]
    public void TheLinesEveryNpcSaysAreRecordedInEachNpcsOwnVoiceAndTheSpeakerWinsTheLookup()
    {
        // V21b: «¡Muy bien!» (answer_accepted), «No te entendí» (not_understood) and the core's hints played in Luna's voice for every NPC.
        // #22: the host's «No te entendí bien.» (guide.uncertain) when the recognizer was not sure, too.
        var shared = new[] { "answer_accepted.1", "answer_accepted.2", "answer_accepted.3", "not_understood.1", "not_understood.2", "feedback.hint.1", "feedback.hint.2", "feedback.hint.gender.agree.1", "feedback.slow_repeat.1", "feedback.slow_repeat.2", "guide.uncertain.1", "guide.uncertain.2" };
        var npcs = TestGame.Data.Npcs.All.Select(static n => n.Id).Where(static id => id != SpeechSpeakers.Guide).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(7, npcs.Count);
        // CL09: the small_talk.* pools' per-NPC copies (SpeechLines) are NpcCopy lines too; these are the lines of the core and the host, which every NPC says.
        var copies = Lines.Where(l => l.Kind == SpeechKind.NpcCopy && !l.LineId.StartsWith("card.", StringComparison.Ordinal) && shared.Any(id => l.LineId.StartsWith(id + ".", StringComparison.Ordinal) && npcs.Contains(l.LineId[(id.Length + 1)..]))).ToList();
        Assert.Equal(npcs.Count * shared.Length, copies.Count);
        foreach (var id in shared)
        {
            foreach (var npc in npcs)
            {
                var copy = Line($"{id}.{npc}");
                Assert.Equal((npc, SpeechKind.NpcCopy, Line(id).Text), (copy.Speaker, copy.Kind, copy.Text));
            }
        }

        var index = new SpeechIndex(Lines);
        Assert.Equal("answer_accepted.1.baker", index.Find("baker", "¡Muy bien!")!.LineId);
        Assert.Equal("answer_accepted.1", index.Find(SpeechSpeakers.Guide, "¡Muy bien!")!.LineId);
        Assert.Equal("not_understood.1.shopkeeper", index.Find("shopkeeper", Line("not_understood.1").Text)!.LineId);
        Assert.Equal("guide.uncertain.2.baker", index.Find("baker", "No te entendí bien. ¿Me lo dices otra vez?")!.LineId); // #22: the baker's own voice
        Assert.Equal("guide.uncertain.2", index.Find(SpeechSpeakers.Guide, "No te entendí bien. ¿Me lo dices otra vez?")!.LineId);
    }

    [Fact]
    public void TheKeyWordsAnNpcTeachesAreRecordedInItsOwnVoice()
    {
        // #36: the shopkeeper's key words («el agua», «el pan») are said before his question, by him: copies of their word cards in his folder, and the lookup finds
        // his copy for him and the guide's card for her.
        var keyWords = Lines.Where(static l => l.Kind == SpeechKind.NpcCopy && l.LineId.StartsWith("card.", StringComparison.Ordinal)).ToList();
        var expected = TestGame.Data.Npcs.All.Where(static n => n.Id != SpeechSpeakers.Guide)
            .SelectMany(static n => n.KeyWords.Select(lemma => (SpeechFiles.CardId(lemma) + "." + n.Id, n.Id, TestGame.Nouns.ForLemma(lemma)!.WithDefinite)))
            .Order().ToList();
        Assert.Equal(expected, keyWords.Select(static l => (l.LineId, l.Speaker, l.Text)).Order().ToList());
        Assert.Contains(("card.agua.shopkeeper", NpcService.ShopkeeperAgent, "el agua"), expected);
        Assert.Equal("shopkeeper/card.agua.shopkeeper.wav", SpeechFiles.RelativePath(Line("card.agua.shopkeeper"), slow: false));

        var index = new SpeechIndex(Lines);
        Assert.Equal("card.agua.shopkeeper", index.Find(NpcService.ShopkeeperAgent, "el agua")!.LineId);
        Assert.Equal("card.pan.shopkeeper", index.Find(NpcService.ShopkeeperAgent, "el pan")!.LineId);
        Assert.Equal("card.agua", index.Find(SpeechSpeakers.Guide, "el agua")!.LineId);
    }

    [Fact]
    public void TheWordCardsAreEveryCatalogueNounS20b()
    {
        // Every catalogue noun has a card (S20b: the book's Nouns page plays it); the file name folds the accent (card.rio for río).
        var cards = Lines.Where(static l => l.Kind == SpeechKind.Word).ToDictionary(static l => l.LineId, static l => l.Text, StringComparer.Ordinal);
        Assert.Equal(
            TestGame.Nouns.Nouns.Select(static n => SpeechFiles.CardId(n.Lemma)).Order(StringComparer.Ordinal),
            cards.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(77, cards.Count); // DY01 diario; // G01 flor, helecho and junco; K05 tronco, escalera, losa, valla, portón and trampilla; I08b casco, coraza, greba, bota, anillo, pulsera, cinturón, collar, amuleto, escudo, farol, saco and mochila (the armour, the accessories, the off-hand and the bags); I08a tela, cuero, hierro, sombrero, gorro, camisa, chaqueta, abrigo, pantalón and zapato (the materials and the clothes); I04b bolsa, ropa, apariencia; I04 cabeza, cuerpo, pierna, pie, espalda, armadura and calor (the equipment panel's labels and stats); Y12 campamento; Y11 terreno and equipo; W10 harina, bol, cuchara, masa, horno, mano; V03 added moneda, manzana and hacha, N07 fuego, Y10 estaca
        Assert.Equal("el hacha", cards["card.hacha"]); // a feminine noun with a stressed a takes el
        Assert.Equal("el río", cards["card.rio"]);
        Assert.Equal("el árbol", cards["card.arbol"]);
        Assert.Equal("la madera", cards["card.madera"]);
        Assert.Equal("la fruta", cards["card.fruta"]);
        Assert.Equal("la antorcha", cards["card.antorcha"]);
        Assert.Equal("la botella", cards["card.botella"]);
        Assert.Equal("el agua", cards["card.agua"]);
        Assert.Equal("el pan", cards["card.pan"]);
        Assert.Equal("el libro", cards["card.libro"]); // the learner's book (S20)
        Assert.All(cards.Values, static text => Assert.Equal(SpeechSpeakers.Guide, Lines.Single(l => l.Text == text && l.Kind == SpeechKind.Word).Speaker));
    }

    [Fact]
    public void TheModelAnswersAreTheLearnerPhrasesAndNoHearsRow()
    {
        var sheet = RouteScene.DataOf(TestGame.Bundle).Phrases;
        var learner = sheet.Rows.Where(static r => r.IsLearnerPhrase && !r.NamesPlayer).ToList(); // a phrase that carries the player's name is never recorded (Z02)
        var guidePhrases = Lines.Where(static l => l.Kind == SpeechKind.Phrase && l.Speaker == SpeechSpeakers.Guide).ToList();
        Assert.Equal(learner.Count, guidePhrases.Count);
        Assert.All(learner, row => Assert.Contains(guidePhrases, p => p.LineId == "phrase." + row.Id && p.Text == row.Spanish));
        Assert.DoesNotContain(Lines, static p => p.LineId == "phrase.que-necesitas");

        // ON01: every learner phrase an NPC offers in its focus has a recording in that NPC's own voice.
        var index = new SpeechIndex(Lines);
        foreach (var npc in TestGame.Data.Npcs.All)
        {
            foreach (var phraseId in npc.Focus.Values.SelectMany(static p => p).Distinct(StringComparer.Ordinal))
            {
                if (sheet.Find(phraseId) is { IsLearnerPhrase: true, NamesPlayer: false } row)
                {
                    var line = index.FindPhrase(npc.Id, row.Id);
                    Assert.NotNull(line);
                    Assert.Equal((npc.Id, row.Spanish, SpeechFiles.PhraseId(row.Id, npc.Id)), (line.Speaker, line.Text, line.LineId));
                }
            }
        }
    }

    [Fact]
    public void TheIndexFindsTheSpeakersOwnLine()
    {
        var index = new SpeechIndex(Lines);

        Assert.Equal("mayor.hello.1", index.Find(NpcService.MayorAgent, "Hola.")!.LineId);
        Assert.Equal("phrase.hola", index.Find(SpeechSpeakers.Guide, "Hola.")!.LineId);
        Assert.Equal("shopkeeper.need.1", index.Find(NpcService.ShopkeeperAgent, "¿Qué necesitas?")!.LineId);
        Assert.Null(index.Find(SpeechSpeakers.Guide, "El río está allí, a la izquierda, a sesenta bloques."));
    }

    [Fact]
    public void TheCommittedSpeechFolderHasEveryFileAndNoneIsMissing()
    {
        var summary = SpeechSummary.Of(Lines, SpeechDirectory);

        Assert.Equal(Lines.Count, summary.Lines);
        Assert.Equal(2 * Lines.Count, summary.Files);
        Assert.Equal(2 * PendingSpeech.Ids.Count, summary.Missing); // exactly the lines S17 phase 1 added and phase 2 renders: nothing else is missing
        Assert.Equal($"speech: {Lines.Count} lines, {2 * Lines.Count} files, {2 * PendingSpeech.Ids.Count} missing", summary.ToString());
        Assert.All(PendingSpeech.Ids, id => Assert.Contains(Lines, l => string.Equals(l.LineId, id, StringComparison.Ordinal)));
    }

    [Fact]
    public void AFolderWithoutFilesMissesEveryFile()
    {
        var empty = Path.Combine(Path.GetTempPath(), "vocaterra-s9-empty-" + Guid.NewGuid().ToString("N"));
        var summary = SpeechSummary.Of(Lines, empty);

        Assert.Equal(2 * Lines.Count, summary.Missing);
    }

    [Fact]
    public void EveryCommittedFileIsAReadableMonoWavOfKokoroRate()
    {
        var store = new SpeechStore(SpeechDirectory, Lines);
        foreach (var line in Lines.Where(static l => !PendingSpeech.Contains(l.LineId)))
        {
            foreach (var id in new[] { line.LineId, SpeechFiles.SlowId(line.LineId) })
            {
                Assert.True(store.TryGet(id, out var clip), id);
                Assert.Contains(clip.SampleRate, new[] { 16000, 24000 });
                Assert.True(clip.Samples.Length > 0, id);
            }
        }
    }

    [Fact]
    public void EveryFileIsInItsSpeakersFolderOrInCardsAndNoneIsLeftLoose()
    {
        // V28: speech/<speaker>/<id>.wav (the word cards' in speech/cards/), the slow file beside its normal one, nothing in the speech folder itself.
        Assert.Empty(Directory.GetFiles(SpeechDirectory));
        foreach (var line in Lines.Where(static l => !PendingSpeech.Contains(l.LineId)))
        {
            Assert.Equal(line.Kind == SpeechKind.Word ? "cards" : line.Speaker, SpeechFiles.FolderOf(line));
            Assert.True(File.Exists(Path.Combine(SpeechDirectory, SpeechFiles.RelativePath(line, false))), SpeechFiles.RelativePath(line, false));
            Assert.True(File.Exists(Path.Combine(SpeechDirectory, SpeechFiles.RelativePath(line, true))), SpeechFiles.RelativePath(line, true));
        }

        Assert.Equal(
            ["baker", "cards", "farmer", "fisher", "guide", "innkeeper", "mayor", "shopkeeper", "smith"],
            Directory.GetDirectories(SpeechDirectory).Select(static d => Path.GetFileName(d)).Order(StringComparer.Ordinal));
        Assert.Equal(2 * Lines.Count - (2 * PendingSpeech.Ids.Count), Directory.GetFiles(SpeechDirectory, "*.wav", SearchOption.AllDirectories).Length);
    }

    [Fact]
    public void AStoreFindsAFileByItsLineIdThroughTheLinesFolder()
    {
        var store = new SpeechStore(SpeechDirectory, Lines);
        var card = Lines.First(static l => l.Kind == SpeechKind.Word);

        Assert.True(store.Contains(card.LineId));
        Assert.True(store.Contains(SpeechFiles.SlowId(card.LineId)));
        Assert.False(store.Contains("no_such_line.1"));
        Assert.False(store.Contains(SpeechFiles.SlowId("no_such_line.1")));
    }
}
