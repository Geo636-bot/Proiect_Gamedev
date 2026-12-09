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

    void OnEnable()
    {
        Subscribe();
    }

    void OnDisable()
    {
        Unsubscribe();
    }

    void Start()
    {
        if (musicSource != null && backgroundMusic != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.loop = true;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        ConfigureAmbient();
    }

    private void Subscribe()
    {
        if (gatherer == null)
        {
            gatherer = FindAnyObjectByType<PlayerGatherer>();
        }
        if (gatherer != null)
        {
            gatherer.Gathered += OnGathered;
        }

        PlayerHunger hunger = FindAnyObjectByType<PlayerHunger>();
        if (hunger != null)
        {
            hunger.Ate += OnAte;
            hunger.Starved += OnStarved;
            hunger.HungerDroppedBelowQuarter += OnHungerDroppedBelowQuarter;
        }

        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null)
        {
            movement.TakingStep += OnTakingStep;
            movement.Exhausted += OnExhausted;
        }

        CampfireCrafter crafter = FindAnyObjectByType<CampfireCrafter>();
        if (crafter != null)
        {
            crafter.CampfireCrafted += OnCampfireCrafted;
            crafter.CampfireRefueled += OnCampfireRefueled;
            crafter.CampfireFailed += OnCampfireFailed;
        }

        DayNightCycle cycle = FindAnyObjectByType<DayNightCycle>();
        if (cycle != null)
        {
            cycle.NightStarted += OnNightStarted;
            cycle.DayStarted += OnDayStarted;
        }

        ResourceNode.Depleted += OnResourceDepleted;
        ResourceNode.Regrew += OnResourceRegrew;

        foreach (Campfire fire in FindObjectsByType<Campfire>())
        {
            SubscribeToCampfire(fire);
        }
    }

    private void Unsubscribe()
    {
        if (gatherer != null)
        {
            gatherer.Gathered -= OnGathered;
        }

        PlayerHunger hunger = FindAnyObjectByType<PlayerHunger>();
        if (hunger != null)
        {
            hunger.Ate -= OnAte;
            hunger.Starved -= OnStarved;
            hunger.HungerDroppedBelowQuarter -= OnHungerDroppedBelowQuarter;
        }

        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null)
        {
            movement.TakingStep -= OnTakingStep;
            movement.Exhausted -= OnExhausted;
        }

        CampfireCrafter crafter = FindAnyObjectByType<CampfireCrafter>();
        if (crafter != null)
        {
            crafter.CampfireCrafted -= OnCampfireCrafted;
            crafter.CampfireRefueled -= OnCampfireRefueled;
            crafter.CampfireFailed -= OnCampfireFailed;
        }

        DayNightCycle cycle = FindAnyObjectByType<DayNightCycle>();
        if (cycle != null)
        {
            cycle.NightStarted -= OnNightStarted;
            cycle.DayStarted -= OnDayStarted;
        }

        ResourceNode.Depleted -= OnResourceDepleted;
        ResourceNode.Regrew -= OnResourceRegrew;

        foreach (Campfire fire in FindObjectsByType<Campfire>())
        {
            UnsubscribeFromCampfire(fire);
        }
    }

    private void SubscribeToCampfire(Campfire fire)
    {
        fire.Lit += OnFireLit;
        fire.Extinguished += OnFireExtinguished;
    }

    private void UnsubscribeFromCampfire(Campfire fire)
    {
        fire.Lit -= OnFireLit;
        fire.Extinguished -= OnFireExtinguished;
    }

    private void ConfigureAmbient()
    {
        if (dayAmbientSource != null && dayAmbientClip != null)
        {
            dayAmbientSource.clip = dayAmbientClip;
            dayAmbientSource.loop = true;
            dayAmbientSource.volume = ambientVolume;
            dayAmbientSource.Play();
        }
        if (nightAmbientSource != null && nightAmbientClip != null)
        {
            nightAmbientSource.clip = nightAmbientClip;
            nightAmbientSource.loop = true;
            nightAmbientSource.volume = 0f; // fade in at night
            nightAmbientSource.Play();
        }
    }

    // ----- helpers -----

    private void PlayClip(AudioClip clip, bool varyPitch = true)
    {
        if (clip == null || sfxSource == null)
        {
            return;
        }

        sfxSource.pitch = varyPitch ? Random.Range(pitchRange.x, pitchRange.y) : 1f;
        sfxSource.PlayOneShot(clip);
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

        AudioClip clip = node.Type == ResourceType.Stone ? stoneDepletedClip : woodDepletedClip;
        PlayClip(clip, false);
    }

    private void OnResourceRegrew(ResourceNode node)
    {
        PlayClip(regrewClip, false);
    }

    private void OnAte(float restored)
    {
        PlayClip(eatClip);
    }

    private void OnStarved()
    {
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
            SubscribeToCampfire(fire);
            if (fire.IsLit)
            {
                StartFireLoop(fire);
            }
        }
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
        loopSource.volume = fireLoopVolume;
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
        if (musicSource != null && nightMusic != null)
        {
            musicSource.clip = nightMusic;
            musicSource.Play();
        }

        CrossfadeAmbient(nightAmbientSource, dayAmbientSource);
    }

    private void OnDayStarted()
    {
        if (musicSource != null && backgroundMusic != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.Play();
        }

        CrossfadeAmbient(dayAmbientSource, nightAmbientSource);
    }

    private void CrossfadeAmbient(AudioSource to, AudioSource from)
    {
        if (to == null)
        {
            return;
        }
        if (!to.isPlaying)
        {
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
        float start = Time.time;
        while (Time.time - start < ambientFadeSeconds)
        {
            float t = Mathf.Clamp01((Time.time - start) / ambientFadeSeconds);
            if (to != null)
            {
                to.volume = Mathf.Lerp(0f, ambientVolume, t);
            }
            if (from != null)
            {
                from.volume = Mathf.Lerp(ambientVolume, 0f, t);
            }
            yield return null;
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
