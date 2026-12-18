using UnityEngine;

// 낮 → 노을 → 밤 → 새벽을 천천히 되풀이한다.
// 배경과 밭에 시간대 색을 곱하고, 밤에는 별이 뜨고 떠다니는 빛이 반딧불이가 된다. 작물은 이 값을 보고 빛난다.
public class DayCycle : MonoBehaviour
{
    public float cycleSeconds = 240f;
    [Range(0f, 1f)] public float time = 0.1f; // 지금 시각. 인스펙터에서 옮겨 바로 볼 수 있다
    public Gradient skyColors;    // 화면 위쪽(하늘)에 곱하는 색
    public Gradient groundColors; // 화면 아래쪽(밭)에 곱하는 색
    public AnimationCurve nightCurve; // 0 낮, 1 밤

    public SpriteRenderer tint;
    public ParticleSystem motes;
    public Color moteDay = new(1f, 0.95f, 0.8f, 0.35f);
    public Color moteNight = new(0.85f, 1f, 0.45f, 1f);
    public ParticleSystem stars;
    public float starRate = 4f;
    public AudioSource dayAmbience;
    public AudioSource nightAmbience;
    public float ambienceVolume = 0.5f;

    Texture2D gradient;

    void Awake()
    {
        // 위아래 두 칸짜리 그림을 화면 크기로 늘리면 두 색 사이가 부드럽게 이어진다.
        gradient = new Texture2D(1, 2, TextureFormat.RGBA32, false);
        gradient.wrapMode = TextureWrapMode.Clamp;
        gradient.filterMode = FilterMode.Bilinear;
        tint.sprite = Sprite.Create(gradient, new Rect(0f, 0f, 1f, 2f), new Vector2(0.5f, 0.5f), 1f);
    }

    void OnDestroy()
    {
        Destroy(tint.sprite);
        Destroy(gradient);
    }

    void Update()
    {
        time = Mathf.Repeat(time + Time.deltaTime / cycleSeconds, 1f);
        float night = Night();

        gradient.SetPixel(0, 0, groundColors.Evaluate(time));
        gradient.SetPixel(0, 1, skyColors.Evaluate(time));
        gradient.Apply();

        var main = motes.main;
        main.startColor = Color.Lerp(moteDay, moteNight, night);
        var emission = stars.emission;
        emission.rateOverTimeMultiplier = starRate * night;

        dayAmbience.volume = ambienceVolume * (1f - night);
        nightAmbience.volume = ambienceVolume * night;
    }

    public float Night()
    {
        return nightCurve.Evaluate(time);
    }
}
