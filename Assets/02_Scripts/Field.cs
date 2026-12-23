using UnityEngine;

// 밭. 작물이 다닐 수 있는 범위와 땅 높이를 알려 준다.
public class Field : MonoBehaviour
{
    public const float Front = -2.3f;
    public const float Back = 5.4f;
    const float Widening = 0.5f;

    public Collider ground;

    // 화면의 왼쪽·오른쪽 끝. 원근 때문에 뒤로 갈수록 넓다. 카메라 위치나 화각을 바꾸면 함께 맞춘다.
    public static float EdgeAt(float z)
    {
        return 6.1f + Widening * z;
    }

    public static Vector3 Clamp(Vector3 position, float half)
    {
        position.z = Mathf.Clamp(position.z, Front, Back);
        float edge = EdgeAt(position.z) - half;
        position.x = Mathf.Clamp(position.x, -edge, edge);
        return position;
    }

    // 밭을 벗어난 작물을 안으로 되돌리고 속도를 튕긴다. 세게 부딪혔으면 true.
    public static bool Bounce(ref Vector3 position, ref Vector3 velocity, float half, float bounce)
    {
        bool hit = false;
        float side = Mathf.Sign(position.x);
        if (position.x * side + half > EdgeAt(position.z))
        {
            hit |= Reflect(ref velocity, new Vector3(side, 0f, -Widening).normalized, bounce);
        }
        if (position.z > Back)
        {
            hit |= Reflect(ref velocity, Vector3.forward, bounce);
        }
        else if (position.z < Front)
        {
            hit |= Reflect(ref velocity, Vector3.back, bounce);
        }
        position = Clamp(position, half);
        return hit;
    }

    static bool Reflect(ref Vector3 velocity, Vector3 outward, float bounce)
    {
        float speed = Vector3.Dot(velocity, outward);
        if (speed <= 0f)
        {
            return false;
        }
        velocity -= outward * speed * (1f + bounce);
        return speed > 0.8f;
    }

    public float HeightAt(Vector3 position)
    {
        var down = new Ray(new Vector3(position.x, 5f, position.z), Vector3.down);
        return ground.Raycast(down, out RaycastHit hit, 10f) ? hit.point.y : 0f;
    }
}
