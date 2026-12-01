namespace StickCardRoguelike.Domain;

public enum PlayerId
{
    PlayerOne = 1,
    PlayerTwo = 2
}

public enum CharacterId
{
    Rain = 1,
    Lasswell = 2,
    Fina = 3,
    Sakura = 4,
    Nichol = 5,
    Charlotte = 6,
    Lightning = 7,
    Jake = 8,
    Cloud = 9,
    Terra = 10,
    Physalis = 11,
    Zidane = 12,
    Akstar = 13,
    Tidus = 14,
    Tifa = 15,
    Elena = 16,
    Raegen = 17,
    Shantotto = 18,
    Cecil = 19,
    Aileen = 20,
    Rikku = 21,
    Balthier = 22,
    Sephiroth = 23,
    Noctis = 24,
    Yuna = 25,
    Aerith = 26,
    Squall = 27,
    Firion = 28,
    OnionKnight = 29,
    Kain = 30,
    Rydia = 31,
    Vivi = 32,
    Bartz = 33,
    Sora = 34,
    Lunafreya = 35,
    Sol = 36,
    Lid = 37,
    Ramza = 38,
    Ace = 39,
    Fryevia = 40
}

public enum EnemyPlanStyle
{
    Training,
    Adaptive,
    Combo
}

public enum AttackType
{
    Light,
    Heavy,
    Class
}

public enum DefenseType
{
    Parry,
    Block,
    Dodge
}

public enum ActionSource
{
    Basic,
    StandardCard
}

public enum CardPlayArea
{
    Attack,
    Defense
}

public enum AttackSelectionKind
{
    Basic,
    Card
}

public enum DefenseSelectionKind
{
    Basic,
    Card
}

public enum MatchPhase
{
    Planning,
    Resolving,
    RoundEnded,
    MatchEnded
}

public enum RoundEndReason
{
    AttackQueueCompleted,
    ExhaustedPlayerRegainedInitiative
}
