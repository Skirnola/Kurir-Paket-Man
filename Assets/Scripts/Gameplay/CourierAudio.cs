using UnityEngine;

[DefaultExecutionOrder(-150)]
public sealed class CourierAudio : MonoBehaviour
{
    public static CourierAudio Instance { get; private set; }
    [SerializeField] private AudioClip buttonClick, buttonHover, deliverySuccess, menuMusic;
    [SerializeField] private AudioClip[] gameplayMusic;
    [SerializeField] private AudioSource musicSource, effectsSource;
    [SerializeField] private AudioLowPassFilter musicFilter;
    private bool gameplay;
    private bool initialized;
    private int lastSong = -1;
    public int CurrentSongIndex => lastSong;
    public AudioSource MusicSource => musicSource;
    public float PauseCutoff => musicFilter.cutoffFrequency;
    private void Awake() { Instance = this; }
    private void Update()
    {
        var flow = CourierGameFlow.Instance;
        if (flow == null) return;
        bool inGame = flow.State != CourierGameFlow.GameState.Menu;
        if (!initialized || inGame != gameplay)
        {
            gameplay = inGame;
            initialized = true;
            musicSource.Stop();
            if (gameplay) NextGameplaySong();
            else { musicSource.clip = menuMusic; musicSource.loop = true; musicSource.Play(); }
        }
        else if (gameplay && !musicSource.isPlaying) NextGameplaySong();
        bool paused = flow.State == CourierGameFlow.GameState.Paused;
        float blend = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
        musicSource.volume = Mathf.Lerp(musicSource.volume, paused ? .16f : .48f, blend);
        musicFilter.cutoffFrequency = Mathf.Lerp(musicFilter.cutoffFrequency, paused ? 900f : 22000f, blend);
    }
    public void NextGameplaySong()
    {
        if (gameplayMusic == null || gameplayMusic.Length == 0) return;
        int next = gameplayMusic.Length == 1 ? 0 : Random.Range(0, gameplayMusic.Length - (lastSong < 0 ? 0 : 1));
        if (lastSong >= 0 && gameplayMusic.Length > 1 && next >= lastSong) next++;
        lastSong = next;
        musicSource.clip = gameplayMusic[next];
        // Loop the playlist; an individual track must finish so a different one can follow.
        musicSource.loop = false;
        musicSource.Play();
    }
    public void PlayClick() { if (buttonClick != null) effectsSource.PlayOneShot(buttonClick, .8f); }
    public void PlayHover() { if (buttonHover != null) effectsSource.PlayOneShot(buttonHover, .4f); }
    public void PlayDeliverySuccess() { if (deliverySuccess != null) effectsSource.PlayOneShot(deliverySuccess, .85f); }
    private void OnDestroy() { if (Instance == this) Instance = null; }
}
