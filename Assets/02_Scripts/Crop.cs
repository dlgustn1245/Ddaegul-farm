using System.Collections;
using UnityEngine;

// 작물 하나의 움직임. 걸을 때는 코드로 움직이고, 굴러갈 때는 물리에 맡긴다.
// 루트는 몸의 한가운데이고, 작물의 크기는 프리팹 루트의 Scale로 정한다. 찌그러짐은 Model에만 주고, Effects는 작물이 굴러도 돌지 않게 매 프레임 세워 준다.
public class Crop : MonoBehaviour
{
    public Transform model;
    public Transform effects;
    public GameObject dirtMoundPrefab;

    [Header("빛")]
    public Light glow;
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
    public float walkSpeed = 0.35f;
    public float rollSpeed = 5.5f;
    public float bounce = 0.7f;
    public float highlightSeconds = 12f;
    public long id;

    enum State { Rising, Walking, Resting, Rolling, Leaving }

    State state;
    FarmServer farm;
    Rigidbody body;
    Material[] materials;
    Texture2D drawing;
    GameObject mound;
    float size;
    Vector3 half; // 가운데에서 옆, 위, 앞까지의 길이
    Vector3 target;
    Vector3 lastVelocity;
    Vector3 badgeScale;
    float yaw;
    float yawSpeed;
    float speed;
    float walkTime;
    float nextAction;
    float rollTime;
    float highlightLeft;

    // 서버에서 받은 작물을 땅에서 솟아오르게 한다. 만든 직후에 한 번 부른다.
    public void Appear(FarmServer owner, long newId, Texture2D texture, Vector3 spot, bool fresh)
    {
        farm = owner;
        id = newId;
        drawing = texture;
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.maxAngularVelocity = 30f;
        size = transform.localScale.x;
        half = model.GetComponent<MeshFilter>().sharedMesh.bounds.extents * size;
        badgeScale = badge.transform.localScale;
        badge.enabled = false;
        speed = walkSpeed * Random.Range(0.7f, 1.3f);
        walkTime = Random.value * 10f;
        nextAction = Random.Range(3f, 8f);

        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        materials = new Material[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            materials[i] = renderers[i].material;
            materials[i].SetTexture("_BaseMap", texture);
            materials[i].SetTexture("_EmissionMap", texture);
        }

        SetDust(false);
        StartCoroutine(Rise(spot));
        if (fresh)
        {
            highlightLeft = highlightSeconds;
            badge.enabled = true;
            sparkles.Play();
            Play(arriveClip, 0.7f);
        }
        LateUpdate();
    }

    void OnDestroy()
    {
        // 실행 중에 만든 것이라 직접 지워야 메모리가 쌓이지 않는다.
        Destroy(drawing);
        Destroy(mound);
        if (materials != null)
        {
            foreach (var material in materials)
            {
                Destroy(material);
            }
        }
    }

    void Update()
    {
        if (state == State.Walking)
        {
            Walk();
        }
    }

    void FixedUpdate()
    {
        if (state != State.Rolling)
        {
            return;
        }
        Vector3 position = body.position;
        Vector3 velocity = body.linearVelocity;
        if (Field.Bounce(ref position, ref velocity, Mathf.Max(half.x, half.y), bounce))
        {
            body.position = position;
            body.linearVelocity = velocity;
            body.angularVelocity = Spin(velocity);
            Play(bumpClip, 0.7f);
            StartCoroutine(Squash(0.25f, 0.35f));
        }
        lastVelocity = velocity;

        rollTime += Time.fixedDeltaTime;
        if ((rollTime > 0.8f && velocity.magnitude < 0.5f) || rollTime > 5f)
        {
            StopAllCoroutines();
            StartCoroutine(StandUp());
        }
    }

    void LateUpdate()
    {
        effects.SetPositionAndRotation(transform.position, Quaternion.identity);
        UpdateLight();
    }

    // 굴러가다 부딪힌 작물도 함께 굴린다.
    void OnCollisionEnter(Collision collision)
    {
        if (state != State.Rolling || lastVelocity.magnitude < 0.8f)
        {
            return;
        }
        Crop other = collision.collider.GetComponentInParent<Crop>();
        if (other != null)
        {
            Play(bumpClip, 0.5f);
            if (other.state == State.Walking || other.state == State.Resting)
            {
                other.Roll(lastVelocity * 0.6f);
            }
        }
    }

    // 누른 지점의 반대쪽으로 굴러간다.
    public void Push(Vector3 point)
    {
        if (state == State.Rising || state == State.Leaving)
        {
            return;
        }
        Vector3 away = transform.position - point;
        away.x *= 2.5f; // 누른 곳은 늘 앞면이라, 옆으로 치우친 만큼을 키워야 좌우로도 잘 구른다
        away.y = 0f;
        Play(rollClip, 0.8f);
        Roll(away.normalized * rollSpeed);
    }

    void Roll(Vector3 velocity)
    {
        StopAllCoroutines();
        SetModel(1f);
        SetDust(true);
        state = State.Rolling;
        rollTime = 0f;
        lastVelocity = velocity;
        body.isKinematic = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.linearVelocity = velocity + Vector3.up;
        body.angularVelocity = Spin(velocity);
    }

    public void Leave()
    {
        StopAllCoroutines();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.None;
        SetDust(false);
        StartCoroutine(Sink());
    }

    // 밭의 한산한 곳을 골라 뒤뚱거리며 걸어간다. 가끔 멈추거나 깡충 뛴다.
    void Walk()
    {
        Vector3 way = target - transform.position;
        way.y = 0f;
        Vector3 move = Vector3.ClampMagnitude(way.normalized + Avoid() * 2.5f, 1.6f);
        walkTime += Time.deltaTime;
        float step = Mathf.Sin(walkTime * 9f);
        yaw = Mathf.SmoothDampAngle(yaw, FacingYaw() - move.x * 26f, ref yawSpeed, 0.4f);
        Stand(transform.position + move * speed * Time.deltaTime, Mathf.Abs(step) * 0.06f * size, step * 5f);

        nextAction -= Time.deltaTime;
        if (nextAction <= 0f)
        {
            nextAction = Random.Range(4f, 9f);
            target = farm.EmptySpot(Field.Front, Field.Back);
            float pick = Random.value;
            if (pick < 0.45f)
            {
                StartCoroutine(Rest());
            }
            else if (pick < 0.8f)
            {
                StartCoroutine(Hop());
            }
        }
        else if (way.magnitude < 0.2f)
        {
            target = farm.EmptySpot(Field.Front, Field.Back);
        }
    }

    // 걸을 때는 물리가 꺼져 있어, 가까운 작물에게서 직접 비켜 줘야 겹치지 않는다.
    Vector3 Avoid()
    {
        Vector3 push = Vector3.zero;
        foreach (Crop other in farm.Crops)
        {
            Vector3 away = transform.position - other.transform.position;
            away.y = 0f;
            float distance = new Vector2(away.x / (half.x + other.half.x), away.z / (half.z + other.half.z)).magnitude;
            if (other != this && distance < 1.2f)
            {
                push += away.normalized * (1.2f - distance);
            }
        }
        return push;
    }

    // 잠깐 멈춰 서서 숨을 쉰다.
    IEnumerator Rest()
    {
        state = State.Resting;
        float seconds = Random.Range(1.5f, 3f);
        yield return Animate(seconds, t =>
        {
            yaw = Mathf.SmoothDampAngle(yaw, FacingYaw(), ref yawSpeed, 0.3f);
            SetModel(1f + 0.025f * Mathf.Sin(t * seconds * 4f));
            Stand(transform.position, 0f, 0f);
        });
        SetModel(1f);
        state = State.Walking;
    }

    // 웅크렸다가 깡충 뛰고, 내려앉을 때 찌그러진다.
    IEnumerator Hop()
    {
        state = State.Resting;
        yield return Animate(0.14f, t =>
        {
            SetModel(1f - 0.18f * t);
        });
        Play(hopClip, 0.35f);
        Vector3 way = target - transform.position;
        way.y = 0f;
        Vector3 step = way.normalized * 0.9f * size;
        yield return Animate(0.42f, t =>
        {
            SetModel(1f + 0.12f * (1f - t));
            Stand(transform.position + step * Time.deltaTime / 0.42f, 2f * size * t * (1f - t), -way.normalized.x * 9f * Mathf.Sin(t * Mathf.PI));
        });
        yield return Squash(0.2f, 0.35f);
        state = State.Walking;
    }

    // 다 구르면 폴짝 일어나 앞을 본다.
    IEnumerator StandUp()
    {
        state = State.Resting;
        SetDust(false);
        SetModel(1f);
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.None;
        Vector3 spot = Field.Clamp(transform.position, half.x);
        Vector3 from = transform.position;
        Quaternion fromRotation = transform.rotation;
        yaw = FacingYaw();
        yawSpeed = 0f;
        Play(hopClip, 0.35f);
        yield return Animate(0.55f, t =>
        {
            float ease = Mathf.SmoothStep(0f, 1f, t);
            Stand(spot, 0f, 0f);
            Vector3 to = transform.position;
            transform.SetPositionAndRotation(
                Vector3.Lerp(from, to, ease) + Vector3.up * 3f * size * t * (1f - t),
                Quaternion.Slerp(fromRotation, transform.rotation, ease));
        });
        yield return Squash(0.2f, 0.35f);
        target = farm.EmptySpot(Field.Front, Field.Back);
        state = State.Walking;
    }

    // 세로로 눌렸다가 출렁이며 돌아온다.
    IEnumerator Squash(float amount, float seconds)
    {
        yield return Animate(seconds, t =>
        {
            SetModel(1f - amount * (1f - t) * Mathf.Cos(t * Mathf.PI * 3f));
        });
    }

    // 흙더미가 솟고 흙이 튄 뒤, 작물이 한 바퀴 돌며 땅 밑에서 올라온다.
    IEnumerator Rise(Vector3 spot)
    {
        state = State.Rising;
        transform.position = spot;
        yaw = FacingYaw();
        Stand(spot, 0f, 0f);
        Vector3 top = transform.position;
        Vector3 under = Vector3.down * (half.y * 2f + 0.2f);
        transform.position = top + under;
        Transform pile = ShowMound(top);
        Play(dirtClip, 0.6f);
        yield return Animate(0.3f, t =>
        {
            pile.localScale = Vector3.one * EaseOutBack(t);
        });
        Play(popClip, 0.8f);
        yield return Animate(0.7f, t =>
        {
            transform.SetPositionAndRotation(top + under * (1f - EaseOutBack(t)), Quaternion.Euler(4f, yaw + 360f * (1f - t) * (1f - t), 0f));
        });
        yield return Squash(0.2f, 0.35f);
        yield return Animate(0.4f, t =>
        {
            pile.localScale = Vector3.one * (1f - t);
        });
        Destroy(mound);
        target = farm.EmptySpot(Field.Front, Field.Back);
        state = State.Walking;
    }

    // 다시 흙더미 속으로 들어가 사라진다.
    IEnumerator Sink()
    {
        state = State.Leaving;
        foreach (var part in GetComponents<Collider>())
        {
            part.enabled = false;
        }
        SetModel(1f);
        Vector3 from = transform.position;
        Quaternion fromRotation = transform.rotation;
        Stand(from, 0f, 0f);
        Vector3 top = transform.position;
        Quaternion upright = transform.rotation;
        Transform pile = ShowMound(top);
        Play(dirtClip, 0.6f);
        yield return Animate(0.3f, t =>
        {
            pile.localScale = Vector3.one * EaseOutBack(t);
            transform.SetPositionAndRotation(Vector3.Lerp(from, top, t), Quaternion.Slerp(fromRotation, upright, t));
        });
        Play(sinkClip, 0.7f);
        yield return Animate(0.6f, t =>
        {
            transform.SetPositionAndRotation(top + Vector3.down * (half.y * 2f + 0.2f) * t * t, Quaternion.Euler(4f, yaw - 360f * t * t, 0f));
        });
        yield return Animate(0.4f, t =>
        {
            pile.localScale = Vector3.one * (1f - t);
        });
        Destroy(gameObject);
    }

    // 밤이 되면 그림이 스스로 빛나며 주변 흙을 비춘다. 방금 도착한 작물은 낮에도 빛난다.
    void UpdateLight()
    {
        float fresh = 0f;
        if (highlightLeft > 0f)
        {
            highlightLeft -= Time.deltaTime;
            fresh = Mathf.Clamp01(highlightLeft / 1.5f); // 끝날 때 천천히 사라진다
            float since = highlightSeconds - highlightLeft;
            float shown = Mathf.Max(0f, since - 0.6f); // 땅 위로 올라올 때쯤 말풍선을 띄운다
            beam.color = new Color(1f, 0.95f, 0.75f, Mathf.Clamp01(since / 0.3f) * Mathf.Clamp01((3f - since) / 1.5f));
            Transform t = badge.transform;
            t.localPosition = new Vector3(0f, half.y / size + 0.45f + Mathf.Abs(Mathf.Sin(since * 3.5f)) * 0.12f, 0f);
            t.localScale = badgeScale * Mathf.Min(1f, EaseOutBack(Mathf.Clamp01(shown / 0.4f))) * Mathf.Min(1f, highlightLeft / 0.3f);
            if (highlightLeft <= 0f)
            {
                badge.enabled = false;
            }
        }
        float under = state == State.Rising || state == State.Leaving ? 0.3f : 1f; // 땅속에 있을 때는 어둡게
        float night = farm.dayCycle.Night() * under;
        float pulse = fresh * (0.45f + 0.2f * Mathf.Sin(Time.time * 4f));
        float crowd = 1f + farm.Crops.Count * 0.1f; // 불빛은 겹칠수록 더해지므로, 작물이 많으면 하나하나를 약하게 한다
        foreach (var material in materials)
        {
            material.SetColor("_EmissionColor", material.GetColor("_BaseColor") * Mathf.Max(night * 0.32f, pulse * 0.2f, 0.01f));
        }
        glow.intensity = Mathf.Max(night * 1.8f / crowd, pulse * 1.2f);
        glow.enabled = glow.intensity > 0.01f;
        halo.color = new Color(1f, 0.88f, 0.6f, Mathf.Max(night * 0.12f / crowd, pulse * 0.4f));
    }

    // 땅 위에 세운다. lift는 땅에서 뜬 높이, lean은 좌우로 기운 각도.
    void Stand(Vector3 spot, float lift, float lean)
    {
        spot = Field.Clamp(spot, half.x);
        spot.y = farm.field.HeightAt(spot) + half.y - 0.05f * size + lift;
        transform.SetPositionAndRotation(spot, Quaternion.Euler(4f, yaw, lean));
    }

    // 관람객이 자기 그림을 볼 수 있도록 카메라 쪽을 보는 각도.
    float FacingYaw()
    {
        Vector3 away = transform.position - farm.farmCamera.transform.position;
        return Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg;
    }

    // 미끄러지지 않고 굴러갈 때의 회전 속도.
    Vector3 Spin(Vector3 velocity)
    {
        return Vector3.Cross(Vector3.up, velocity) / half.y;
    }

    // 부피를 지키며 세로로 늘이거나 누른다. 서 있을 때는 바닥에 닿은 채로 눌린다.
    void SetModel(float tall)
    {
        float wide = 1f / Mathf.Sqrt(tall);
        model.localScale = new Vector3(wide, tall, wide);
        model.localPosition = new Vector3(0f, state == State.Rolling ? 0f : half.y / size * (tall - 1f), 0f);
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
            sound.panStereo = transform.position.x / 8f * 0.7f; // 작물이 있는 쪽 스피커에서 더 크게
            sound.PlayOneShot(clip, volume);
        }
    }

    // 흙 튀는 파티클은 생길 때 한 번 터진다.
    Transform ShowMound(Vector3 center)
    {
        Destroy(mound);
        mound = Instantiate(dirtMoundPrefab, center + Vector3.down * half.y, Quaternion.identity);
        mound.transform.localScale = Vector3.one * size;
        Transform pile = mound.transform.Find("Mound");
        pile.localScale = Vector3.zero;
        return pile;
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
