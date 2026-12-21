using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class Monster
{
    [SerializeField] MonsterBase _base;
    [SerializeField] int unlockedMoveSlots;
    [SerializeField] bool movesInitialized;
    [SerializeField] private string generatedName;

    private static readonly string[] FirstNames =
    {
        "Ronald", "Jeremy", "Ron", "Oswald", "Bartholomew", "Reginald", "Cornelius", "Gary", "Barry", "Terry",
        "Darryl", "Lionel", "Nigel", "Rupert", "Percival", "Rodney", "Marvin", "Milford", "Buster", "Chester",
        "Lester", "Mortimer", "Wilbur", "Sheldon", "Gilbert", "Stanley", "Hubert", "Cedric", "Frank", "Earl",
        "Bob", "Kevin", "Greg", "Dennis", "Todd", "Clive", "Mervin", "Wendell", "Archibald", "Cecil",
        "Boris", "Murray", "Vernon", "Eugene", "Lloyd", "Gordon", "Keith", "Dwayne", "Melvin", "Floyd",
        "Pickles", "Waffles", "Noodle", "Beans", "Pudding", "Crouton", "Meatball", "Turnip", "Tater", "Biscuit",
        "Johnny", "John", "Ponis", "Ponito", "Mawy", "Margerine", "Lemon", "Bonito", "Bonita", "Pingis",
        "Fargu", "Elvis", "Jerry", "Jewwy", "Longinus", "Gargamell", "Carmello", "Camel", "Chapo", "Chapi",
        "Cholo", "Donkey", "Burrito", "Taco", "Carlos", "Sponchpop", "Biggie", "Farquas", "Pingie", "Moo",
        "Mippy", "Nippei", "Duilio", "Dumbo", "Bumbo", "Gumbo", "Tumbo", "Figitspinur", "Dontavius", "Elijah",
        "Drey'von", "Drake", "Soldjaboi", "Ant", "Mexico", "America", "Spain", "Japan", "China", "Trumpet",
        "Tuba", "Violin", "Davontre", "Winkie", "Tinkie", "Dwingie", "Pwingie", "Lettuce", "Spinach", "Mince",
        "Meat", "Onion", "Garbage", "Splat", "Edwurd", "Edward", "Eddie", "Mitchie", "Mitch", "Mitchell",
        "Morgore", "Morgan", "Morgis", "Gorblor", "Borges", "Boris", "Ollie", "Oliva", "Oli", "Trolley",
        "Tropical", "Marduk", "Kung-fu", "Kung", "Mung", "Lung", "Heart", "Head", "Lemon", "Lime",
        "Earwick", "Thumbtack", "Wingnut", "Mouth", "Salamander", "Lizard", "Marimo", "Melon", "Boobie", "Bonis",
        "Puti", "Putino", "Batinis", "Congo", "Kayngaruu", "Kohaluh", "Pizza", "Espanito", "Poland", "Puertorico",
        "Slade", "Dissleksic", "Dihrehehha", "Piipii", "Archibald", "Archie", "Mangolio", "Blanket", "Blankie", "Whitey",
        "Chikin", "Julio", "Juanita", "Marley", "Mdot", "Reginald", "Jcee", "Jesse", "Giuseppe", "Arnold",
        "Arnoldo", "Artichoke", "Artie", "Marty", "Malupio", "Marinara", "Bam", "Barney", "Balls", "Balsak",
        "Babak", "Babakeo", "Ethan", "Tpain", "Neegee", "Shaygee", "Larvel", "Larvontre", "Diego", "Govinda",
        "Godiver", "Pelonchio", "Dum", "Stoogie", "Stooge", "Jiggles", "Josh", "Alex", "Chad", "Joshua",
        "Moshua", "Smoshua", "Alec", "Alzor", "Amanda", "Mandawg", "Trent", "Danielle", "Honey", "Muscato",
        "Ed", "Edgar", "Elron", "Marion", "Melvin", "Scoob", "Booger", "Scab", "Earwax", "Lymphnode",
        "Pasketti", "Hayum", "Mayum", "Oldguy", "Littleguy", "Pistachio", "Peperoncino", "Pepperoni", "Pepe", "Pomeranian",
        "Jelovio", "Jelini", "Tomboni", "Stromboli", "Tipdik", "Algonquin", "Fire", "Bonno", "Michael", "Mike",
        "Miz", "Asmonn", "Asmongler", "Neon", "Petri", "Speed", "Calvin", "Calabrio", "Pachina", "Penop",
        "Anup", "Anoop", "Anole", "Delinquiotus", "Gei", "Trevor", "Travis", "Blam", "Blend", "Benny",
        "Ben", "Pen", "Mariak", "Maria", "Mariah", "Marion", "Lilly", "Leroy", "Aaron", "Melossa",
        "Melissa", "Pelisa", "Belisa", "Fat", "Fatty", "Gloopy", "Glimmer", "Sparke", "Sparkle", "Zoomer",
        "Zoomy", "Spaz", "Lemonzos", "Lorenzo", "Lawrence", "Thomas", "Thom", "Mom", "Dad", "Peenutt",
        "Pop", "Pops", "Poo", "Booboo", "Biiboo", "Boobii", "Booii", "Boi", "Bill", "Billy",
        "Bong", "Mario", "Luigi", "Peach", "Darkness", "Evilio", "Death", "Darontre", "Da'ron", "Mark",
        "Marky", "Markihammer", "Caleb", "Calebsickle", "Peewee", "Cat", "Catguy", "Donkons", "Blunkey", "Dunko",
        "Lankey", "Spanky", "Larrio", "Toenail", "Nail", "Vegetable", "Fruit", "Boot", "Poot", "Socks",
        "Orange", "Red", "Blue", "Yellow", "White", "Black", "Turquoise", "Pink", "Pinkerton", "Ploppy",
        "Purple", "Indigo", "Violet", "Maroon", "Gray", "Grey", "Mestiso", "Mustache", "Colombia", "Colombian",
        "Earl", "Arthur", "Arturo", "Jésus", "Paris", "India", "Pakistani", "Indian", "British", "English",
        "American", "Danish", "Dutch", "Donut", "Coffee", "Cherry", "Cheri", "Sherri", "Pear", "Walnut",
        "Almond", "Sprigg", "Spring", "Ping", "Pong", "Wing", "Wong", "Song", "Tim", "Tam",
        "Timtam", "Jim", "Jam", "Jimjam", "Tit", "Tat", "Tittat", "Moloch", "Ba'al", "Devil",
        "Demonio", "Deviledegg", "Cruelty", "Sponge", "Spongey", "Boo", "Barnicle", "Barniclantre", "Bartolemule", "Bartholemule",
        "Bart", "Homer", "Oj", "O_O", "Eyeball", "Nosehole", "Nostril", "Nosehair", "Earwax", "Toejam",
        "Bellybutton", "Crack", "Hairy", "Harry", "Porter", "Weed", "Gang", "Gangsta", "Pimpy", "Lint",
        "Pint", "Gerald", "Geraldo", "Herald", "Herold", "Meril", "Beril", "Berilium", "Titanium", "Titanio",
        "Borgir", "Sminem", "Smitty", "Smelly", "Sweet", "Angel", "Angelo", "Paolo", "Paul", "Paulina",
        "Tré", "Trévon", "Trevor", "Nevil", "Dario", "Louis", "Luis", "Twinky", "Winky", "Blinky",
        "Blinker", "Puff", "Shrimp", "Barby", "Australian", "Australia", "Australiopithacus", "Zoo", "Zizzy", "Barney",
        "Barnabus", "Malik", "Jamaal", "Jamal", "Javonte", "Javontre", "Television", "Lebanon", "Israel", "Homonculus",
        "Stanley", "Merrick", "Yugi", "Knight", "Night", "Day", "Erik", "Derrick", "Daredik", "Margerine",
        "Ham", "Pontius", "Pontiac", "Skeleton", "Surfer", "Colin", "Colon", "Telemachus", "Achilles", "Pluto",
        "Jupiter", "Mars", "Zeus", "Aphrodite", "Kale", "Spinach", "Eyebooger", "Hairball", "Gliberg", "Gilbert",
        "Imogen", "Jane", "Joseph", "Jotaro", "Josuke", "Jolene", "Ronald", "Mingis", "Mog", "Weasel",
        "Bench", "Toilet", "Glubo", "Gliblo", "Mippy", "Milton", "Applesauce", "Apple", "Potato", "Cheese",
        "Alberto", "Albert", "Gawy", "Gary", "Ronaldo"
    };

    private static readonly string[] LastNames =
    {
        "Wobblebottom", "McDoodle", "Noodleman", "Puddleton", "Crumbsnatcher", "Waffleton", "Picklebean", "Bumblefoot",
        "Grumblepants", "Pancake", "Fiddlefaddle", "Soggyboots", "Muffintop", "Dingleberry", "Noodleworth", "Gumdrop",
        "Toadstool", "Pumpernickel", "Underbiscuit", "Wigglesworth", "Snickerdoodle", "Bloop", "Fizzlepop", "Tumbleweed",
        "Cheeseman", "Taterbash", "Spooner", "Flapjack", "Crankshaft", "Hiccup", "Pigeon", "Bumbershoot", "Bananapants",
        "Meatloaf", "Sassafras", "Muddlewick", "Puddingcup", "Oatmeal", "Doodlebug", "Noodleknob", "Cabbagepatch"
    };

    private static readonly string[] NameModifiers =
    {
        "King", "Colonel", "Pawn", "Jester", "Captain", "Professor", "Baron", "Duchess", "Sir", "Count",
        "Doctor", "General", "Admiral", "Mayor", "Supreme", "Tiny", "Grand", "Chief", "Deputy", "The Magnificent",
        "Lord", "Madam", "Commodore", "Squire", "Archduke", "Assistant Regional", "Title", "Captain", "Uncle", "Cap'n",
        "Swagged Out", "Big", "Little", "Lil", "Sir", "Miss", "Lady", "Lord", "El", "La",
        "Las", "Los", "Tough", "Tuff", "Figgy", "Pimpin'", "Swaggy", "Buff", "Fresh", "Old",
        "Ancient", "Revered", "Honored", "General", "Major", "Sargent", "Fat", "Skinny", "Mini", "Huge",
        "Speedy", "Animalistic", "Glorious", "Holy", "King", "Queen", "Happy", "Sad", "Heinous", "Dishonored",
        "President", "Presidente", "Senator", "Congressman", "Vegetable", "Brainlet", "Dumb", "Genius", "5head", "Genius",
        "Master", "Sensei", "Shifu"
    };

    public Monster(MonsterBase mBase)
        : this(mBase, true)
    {
    }

    public string GeneratedName => generatedName;

    public Monster(MonsterBase mBase, bool initializeMoves)
    {
        if (mBase == null)
        {
            Debug.LogError("MonsterBase is NULL when creating Monster!");
            return;
        }

        _base = mBase;

        Initialize(initializeMoves);
    }

    public MonsterBase Base {
        get {
            return _base;
        }
    }
    [SerializeField] int evolutionProgress = 0;

    public int EvolutionProgress
    {
        get => evolutionProgress;
        set
        {
            int progress = Mathf.Max(0, value);
            if (_base != null)
            {
                if (_base.EvolutionRequirement <= 0)
                    progress = 0;
                else
                    progress = Mathf.Min(progress, _base.EvolutionRequirement);
            }

            if (evolutionProgress == progress)
                return;

            float hpRatio = MaxHp > 0 ? (float)HP / MaxHp : 1f;
            bool shouldPreserveHp = Stats != null;
            evolutionProgress = progress;

            if (shouldPreserveHp && _base != null)
            {
                RecalculateStats(hpRatio);
                Debug.Log($"{Base.Name} evolution progress increased to {evolutionProgress}. Stats: HP {MaxHp}, Attack {Attack}, Defense {Defense}, Magic Attack {MagicAttack}, Magic Defense {MagicDefense}, Speed {Speed}.");
            }
        }
    }

    public int HP { get; set; }
    [SerializeField] List<Move> moves;
    public List<Move> Moves
    {
        get => moves;
        set => moves = value;
    }
    public int UnlockedMoveSlots => unlockedMoveSlots;
    public Move CurrentMove { get; set; }
    public Dictionary<Stat, int> Stats { get; private set; }

    public Dictionary<Stat, int> StatBoosts { get; private set; }
    public Condition Status { get; private set; }
    public int StatusTime { get; set; }
    public Condition VolatileStatus { get; set; }
    public int VolatileStatusTime { get; set; }

    public Queue<string> StatusChanges { get; private set; }
    public bool HpChanged { get; set; }
    public event System.Action OnStatusChanged;

    public void Init()
    {
        Initialize(true);
    }

    void Initialize(bool initializeMoves)
    {
        if (Base == null)
            return;

        EnsureGeneratedName();

        bool wasInitialized = movesInitialized;
        float hpRatio = MaxHp > 0 ? (float)HP / MaxHp : 1f;

        if (Base.EvolutionRequirement <= 0)
            evolutionProgress = 0;
        else
            evolutionProgress = Mathf.Clamp(evolutionProgress, 0, Base.EvolutionRequirement);

        if (Moves == null)
            Moves = new List<Move>();

        if (!movesInitialized && initializeMoves)
        {
            unlockedMoveSlots = Base.InitialUnlockedMoveSlots;
            Moves.Clear();
            for (int slotIndex = 0; slotIndex < unlockedMoveSlots; slotIndex++)
                AddRandomMoveForSlot(slotIndex);

            movesInitialized = true;
        }

        CalculateStats();
        if (wasInitialized)
        {
            HP = HP <= 0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(hpRatio * MaxHp), 1, MaxHp);
        }
        else
        {
            HP = MaxHp;
        }

        StatusChanges = new Queue<string>();
        ResetStatboost();
        Status = null;
        VolatileStatus = null;
    }

    void AddRandomMoveForSlot(int slotIndex)
    {
        var candidates = Base.GetMoveCandidates(slotIndex);
        if (candidates.Count == 0)
        {
            Debug.LogWarning($"{Base.Name} has no move candidates for unlocked slot {slotIndex + 1}.");
            return;
        }

        Moves.Add(new Move(candidates[UnityEngine.Random.Range(0, candidates.Count)]));
    }

    public void InheritMovesAndUnlockSlot(Monster source)
    {
        if (source == null || Base == null || source.Moves == null)
            return;

        source.EnsureGeneratedName();
        generatedName = source.generatedName;

        int expectedSlots = Mathf.Min(4, source.unlockedMoveSlots + 1);
        if (Base.InitialUnlockedMoveSlots != expectedSlots)
        {
            Debug.LogWarning($"{Base.Name} is configured for {Base.InitialUnlockedMoveSlots} initial move slots, but evolution from {source.Base.Name} expects {expectedSlots}. The evolved monster will use the expected count.");
        }

        unlockedMoveSlots = expectedSlots;
        Moves = source.Moves
            .Where(move => move != null && move.Base != null)
            .Select(move =>
            {
                var inheritedMove = new Move(move.Base);
                inheritedMove.AP = move.AP;
                return inheritedMove;
            })
            .ToList();

        if (unlockedMoveSlots > source.unlockedMoveSlots)
            AddRandomMoveForSlot(source.unlockedMoveSlots);

        movesInitialized = true;
    }

    private void EnsureGeneratedName()
    {
        if (!string.IsNullOrWhiteSpace(generatedName))
            return;

        List<string> nameParts = new List<string>(3);
        if (UnityEngine.Random.value < 0.05f)
            nameParts.Add(NameModifiers[UnityEngine.Random.Range(0, NameModifiers.Length)]);

        nameParts.Add(FirstNames[UnityEngine.Random.Range(0, FirstNames.Length)]);

        if (UnityEngine.Random.value < 0.2f)
            nameParts.Add(LastNames[UnityEngine.Random.Range(0, LastNames.Length)]);

        generatedName = string.Join(" ", nameParts);
    }

    void CalculateStats()
    {
        float multiplier = 1f + 0.15f * evolutionProgress;
        Stats = new Dictionary<Stat, int>
        {
            { Stat.Attack, ScaleBaseStat(Base.Attack, multiplier) },
            { Stat.Defense, ScaleBaseStat(Base.Defense, multiplier) },
            { Stat.MagicAttack, ScaleBaseStat(Base.MagicAttack, multiplier) },
            { Stat.MagicDefense, ScaleBaseStat(Base.MagicDefense, multiplier) },
            { Stat.Speed, ScaleBaseStat(Base.Speed, multiplier) }
        };

        MaxHp = Mathf.Max(1, ScaleBaseStat(Base.MaxHp, multiplier));
    }

    void RecalculateStats(float hpRatio)
    {
        bool wasFainted = HP <= 0;
        CalculateStats();

        if (wasFainted)
        {
            HP = 0;
        }
        else
        {
            HP = Mathf.Clamp(Mathf.RoundToInt(hpRatio * MaxHp), 1, MaxHp);
        }

        HpChanged = true;
    }

    int ScaleBaseStat(int baseStat, float multiplier)
    {
        if (baseStat <= 0)
            return baseStat;

        return Mathf.Max(1, Mathf.RoundToInt(baseStat * multiplier));
    }

    void ResetStatboost()
    {
        StatBoosts = new Dictionary<Stat, int>()
        {
            {Stat.Attack, 0},
            {Stat.Defense, 0},
            {Stat.MagicAttack, 0},
            {Stat.MagicDefense, 0},
            {Stat.Speed, 0},
            {Stat.Accuracy, 0 },
            {Stat.Evasion, 0 },
        };
    }

    int GetStat(Stat stat)
    {
        int statVal = Stats[stat];

        //Apply stat boost
        int boost = StatBoosts[stat];
        var boostValues = new float[] { 1f, 1.5f, 2f, 2.5f, 3f, 3.5f, 4f };

        if (boost >= 0)
            statVal = Mathf.FloorToInt(statVal * boostValues[boost]);
        else
            statVal = Mathf.FloorToInt(statVal / boostValues[-boost]);

        return statVal;


    }

    public void ApplyBoosts(List<StatBoost> statBoosts)
    {
         foreach (var statBoost in statBoosts)
        {
            var stat = statBoost.stat;
            var boost = statBoost.boost;

            StatBoosts[stat] = Mathf.Clamp(StatBoosts[stat] + boost, -6, 6);

            if (boost > 0)
                StatusChanges.Enqueue($"{Base.Name}'s {stat} increased!");
            else
                StatusChanges.Enqueue($"{Base.Name}'s {stat} decreased!");

            Debug.Log($"{stat} has been boosted to {StatBoosts[stat]}");

        }
    }


    public int Attack
    {
        get { return GetStat(Stat.Attack); }
    }

    public int Defense
    {
        get { return GetStat(Stat.Defense); }
    }

    public int MagicAttack
    {
        get { return GetStat(Stat.MagicAttack); }
    }

    public int MagicDefense
    {
        get { return GetStat(Stat.MagicDefense); }
    }


    public int MaxHp { get; private set; }

    public int Speed
    {
        get { return GetStat(Stat.Speed); }
    }

    public DamageDetails TakeDamage(Move move, Monster attacker)
    {
        float critical = 1f;
        if (UnityEngine.Random.value * 100f <= 5f)
            critical = 2f;

        float type = TypeChart.GetEffectiveness(move.Base.Type, this.Base.Type1) * TypeChart.GetEffectiveness(move.Base.Type, this.Base.Type2);

        var damageDetails = new DamageDetails()
        {
            TypeEffectiveness = type,
            Critical = critical,
            Fainted = false,
        };

        float attack = (move.Base.Category == MoveCategory.Magical) ? attacker.MagicAttack : attacker.Attack;
        float defense = (move.Base.Category == MoveCategory.Magical) ? MagicDefense : Defense;

        float modifiers = (UnityEngine.Random.Range(0.9f, 1f) * type * critical);
        const float fixedDamageScale = 0.1f;
        float d = fixedDamageScale * move.Base.Power * (attack / Mathf.Max(1f, defense)) + 2;
        int damage = Mathf.Approximately(type, 0f) ? 0 : Mathf.Max(1, Mathf.FloorToInt(d * modifiers));

        UpdateHp(damage);

        return damageDetails;
    }
    
    public void UpdateHp(int damage)
    {
        HP = Mathf.Clamp(HP - damage, 0, MaxHp);
        HpChanged = true;
    }
    public void Heal(int amount)
    {
        HP = Mathf.Clamp(HP + amount, 0, MaxHp);
        HpChanged = true;  // so the UI knows HP was updated
    }

    public void RestoreFullHealth()
    {
        HP = MaxHp;
        Status = null;
        VolatileStatus = null;
        StatusTime = 0;
        VolatileStatusTime = 0;
        ResetStatboost();
        StatusChanges.Clear();
        HpChanged = true;
        OnStatusChanged?.Invoke();
    }

    public void SetStatus(ConditionID conditionID)
    {
        if (Status != null) return;

        Status = ConditionsDB.Conditions[conditionID];
        Status?.OnStart?.Invoke(this);
        StatusChanges.Enqueue($"{Base.name} {Status.StartMessage}");
        OnStatusChanged?.Invoke();
    }

    public void SetVolatileStatus(ConditionID conditionID)
    {
        if (VolatileStatus != null) return;

        VolatileStatus = ConditionsDB.Conditions[conditionID];
        VolatileStatus?.OnStart?.Invoke(this);
        StatusChanges.Enqueue($"{Base.name} {VolatileStatus.StartMessage}");
    }

    public void CureStatus()
    {
        Status = null;
        OnStatusChanged?.Invoke();
    }

    public void CureVolatileStatus()
    {
        VolatileStatus = null;
        OnStatusChanged?.Invoke();
    }
    public Move GetRandomMove()
    {
        if (Moves == null)
            return null;

        var movesWithAP = Moves.Where(move => move != null && move.Base != null && move.AP > 0).ToList();
        if (movesWithAP.Count == 0)
            return null;

        return movesWithAP[UnityEngine.Random.Range(0, movesWithAP.Count)];
    }

    public bool OnBeforeMove() 
    {
        bool canPerformMove = true;
        if (Status?.OnBeforeMove != null)
        {
            if (!Status.OnBeforeMove(this))
                canPerformMove = false;
        }

        if (VolatileStatus?.OnBeforeMove != null)
        {
            if (!VolatileStatus.OnBeforeMove(this))
                canPerformMove = false;
        }

        return canPerformMove; 
    }

    public void OnAfterTurn()
    {
        Status?.OnAfterTurn?.Invoke(this);
        VolatileStatus?.OnAfterTurn?.Invoke(this);
    }

    public void OnBattleOver()
    {
        VolatileStatus = null;
        ResetStatboost();
    }
}

public class DamageDetails
{
    public bool Fainted { get; set; }
    public float Critical { get; set; }
    public float TypeEffectiveness { get; set; }
}

