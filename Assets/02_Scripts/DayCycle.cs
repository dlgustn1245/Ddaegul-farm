using UnityEngine;

// 낮 → 노을 → 밤 → 새벽을 천천히 되풀이한다.
// 해와 하늘, 주변 빛의 색을 바꾸고, 밤에는 별과 달이 뜨고 헛간에 불이 켜진다. 작물은 Night()를 보고 빛난다.
public class DayCycle : MonoBehaviour
{
    public float cycleSeconds = 240f;
    [Range(0f, 1f)] public float time = 0.1f; // 지금 시각. 인스펙터에서 옮겨 바로 볼 수 있다
    public AnimationCurve nightCurve; // 0 낮, 1 밤

    [Header("해와 달 (빛 하나를 같이 쓴다. 세기가 0일 때 자리를 바꾼다)")]
    public Light sun;
    public Gradient sunColor;
    public AnimationCurve sunIntensity;
    public AnimationCurve sunHeight;
    public AnimationCurve sunTurn;

    [Header("하늘")]
    public Gradient skyTop;
    public Gradient skyMiddle;
    public Gradient skyHorizon;

    [Header("주변 빛")]
    public Gradient ambientSky;
    public Gradient ambientSide;
    public Gradient ambientGround;

    [Header("밤")]
    public Light lamp;
    public float lampIntensity = 5f;
    public Renderer lampWindow;
    public ParticleSystem motes;
    public Color moteDay = new(1f, 0.95f, 0.8f, 0.35f);
    public Color moteNight = new(0.85f, 1f, 0.45f, 1f);

    [Header("소리")]
    public AudioSource dayAmbience;
    public AudioSource nightAmbience;
    public float ambienceVolume = 0.5f;

    Material sky;
    MaterialPropertyBlock window;

    void Awake()
    {
        sky = new Material(RenderSettings.skybox); // 원본 재질 파일이 바뀌지 않게 복사해서 쓴다
        RenderSettings.skybox = sky;
    }

    void OnDestroy()
    {
        Destroy(sky);
    }

    void Update()
    {
        time = Mathf.Repeat(time + Time.deltaTime / cycleSeconds, 1f);
        Apply();
    }

    public void Apply()
    {
        float night = Night();
        sun.transform.rotation = Quaternion.Euler(sunHeight.Evaluate(time), sunTurn.Evaluate(time), 0f);
        sun.color = sunColor.Evaluate(time);
        sun.intensity = sunIntensity.Evaluate(time);

        Color horizon = skyHorizon.Evaluate(time);
        RenderSettings.skybox.SetColor("_Top", skyTop.Evaluate(time));
        RenderSettings.skybox.SetColor("_Middle", skyMiddle.Evaluate(time));
        RenderSettings.skybox.SetColor("_Horizon", horizon);
        RenderSettings.skybox.SetFloat("_Night", night);
        RenderSettings.fogColor = horizon; // 먼 언덕이 하늘에 스며든다
        RenderSettings.ambientSkyColor = ambientSky.Evaluate(time);
        RenderSettings.ambientEquatorColor = ambientSide.Evaluate(time);
        RenderSettings.ambientGroundColor = ambientGround.Evaluate(time);
        RenderSettings.reflectionIntensity = Mathf.Lerp(1f, 0.1f, night);

        lamp.enabled = night > 0.01f;
        lamp.intensity = lampIntensity * night;
        window ??= new MaterialPropertyBlock();
        window.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.3f) * (night * 3f));
        lampWindow.SetPropertyBlock(window);
        var main = motes.main;
        main.startColor = Color.Lerp(moteDay, moteNight, night);

        dayAmbience.volume = ambienceVolume * (1f - night);
        nightAmbience.volume = ambienceVolume * night;
    }

    public float Night()
    {
        return nightCurve.Evaluate(time);
    }
}
