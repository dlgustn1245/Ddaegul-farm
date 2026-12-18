using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// 작물 하나의 움직임. 루트는 땅에 닿는 지점이고, 기울기와 회전은 Body에만 준다.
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
    public float walkSpeed = 0.5f;
    public float rollSpeed = 7f;
    public float friction = 1.5f;
    public float bounce = 0.7f;
    public long id;

    enum State { Rising, Walking, Rolling, Settling, Leaving }

    State state;
    SpriteRenderer bodyRenderer;
    SortingGroup sortingGroup;
    SpriteMask groundMask;
    Sprite maskSprite;
    GameObject mound;
    Sprite drawing;
    Vector2 velocity;
    Vector3 shadowScale;
    float bodyY;
    float direction;
    float speed;
    float walkTime;

    void Awake()
    {
        bodyRenderer = body.GetComponent<SpriteRenderer>();
        sortingGroup = GetComponent<SortingGroup>();
        bodyY = body.localPosition.y;
        shadowScale = shadow.localScale;
        direction = Random.value < 0.5f ? -1f : 1f;
        speed = walkSpeed * Random.Range(0.7f, 1.3f);
        walkTime = Random.value * 10f;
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
        transform.localScale = Vector3.one * (0.27f - 0.175f * ground.y);
        sortingGroup.sortingOrder = Mathf.RoundToInt(-ground.y * 100f);
    }

    // 누른 지점의 반대쪽으로 굴러간다.
    public void Push(Vector2 point)
    {
        if (state == State.Rising)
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
        body.localPosition = new Vector3(0f, bodyY, 0f);
        state = State.Rolling;
    }

    public void Leave()
    {
        StopAllCoroutines();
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

    // 좌우로 뒤뚱거리며 걷다가 벽에서 돌아선다.
    void Walk()
    {
        walkTime += Time.deltaTime;
        float step = Mathf.Sin(walkTime * 9f);
        body.localRotation = Quaternion.Euler(0f, 0f, step * 5f);
        body.localPosition = new Vector3(0f, bodyY + Mathf.Abs(step) * 0.05f, 0f);

        Vector3 position = transform.position;
        position.x += direction * speed * transform.localScale.x * Time.deltaTime;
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

    // 굴러가며 점점 느려진다. 벽과 밭 끝에서 튕겨 나온다.
    void Roll()
    {
        Vector2 position = (Vector2)transform.position + velocity * Time.deltaTime;
        float half = bodyRenderer.bounds.extents.x;
        if (position.x - half < Left)
        {
            position.x = Left + half;
            velocity.x = Mathf.Abs(velocity.x) * bounce;
        }
        else if (position.x + half > Right)
        {
            position.x = Right - half;
            velocity.x = -Mathf.Abs(velocity.x) * bounce;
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

        // 옆으로 간 거리만큼 돈다
        float radius = bodyRenderer.sprite.bounds.extents.y * transform.localScale.x;
        body.Rotate(0f, 0f, -velocity.x * Time.deltaTime / radius * Mathf.Rad2Deg);
        velocity *= Mathf.Exp(-friction * Time.deltaTime);
        if (velocity.sqrMagnitude < 0.01f)
        {
            StartCoroutine(Settle());
        }
    }

    // 멈추면 똑바로 서서 굴러온 방향으로 다시 걷는다.
    IEnumerator Settle()
    {
        state = State.Settling;
        if (Mathf.Abs(velocity.x) > 0.001f)
        {
            direction = Mathf.Sign(velocity.x);
        }
        velocity = Vector2.zero;
        float from = Mathf.DeltaAngle(0f, body.localEulerAngles.z);
        yield return Animate(0.5f, t =>
        {
            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(from, 0f, EaseOutBack(t)));
        });
        state = State.Walking;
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
        yield return Animate(0.25f, t =>
        {
            pile.localScale = Vector3.one * EaseOutBack(t);
        });
        yield return Animate(0.6f, t =>
        {
            body.localPosition = new Vector3(0f, Mathf.LerpUnclamped(under, bodyY, EaseOutBack(t)), 0f);
            shadow.localScale = shadowScale * t;
        });
        SetUnderground(false);
        yield return new WaitForSeconds(0.4f);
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
        Transform pile = ShowMound();
        yield return Animate(0.25f, t =>
        {
            pile.localScale = Vector3.one * EaseOutBack(t);
            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(fromAngle, 0f, t));
        });
        SetUnderground(true);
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
