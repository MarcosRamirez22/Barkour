using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Scene audio defaults to SFX unless explicitly marked as music.
public sealed class MenuAudioSettings : MonoBehaviour
{
    public bool music;
    [SerializeField, Min(0f)] private float fadeInDuration;
    private AudioSource source;
    private float authoredVolume;
    private float fadeGain = 1f;
    private bool fadeOverridden;
    public static float Master => PlayerPrefs.GetFloat("Barkour.Audio.Master", 1f);
    public static float Music => PlayerPrefs.GetFloat("Barkour.Audio.Music", .7f);
    public static float Sfx => PlayerPrefs.GetFloat("Barkour.Audio.Sfx", 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneLoaded += SceneLoaded;
        AudioListener.volume = Master;
    }
    private static void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var audioSource in root.GetComponentsInChildren<AudioSource>(true))
                if (!audioSource.TryGetComponent<MenuAudioSettings>(out _))
                    audioSource.gameObject.AddComponent<MenuAudioSettings>();
    }
    private void Awake()
    {
        source = GetComponent<AudioSource>();
        authoredVolume = source.volume;
        if (fadeInDuration > 0f) fadeGain = 0f;
        if (music) source.ignoreListenerPause = true;
    }
    private IEnumerator Start()
    {
        if (fadeInDuration <= 0f) yield break;

        float startTime = Time.unscaledTime;
        while (!fadeOverridden && Time.unscaledTime - startTime < fadeInDuration)
        {
            fadeGain = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - startTime) / fadeInDuration);
            Apply();
            yield return null;
        }

        if (!fadeOverridden) SetFadeGain(1f);
    }

    public float FadeGain => fadeGain;

    public void SetFadeGain(float gain)
    {
        fadeOverridden = true;
        fadeGain = gain;
        Apply();
    }

    private void OnEnable() { Apply(); }
    private void OnDisable() { if (source) source.volume = authoredVolume; }
    private void Apply() { if (source) source.volume = authoredVolume * fadeGain * (music ? Music : Sfx); }
    public static void Set(string channel, float value)
    {
        PlayerPrefs.SetFloat("Barkour.Audio." + channel, Mathf.Clamp01(value));
        AudioListener.volume = Master;
        foreach (var item in FindObjectsByType<MenuAudioSettings>(FindObjectsSortMode.None)) item.Apply();
    }
    public static void Save() { PlayerPrefs.Save(); }
}
