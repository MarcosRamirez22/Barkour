using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class BirdAmbience : MonoBehaviour
{
    [SerializeField, Min(0f)] private float minimumGap = 8f;
    [SerializeField, Min(0f)] private float maximumGap = 20f;

    private readonly System.Random random = new System.Random();
    private AudioSource source;
    private float gapRemaining;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        ChooseGap();
    }

    private void OnDisable()
    {
        source.Stop();
    }

    private void Update()
    {
        var run = RunManager.Instance;
        if (run == null || !run.IsRunning)
        {
            if (source.isPlaying)
                source.Stop();
            return;
        }

        if (Time.deltaTime <= 0f || AudioListener.pause || source.isPlaying || source.clip == null)
            return;

        gapRemaining -= Time.deltaTime;
        if (gapRemaining > 0f)
            return;

        source.Play();
        ChooseGap();
    }

    private void ChooseGap()
    {
        gapRemaining = Mathf.Lerp(minimumGap, Mathf.Max(minimumGap, maximumGap), (float)random.NextDouble());
    }
}
