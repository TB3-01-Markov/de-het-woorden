namespace DeHetWoorden.Core.Training;

public enum TrainingMode
{
    /// <summary>20 words: due words first, then new ones.</summary>
    Quick,
    /// <summary>Words of one topic.</summary>
    Topic,
    /// <summary>Words that follow one rule.</summary>
    Rule,
    /// <summary>Only words the player has missed and not yet learned.</summary>
    Mistakes,
    /// <summary>As many words as possible in 60 seconds.</summary>
    Blitz,
    /// <summary>Fill in the article or demonstrative in a sentence.</summary>
    Sentences
}
