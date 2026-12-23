using UnityEngine;

// 카메라가 천천히 흔들려 입체감을 주고, 새 작물이 도착하면 잠깐 그쪽으로 다가간다.
public class FarmCamera : MonoBehaviour
{
    public Vector2 sway = new(0.3f, 0.1f);
    public float watchSeconds = 4f;
    public float approach = 0.15f; // 도착한 작물까지 거리의 몇 배만큼 다가갈지

    Vector3 home;
    Vector3 aim;
    Vector3 focus;
    Transform target;
    float watchLeft;
    float weight;
    float weightSpeed;

    void Awake()
    {
        home = transform.position;
        aim = home + transform.forward * 13f;
        focus = aim;
    }

    public void Watch(Transform crop)
    {
        target = crop;
        watchLeft = watchSeconds;
    }

    void LateUpdate()
    {
        watchLeft -= Time.deltaTime;
        bool watching = watchLeft > 0f && target != null;
        if (watching)
        {
            focus = Vector3.Lerp(focus, target.position, 1f - Mathf.Exp(-3f * Time.deltaTime));
        }
        weight = Mathf.SmoothDamp(weight, watching ? 1f : 0f, ref weightSpeed, 0.9f);

        Vector3 drift = new(Mathf.Sin(Time.time * 0.23f) * sway.x, Mathf.Sin(Time.time * 0.31f) * sway.y, 0f);
        transform.position = home + drift + (focus - home) * (approach * weight);
        transform.LookAt(Vector3.Lerp(aim, focus, 0.3f * weight));
    }
}
