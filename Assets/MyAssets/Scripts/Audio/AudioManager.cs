using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("---Audio Sources---")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource SFXSource;

    [Header("---Music Clips---")]
    [Tooltip("Shuffled and played one after another")]
    [SerializeField] private AudioClip[] backgroundTracks;
    [SerializeField] private AudioClip bossMusic;
    [Tooltip("Plays during the coin flip and the ambush fight")]
    [SerializeField] private AudioClip ambushMusic;

    [Header("---SFX Clips---")]
    [SerializeField] private AudioClip slotReelSpin;
    [Tooltip("Plays once when the player starts a spin")]
    [SerializeField] private AudioClip slotSpinStart;
    [Tooltip("Plays each time a reel stops")]
    [SerializeField] private AudioClip slotReelStop;
    [Tooltip("Item icon pops up (combat, room or reward)")]
    [SerializeField] private AudioClip itemPop;
    [Tooltip("Major item slams onto the screen")]
    [SerializeField] private AudioClip itemSlam;
    [Tooltip("Plays during the reveal build-up (loops) and stops when the item is revealed")]
    [SerializeField] private AudioClip itemRevealBuildUp;
    [Tooltip("Plays each time the charge reaches a rarity stage: Common, Rare, Epic, Legendary, Mythic")]
    [SerializeField] private AudioClip[] itemRevealPowerUp;
    [Tooltip("Plays when the item is fully revealed, per rarity: Common, Rare, Epic, Legendary, Mythic (missing ones fall back to the item pop)")]
    [SerializeField] private AudioClip[] itemReveal;
    [Tooltip("Jackpot hit; pitch rises with the number of jackpots in the attack")]
    [SerializeField] private AudioClip jackpot;
    [Tooltip("Perfect parry")]
    [SerializeField] private AudioClip parryPerfect;
    [Tooltip("Good parry")]
    [SerializeField] private AudioClip parryGood;
    [SerializeField] private AudioClip parryFail;
    [Header("---Extra SFX Clips---")]
    [SerializeField] private AudioClip partyDeath;
    [SerializeField] private AudioClip enemyDeath;
    [Tooltip("Any healing (party or enemy)")]
    [SerializeField] private AudioClip heal;
    [Tooltip("An attack misses")]
    [SerializeField] private AudioClip attackMiss;
    [Tooltip("An enemy attack is dodged")]
    [SerializeField] private AudioClip dodge;
    [SerializeField] private AudioClip skipTurn;
    [Tooltip("Gold counter starts counting up")]
    [SerializeField] private AudioClip goldGain;
    [Tooltip("Battle won, as the reward rain starts")]
    [SerializeField] private AudioClip victory;
    [SerializeField] private AudioClip defeat;
    [Tooltip("A party card is dropped in a new attack order position")]
    [SerializeField] private AudioClip partyReorder;
    [SerializeField] private AudioClip slotResultShown;
    [SerializeField] private AudioClip playerAttack;
    [SerializeField] private AudioClip enemyAttack;
    [SerializeField] private AudioClip playerHurt;
    [SerializeField] private AudioClip enemyHurt;
    [SerializeField] private AudioClip buyItem;
    [SerializeField] private AudioClip enterRoom;
    [SerializeField] private AudioClip exitRoom;
    [SerializeField] private AudioClip enemyWheelSpin;
    [SerializeField] private AudioClip enemyWheelResult;
    [SerializeField] private AudioClip spinReady;

    private readonly System.Collections.Generic.List<AudioClip> queue = new System.Collections.Generic.List<AudioClip>();
    private AudioClip lastPlayed;
    private bool playlistActive;
    private AudioSource wheelSource;
    private AudioSource jackpotSource;
    private AudioSource spinSource;
    private int lastHealFrame = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        ResumePlaylist();
    }

    private void Update()
    {
        if (playlistActive && !musicSource.isPlaying && Application.isFocused)
            PlayNextTrack();
    }

    // Starts the shuffled playlist, or does nothing if it is already running
    public void ResumePlaylist()
    {
        var tracks = CurrentTracks;
        if (playlistActive || tracks == null || tracks.Length == 0) return;
        playlistActive = true;
        PlayNextTrack();
    }

    // Floor playlist, falls back to the default tracks when a floor has none
    private AudioClip[] floorTracks;
    private AudioClip[] CurrentTracks => floorTracks != null && floorTracks.Length > 0 ? floorTracks : backgroundTracks;

    // Restarts the playlist with the given floor's tracks
    public void SetFloorPlaylist(AudioClip[] tracks)
    {
        floorTracks = tracks;
        queue.Clear();
        playlistActive = false;
        musicSource.Stop();
        ResumePlaylist();
    }

    // Room music (boss, shop, ...) falls back to the playlist when no clip is set
    public void PlayRoomMusic(AudioClip clip)
    {
        if (clip != null) PlayLooped(clip);
        else ResumePlaylist();
    }

    public void PlayBossMusic() => PlayLooped(bossMusic);

    public void PlayAmbushMusic() => PlayLooped(ambushMusic);

    public void PlayRandomSFX(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return;
        PlaySFX(clips[Random.Range(0, clips.Length)]);
    }

    private void PlayLooped(AudioClip clip)
    {
        if (clip == null) return;
        playlistActive = false;
        musicSource.Stop();
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.Play();
    }

    // Each track plays once per shuffle; no immediate repeat across reshuffles
    private void PlayNextTrack()
    {
        if (queue.Count == 0)
        {
            queue.AddRange(CurrentTracks);
            for (int i = queue.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (queue[i], queue[j]) = (queue[j], queue[i]);
            }
            if (queue.Count > 1 && queue[queue.Count - 1] == lastPlayed)
                (queue[0], queue[queue.Count - 1]) = (queue[queue.Count - 1], queue[0]);
        }

        lastPlayed = queue[queue.Count - 1];
        queue.RemoveAt(queue.Count - 1);
        if (lastPlayed == null) return;
        musicSource.clip = lastPlayed;
        musicSource.loop = false;
        musicSource.Play();
    }

    //Play a specific music clip
    public void PlayMusic(AudioClip clip)
    {
        if (clip != null)
        {
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    //Play a specific SFX clip
    public void PlaySFX(AudioClip clip)
    {
        if (clip != null)
        {
            SFXSource.PlayOneShot(clip);
        }
    }

    // Own source so the spin sound can be cut off the moment the reel lands
    public void PlaySlotReelSpin()
    {
        if (slotReelSpin == null) return;
        if (spinSource == null)
        {
            spinSource = gameObject.AddComponent<AudioSource>();
            spinSource.playOnAwake = false;
            spinSource.outputAudioMixerGroup = SFXSource.outputAudioMixerGroup;
            spinSource.volume = SFXSource.volume;
        }
        spinSource.clip = slotReelSpin;
        spinSource.Play();
    }

    public void StopSlotReelSpin()
    {
        if (spinSource != null) spinSource.Stop();
    }

    public void PlaySlotSpinStart() => PlaySFX(slotSpinStart);
    public void PlayParryFail() => PlaySFX(parryFail);
    public void PlayPartyDeath() => PlaySFX(partyDeath);
    public void PlayEnemyDeath() => PlaySFX(enemyDeath);
    public void PlayAttackMiss() => PlaySFX(attackMiss);
    public void PlayDodge() => PlaySFX(dodge);
    public void PlaySkipTurn() => PlaySFX(skipTurn);
    public void PlayGoldGain() => PlaySFX(goldGain);
    public void PlayVictory() => PlaySFX(victory);
    public void PlayDefeat() => PlaySFX(defeat);
    public void PlayPartyReorder() => PlaySFX(partyReorder);

    // Several members can heal in the same frame (room heals), so only one sound per frame
    public void PlayHeal()
    {
        if (Time.frameCount == lastHealFrame) return;
        lastHealFrame = Time.frameCount;
        PlaySFX(heal);
    }
    public void PlaySlotReelStop() => PlaySFX(slotReelStop);
    public void PlayItemPop() => PlaySFX(itemPop);
    public void PlayItemSlam() => PlaySFX(itemSlam);
    public void PlayParryPerfect() => PlaySFX(parryPerfect);
    public void PlayParryGood() => PlaySFX(parryGood);

    // Own source so the raised pitch doesn't affect other sounds
    public void PlayJackpot(int count)
    {
        if (jackpot == null) return;
        var theme = UITheme.Instance;
        if (jackpotSource == null)
        {
            jackpotSource = gameObject.AddComponent<AudioSource>();
            jackpotSource.playOnAwake = false;
            if (SFXSource != null) jackpotSource.outputAudioMixerGroup = SFXSource.outputAudioMixerGroup;
        }
        int steps = Mathf.Min(Mathf.Max(1, count), Mathf.Max(1, theme.JackpotPitchMaxCount)) - 1;
        jackpotSource.pitch = theme.JackpotPitchBase + theme.JackpotPitchStep * steps;
        jackpotSource.PlayOneShot(jackpot, SFXSource != null ? SFXSource.volume : 1f);
    }

    private AudioSource revealSource;

    // Build-up loop on its own source so it can be cut the moment the item is revealed
    public void PlayItemRevealBuildUp()
    {
        if (itemRevealBuildUp == null) return;
        if (revealSource == null)
        {
            revealSource = gameObject.AddComponent<AudioSource>();
            revealSource.playOnAwake = false;
            revealSource.outputAudioMixerGroup = SFXSource.outputAudioMixerGroup;
            revealSource.volume = SFXSource.volume;
        }
        revealSource.clip = itemRevealBuildUp;
        revealSource.loop = true;
        revealSource.Play();
    }

    public void PlayItemRevealPowerUp(Rarity stage)
    {
        int i = (int)stage;
        if (itemRevealPowerUp != null && i < itemRevealPowerUp.Length) PlaySFX(itemRevealPowerUp[i]);
    }

    // Final reveal sound for the item's rarity
    public void PlayItemReveal(Rarity rarity)
    {
        int i = (int)rarity;
        AudioClip clip = itemReveal != null && i < itemReveal.Length ? itemReveal[i] : null;
        PlaySFX(clip != null ? clip : itemPop);
    }

    public void StopItemReveal()
    {
        if (revealSource != null) revealSource.Stop();
    }
    public void PlaySlotResultShown() => PlaySFX(slotResultShown);
    public void PlayPlayerAttack() => PlaySFX(playerAttack);
    public void PlayEnemyAttack() => PlaySFX(enemyAttack);

    // Own random clip when the character/enemy has any, otherwise the generic one
    public void PlayPlayerAttack(AudioClip[] own)
    {
        if (own != null && own.Length > 0) PlayRandomSFX(own);
        else PlayPlayerAttack();
    }

    public void PlayEnemyAttack(AudioClip[] own)
    {
        if (own != null && own.Length > 0) PlayRandomSFX(own);
        else PlayEnemyAttack();
    }
    public void PlayPlayerHurt() => PlaySFX(playerHurt);
    public void PlayEnemyHurt() => PlaySFX(enemyHurt);
    public void PlayBuyItem() => PlaySFX(buyItem);
    public void PlayEnterRoom() => PlaySFX(enterRoom);
    public void PlayExitRoom() => PlaySFX(exitRoom);
    // Own source so the spin sound can be cut off the moment the wheel lands
    public void PlayEnemyWheelSpin()
    {
        if (enemyWheelSpin == null) return;
        if (wheelSource == null)
        {
            wheelSource = gameObject.AddComponent<AudioSource>();
            wheelSource.playOnAwake = false;
            wheelSource.outputAudioMixerGroup = SFXSource.outputAudioMixerGroup;
            wheelSource.volume = SFXSource.volume;
        }
        wheelSource.clip = enemyWheelSpin;
        wheelSource.Play();
    }

    public void StopEnemyWheelSpin()
    {
        if (wheelSource != null) wheelSource.Stop();
    }
    public void PlayEnemyWheelResult() => PlaySFX(enemyWheelResult);
    public void PlaySpinReady() => PlaySFX(spinReady);
}