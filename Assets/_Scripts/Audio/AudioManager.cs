using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// plays music and all game sounds
public class AudioManager : MonoBehaviour
{
    [Header("Audio sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Music")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.45f;

    [Header("Gather sounds")]
    [SerializeField] private AudioClip woodClip;
    [SerializeField] private AudioClip stoneClip;
    [SerializeField] private AudioClip berriesClip;
    [SerializeField] private AudioClip mushroomClip;
    [SerializeField] private AudioClip ironClip;
    [SerializeField] private Vector2 pitchRange = new Vector2(0.92f, 1.08f);

    [Header("Resource feedback")]
    [SerializeField] private AudioClip woodDepletedClip;  // tree falls
    [SerializeField] private float woodDepletedStart = 4f; // seconds skipped before the crash
    [SerializeField] private AudioClip stoneDepletedClip; // rock breaks
    [SerializeField, Range(0f, 1f)] private float stoneDepletedVolume = 0.25f;
    [SerializeField] private AudioClip regrewClip;        // bush grows berries back

    [Header("Campfire")]
    [SerializeField] private AudioClip craftedClip;
    [SerializeField] private AudioClip torchClip;       // torch starts to burn
    [SerializeField] private AudioClip refueledClip;    // wood added to fire
    [SerializeField] private AudioClip cookClip;
    [SerializeField] private AudioClip fireLoopClip;
    [SerializeField] private AudioClip extinguishedClip;
    [SerializeField] private AudioClip fireGrewClip;  // great fire pushes darkness back
    [SerializeField, Range(0f, 1f)] private float fireLoopVolume = 0.8f;
    [SerializeField] private float fireDistance = 26f;

    [Header("Player state")]
    [SerializeField] private AudioClip eatClip;
    [SerializeField] private AudioClip starvedClip;     // game over
    [SerializeField] private AudioClip[] stepClips;     // one is picked at random
    [SerializeField] private AudioClip exhaustedClip;   // heavy breathing when tired
    [SerializeField] private AudioClip stomachGrowlClip;// low hunger

    [Header("Fighting")]
    [SerializeField] private AudioClip attackClip;
    [SerializeField] private AudioClip hurtClip;
    [SerializeField] private AudioClip[] monsterGrowlClips;
    [SerializeField] private float growlGap = 0.4f; // seconds between growls
    [SerializeField] private AudioClip monsterHitClip;
    [SerializeField] private AudioClip monsterDeathClip;
    [SerializeField] private AudioClip parryClip;
    [SerializeField] private AudioClip stunnedHitClip;
    [SerializeField] private AudioClip burnClip;
    [SerializeField] private AudioClip wonClip;

    [Header("Boss")]
    [SerializeField] private AudioClip bossRoarClip;
    [SerializeField] private AudioClip bossGrowlClip;
    [SerializeField] private AudioClip bossChargeClip;
    [SerializeField] private AudioClip bossStepClip;
    [SerializeField] private AudioClip bossSlamClip;
    [SerializeField] private AudioClip bossHurtClip;
    [SerializeField] private AudioClip bossDeathClip;

    [Header("Building")]
    [SerializeField] private AudioClip wallBrokenClip;
    [SerializeField] private AudioClip stonePlacedClip;
    [SerializeField] private AudioClip pickupClip;
    [SerializeField, Min(1)] private int placeSounds = 6; // max sounds for one line
    [SerializeField] private float placeGap = 0.055f;

    [Header("Action failure")]
    [SerializeField] private AudioClip failClip;        // action not possible

    [Header("Ambient day / night")]
    [SerializeField] private AudioSource dayAmbientSource;
    [SerializeField] private AudioSource nightAmbientSource;
    [SerializeField] private AudioClip dayAmbientClip;
    [SerializeField] private AudioClip nightAmbientClip;
    [SerializeField] private float ambientFadeSeconds = 1.5f;
    [SerializeField, Range(0f, 1f)] private float ambientVolume = 0.35f;

    [Header("Many sounds at once")]
    [SerializeField, Min(1)] private int voiceCount = 14;
    [SerializeField, Min(1)] private int sameAtOnce = 3; // max equal sounds starting together
    [SerializeField] private float biteGap = 0.3f;
    [SerializeField] private float hearingDistance = 18f;

    [Header("References")]
    [SerializeField] private PlayerGatherer gatherer;

    // separate sources keep each pitch right
    private AudioSource[] voices;
    private Transform cameraTransform;
    private Coroutine ambientFadeRoutine;
    private float nextGrowlTime;
    private float nextBiteTime;

    // kept to unsubscribe later
    private PlayerHunger hunger;
    private PlayerMovement movement;
    private PlayerCrafting crafting;
    private BaseBuilder builder;
    private PlayerAttack attack;
    private PlayerParry parry;
    private BossPowers powers;
    private PlayerHealth health;
    private GreatFire greatFire;
    private SurvivalGoal goal;
    private DayNightCycle cycle;
    private bool started;
    private bool subscribed;
    private readonly Dictionary<Campfire, AudioSource> fireLoops = new Dictionary<Campfire, AudioSource>();

    // first subscribe must happen in Start
    void OnEnable()
    {
        if (started)
        {
            Subscribe();
        }
    }

    void OnDisable()
    {
        Unsubscribe();
    }

    void Awake()
    {
        voices = new AudioSource[voiceCount];
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = sfxSource.gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
        }
        cameraTransform = Camera.main.transform;
    }

    void Start()
    {
        started = true;
        Subscribe();

        if (musicSource != null && backgroundMusic != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.loop = true;
            musicSource.Play();
        }

        ConfigureAmbient();
        ApplyVolumes();
    }

    // fires get quieter when far away
    void Update()
    {
        foreach (KeyValuePair<Campfire, AudioSource> pair in fireLoops)
        {
            if (pair.Key == null)
            {
                continue;
            }
            Vector3 offset = pair.Key.transform.position - gatherer.transform.position;
            pair.Value.volume = FireLoopLevel * Mathf.Clamp01(1f - offset.magnitude / fireDistance);
            pair.Value.panStereo = SideOf(offset) * 0.6f;
        }
    }

    private float AmbientLevel => ambientVolume * GameSettings.EffectsVolume;
    private float FireLoopLevel => fireLoopVolume * GameSettings.EffectsVolume;

    private void ApplyVolumes()
    {
        if (musicSource != null) musicSource.volume = musicVolume * GameSettings.MusicVolume;

        bool night = cycle != null && cycle.IsDark;
        AudioSource ambient = night ? nightAmbientSource : dayAmbientSource;
        if (ambientFadeRoutine == null && ambient != null) ambient.volume = AmbientLevel;

        // sounds that still play
        foreach (AudioSource voice in voices)
        {
            voice.volume = Mathf.Min(voice.volume, GameSettings.EffectsVolume);
        }
    }

    private void Subscribe()
    {
        if (subscribed)
        {
            return;
        }
        subscribed = true;

        if (gatherer == null)
        {
            gatherer = FindAnyObjectByType<PlayerGatherer>();
        }
        if (gatherer != null)
        {
            gatherer.Started += OnWorkStarted;
            gatherer.Gathered += OnGathered;
            gatherer.Refused += OnRefused;
        }

        hunger = FindAnyObjectByType<PlayerHunger>();
        if (hunger != null)
        {
            hunger.Ate += OnAte;
            hunger.StomachGrowled += OnStomachGrowled;
            hunger.NothingToEat += OnRefused;
        }

        movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null)
        {
            movement.TakingStep += OnTakingStep;
            movement.Exhausted += OnExhausted;
        }

        crafting = FindAnyObjectByType<PlayerCrafting>();
        if (crafting != null)
        {
            crafting.Crafted += OnCrafted;
            crafting.Failed += OnCraftFailed;
        }

        builder = FindAnyObjectByType<BaseBuilder>();
        if (builder != null)
        {
            builder.Placed += OnPlaced;
            builder.TookBack += OnPickedUp;
            builder.Refused += OnRefused;
        }

        attack = FindAnyObjectByType<PlayerAttack>();
        if (attack != null)
        {
            attack.Swung += OnSwung;
            attack.Threw += OnSwung;
            attack.Shocked += OnShocked;
        }

        parry = FindAnyObjectByType<PlayerParry>();
        if (parry != null)
        {
            parry.Started += OnSwung;
            parry.Parried += OnParried;
        }

        powers = FindAnyObjectByType<BossPowers>();
        if (powers != null)
        {
            powers.Blasted += OnBlasted;
            powers.Dashed += OnSwung;
            powers.Shot += OnFireShot;
        }

        greatFire = GreatFire.Current;
        if (greatFire != null)
        {
            greatFire.Fed += OnFireFed;
            greatFire.Bitten += OnFireBitten;
            greatFire.GotLow += OnFireLow;
            greatFire.SavedPlayer += OnFireGrew;
        }

        health = FindAnyObjectByType<PlayerHealth>();
        if (health != null)
        {
            health.Damaged += OnDamaged;
        }

        goal = FindAnyObjectByType<SurvivalGoal>();
        if (goal != null)
        {
            goal.Ended += OnRunEnded;
            goal.NightSurvived += OnNightSurvived;
        }

        cycle = FindAnyObjectByType<DayNightCycle>();
        if (cycle != null)
        {
            cycle.PhaseChanged += OnPhaseChanged;
            cycle.DayStarted += OnDayStarted;
        }

        ResourceNode.Depleted += OnResourceDepleted;
        ResourceNode.Regrew += OnResourceRegrew;
        Den.Stirred += OnDenStirred;
        Monster.Growled += OnMonsterGrowled;
        Monster.Hurt += OnMonsterHurt;
        Monster.Killed += OnMonsterKilled;
        Monster.Ignited += OnMonsterIgnited;
        Boss.Roared += OnBossRoared;
        Boss.Charged += OnBossCharged;
        Boss.Stepped += OnBossStepped;
        Boss.Slammed += OnBossSlammed;
        Boss.Fell += OnBossFell;
        Torch.Lit += OnTorchLit;
        GreatFire.Grew += OnFireGrew;
        Structure.Hit += OnWallHit;
        Structure.Broken += OnWallBroken;
        SpikesPiece.Stabbed += OnStabbed;
        Exploder.Exploded += OnExploded;
        ThrownThing.Landed += OnThrownLanded;
        BossLoot.Taken += OnLootTaken;
        ItemPickup.Collected += OnPickedUp;
        ItemPickup.Dropped += OnPickedUp;
        GameSettings.Changed += ApplyVolumes;

        TrackFires();
    }

    private void Unsubscribe()
    {
        if (!subscribed)
        {
            return;
        }
        subscribed = false;

        if (gatherer != null)
        {
            gatherer.Started -= OnWorkStarted;
            gatherer.Gathered -= OnGathered;
            gatherer.Refused -= OnRefused;
        }

        if (hunger != null)
        {
            hunger.Ate -= OnAte;
            hunger.StomachGrowled -= OnStomachGrowled;
            hunger.NothingToEat -= OnRefused;
        }

        if (movement != null)
        {
            movement.TakingStep -= OnTakingStep;
            movement.Exhausted -= OnExhausted;
        }

        if (crafting != null)
        {
            crafting.Crafted -= OnCrafted;
            crafting.Failed -= OnCraftFailed;
        }

        if (builder != null)
        {
            builder.Placed -= OnPlaced;
            builder.TookBack -= OnPickedUp;
            builder.Refused -= OnRefused;
        }

        if (attack != null)
        {
            attack.Swung -= OnSwung;
            attack.Threw -= OnSwung;
            attack.Shocked -= OnShocked;
        }

        if (parry != null)
        {
            parry.Started -= OnSwung;
            parry.Parried -= OnParried;
        }

        if (powers != null)
        {
            powers.Blasted -= OnBlasted;
            powers.Dashed -= OnSwung;
            powers.Shot -= OnFireShot;
        }

        if (greatFire != null)
        {
            greatFire.Fed -= OnFireFed;
            greatFire.Bitten -= OnFireBitten;
            greatFire.GotLow -= OnFireLow;
            greatFire.SavedPlayer -= OnFireGrew;
        }

        if (health != null)
        {
            health.Damaged -= OnDamaged;
        }

        if (goal != null)
        {
            goal.Ended -= OnRunEnded;
            goal.NightSurvived -= OnNightSurvived;
        }

        if (cycle != null)
        {
            cycle.PhaseChanged -= OnPhaseChanged;
            cycle.DayStarted -= OnDayStarted;
        }

        ResourceNode.Depleted -= OnResourceDepleted;
        ResourceNode.Regrew -= OnResourceRegrew;
        Den.Stirred -= OnDenStirred;
        Monster.Growled -= OnMonsterGrowled;
        Monster.Hurt -= OnMonsterHurt;
        Monster.Killed -= OnMonsterKilled;
        Monster.Ignited -= OnMonsterIgnited;
        Boss.Roared -= OnBossRoared;
        Boss.Charged -= OnBossCharged;
        Boss.Stepped -= OnBossStepped;
        Boss.Slammed -= OnBossSlammed;
        Boss.Fell -= OnBossFell;
        Torch.Lit -= OnTorchLit;
        GreatFire.Grew -= OnFireGrew;
        Structure.Hit -= OnWallHit;
        Structure.Broken -= OnWallBroken;
        SpikesPiece.Stabbed -= OnStabbed;
        Exploder.Exploded -= OnExploded;
        ThrownThing.Landed -= OnThrownLanded;
        BossLoot.Taken -= OnLootTaken;
        ItemPickup.Collected -= OnPickedUp;
        ItemPickup.Dropped -= OnPickedUp;
        GameSettings.Changed -= ApplyVolumes;

        foreach (Campfire fire in fireLoops.Keys)
        {
            if (fire != null)
            {
                fire.Lit -= OnFireLit;
                fire.Extinguished -= OnFireExtinguished;
            }
        }
        fireLoops.Clear();
    }

    // fires can already be lit
    private void TrackFires()
    {
        foreach (Campfire fire in FindObjectsByType<Campfire>())
        {
            if (fireLoops.ContainsKey(fire))
            {
                continue;
            }

            AudioSource loop = fire.gameObject.AddComponent<AudioSource>();
            loop.clip = fireLoopClip;
            loop.loop = true;
            loop.playOnAwake = false;
            loop.volume = 0f;
            fireLoops.Add(fire, loop);
            fire.Lit += OnFireLit;
            fire.Extinguished += OnFireExtinguished;
            if (fire.IsLit)
            {
                loop.Play();
            }
        }
    }

    private void ConfigureAmbient()
    {
        if (dayAmbientSource != null)
        {
            dayAmbientSource.clip = dayAmbientClip;
            dayAmbientSource.loop = true;
            dayAmbientSource.volume = 0f;
        }
        if (nightAmbientSource != null)
        {
            nightAmbientSource.clip = nightAmbientClip;
            nightAmbientSource.loop = true;
            nightAmbientSource.volume = 0f;
        }

        // start only the matching one
        bool night = cycle != null && cycle.IsDark;
        AudioSource active = night ? nightAmbientSource : dayAmbientSource;
        if (active != null && active.clip != null)
        {
            active.volume = AmbientLevel;
            active.Play();
        }
    }

    // helpers

    private void PlayClip(AudioClip clip, bool varyPitch = true, float volume = 1f, float pan = 0f, float start = 0f)
    {
        if (clip == null || CountStarting(clip) >= sameAtOnce)
        {
            return;
        }

        AudioSource voice = FreeVoice();
        voice.clip = clip;
        voice.pitch = varyPitch ? Random.Range(pitchRange.x, pitchRange.y) : 1f;
        voice.volume = volume * GameSettings.EffectsVolume;
        voice.panStereo = pan;
        voice.Play();
        voice.time = start;
    }

    // copies that started just now
    private int CountStarting(AudioClip clip)
    {
        int count = 0;
        foreach (AudioSource voice in voices)
        {
            if (voice.isPlaying && voice.clip == clip && voice.time < 0.04f)
            {
                count++;
            }
        }
        return count;
    }

    // quieter far away, left or right
    private void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float start = 0f)
    {
        Vector3 offset = position - gatherer.transform.position;
        float distance = Mathf.Clamp01(offset.magnitude / hearingDistance);
        PlayClip(clip, true, volume * (1f - 0.85f * distance), SideOf(offset), start);
    }

    // negative is left, positive is right
    private float SideOf(Vector3 offset)
    {
        float side = Vector3.Dot(offset, cameraTransform.right) / hearingDistance;
        return Mathf.Clamp(side * 1.5f, -0.8f, 0.8f);
    }

    // silent, or the first to end
    private AudioSource FreeVoice()
    {
        AudioSource best = voices[0];
        float shortest = float.MaxValue;
        foreach (AudioSource voice in voices)
        {
            if (!voice.isPlaying)
            {
                return voice;
            }
            float left = voice.clip.length - voice.time;
            if (left < shortest)
            {
                shortest = left;
                best = voice;
            }
        }
        return best;
    }

    // event handlers

    private void OnWorkStarted(ResourceType type, float seconds)
    {
        if (PlayerGatherer.IsHard(type))
        {
            PlayClip(attackClip, true, 0.6f);
        }
    }

    private void OnGathered(ResourceType type)
    {
        PlayClip(ClipFor(type));
    }

    private void OnResourceDepleted(ResourceNode node)
    {
        if (node == null)
        {
            return;
        }

        if (node.Type == ResourceType.Stone || node.Type == ResourceType.Iron)
        {
            PlayAt(stoneDepletedClip, node.transform.position, stoneDepletedVolume);
        }
        else if (node.Type == ResourceType.Wood)
        {
            PlayAt(woodDepletedClip, node.transform.position, 1f, woodDepletedStart);
        }
    }

    private void OnResourceRegrew(ResourceNode node)
    {
        // only near the player
        if (Vector3.Distance(node.transform.position, gatherer.transform.position) < hearingDistance * 0.5f)
        {
            PlayAt(regrewClip, node.transform.position);
        }
    }

    private void OnAte(float restored)
    {
        PlayClip(eatClip);
    }

    private void OnRunEnded(DeathCause cause)
    {
        // stop everything except the hurt sound
        if (ambientFadeRoutine != null)
        {
            StopCoroutine(ambientFadeRoutine);
            ambientFadeRoutine = null;
        }
        if (musicSource != null) musicSource.Stop();
        if (dayAmbientSource != null) dayAmbientSource.Stop();
        if (nightAmbientSource != null) nightAmbientSource.Stop();
        foreach (AudioSource loop in fireLoops.Values)
        {
            if (loop != null) loop.Stop();
        }
        foreach (AudioSource voice in voices)
        {
            if (voice.clip != hurtClip) voice.Stop();
        }

        PlayClip(starvedClip, false);
    }

    private void OnStomachGrowled()
    {
        PlayClip(stomachGrowlClip, false);
    }

    // action not possible
    private void OnRefused()
    {
        PlayClip(failClip, false);
    }

    private void OnTakingStep(bool sprinting)
    {
        if (stepClips == null || stepClips.Length == 0)
        {
            return;
        }

        AudioClip clip = stepClips[Random.Range(0, stepClips.Length)];
        PlayClip(clip);
    }

    private void OnExhausted()
    {
        // only one at a time
        if (!System.Array.Exists(voices, voice => voice.isPlaying && voice.clip == exhaustedClip))
        {
            PlayClip(exhaustedClip, false);
        }
    }

    private void OnCrafted(RecipeData recipe)
    {
        PlayClip(recipe.NeedsFire ? cookClip : craftedClip, false);
    }

    // one sound after another
    private void OnPlaced(PieceData piece, int number)
    {
        if (number < placeSounds)
        {
            StartCoroutine(PlayLater(piece.Kind == PieceKind.Stone ? stonePlacedClip : woodClip, number * placeGap));
        }
    }

    private IEnumerator PlayLater(AudioClip clip, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        PlayClip(clip, true, 0.8f);
    }

    private void OnShocked()
    {
        PlayClip(bossSlamClip, true, 0.6f);
    }

    private void OnBlasted(Vector3 middle, float radius)
    {
        PlayClip(burnClip);
        PlayClip(bossSlamClip, true, 0.6f);
    }

    private void OnFireShot()
    {
        PlayAt(torchClip, greatFire.transform.position, 0.5f);
    }

    private void OnFireFed()
    {
        PlayClip(refueledClip, true, 0.7f);
    }

    private void OnFireBitten()
    {
        if (Time.time >= nextBiteTime)
        {
            nextBiteTime = Time.time + biteGap;
            PlayAt(extinguishedClip, greatFire.transform.position, 0.5f);
        }
    }

    // heard everywhere
    private void OnFireLow()
    {
        PlayClip(extinguishedClip, false, 0.4f);
    }

    private void OnStabbed(SpikesPiece spikes)
    {
        PlayAt(monsterHitClip, spikes.transform.position, 0.5f);
    }

    private void OnExploded(Exploder exploder)
    {
        PlayAt(bossSlamClip, exploder.transform.position);
        PlayAt(burnClip, exploder.transform.position);
    }

    private void OnThrownLanded(ThrownThing thing)
    {
        if (thing.IsWeapon)
        {
            PlayAt(thing.IsFire ? burnClip : stoneClip, thing.transform.position, 0.5f);
        }
    }

    private void OnLootTaken(ItemData item)
    {
        PlayClip(fireGrewClip, false);
        PlayClip(parryClip);
    }

    private void OnSwung()
    {
        PlayClip(attackClip);
    }

    private void OnParried(Monster monster)
    {
        PlayClip(parryClip);
    }

    private void OnDamaged()
    {
        PlayClip(hurtClip);
    }

    private void OnBossRoared(Boss boss)
    {
        PlayAt(bossRoarClip, boss.transform.position);
    }

    private void OnBossCharged(Boss boss)
    {
        PlayAt(bossChargeClip, boss.transform.position);
    }

    private void OnBossStepped(Boss boss)
    {
        PlayAt(bossStepClip, boss.transform.position, 0.6f);
    }

    private void OnBossSlammed(Boss boss)
    {
        PlayAt(bossSlamClip, boss.transform.position);
    }

    private void OnBossFell(Boss boss)
    {
        PlayAt(bossHurtClip, boss.transform.position);
    }

    private void OnMonsterGrowled(Monster monster)
    {
        if (monster is Boss || monster.IsElite)
        {
            PlayAt(bossGrowlClip, monster.transform.position);
            return;
        }
        if (Time.time < nextGrowlTime || monsterGrowlClips.Length == 0)
        {
            return;
        }
        nextGrowlTime = Time.time + growlGap;
        PlayAt(monsterGrowlClips[Random.Range(0, monsterGrowlClips.Length)], monster.transform.position);
    }

    private void OnDenStirred(Den den)
    {
        PlayClip(monsterGrowlClips[Random.Range(0, monsterGrowlClips.Length)], true, 0.7f);
    }

    private void OnMonsterHurt(Monster monster)
    {
        PlayClip(monster.WasStunnedWhenHit ? stunnedHitClip : monsterHitClip);
    }

    private void OnMonsterKilled(Monster monster)
    {
        if (monster is Boss)
        {
            PlayClip(stunnedHitClip);
            PlayClip(bossDeathClip, false);
            return;
        }
        if (monster.WasStunnedWhenHit)
        {
            PlayClip(stunnedHitClip);
        }
        PlayClip(monsterDeathClip);
    }

    private void OnMonsterIgnited(Monster monster)
    {
        PlayAt(burnClip, monster.transform.position);
    }

    private void OnTorchLit()
    {
        PlayClip(torchClip);
    }

    private void OnFireGrew()
    {
        PlayClip(fireGrewClip, false);
    }

    private void OnWallHit(Structure wall)
    {
        PlayAt(wall.IsStone ? stoneClip : woodClip, wall.transform.position);
    }

    private void OnWallBroken(Structure wall)
    {
        PlayAt(wall.IsStone ? stoneDepletedClip : wallBrokenClip, wall.transform.position, wall.IsStone ? stoneDepletedVolume : 1f);
    }

    private void OnPickedUp()
    {
        PlayClip(pickupClip);
    }

    private void OnCraftFailed(RecipeData recipe)
    {
        PlayClip(failClip, false);
    }

    private void OnFireLit(Campfire fire)
    {
        fireLoops[fire].Play();
    }

    private void OnFireExtinguished(Campfire fire)
    {
        fireLoops[fire].Stop();
        PlayClip(extinguishedClip, false, 0.7f); // heard everywhere
    }

    private void OnNightSurvived(int nights)
    {
        PlayClip(wonClip, false, 0.55f);
    }

    // crickets start at dusk
    private void OnPhaseChanged(DayPhase phase)
    {
        if (phase != DayPhase.Dusk)
        {
            return;
        }

        CrossfadeAmbient(nightAmbientSource, dayAmbientSource);
    }

    private void OnDayStarted()
    {
        CrossfadeAmbient(dayAmbientSource, nightAmbientSource);
    }

    private void CrossfadeAmbient(AudioSource to, AudioSource from)
    {
        if (to == null || to.clip == null)
        {
            return;
        }
        if (!to.isPlaying)
        {
            to.volume = 0f;
            to.Play();
        }

        if (ambientFadeRoutine != null)
        {
            StopCoroutine(ambientFadeRoutine);
        }
        ambientFadeRoutine = StartCoroutine(FadeAmbient(to, from));
    }

    private IEnumerator FadeAmbient(AudioSource to, AudioSource from)
    {
        float toStart = to.volume;
        float fromStart = from != null ? from.volume : 0f;
        float elapsed = 0f;
        while (elapsed < ambientFadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / ambientFadeSeconds);
            to.volume = Mathf.Lerp(toStart, AmbientLevel, t);
            if (from != null)
            {
                from.volume = Mathf.Lerp(fromStart, 0f, t);
            }
            yield return null;
        }

        to.volume = AmbientLevel;
        if (from != null)
        {
            // silent clips would keep running
            from.volume = 0f;
            from.Stop();
        }
        ambientFadeRoutine = null;
    }

    private AudioClip ClipFor(ResourceType type)
    {
        switch (type)
        {
            case ResourceType.Wood:
                return woodClip;
            case ResourceType.Stone:
                return stoneClip;
            case ResourceType.Berries:
                return berriesClip;
            case ResourceType.Mushroom:
                return mushroomClip;
            case ResourceType.Iron:
                return ironClip;
            default:
                return null;
        }
    }
}
