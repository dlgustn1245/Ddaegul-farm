using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// 작물 하나의 움직임. 루트는 땅에 닿는 지점이고, 기울기·회전·찌그러짐은 Body에만 준다.
public class Crop : MonoBehaviour
{
    // 작물이 다닐 수 있는 땅. x는 화면 좌우 벽, y는 밭의 뒤(위)와 앞(아래)
    public const float Left = -9.44f;
    public const float Right = 9.44f;
    public const float Back = -1.2f;
    public const float Front = -4.5f;

    public Transform body;
    public Transform shadow;
    public GameObject dirtMoundPrefab;

    [Header("빛")]
    public SpriteRenderer halo;
    public SpriteRenderer beam;
    public SpriteRenderer badge;
    public ParticleSystem sparkles;
    public ParticleSystem dust;

    [Header("소리")]
    public AudioSource sound;
    public AudioClip popClip;
    public AudioClip dirtClip;
    public AudioClip rollClip;
    public AudioClip bumpClip;
    public AudioClip hopClip;
    public AudioClip sinkClip;
    public AudioClip arriveClip;

    [Header("움직임")]
    public float walkSpeed = 0.5f;
    public float rollSpeed = 7f;
    public float friction = 1.5f;
    public float bounce = 0.7f;
    public float highlightSeconds = 12f;
    public long id;
    public DayCycle dayCycle; // FarmServer가 만들 때 넣어 준다

    enum State { Rising, Walking, Idle, Rolling, Leaving }

    State state;
    SpriteRenderer bodyRenderer;
    SpriteRenderer shadowRenderer;
    SortingGroup sortingGroup;
    SpriteMask groundMask;
    Sprite maskSprite;
    GameObject mound;
    Sprite drawing;
    Vector2 velocity;
    Vector3 shadowScale;
    Vector3 badgeScale;
    Color shadowColor;
    float bodyY;
    float direction;
    float speed;
    float walkTime;
    float nextAction;
    float highlightLeft;

    void Awake()
    {
        bodyRenderer = body.GetComponent<SpriteRenderer>();
        shadowRenderer = shadow.GetComponent<SpriteRenderer>();
        sortingGroup = GetComponent<SortingGroup>();
        bodyY = body.localPosition.y;
        shadowScale = shadow.localScale;
        shadowColor = shadowRenderer.color;
        badgeScale = badge.transform.localScale;
        direction = Random.value < 0.5f ? -1f : 1f;
        speed = walkSpeed * Random.Range(0.7f, 1.3f);
        walkTime = Random.value * 10f;
        nextAction = Random.Range(3f, 8f);
        badge.enabled = false;
        SetDust(false);
        StartCoroutine(Rise()); // Awake에서 시작해야 땅 위에 한 프레임 보였다가 숨는 일이 없다
    }

    void OnDestroy()
    {
        // FarmServer가 실행 중에 만든 그림이라 직접 지워야 메모리가 쌓이지 않는다.
        if (drawing != null)
        {
            Destroy(drawing.texture);
            Destroy(drawing);
        }
        Destroy(maskSprite);
    }

    void Update()
    {
        if (state == State.Walking)
        {
            Walk();
        }
        else if (state == State.Rolling)
        {
            Roll();
        }
        UpdateLight();
    }

    public void SetDrawing(Sprite sprite)
    {
        drawing = sprite;
        bodyRenderer.sprite = sprite;
    }

    // 아래쪽(앞)일수록 크고 앞에 그린다.
    public void SetGround(Vector2 ground)
    {
        transform.position = ground;
        transform.localScale = Vector3.one * SizeAt(ground.y);
        sortingGroup.sortingOrder = Mathf.RoundToInt(-ground.y * 100f);
    }

    // 방금 도착한 작물. 빛기둥이 내려오고 몇 초 동안 말풍선과 후광으로 표시한다.
    public void Highlight()
    {
        highlightLeft = highlightSeconds;
        badge.enabled = true;
        sparkles.Play();
        Play(arriveClip, 0.7f);
    }

    // 누른 지점의 반대쪽으로 굴러간다.
    public void Push(Vector2 point)
    {
        if (state == State.Rising || state == State.Leaving)
        {
            return;
        }
        StopAllCoroutines();
        Vector2 away = (Vector2)bodyRenderer.bounds.center - point;
        away.y *= 0.5f; // 화면의 위아래는 밭의 앞뒤라서 덜 움직인다
        if (away.sqrMagnitude < 0.0001f)
        {
            away = new Vector2(direction, 0f);
        }
        velocity = away.normalized * rollSpeed * transform.localScale.x;
        SetBody(0f, 1f, body.localEulerAngles.z);
        SetDust(true);
        Play(rollClip, 0.8f);
        state = State.Rolling;
    }

    public void Leave()
    {
        StopAllCoroutines();
        SetDust(false);
        StartCoroutine(Sink());
    }

    // 그림 모양에 가깝게 타원으로 판정한다.
    public bool Contains(Vector2 point)
    {
        Bounds bounds = bodyRenderer.bounds;
        float x = (point.x - bounds.center.x) / bounds.extents.x;
        float y = (point.y - bounds.center.y) / bounds.extents.y;
        return x * x + y * y <= 1f;
    }

    // 좌우로 뒤뚱거리며 걷는다. 가끔 멈추거나 돌아서거나 깡충 뛴다.
    void Walk()
    {
        walkTime += Time.deltaTime;
        float step = Mathf.Sin(walkTime * 9f);
        SetBody(Mathf.Abs(step) * 0.05f, 1f, step * 5f);
        MoveX(direction * speed * transform.localScale.x * Time.deltaTime);

        nextAction -= Time.deltaTime;
        if (nextAction <= 0f)
        {
            nextAction = Random.Range(4f, 9f);
            float pick = Random.value;
            if (pick < 0.45f)
            {
                StartCoroutine(Rest());
            }
            else if (pick < 0.8f)
            {
                StartCoroutine(Hop());
            }
            else
            {
                direction = -direction;
            }
        }
    }

    // 굴러가며 점점 느려진다. 벽과 밭 끝에서 찌그러지며 튕겨 나온다.
    void Roll()
    {
        Vector2 position = (Vector2)transform.position + velocity * Time.deltaTime;
        float half = bodyRenderer.bounds.extents.x;
        bool hit = false;
        if (position.x - half < Left)
        {
            position.x = Left + half;
            velocity.x = Mathf.Abs(velocity.x) * bounce;
            hit = true;
        }
        else if (position.x + half > Right)
        {
            position.x = Right - half;
            velocity.x = -Mathf.Abs(velocity.x) * bounce;
            hit = true;
        }
        if (position.y > Back)
        {
            position.y = Back;
            velocity.y = -Mathf.Abs(velocity.y) * bounce;
        }
        else if (position.y < Front)
        {
            position.y = Front;
            velocity.y = Mathf.Abs(velocity.y) * bounce;
        }
        SetGround(position);
        if (hit)
        {
            Play(bumpClip, 0.7f);
            StartCoroutine(Squash(0.25f, 0.35f));
        }

        // 옆으로 간 거리만큼 돈다
        float radius = bodyRenderer.sprite.bounds.extents.y * transform.localScale.x;
        body.Rotate(0f, 0f, -velocity.x * Time.deltaTime / radius * Mathf.Rad2Deg);
        velocity *= Mathf.Exp(-friction * Time.deltaTime);
        if (velocity.sqrMagnitude < 0.01f)
        {
            StopAllCoroutines();
            StartCoroutine(Settle());
        }
    }

    // 멈추면 똑바로 서서 굴러온 방향으로 다시 걷는다.
    IEnumerator Settle()
    {
        state = State.Idle;
        SetDust(false);
        if (Mathf.Abs(velocity.x) > 0.001f)
        {
            direction = Mathf.Sign(velocity.x);
        }
        velocity = Vector2.zero;
        float from = Mathf.DeltaAngle(0f, body.localEulerAngles.z);
        yield return Animate(0.5f, t =>
        {
            SetBody(0f, 1f, Mathf.LerpUnclamped(from, 0f, EaseOutBack(t)));
        });
        state = State.Walking;
    }

    // 잠깐 멈춰 섰다가, 가끔은 반대로 돌아선다.
    IEnumerator Rest()
    {
        state = State.Idle;
        float from = Mathf.DeltaAngle(0f, body.localEulerAngles.z);
        yield return Animate(0.25f, t =>
        {
            SetBody(0f, 1f, Mathf.Lerp(from, 0f, t));
        });
        yield return new WaitForSeconds(Random.Range(1f, 2.5f));
        if (Random.value < 0.4f)
        {
            direction = -direction;
        }
        state = State.Walking;
    }

    // 웅크렸다가 깡충 뛰고, 내려앉을 때 찌그러진다.
    IEnumerator Hop()
    {
        state = State.Idle;
        yield return Animate(0.12f, t =>
        {
            SetBody(0f, 1f - 0.15f * t, 0f);
        });
        Play(hopClip, 0.35f);
        float step = direction * 0.6f * transform.localScale.x;
        yield return Animate(0.42f, t =>
        {
            float stretch = 1f + 0.12f * (1f - t);
            SetBody(4f * 0.32f * t * (1f - t), stretch, -direction * 8f * Mathf.Sin(t * Mathf.PI));
            MoveX(step * Time.deltaTime / 0.42f);
        });
        yield return Squash(0.18f, 0.3f);
        state = State.Walking;
    }

    // 세로로 눌렸다가 출렁이며 돌아온다.
    IEnumerator Squash(float amount, float seconds)
    {
        float angle = body.localEulerAngles.z;
        float lift = body.localPosition.y - bodyY;
        yield return Animate(seconds, t =>
        {
            float k = amount * (1f - t) * Mathf.Cos(t * Mathf.PI * 3f);
            SetBody(lift * (1f - t), 1f - k, state == State.Rolling ? body.localEulerAngles.z : angle);
        });
    }

    // 흙더미가 솟고 흙이 튄 뒤, 작물이 땅 밑에서 올라온다.
    IEnumerator Rise()
    {
        state = State.Rising;
        float under = bodyY - bodyRenderer.sprite.bounds.size.y;
        body.localPosition = new Vector3(0f, under, 0f);
        shadow.localScale = Vector3.zero;
        SetUnderground(true);
        Transform pile = ShowMound();
        Play(dirtClip, 0.6f);
        yield return Animate(0.25f, t =>
        {
            pile.localScale = Vector3.one * EaseOutBack(t);
        });
        Play(popClip, 0.8f);
        yield return Animate(0.6f, t =>
        {
            body.localPosition = new Vector3(0f, Mathf.LerpUnclamped(under, bodyY, EaseOutBack(t)), 0f);
            shadow.localScale = shadowScale * t;
        });
        SetUnderground(false);
        yield return Squash(0.2f, 0.35f);
        yield return Animate(0.3f, t =>
        {
            pile.localScale = Vector3.one * (1f - t);
        });
        Destroy(mound);
        state = State.Walking;
    }

    // 다시 흙더미 속으로 들어가 사라진다.
    IEnumerator Sink()
    {
        state = State.Leaving;
        float fromY = body.localPosition.y;
        float fromAngle = Mathf.DeltaAngle(0f, body.localEulerAngles.z);
        float under = bodyY - bodyRenderer.sprite.bounds.size.y;
        Vector3 fromShadow = shadow.localScale;
        body.localScale = Vector3.one;
        Transform pile = ShowMound();
        Play(dirtClip, 0.6f);
        yield return Animate(0.25f, t =>
        {
            pile.localScale = Vector3.one * EaseOutBack(t);
            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(fromAngle, 0f, t));
        });
        SetUnderground(true);
        Play(sinkClip, 0.7f);
        yield return Animate(0.5f, t =>
        {
            body.localPosition = new Vector3(0f, Mathf.Lerp(fromY, under, t * t), 0f);
            shadow.localScale = fromShadow * (1f - t);
        });
        yield return Animate(0.3f, t =>
        {
            pile.localScale = Vector3.one * (1f - t);
        });
        Destroy(gameObject);
    }

    // 후광은 밤이 될수록, 그리고 방금 도착했을 때 밝아진다.
    void UpdateLight()
    {
        float fresh = 0f;
        if (highlightLeft > 0f)
        {
            highlightLeft -= Time.deltaTime;
            fresh = Mathf.Clamp01(highlightLeft / 1.5f); // 끝날 때 천천히 사라진다
            float since = highlightSeconds - highlightLeft;
            beam.color = new Color(1f, 0.95f, 0.75f, Mathf.Clamp01(since / 0.3f) * Mathf.Clamp01((2f - since) / 1.2f));
            Transform t = badge.transform;
            t.localPosition = new Vector3(0f, bodyY * 2f + 0.15f + Mathf.Abs(Mathf.Sin(since * 3.5f)) * 0.12f, 0f);
            t.localScale = badgeScale * Mathf.Min(1f, EaseOutBack(Mathf.Clamp01(since / 0.4f))) * Mathf.Min(1f, highlightLeft / 0.3f);
            if (highlightLeft <= 0f)
            {
                badge.enabled = false;
            }
        }
        float night = dayCycle != null ? dayCycle.Night() : 0f;
        float pulse = fresh * (0.45f + 0.2f * Mathf.Sin(Time.time * 4f));
        float glow = Mathf.Max(night * 0.55f, pulse);
        halo.color = new Color(1f, 0.88f, 0.6f, glow);
        shadowRenderer.color = new Color(shadowColor.r, shadowColor.g, shadowColor.b, shadowColor.a * (1f - 0.6f * night));
    }

    // 바닥에 닿은 채로 찌그러지도록 높이를 함께 맞춘다.
    void SetBody(float lift, float squashY, float angle)
    {
        body.localScale = new Vector3(2f - squashY, squashY, 1f);
        body.localPosition = new Vector3(0f, bodyY * squashY + lift, 0f);
        body.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    // 걷거나 뛸 때 옆으로 움직이고 벽에서 돌아선다.
    void MoveX(float dx)
    {
        Vector3 position = transform.position;
        position.x += dx;
        float half = bodyRenderer.bounds.extents.x;
        if (position.x - half < Left)
        {
            position.x = Left + half;
            direction = 1f;
        }
        else if (position.x + half > Right)
        {
            position.x = Right - half;
            direction = -1f;
        }
        transform.position = position;
    }

    void SetDust(bool on)
    {
        var emission = dust.emission;
        emission.enabled = on;
    }

    void Play(AudioClip clip, float volume)
    {
        if (clip != null)
        {
            sound.panStereo = transform.position.x / Right * 0.7f; // 작물이 있는 쪽 스피커에서 더 크게
            sound.PlayOneShot(clip, volume);
        }
    }

    // 흙더미는 작물의 자식이라 작물과 같이 움직이고 커진다. 흙 튀는 파티클은 생길 때 한 번 터진다.
    Transform ShowMound()
    {
        if (mound != null)
        {
            Destroy(mound);
        }
        mound = Instantiate(dirtMoundPrefab, transform);
        mound.GetComponent<SortingGroup>().sortingOrder = 2; // 작물(Body 1)보다 앞
        Transform pile = mound.transform.Find("Mound");
        pile.localScale = Vector3.zero;
        return pile;
    }

    // 땅 밑으로 내려간 부분을 가린다. 마스크의 아래 끝이 땅이다.
    void SetUnderground(bool on)
    {
        if (groundMask == null)
        {
            maskSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0f), 4f);
            groundMask = new GameObject("GroundMask").AddComponent<SpriteMask>();
            groundMask.sprite = maskSprite;
            groundMask.transform.SetParent(transform, false);
            groundMask.transform.localScale = new Vector3(4f, 4f, 1f); // 가장 큰 작물(고구마 2.3)보다 넉넉히
        }
        groundMask.enabled = on;
        bodyRenderer.maskInteraction = on ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
    }

    // 아래쪽(앞)일수록 크게. 터치로 피는 꽃도 같은 크기 규칙을 쓴다.
    public static float SizeAt(float y)
    {
        return 0.27f - 0.175f * y;
    }

    static IEnumerator Animate(float seconds, System.Action<float> step)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
        {
            step(t);
            yield return null;
        }
        step(1f);
    }

    // 끝에서 살짝 넘쳤다가 돌아온다.
    static float EaseOutBack(float t)
    {
        const float c = 1.70158f;
        t -= 1f;
        return 1f + (c + 1f) * t * t * t + c * t * t;
    }
}
