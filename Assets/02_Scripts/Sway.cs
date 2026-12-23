using UnityEngine;

// 자식(새싹, 나무)들을 바람에 흔들리듯 뿌리에서 조금씩 기울인다.
public class Sway : MonoBehaviour
{
    public float angle = 4f;
    public float speed = 1.4f;

    Quaternion[] rest;

    void Awake()
    {
        rest = new Quaternion[transform.childCount];
        for (int i = 0; i < rest.Length; i++)
        {
            rest[i] = transform.GetChild(i).rotation;
        }
    }

    void Update()
    {
        for (int i = 0; i < rest.Length; i++)
        {
            Transform plant = transform.GetChild(i);
            float wind = Mathf.Sin(Time.time * speed - plant.position.x * 0.5f) + 0.4f * Mathf.Sin(Time.time * speed * 2.3f + i);
            plant.rotation = Quaternion.Euler(0f, 0f, wind * angle) * rest[i];
        }
    }
}
