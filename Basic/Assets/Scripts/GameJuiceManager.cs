using System.Collections;
using UnityEngine;

public class GameJuiceManager : MonoBehaviour
{
    public static GameJuiceManager Instance { get; private set; }

    [Header("카메라 흔들림 (Screen Shake)")]
    [SerializeField] private float defaultShakeDuration = 0.15f;
    [SerializeField] private float defaultShakeMagnitude = 0.18f;

    [Header("히트스탑 (타격/사망 순간 정지)")]
    [SerializeField] private float deathFreezeDuration = 0.08f;

    [Header("절차적 8비트 효과음 볼륨")]
    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 0.35f;

    private AudioSource audioSource;
    private AudioClip jumpClip;
    private AudioClip landClip;
    private AudioClip trapTriggerClip;
    private AudioClip trapCrashClip;
    private AudioClip fakeCrackClip;
    private AudioClip deathClip;
    private AudioClip clearClip;

    private Coroutine shakeCoroutine;

    private void Awake()
    {
        Time.timeScale = 1f;

        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        audioSource = gameObject.GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        GenerateProceduralSounds();
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    private void GenerateProceduralSounds()
    {
        jumpClip = CreateSweepClip("JumpSFX", 260f, 620f, 0.14f, true);
        landClip = CreateSweepClip("LandSFX", 160f, 70f, 0.08f, false);
        trapTriggerClip = CreateSweepClip("TrapTriggerSFX", 880f, 440f, 0.09f, true);
        trapCrashClip = CreateNoiseClip("TrapCrashSFX", 0.16f);
        fakeCrackClip = CreateSweepClip("FakeCrackSFX", 380f, 190f, 0.12f, true);
        deathClip = CreateSweepClip("DeathSFX", 420f, 85f, 0.32f, true);
        clearClip = CreateArpeggioClip("ClearSFX", new float[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.09f);
    }

    public void PlayJumpEffect(Vector3 position)
    {
        if (jumpClip != null) audioSource.PlayOneShot(jumpClip, sfxVolume);
        SpawnBurstParticles(position + Vector3.down * 0.45f, new Color(0.85f, 0.92f, 1f, 0.8f), 8, 2.5f, 0.25f);
    }

    public void PlayLandEffect(Vector3 position)
    {
        if (landClip != null) audioSource.PlayOneShot(landClip, sfxVolume * 0.7f);
        SpawnBurstParticles(position + Vector3.down * 0.48f, new Color(0.75f, 0.82f, 0.9f, 0.75f), 6, 2.0f, 0.2f);
    }

    public void PlayTrapTriggerEffect(Vector3 position)
    {
        if (trapTriggerClip != null) audioSource.PlayOneShot(trapTriggerClip, sfxVolume * 0.85f);
    }

    public void PlayTrapCrashEffect(Vector3 position)
    {
        if (trapCrashClip != null) audioSource.PlayOneShot(trapCrashClip, sfxVolume * 0.9f);
        SpawnBurstParticles(position, new Color(0.95f, 0.3f, 0.25f, 1f), 14, 4.5f, 0.35f);
        ShakeCamera(0.14f, 0.2f);
    }

    public void PlayFakeGroundCrackEffect(Vector3 position)
    {
        if (fakeCrackClip != null) audioSource.PlayOneShot(fakeCrackClip, sfxVolume * 0.8f);
        SpawnBurstParticles(position, new Color(0.65f, 0.75f, 0.85f, 0.9f), 10, 3.2f, 0.3f);
    }

    public void PlayDeathEffect(Vector3 position)
    {
        if (deathClip != null) audioSource.PlayOneShot(deathClip, sfxVolume);
        SpawnBurstParticles(position, new Color(0.23f, 0.51f, 0.96f, 1f), 22, 6.0f, 0.45f);
        ShakeCamera(0.25f, 0.32f);
        TriggerHitStop(deathFreezeDuration);
    }

    public void PlayClearEffect(Vector3 position)
    {
        if (clearClip != null) audioSource.PlayOneShot(clearClip, sfxVolume);
        SpawnBurstParticles(position + Vector3.up * 1.5f, new Color(1f, 0.85f, 0.15f, 1f), 30, 6.5f, 0.7f);
        ShakeCamera(0.15f, 0.12f);
    }

    public void ShakeCamera(float duration = -1f, float magnitude = -1f)
    {
        if (Camera.main == null) return;
        float d = duration > 0 ? duration : defaultShakeDuration;
        float m = magnitude > 0 ? magnitude : defaultShakeMagnitude;

        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeRoutine(d, m));
    }

    private IEnumerator ShakeRoutine(float duration, float magnitude)
    {
        Transform camTransform = Camera.main.transform;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float damper = 1f - (elapsed / duration);
            Vector2 offset = Random.insideUnitCircle * (magnitude * damper);
            camTransform.position += new Vector3(offset.x, offset.y, 0f);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    public void TriggerHitStop(float duration)
    {
        StartCoroutine(HitStopRoutine(duration));
    }

    private IEnumerator HitStopRoutine(float duration)
    {
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = 1f;
    }

    public void SpawnBurstParticles(Vector3 pos, Color color, int count, float speed, float lifetime)
    {
        GameObject psObj = new GameObject("JuiceParticle");
        psObj.transform.position = pos;

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startColor = color;
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startLifetime = lifetime;
        main.gravityModifier = 1.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;

        var emission = ps.emission;
        emission.enabled = true;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.25f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        ParticleSystemRenderer renderer = psObj.GetComponent<ParticleSystemRenderer>();
        Shader defaultShader = Shader.Find("Sprites/Default");
        if (defaultShader != null)
        {
            renderer.material = new Material(defaultShader);
        }
        renderer.sortingOrder = 10;

        ps.Play();
        Destroy(psObj, lifetime + 0.2f);
    }

    private AudioClip CreateSweepClip(string clipName, float startFreq, float endFreq, float duration, bool squareWave)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.FloorToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += freq / sampleRate;
            float wave = squareWave ? (Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 0.6f : -0.6f) : Mathf.Sin(phase * Mathf.PI * 2f);
            float envelope = 1f - t;
            samples[i] = wave * envelope;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateNoiseClip(string clipName, float duration)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.FloorToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float envelope = Mathf.Pow(1f - t, 2f);
            samples[i] = Random.Range(-0.8f, 0.8f) * envelope;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateArpeggioClip(string clipName, float[] freqs, float noteDuration)
    {
        int sampleRate = 44100;
        int samplesPerNote = Mathf.FloorToInt(sampleRate * noteDuration);
        int totalSamples = samplesPerNote * freqs.Length;
        float[] samples = new float[totalSamples];

        for (int n = 0; n < freqs.Length; n++)
        {
            float phase = 0f;
            for (int i = 0; i < samplesPerNote; i++)
            {
                float t = (float)i / samplesPerNote;
                phase += freqs[n] / sampleRate;
                float wave = Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 0.55f : -0.55f;
                float envelope = 1f - (t * 0.4f);
                samples[n * samplesPerNote + i] = wave * envelope;
            }
        }

        AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
