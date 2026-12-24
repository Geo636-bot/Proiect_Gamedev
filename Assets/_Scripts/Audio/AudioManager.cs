using System.Collections;
using UnityEngine;

// central sound hub: music, gather feedback, resource depletion/regrow, campfire and day/night sounds.
// subscribes to existing gameplay events and plays the matching clip on the SFX source.
public class AudioManager : MonoBehaviour
{
    [Header("Audio sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Music")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.45f;
    [SerializeField] private AudioClip nightMusic;      // optional: tense music at night

    [Header("Gather sounds")]
    [SerializeField] private AudioClip woodClip;
    [SerializeField] private AudioClip stoneClip;
    [SerializeField] private AudioClip berriesClip;
    [SerializeField] private Vector2 pitchRange = new Vector2(0.92f, 1.08f);

    [Header("Resource feedback")]
    [SerializeField] private AudioClip woodDepletedClip;  // tree falls
    [SerializeField] private AudioClip stoneDepletedClip; // rock breaks
    [SerializeField, Range(0f, 1f)] private float stoneDepletedVolume = 0.25f;
    [SerializeField] private AudioClip regrewClip;        // bush grows berries back

    [Header("Campfire")]
    [SerializeField] private AudioClip craftedClip;     // campfire placed
    [SerializeField] private AudioClip refueledClip;    // wood added to fire
    [SerializeField] private AudioClip fireLoopClip;    // crackling loop (3D, on the fire)
    [SerializeField] private AudioClip extinguishedClip;// fire burns out
    [SerializeField, Range(0f, 1f)] private float fireLoopVolume = 0.8f;

    [Header("Player state")]
    [SerializeField] private AudioClip eatClip;         // eat a berry
    [SerializeField] private AudioClip starvedClip;     // game over (died of hunger)
    [SerializeField] private AudioClip[] stepClips;     // multiple for variation (walk/sprint)
    [SerializeField] private AudioClip exhaustedClip;   // heavy breathing when sprinting out
    [SerializeField] private AudioClip stomachGrowlClip;// low hunger

    [Header("Fighting")]
    [SerializeField] private AudioClip attackClip;
    [SerializeField] private AudioClip hurtClip;
    [SerializeField] private AudioClip[] monsterGrowlClips;
    [SerializeField] private float growlGap = 1.5f; // so many monsters dont growl at once
    [SerializeField] private AudioClip monsterHitClip;
    [SerializeField] private AudioClip monsterDeathClip;
    [SerializeField] private AudioClip wonClip;

    [Header("Action failure")]
    [SerializeField] private AudioClip failClip;        // can't craft / refuel / spot blocked

    [Header("Ambient day / night")]
    [SerializeField] private AudioSource dayAmbientSource;
    [SerializeField] private AudioSource nightAmbientSource;
    [SerializeField] private AudioClip dayAmbientClip;
    [SerializeField] private AudioClip nightAmbientClip;
    [SerializeField] private float ambientFadeSeconds = 1.5f;
    [SerializeField, Range(0f, 1f)] private float ambientVolume = 0.35f;

    [Header("References")]
    [SerializeField] private PlayerGatherer gatherer;

    private Coroutine ambientFadeRoutine;
    private float nextGrowlTime;

    // cached so we unsubscribe from exactly what we subscribed to
    private PlayerHunger hunger;
    private PlayerMovement movement;
    private CampfireCrafter crafter;
    private SpearCrafter spearCrafter;
    private PlayerAttack attack;
    private PlayerHealth health;
    private SurvivalGoal goal;
    private DayNightCycle cycle;
    private bool started;
    private bool subscribed;
    private readonly System.Collections.Generic.HashSet<Campfire> trackedFires = new System.Collections.Generic.HashSet<Campfire>();

    // PlayerHunger, CampfireCrafter and DayNightCycle are added at runtime by
    // SurvivalSystemsBootstrap (SceneManager.sceneLoaded), which runs AFTER OnEnable
    // but BEFORE Start. So the first subscription must happen in Start, not OnEnable.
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

    private float AmbientLevel => ambientVolume * GameSettings.EffectsVolume;
    private float FireLoopLevel => fireLoopVolume * GameSettings.EffectsVolume;

    private void ApplyVolumes()
    {
        if (musicSource != null) musicSource.volume = musicVolume * GameSettings.MusicVolume;
        if (sfxSource != null) sfxSource.volume = GameSettings.EffectsVolume;

        bool night = cycle != null && cycle.IsNight;
        AudioSource ambient = night ? nightAmbientSource : dayAmbientSource;
        if (ambientFadeRoutine == null && ambient != null) ambient.volume = AmbientLevel;

        foreach (Campfire fire in trackedFires)
        {
            AudioSource loop = fire != null ? fire.GetComponent<AudioSource>() : null;
            if (loop != null) loop.volume = FireLoopLevel;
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
            gatherer.Gathered += OnGathered;
        }

        hunger = FindAnyObjectByType<PlayerHunger>();
        if (hunger != null)
        {
            hunger.Ate += OnAte;
            hunger.HungerDroppedBelowQuarter += OnHungerDroppedBelowQuarter;
        }

        movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null)
        {
            movement.TakingStep += OnTakingStep;
            movement.Exhausted += OnExhausted;
        }

        crafter = FindAnyObjectByType<CampfireCrafter>();
        if (crafter != null)
        {
            crafter.CampfireCrafted += OnCampfireCrafted;
            crafter.CampfireRefueled += OnCampfireRefueled;
            crafter.CampfireFailed += OnCampfireFailed;
        }

        spearCrafter = FindAnyObjectByType<SpearCrafter>();
        if (spearCrafter != null)
        {
            spearCrafter.Crafted += OnSpearCrafted;
            spearCrafter.Failed += OnCampfireFailed;
        }

        attack = FindAnyObjectByType<PlayerAttack>();
        if (attack != null)
        {
            attack.Swung += OnSwung;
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
        }

        cycle = FindAnyObjectByType<DayNightCycle>();
        if (cycle != null)
        {
            cycle.NightStarted += OnNightStarted;
            cycle.DayStarted += OnDayStarted;
        }

        ResourceNode.Depleted += OnResourceDepleted;
        ResourceNode.Regrew += OnResourceRegrew;
        Monster.Growled += OnMonsterGrowled;
        Monster.Hurt += OnMonsterHurt;
        Monster.Killed += OnMonsterKilled;
        GameSettings.Changed += ApplyVolumes;

        foreach (Campfire fire in FindObjectsByType<Campfire>())
        {
            SubscribeToCampfire(fire);
        }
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
            gatherer.Gathered -= OnGathered;
        }

        if (hunger != null)
        {
            hunger.Ate -= OnAte;
            hunger.HungerDroppedBelowQuarter -= OnHungerDroppedBelowQuarter;
        }

        if (movement != null)
        {
            movement.TakingStep -= OnTakingStep;
            movement.Exhausted -= OnExhausted;
        }

        if (crafter != null)
        {
            crafter.CampfireCrafted -= OnCampfireCrafted;
            crafter.CampfireRefueled -= OnCampfireRefueled;
            crafter.CampfireFailed -= OnCampfireFailed;
        }

        if (spearCrafter != null)
        {
            spearCrafter.Crafted -= OnSpearCrafted;
            spearCrafter.Failed -= OnCampfireFailed;
        }

        if (attack != null)
        {
            attack.Swung -= OnSwung;
        }

        if (health != null)
        {
            health.Damaged -= OnDamaged;
        }

        if (goal != null)
        {
            goal.Ended -= OnRunEnded;
        }

        if (cycle != null)
        {
            cycle.NightStarted -= OnNightStarted;
            cycle.DayStarted -= OnDayStarted;
        }

        ResourceNode.Depleted -= OnResourceDepleted;
        ResourceNode.Regrew -= OnResourceRegrew;
        Monster.Growled -= OnMonsterGrowled;
        Monster.Hurt -= OnMonsterHurt;
        Monster.Killed -= OnMonsterKilled;
        GameSettings.Changed -= ApplyVolumes;

        foreach (Campfire fire in trackedFires)
        {
            if (fire != null)
            {
                fire.Lit -= OnFireLit;
                fire.Extinguished -= OnFireExtinguished;
            }
        }
        trackedFires.Clear();
    }

    // returns true only the first time a fire is seen (avoids double sounds)
    private bool SubscribeToCampfire(Campfire fire)
    {
        if (fire == null || !trackedFires.Add(fire))
        {
            return false;
        }
        fire.Lit += OnFireLit;
        fire.Extinguished += OnFireExtinguished;
        return true;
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

        // start only the ambient that matches the current phase
        bool night = cycle != null && cycle.IsNight;
        AudioSource active = night ? nightAmbientSource : dayAmbientSource;
        if (active != null && active.clip != null)
        {
            active.volume = AmbientLevel;
            active.Play();
        }
    }

    // ----- helpers -----

    private void PlayClip(AudioClip clip, bool varyPitch = true, float volume = 1f)
    {
        if (clip == null || sfxSource == null)
        {
            return;
        }

        sfxSource.pitch = varyPitch ? Random.Range(pitchRange.x, pitchRange.y) : 1f;
        sfxSource.PlayOneShot(clip, volume);
    }

    // ----- event handlers -----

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

        if (node.Type == ResourceType.Stone)
        {
            PlayClip(stoneDepletedClip, false, stoneDepletedVolume);
        }
        else
        {
            PlayClip(woodDepletedClip, false);
        }
    }

    private void OnResourceRegrew(ResourceNode node)
    {
        PlayClip(regrewClip, false);
    }

    private void OnAte(float restored)
    {
        PlayClip(eatClip);
    }

    private void OnRunEnded(bool won)
    {
        if (won)
        {
            PlayClip(wonClip, false);
            return;
        }

        // silence everything else so the last sound is clearly heard
        if (ambientFadeRoutine != null)
        {
            StopCoroutine(ambientFadeRoutine);
            ambientFadeRoutine = null;
        }
        if (musicSource != null) musicSource.Stop();
        if (dayAmbientSource != null) dayAmbientSource.Stop();
        if (nightAmbientSource != null) nightAmbientSource.Stop();
        foreach (Campfire fire in trackedFires)
        {
            AudioSource loop = fire != null ? fire.GetComponent<AudioSource>() : null;
            if (loop != null) loop.Stop();
        }

        if (sfxSource != null)
        {
            sfxSource.Stop(); // cut footsteps / breathing still playing
        }
        PlayClip(starvedClip, false);
    }

    private void OnHungerDroppedBelowQuarter()
    {
        PlayClip(stomachGrowlClip, false);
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
        PlayClip(exhaustedClip, false);
    }

    private void OnCampfireCrafted()
    {
        PlayClip(craftedClip, false);

        // a freshly crafted fire is already lit, so "Lit" never fires on it —
        // find the new fire(s) and start their crackling loop directly
        foreach (Campfire fire in FindObjectsByType<Campfire>())
        {
            if (SubscribeToCampfire(fire) && fire.IsLit)
            {
                StartFireLoop(fire);
            }
        }
    }

    private void OnSpearCrafted()
    {
        PlayClip(craftedClip, false);
    }

    private void OnSwung()
    {
        PlayClip(attackClip);
    }

    private void OnDamaged()
    {
        PlayClip(hurtClip);
    }

    private void OnMonsterGrowled(Monster monster)
    {
        if (Time.time < nextGrowlTime || monsterGrowlClips.Length == 0)
        {
            return;
        }
        nextGrowlTime = Time.time + growlGap;
        PlayClip(monsterGrowlClips[Random.Range(0, monsterGrowlClips.Length)]);
    }

    private void OnMonsterHurt(Monster monster)
    {
        PlayClip(monsterHitClip);
    }

    private void OnMonsterKilled(Monster monster)
    {
        PlayClip(monsterDeathClip);
    }

    private void OnCampfireRefueled()
    {
        PlayClip(refueledClip, false);
    }

    private void OnCampfireFailed()
    {
        PlayClip(failClip, false);
    }

    private void OnFireLit(Campfire fire)
    {
        StartFireLoop(fire);
    }

    private void StartFireLoop(Campfire fire)
    {
        if (fireLoopClip == null || fire == null)
        {
            return;
        }

        // dedicated 3D loop source on the fire so it crackles in position
        AudioSource loopSource = fire.GetComponent<AudioSource>();
        if (loopSource == null)
        {
            loopSource = fire.gameObject.AddComponent<AudioSource>();
            loopSource.spatialBlend = 1f;
            loopSource.loop = true;
            loopSource.playOnAwake = false;
        }

        loopSource.clip = fireLoopClip;
        loopSource.volume = FireLoopLevel;
        loopSource.Play();
    }

    private void OnFireExtinguished(Campfire fire)
    {
        AudioSource loopSource = fire.GetComponent<AudioSource>();
        if (loopSource != null)
        {
            loopSource.Stop();
        }

        PlayClip(extinguishedClip, false);
    }

    private void OnNightStarted()
    {
        if (musicSource != null && nightMusic != null && musicSource.clip != nightMusic)
        {
            musicSource.clip = nightMusic;
            musicSource.Play();
        }

        CrossfadeAmbient(nightAmbientSource, dayAmbientSource);
    }

    private void OnDayStarted()
    {
        if (musicSource != null && backgroundMusic != null && musicSource.clip != backgroundMusic)
        {
            musicSource.clip = backgroundMusic;
            musicSource.Play();
        }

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
            // really stop it, otherwise a long clip keeps running in the background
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
            default:
                return null;
        }
    }
}
